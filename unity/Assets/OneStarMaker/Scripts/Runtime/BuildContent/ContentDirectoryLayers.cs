#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Runtime.BuildContent
{
    /// <summary>
    /// 1 つの session が所有する、順のある層の列（base と任意の上書き 1 つ、または同じ revision の単位の列）。層ごとの native の登録・root・索引と、
    /// 層をまたぐ key の解決、層の部分を持つ cache の key、登録の順と逆順の解除、巻き戻しの再試行をここに置く。
    /// token・発行済みの処理・失敗した後始末の数え方は session に残し（session 全体で 1 組）、ここは数えない。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 層は登録の口の引数だけで決まり、作った後に足す・外す member を持たない。上書きは最初の load より前に base と一緒に揃う。
    /// </para>
    /// <para>
    /// 解除は層の列の逆順に 1 層ずつ行い、ある層の解除が失敗したらそれより前の層（base）を解除しない。後から登録した directory の解除は、
    /// 先に登録した directory から載せた物を壊すことがある（Unity の挙動）ので、上書きが残ったまま base を外す順を作らない。
    /// 各層の成功した解除は高々 1 回で、どこまで解除したかをここで保持する。全ての層を解除してから gate の予約を返す。
    /// session の解除の 3 経路（明示 close・自動の解除、Play 停止、登録の巻き戻し）と、巻き戻しの再試行は全て
    /// <see cref="TryUnregisterAll"/> を呼ぶだけにし、どれが先に走っても同じ層を 2 回解除しない。
    /// </para>
    /// <para>
    /// 巻き戻しの再試行は process に 1 つだけ保留できる。gate は登録を 1 件しか持たず（層は 1 件の登録の中にある）、
    /// 次の登録は native の登録の前に保留中の再試行を走らせ、失敗すれば登録を拒むので、2 つ目が要る時点が無い。
    /// script の reload で static が消えても、その時点で native の登録は Unity 側でも消えている（実測）ので、static のままでよい。
    /// </para>
    /// </remarks>
    internal sealed class ContentDirectoryLayers
    {
        private static readonly object PendingSync = new();
        private static ContentDirectoryLayers? _pendingRollback;

        private readonly Layer[] _layers;
        private readonly IDisposable _reservation;
        private readonly object _sync = new();
        private bool _reservationReturned;
        // 上書きの root にある native の id と同じ id を持つ base の entry。native の load は directory を指定せず id で読むので、
        // この entry を base から読んでも上書きの版が出る。base の層の解決から除き、record と base の pin を嘘にしない。
        private readonly HashSet<BuildContentEntry> _shadowed = new();

        // 単位の列の登録だけが持つ、検証済みの索引（key → 単位の答えの正本）。base と上書きの登録では null。
        private readonly VerifiedRevisionUnits? _units;
        private readonly Dictionary<string, Layer> _unitLayers = new(StringComparer.Ordinal);

        private ContentDirectoryLayers(Layer[] layers, IDisposable reservation, VerifiedRevisionUnits? units = null)
        {
            _layers = layers; _reservation = reservation; _units = units;
            foreach (var layer in layers)
                if (layer.Role == LayerRole.Unit) _unitLayers.Add(layer.UnitName!, layer);
        }

        /// <summary>先頭の層（base、単位の列では一番上の common の単位）。</summary>
        internal Layer Base => _layers[0];

        /// <summary>上書きの層（役割で決める。層の数や位置では決めない）。上書きを渡さない登録では null。</summary>
        internal Layer? Overlay => _layers.FirstOrDefault(x => x.Role == LayerRole.Overlay);

        /// <summary>単位の列の登録か。</summary>
        internal bool IsUnits => _units != null;

        /// <summary>登録した単位の層（登録の順）。単位の列でない登録では空。</summary>
        internal IReadOnlyList<Layer> UnitLayers => _layers.Where(x => x.Role == LayerRole.Unit).ToArray();

        /// <summary>全ての層の解除と予約の返却が済んだか。</summary>
        internal bool IsReleased
        {
            get { lock (_sync) return _reservationReturned; }
        }

        /// <summary>
        /// 予約し、base → 上書きの順に native へ登録し、root と索引を作り、上書きの記録を base の検証済みの値と照合する。
        /// 途中で失敗したら上書き → base の順に巻き戻して例外を返す。巻き戻しが失敗したら予約を残し、次の登録の前に再試行する。
        /// </summary>
        /// <param name="verifyInsideLease">予約の中で base を検証し直す（検証済みでない登録では null を返す）。native の登録の前に呼ぶ。</param>
        internal static ContentDirectoryLayers Register(string target, Layer baseLayer, Layer? overlayLayer,
            Func<VerifiedInstalledRevision?> verifyInsideLease, out VerifiedInstalledRevision? verified)
        {
            var identity = baseLayer.Identity;
            // 単位の directory は単位の口でだけ登録する（索引との結び付きを迂回して単独に登録させない）。identity の形で拒むのは
            // 拒む側だけで、受け入れの根拠は索引の digest である。今の identity（UTC 時刻 + GUID）は '.' を含まないので掛からない。
            foreach (var layer in overlayLayer == null ? new[] { baseLayer } : new[] { baseLayer, overlayLayer })
                if (ContentRevisionIndex.IsUnitIdentity(layer.Identity))
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                        "A unit content directory (" + layer.Identity + ") can only be registered through the unit registration with its revision index.",
                        identity, target);
            VerifiedInstalledRevision? reverified = null;
            var result = RegisterCore(target, identity, overlayLayer == null ? new[] { baseLayer } : new[] { baseLayer, overlayLayer }, null,
                layers =>
                {
                    reverified = verifyInsideLease();
                    layers.RegisterNative(target, reverified);
                });
            verified = reverified;
            return result;
        }

        /// <summary>
        /// 同じ revision の単位の列を、登録の順（単位の木の親 → 子、同じ深さは名前の ordinal 順）に予約・検証し直し・native へ登録し、
        /// 各単位の root を索引と照合する。途中で失敗したら逆順に巻き戻して例外を返す（部分的な組を残さない）。
        /// </summary>
        /// <param name="verifyInsideLease">予約の中で組を検証し直す（cache の索引の写しを pin した digest で照合し、全ての単位を再検証する）。</param>
        internal static ContentDirectoryLayers RegisterUnits(string target, VerifiedRevisionUnits units, IReadOnlyList<Layer> unitLayers,
            Func<VerifiedRevisionUnits> verifyInsideLease, out VerifiedRevisionUnits verified)
        {
            if (unitLayers.Count == 0 || unitLayers.Any(x => x.Role != LayerRole.Unit))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "A unit registration takes unit layers only.", units.Revision, target);
            VerifiedRevisionUnits? reverified = null;
            var result = RegisterCore(target, units.Revision, unitLayers.ToArray(), units, layers =>
            {
                reverified = verifyInsideLease();
                if (!reverified.UnitNames.SequenceEqual(unitLayers.Select(x => x.UnitName!), StringComparer.Ordinal)
                    || !reverified.Units.Select(x => x.Identity).SequenceEqual(unitLayers.Select(x => x.Identity), StringComparer.Ordinal))
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                        "The verified unit set no longer matches the layers to register.", units.Revision, target);
                layers.RegisterNativeUnits(target, reverified);
            });
            verified = reverified!;
            return result;
        }

        // 予約 → 予約の中の検証と native の登録 → 失敗なら逆順の巻き戻し、を base と上書きの登録と単位の列で共有する。
        private static ContentDirectoryLayers RegisterCore(string target, string identity, Layer[] layerList, VerifiedRevisionUnits? units,
            Action<ContentDirectoryLayers> registerInsideReservation)
        {
            RetryPendingRollback(identity, target);
            var reservation = ContentRevisionGate.Reserve(layerList.Select(x => new ContentRevisionLayer(x.Identity, target, x.Path)).ToArray());
            var layers = new ContentDirectoryLayers(layerList, reservation, units);
            try
            {
                registerInsideReservation(layers);
                return layers;
            }
            catch (Exception ex)
            {
                if (!layers.TryUnregisterAll(out var cleanupException))
                {
                    // native 登録が残ったまま予約を返すと、別処理が物理削除を許可される。予約は gate に残し、次の登録の前に再試行する。
                    layers.DeferRollback();
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.RegistrationFailed,
                        "Content directory registration rollback failed.", identity, target,
                        innerException: new AggregateException(ex, cleanupException!));
                }
                if (ex is ContentDirectoryException) throw;
                throw new ContentDirectoryException(ContentDirectoryFailureCode.RegistrationFailed, "Content directory registration failed.", identity, target, innerException: ex);
            }
        }

        private void RegisterNative(string target, VerifiedInstalledRevision? verified)
        {
            var identity = Base.Identity;
            var baseRoot = RegisterLayer(Base, Base.Identity, target, identity);
            // 記録を持つ root は上書きとして作った directory。単独の directory・base として登録すると、照合を経ずに読まれる。
            if (baseRoot.OverlayBase != null)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidRoot,
                    "Content directory root carries an overlay base record; it can only be registered as an overlay layer.", identity, target);
            var overlay = Overlay;
            if (overlay == null) return;

            var overlayRoot = RegisterLayer(overlay, overlay.Identity, target, identity);
            var record = overlayRoot.OverlayBase
                ?? throw new ContentDirectoryException(ContentDirectoryFailureCode.OverlayBaseMissing,
                    "The overlay content directory root has no base record.", identity, target);
            if (verified == null)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "An overlay can only be stacked on a verified installed revision.", identity, target);
            var mismatch = BuildContentOverlayBase.FindMismatch(record, verified, baseRoot.Declaration?.Name);
            if (mismatch != null)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.OverlayBaseMismatch,
                    "The overlay base record does not match the registered base (" + mismatch + ").", identity, target);
            ComputeShadow();
        }

        // 単位の列の native の登録。各単位の root の identity が単位の identity であること（TryCreate）、上書きの記録を持たないこと、
        // root の entry の (logical key, kind, 表現) の集合が索引のその単位の一覧と等しいこと、単位の間で宣言が同じこと、
        // 単位の root の entry の native の id が別の単位の root の entry と重ならないこと（native の load は directory を指定せず id で読むので、
        // 重なると論理の entry と実体が食い違う）を、全ての単位を登録した後に確かめる。どれかに落ちれば呼び手が逆順に巻き戻す。
        private void RegisterNativeUnits(string target, VerifiedRevisionUnits units)
        {
            var revision = units.Revision;
            foreach (var layer in _layers)
            {
                var root = RegisterLayer(layer, layer.Identity, target, revision);
                if (root.OverlayBase != null)
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidRoot,
                        "A unit content directory root must not carry an overlay base record.", revision, target);
            }
            var declaration = Base.Root!.Declaration?.Name;
            foreach (var layer in _layers)
            {
                if (!string.Equals(layer.Root!.Declaration?.Name, declaration, StringComparison.Ordinal))
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidRoot,
                        "Unit " + layer.UnitName + " was built from a different declaration.", revision, target);
                var expected = units.Index.FindUnit(layer.UnitName!)!.Roots
                    .Select(x => x.logicalKey + "\n" + x.kind + "\n" + ContentEntryMatch.EffectiveRepresentation(x.representation))
                    .OrderBy(x => x, StringComparer.Ordinal);
                var actual = layer.Index!.Entries
                    .Select(x => x.LogicalKey + "\n" + x.Kind + "\n" + ContentEntryMatch.EffectiveRepresentation(x.Representation))
                    .OrderBy(x => x, StringComparer.Ordinal);
                if (!expected.SequenceEqual(actual, StringComparer.Ordinal))
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidRoot,
                        "The root entries of unit " + layer.UnitName + " do not match the revision index.", revision, target);
            }
            for (var i = 0; i < _layers.Length; i++)
                for (var j = i + 1; j < _layers.Length; j++)
                    foreach (var a in _layers[i].Index!.Entries)
                        foreach (var b in _layers[j].Index!.Entries)
                            if (SameNativeId(a, b))
                                throw new ContentDirectoryException(ContentDirectoryFailureCode.EntryAmbiguous,
                                    "Units " + _layers[i].UnitName + " and " + _layers[j].UnitName + " have root entries with the same native id.",
                                    revision, target, a.LogicalKey, a.Representation);
        }

        private static BuildContentRoot RegisterLayer(Layer layer, string expectedIdentity, string target, string sessionIdentity)
        {
            var registered = layer.Native.Register(layer.Path);
            // 有効な handle を得た層だけを解除の対象にする（1 directory の登録の巻き戻しと同じ）。
            layer.Registered = registered;
            if (!registered)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.RegistrationFailed,
                    "Content directory registration returned an invalid handle.", sessionIdentity, target);
            var roots = layer.Native.GetRoots();
            if (roots.Length != 1 || roots[0] == null)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidRoot, "Content directory must contain exactly one BuildContentRoot.", sessionIdentity, target);
            if (!ContentDirectoryIndex.TryCreate(roots[0], expectedIdentity, target, out var index, out var issue))
                throw new ContentDirectoryException(issue.Code, issue.Message, sessionIdentity, target, issue.LogicalKey, issue.Representation);
            layer.Root = roots[0];
            layer.Index = index;
            return roots[0];
        }

        private void ComputeShadow()
        {
            var overlay = Overlay!.Index!.Entries;
            foreach (var entry in Base.Index!.Entries)
                foreach (var other in overlay)
                    if (SameNativeId(entry, other)) { _shadowed.Add(entry); break; }
        }

        // Scene は loadable scene id、Object は loadable object id。種別をまたいでは比べない。
        private static bool SameNativeId(BuildContentEntry a, BuildContentEntry b)
        {
            if (a.Kind != b.Kind) return false;
            if (a.Kind == BuildContentKind.Scene) return a.SceneId.Equals(b.SceneId);
            return a.Object != null && b.Object != null && a.Object.LoadableObjectId.Equals(b.Object.LoadableObjectId);
        }

        /// <summary>
        /// (logical key, kind, 実効の表現) の単位で層を選ぶ。上書きを渡さない登録では今の 1 directory の規則のまま。
        /// 上書きを重ねた登録: 要求の表現 R を上書き → base（影を除く）の順に引き、どちらにも無く R が Full でなければ Full を同じ順に引く。
        /// 表現の指定が無い要求は Full だけを引く。
        /// </summary>
        internal LayerResolution Resolve(string logicalKey, BuildContentKind kind, string representation)
        {
            if (_units != null)
            {
                // 単位の列: key の単位を索引で決め（1 つの key の全ての表現は 1 つの単位にある）、その単位が登録されていれば
                // その層の中で今の規則（要求の表現が無ければ Full）で引く。登録されていなければ見つからないとし、単位の名前を返す。
                // 答えは登録した単位の集合と順に依らない。
                var unit = _units.Index.FindUnitOf(kind, logicalKey, representation);
                if (unit == null) return default;
                if (!_unitLayers.TryGetValue(unit, out var layer)) return new LayerResolution(null, null, false, unit);
                var found = kind == BuildContentKind.Scene
                    ? layer.Index!.TryResolveScene(logicalKey, representation, out var unitEntry, out _)
                    : layer.Index!.TryResolveObject(logicalKey, representation, out unitEntry, out _);
                return found ? new LayerResolution(layer, unitEntry, false) : default;
            }
            var overlay = Overlay;
            if (overlay == null)
            {
                var found = kind == BuildContentKind.Scene
                    ? Base.Index!.TryResolveScene(logicalKey, representation, out var single, out _)
                    : Base.Index!.TryResolveObject(logicalKey, representation, out single, out _);
                return found ? new LayerResolution(Base, single, false) : default;
            }

            var requested = ContentEntryMatch.EffectiveRepresentation(representation);
            if (overlay.Index!.TryGetExact(logicalKey, requested, kind, out var entry))
                return new LayerResolution(overlay, entry, false);
            var shadowedAtRequested = false;
            if (Base.Index!.TryGetExact(logicalKey, requested, kind, out entry))
            {
                if (!_shadowed.Contains(entry!)) return new LayerResolution(Base, entry, false);
                shadowedAtRequested = true;
            }
            if (!string.Equals(requested, ContentEntryMatch.Full, StringComparison.Ordinal))
            {
                if (overlay.Index.TryGetExact(logicalKey, ContentEntryMatch.Full, kind, out entry))
                    return new LayerResolution(overlay, entry, shadowedAtRequested);
                if (Base.Index.TryGetExact(logicalKey, ContentEntryMatch.Full, kind, out entry) && !_shadowed.Contains(entry!))
                    return new LayerResolution(Base, entry, shadowedAtRequested);
            }
            return new LayerResolution(null, null, shadowedAtRequested);
        }

        /// <summary>
        /// 層の列の逆順に、未解除の層を 1 つずつ解除し、全て済んだら予約を返す。失敗したらそこで止め（前の層を解除しない）、false と例外を返す。
        /// 何度呼んでも、成功した層は再び解除しない。
        /// </summary>
        internal bool TryUnregisterAll(out Exception? failure)
        {
            lock (_sync)
            {
                failure = null;
                if (_reservationReturned) return true;
                for (var i = _layers.Length - 1; i >= 0; i--)
                {
                    var layer = _layers[i];
                    if (!layer.Registered || layer.Unregistered) continue;
                    try { layer.Native.Unregister(); layer.Unregistered = true; }
                    catch (Exception ex) { failure = ex; return false; }
                }
                try { _reservation.Dispose(); _reservationReturned = true; }
                catch (Exception ex) { failure = ex; return false; }
                return true;
            }
        }

        /// <summary>次の登録の前に走る巻き戻しの再試行が保留されているか（test が途中の状態を見るため）。</summary>
        internal static bool HasPendingRollback
        {
            get { lock (PendingSync) return _pendingRollback != null; }
        }

        /// <summary>解除に失敗した層の列を、次の登録の前の再試行に預ける（保留は process に 1 つ）。</summary>
        internal void DeferRollback()
        {
            lock (PendingSync) _pendingRollback ??= this;
        }

        private static void RetryPendingRollback(string identity, string target)
        {
            lock (PendingSync)
            {
                // 別 path への再試行でも、先の解除が成功するまで新規登録しない。
                var pending = _pendingRollback;
                if (pending == null) return;
                if (pending.TryUnregisterAll(out var failure)) { _pendingRollback = null; return; }
                throw new ContentDirectoryException(ContentDirectoryFailureCode.RegistrationFailed,
                    "Earlier content directory rollback is still pending.", identity, target, innerException: failure);
            }
        }

        /// <summary>
        /// session に共通の cache の前置き。base と上書きの登録は base の directory の値（1 層の登録の今の前置きと同じ）、
        /// 単位の列は revision と索引の digest から作る（どの単位の identity でもない）。
        /// </summary>
        internal string CachePrefix(string target) => _units == null
            ? ContentDirectoryIndex.CachePrefix(Base.Path, Base.Identity, target)
            : ContentDirectoryIndex.UnitsPrefix(_units.Revision, _units.IndexSha256, target);

        /// <summary>選ばれた層の entry の cache の key。上書きと単位の層は共通の前置きの後に層の部分を続ける。</summary>
        internal string CacheKey(string target, Layer layer, BuildContentEntry entry)
        {
            var prefix = CachePrefix(target);
            return ContentDirectoryIndex.CacheKey(layer.Role switch
            {
                LayerRole.Overlay => ContentDirectoryIndex.OverlayLayerPrefix(prefix, layer.Path, layer.Identity),
                LayerRole.Unit => ContentDirectoryIndex.UnitLayerPrefix(prefix, layer.Path, layer.Identity),
                _ => prefix
            }, entry);
        }

        internal enum LayerRole { Base, Overlay, Unit }

        /// <summary>層 1 つ。path は gate で正規化した値。役割（base・上書き・単位とその名前）を明示して持つ。</summary>
        internal sealed class Layer
        {
            internal Layer(bool isOverlay, string path, string identity, IContentNativeDirectory native)
            { Role = isOverlay ? LayerRole.Overlay : LayerRole.Base; Path = path; Identity = identity; Native = native; }

            /// <summary>単位の層。identity は単位の identity（索引の revision と名前から作った値）。</summary>
            internal Layer(string unitName, string path, string identity, IContentNativeDirectory native)
            { Role = LayerRole.Unit; UnitName = unitName; Path = path; Identity = identity; Native = native; }

            internal LayerRole Role { get; }
            /// <summary>単位の名前（単位の層だけ）。</summary>
            internal string? UnitName { get; }
            internal bool IsOverlay => Role == LayerRole.Overlay;
            internal string Path { get; }
            internal string Identity { get; }
            internal IContentNativeDirectory Native { get; }
            internal BuildContentRoot? Root { get; set; }
            internal ContentDirectoryIndex? Index { get; set; }
            internal bool Registered { get; set; }
            internal bool Unregistered { get; set; }
        }
    }

    /// <summary>
    /// 層の解決の答え。<see cref="Entry"/> が null なら見つからない。
    /// <see cref="BaseShadowedAtRequested"/> は「base の root に要求の表現そのものの entry があったが、上書きの id による影で除いた」。
    /// </summary>
    internal readonly struct LayerResolution
    {
        internal LayerResolution(ContentDirectoryLayers.Layer? layer, BuildContentEntry? entry, bool baseShadowedAtRequested,
            string? unregisteredUnit = null)
        { Layer = layer; Entry = entry; BaseShadowedAtRequested = baseShadowedAtRequested; UnregisteredUnit = unregisteredUnit; }

        internal ContentDirectoryLayers.Layer? Layer { get; }
        internal BuildContentEntry? Entry { get; }
        internal bool BaseShadowedAtRequested { get; }
        /// <summary>単位の列で、key の単位が索引にあるが登録されていない時の単位の名前（取れば読める単位）。それ以外は null。</summary>
        internal string? UnregisteredUnit { get; }
    }
}
