#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Runtime.BuildContent
{
    /// <summary>
    /// 1 つの session が所有する、順のある層の列（base と任意の上書き 1 つ、または同じ revision の単位の列と任意の上書き 1 つ）。層ごとの native の登録・root・索引と、
    /// 層をまたぐ key の解決、層の部分を持つ cache の key、登録の順と逆順の解除、巻き戻しの再試行をここに置く。
    /// token・発行済みの処理・失敗した後始末の数え方は session に残し（session 全体で 1 組）、ここは数えない。
    /// </summary>
    /// <remarks>
    /// <para>
    /// base と上書きの層は登録の口の引数だけで決まり、作った後に足す・外す member を持たない。上書きは最初の load より前に base と一緒に揃う。
    /// 単位の列だけは、同じ検証済みの索引のまだ登録していない単位を <see cref="AppendUnits"/> で、上書きの層 1 つを最初の load の前に
    /// <see cref="AppendOverlay"/> で足せる（外す member は無い）。
    /// 解決に使う公開の層の列（<c>_published</c>）と、解除の順と済みの印を持つ後始末の台帳（<c>_ledger</c>）を分けて持つ。
    /// 足す区間で巻き戻せなかった層は台帳にだけ入れ、公開の列に入れない（読ませないが、終わりの解除で解除し直す）。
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

        // 解決に使う公開の層の列。copy-on-write で差し替える（読み手は lock を取らない）。
        private volatile Layer[] _published;
        // 後始末の台帳: 登録した全ての層（巻き戻せなかった層を含む）の登録の順。解除はこの逆順。_sync の中で読み書きする。
        private readonly List<Layer> _ledger;
        private readonly IDisposable _reservation;
        private readonly object _sync = new();
        private bool _reservationReturned;
        // 上書きの root にある native の id と同じ id を持つ、上書きでない層（base、単位の列では公開済みの単位）の entry。native の load は
        // directory を指定せず id で読むので、この entry をその層から読んでも上書きの版が出る。層の解決から除き、record と pin を嘘にしない。
        // copy-on-write で差し替える（単位の session では上書きを最初の load の前に足す区間で 1 回だけ作る）。上書きの後に足す単位は、
        // 追加の検査が上書きの root の id と同じ比べ方（SameNativeId）で重なりを拒むので影を持たず、作り直さない。
        private volatile HashSet<BuildContentEntry> _shadowed = new();

        // 単位の列の登録だけが持つ、検証済みの索引（key → 単位の答えの正本）。base と上書きの登録では null。
        private readonly VerifiedRevisionUnits? _units;
        // 公開した単位の層（名前 → 層）。copy-on-write で差し替える。
        private volatile Dictionary<string, Layer> _unitLayers = new(StringComparer.Ordinal);
        // 公開した単位の root の entry の native の id（足す単位の検査が 2 重の繰り返しにならないよう集合で持つ）。単位の列だけ。
        private NativeIds _nativeIds = new();

        private ContentDirectoryLayers(Layer[] layers, IDisposable reservation, VerifiedRevisionUnits? units = null)
        {
            _published = layers; _ledger = new List<Layer>(layers); _reservation = reservation; _units = units;
            var unitLayers = new Dictionary<string, Layer>(StringComparer.Ordinal);
            foreach (var layer in layers)
                if (layer.Role == LayerRole.Unit) unitLayers.Add(layer.UnitName!, layer);
            _unitLayers = unitLayers;
        }

        /// <summary>先頭の層（base、単位の列では一番上の common の単位）。</summary>
        internal Layer Base => _published[0];

        /// <summary>上書きの層（役割で決める。層の数や位置では決めない）。上書きを渡さない登録では null。</summary>
        internal Layer? Overlay => _published.FirstOrDefault(x => x.Role == LayerRole.Overlay);

        /// <summary>単位の列の登録か。</summary>
        internal bool IsUnits => _units != null;

        /// <summary>公開した単位の層（登録の順）。単位の列でない登録では空。</summary>
        internal IReadOnlyList<Layer> UnitLayers => _published.Where(x => x.Role == LayerRole.Unit).ToArray();

        /// <summary>その単位を公開したか（足す区間で巻き戻せなかった単位は公開しない）。</summary>
        internal bool HasUnit(string unitName) => _unitLayers.ContainsKey(unitName);

        /// <summary>
        /// 後始末の台帳の snapshot（登録の順の層の identity。巻き戻せずに台帳にだけ入れた層を含む）。終わりの解除はこの逆順。
        /// test と判定の実機の case が登録の順を観測するための読み口で、製品の判断に使わない。
        /// </summary>
        internal IReadOnlyList<string> LedgerSnapshot()
        {
            lock (_sync) return _ledger.Select(x => x.Identity).ToArray();
        }

        /// <summary>全ての層の解除と予約の返却が済んだか。</summary>
        internal bool IsReleased
        {
            get { lock (_sync) return _reservationReturned; }
        }

        internal (int UnreleasedLayers, bool ReservationReturnConfirmed) CaptureRetention()
        {
            lock (_sync)
            {
                int unreleased = 0;
                foreach (var layer in _ledger)
                {
                    if (layer.Registered && !layer.Unregistered)
                        unreleased++;
                }
                return (unreleased, _reservationReturned);
            }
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
            var reservation = ContentRevisionGate.Reserve(layerList.Select(x => new ContentRevisionLayer(x.Identity, target, x.Path)).ToArray(), units != null);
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
            _shadowed = ComputeShadow(new[] { Base }, overlay);
        }

        // 単位の列の native の登録。各単位の root の identity が単位の identity であること（TryCreate）、上書きの記録を持たないこと、
        // root の entry の (logical key, kind, 表現) の集合が索引のその単位の一覧と等しいこと、単位の間で宣言が同じこと、
        // 単位の root の entry の native の id が別の単位の root の entry と重ならないこと（native の load は directory を指定せず id で読むので、
        // 重なると論理の entry と実体が食い違う）を、全ての単位を登録した後に確かめる。どれかに落ちれば呼び手が逆順に巻き戻す。
        private void RegisterNativeUnits(string target, VerifiedRevisionUnits units)
        {
            var revision = units.Revision;
            var layers = _published;
            foreach (var layer in layers)
            {
                var root = RegisterLayer(layer, layer.Identity, target, revision);
                if (root.OverlayBase != null)
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidRoot,
                        "A unit content directory root must not carry an overlay base record.", revision, target);
            }
            var declaration = Base.Root!.Declaration?.Name;
            foreach (var layer in layers) CheckUnitRoot(layer, units.Index, declaration, revision, target);
            for (var i = 0; i < layers.Length; i++)
                for (var j = i + 1; j < layers.Length; j++)
                    foreach (var a in layers[i].Index!.Entries)
                        foreach (var b in layers[j].Index!.Entries)
                            if (SameNativeId(a, b))
                                throw new ContentDirectoryException(ContentDirectoryFailureCode.EntryAmbiguous,
                                    "Units " + layers[i].UnitName + " and " + layers[j].UnitName + " have root entries with the same native id.",
                                    revision, target, a.LogicalKey, a.Representation);
            var ids = new NativeIds();
            foreach (var layer in layers) ids.AddAll(layer.Index!.Entries);
            _nativeIds = ids;
        }

        // 単位の root の宣言の名前が base（common の単位）と同じで、root の entry の (logical key, kind, 表現) の集合が索引のその単位の一覧と等しいこと。
        private static void CheckUnitRoot(Layer layer, ContentRevisionIndex index, string? declaration, string revision, string target)
        {
            if (!string.Equals(layer.Root!.Declaration?.Name, declaration, StringComparison.Ordinal))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidRoot,
                    "Unit " + layer.UnitName + " was built from a different declaration.", revision, target);
            var expected = index.FindUnit(layer.UnitName!)!.Roots
                .Select(x => x.logicalKey + "\n" + x.kind + "\n" + ContentEntryMatch.EffectiveRepresentation(x.representation))
                .OrderBy(x => x, StringComparer.Ordinal);
            var actual = layer.Index!.Entries
                .Select(x => x.LogicalKey + "\n" + x.Kind + "\n" + ContentEntryMatch.EffectiveRepresentation(x.Representation))
                .OrderBy(x => x, StringComparer.Ordinal);
            if (!expected.SequenceEqual(actual, StringComparer.Ordinal))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidRoot,
                    "The root entries of unit " + layer.UnitName + " do not match the revision index.", revision, target);
        }

        /// <summary>
        /// 公開済みの単位の列に、同じ検証済みの索引のまだ登録していない単位の組を足す（main thread の追加の区間の中で、同じ session の
        /// 発行中の native の処理が 0 の時に呼ぶ）。gate の登録を延長し、親 → 子の順に 1 単位ずつ native に登録してその単位を検査し、
        /// 全てが通った時だけ公開の列と単位の辞書を差し替えて延長を commit する。
        /// </summary>
        /// <remarks>
        /// <para>
        /// 組は all-or-nothing。どれかの単位の登録・検査が落ちれば、この区間で登録した単位を逆順に解除する。全て解除できれば延長を取り消す
        /// （台帳と lease を残さず、次の要求は取り直しから始める）。区間の単位は未公開で、発行中の native の処理も無いので、その単位から
        /// 載った物もその単位の id で載った物も無く、解除が既載の物を壊さない。
        /// </para>
        /// <para>
        /// 巻き戻しの解除が失敗した時は、その層で逆順の解除を止め（親を先に解除しない）、延長を commit して lease を登録へ移し、
        /// 区間の層を後始末の台帳にだけ入れる（公開しない）。呼び手は session を止めた状態にし、層は終わりの解除が台帳の逆順に解除し直す。
        /// </para>
        /// <para>
        /// 検査は今の単位の列の登録と同じ（root がちょうど 1 つで identity が単位の identity、上書きの記録を持たない、宣言の名前、
        /// root の entry と索引の一覧、公開済みの単位と同じ区間で先に足した単位の root の entry との native の id の重なり）を、足す単位だけについて行う。
        /// </para>
        /// </remarks>
        /// <param name="appended">足す単位の検証済みの値（lease の中で検証した物）。<paramref name="layers"/> と同じ並び。</param>
        /// <exception cref="ContentDirectoryException">
        /// 単位の列でない・組が空・単位が公開済み（<see cref="ContentDirectoryFailureCode.InvalidConfiguration"/>）、gate の延長の拒否。どれも何も登録していない。
        /// native の登録と検査の失敗は例外にせず、結果で返す。
        /// </exception>
        internal AppendResult AppendUnits(string target, VerifiedRevisionUnits appended, IReadOnlyList<Layer> layers)
        {
            var units = _units ?? throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                "Only a registration of a revision divided into units can add units.", Base.Identity, target);
            var revision = units.Revision;
            if (layers == null || layers.Count == 0 || appended == null || layers.Count != appended.UnitNames.Count
                || layers.Where((x, i) => x.Role != LayerRole.Unit || !string.Equals(x.UnitName, appended.UnitNames[i], StringComparison.Ordinal)).Any()
                || !string.Equals(appended.IndexSha256, units.IndexSha256, StringComparison.Ordinal))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "The units to add must be unit layers of the same revision index.", revision, target);
            var published = _unitLayers;
            var again = layers.Where(x => published.ContainsKey(x.UnitName!)).Select(x => x.UnitName).ToArray();
            if (again.Length != 0)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Units " + string.Join(", ", again) + " are already registered.", revision, target);

            var extension = ContentRevisionGate.Extend(_reservation, layers.Select(x => new ContentRevisionLayer(x.Identity, target, x.Path)).ToArray());
            var registerCalls = 0;
            var ids = _nativeIds.Copy();
            try
            {
                var declaration = Base.Root!.Declaration?.Name;
                foreach (var layer in layers)
                {
                    registerCalls++;
                    var root = RegisterLayer(layer, layer.Identity, target, revision);
                    if (root.OverlayBase != null)
                        throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidRoot,
                            "A unit content directory root must not carry an overlay base record.", revision, target);
                    CheckUnitRoot(layer, units.Index, declaration, revision, target);
                    var clash = ids.FindAny(layer.Index!.Entries);
                    if (clash != null)
                        throw new ContentDirectoryException(ContentDirectoryFailureCode.EntryAmbiguous,
                            "Unit " + layer.UnitName + " has a root entry with the same native id as a registered unit or the overlay root.",
                            revision, target, clash.LogicalKey, clash.Representation);
                    ids.AddAll(layer.Index.Entries);
                }
            }
            catch (Exception ex)
            {
                for (var i = layers.Count - 1; i >= 0; i--)
                {
                    var layer = layers[i];
                    if (!layer.Registered || layer.Unregistered) continue;
                    try { layer.Native.Unregister(); layer.Unregistered = true; }
                    catch (Exception cleanup)
                    {
                        // 巻き戻せない層が残る: native の寿命に lease と台帳の寿命を合わせる（公開はしない）。
                        extension.Commit();
                        lock (_sync) _ledger.AddRange(layers);
                        return new AppendResult(new AggregateException(ex, cleanup), true, registerCalls);
                    }
                }
                extension.Dispose();
                return new AppendResult(ex, false, registerCalls);
            }

            lock (_sync)
            {
                _ledger.AddRange(layers);
                var unitLayers = new Dictionary<string, Layer>(published, StringComparer.Ordinal);
                foreach (var layer in layers) unitLayers.Add(layer.UnitName!, layer);
                _published = _published.Concat(layers).ToArray();
                _unitLayers = unitLayers;
                _nativeIds = ids;
            }
            extension.Commit();
            return new AppendResult(null, false, registerCalls);
        }

        /// <summary>
        /// 公開済みの単位の列に上書きの層を 1 つ足す（main thread の区間の中で、最初の load の前に、同じ session の発行中の native の処理と
        /// 生きている token が 0 の時に呼ぶ）。gate の登録を延長し、native に登録して root の記録を単位の revision の identity（contentSet、
        /// revision、target、索引の digest、宣言の名前）と照合し、影を計算してから公開の列・影・native の id の集合を差し替えて延長を commit する。
        /// </summary>
        /// <remarks>
        /// 上書きの層は台帳の末尾に入るので、終わりの解除は（後から足した単位 →）上書き → 先に登録した単位の順になる。上書きの root の entry の
        /// native の id を単位の id の集合に足し、上書きの後の単位の追加が上書きの root と同じ id の root を持てば今の重なりの検査で拒む。
        /// 失敗は単位の追加と同じ all-or-nothing（上書きの層を解除して延長を取り消す。解除が失敗したら延長を commit し、層を台帳にだけ入れる）。
        /// </remarks>
        /// <exception cref="ContentDirectoryException">単位の列でない・上書きの層が既にある・上書きの層でない（何も登録しない）、gate の延長の拒否。</exception>
        internal AppendResult AppendOverlay(string target, Layer overlay)
        {
            var units = _units ?? throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                "Only a registration of a revision divided into units can add an overlay layer.", Base.Identity, target);
            var revision = units.Revision;
            if (overlay == null || overlay.Role != LayerRole.Overlay || Overlay != null)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "One overlay layer can be added to a unit registration.", revision, target);
            var extension = ContentRevisionGate.Extend(_reservation, new[] { new ContentRevisionLayer(overlay.Identity, target, overlay.Path) });
            HashSet<BuildContentEntry> shadowed;
            NativeIds ids;
            try
            {
                var root = RegisterLayer(overlay, overlay.Identity, target, revision);
                var record = root.OverlayBase
                    ?? throw new ContentDirectoryException(ContentDirectoryFailureCode.OverlayBaseMissing,
                        "The overlay content directory root has no base record.", revision, target);
                var mismatch = BuildContentOverlayBase.FindMismatch(record, units.ContentSet, units.Revision, units.Target, units.IndexSha256,
                    Base.Root!.Declaration?.Name);
                if (mismatch != null)
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.OverlayBaseMismatch,
                        "The overlay base record does not match the registered revision divided into units (" + mismatch + ").", revision, target);
                shadowed = ComputeShadow(_published, overlay);
                ids = _nativeIds.Copy();
                ids.AddAll(overlay.Index!.Entries);
            }
            catch (Exception ex)
            {
                if (overlay.Registered && !overlay.Unregistered)
                {
                    try { overlay.Native.Unregister(); overlay.Unregistered = true; }
                    catch (Exception cleanup)
                    {
                        extension.Commit();
                        lock (_sync) _ledger.Add(overlay);
                        return new AppendResult(new AggregateException(ex, cleanup), true, 1);
                    }
                }
                extension.Dispose();
                return new AppendResult(ex, false, overlay.Registered ? 1 : 0);
            }

            lock (_sync)
            {
                _ledger.Add(overlay);
                _published = _published.Concat(new[] { overlay }).ToArray();
                _shadowed = shadowed;
                _nativeIds = ids;
            }
            extension.Commit();
            return new AppendResult(null, false, 1);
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

        // 影: 上書きでない全ての層（base と上書きの登録では base だけ、単位の列では公開済みの単位）の entry のうち、上書きの root の entry と
        // 同じ native の id の物。base と上書きの組と、単位の列と上書きの組で同じ 1 つの規則にする。
        private static HashSet<BuildContentEntry> ComputeShadow(IEnumerable<Layer> layers, Layer overlay)
        {
            var shadowed = new HashSet<BuildContentEntry>();
            var overlayEntries = overlay.Index!.Entries;
            foreach (var layer in layers)
            {
                if (layer.Role == LayerRole.Overlay) continue;
                foreach (var entry in layer.Index!.Entries)
                    foreach (var other in overlayEntries)
                        if (SameNativeId(entry, other)) { shadowed.Add(entry); break; }
            }
            return shadowed;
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
                var unitOverlay = Overlay;
                if (unitOverlay != null) return ResolveUnitsWithOverlay(unitOverlay, logicalKey, kind, representation);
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
            var baseShadowed = _shadowed;
            if (Base.Index!.TryGetExact(logicalKey, requested, kind, out entry))
            {
                if (!baseShadowed.Contains(entry!)) return new LayerResolution(Base, entry, false);
                shadowedAtRequested = true;
            }
            if (!string.Equals(requested, ContentEntryMatch.Full, StringComparison.Ordinal))
            {
                if (overlay.Index.TryGetExact(logicalKey, ContentEntryMatch.Full, kind, out entry))
                    return new LayerResolution(overlay, entry, shadowedAtRequested);
                if (Base.Index.TryGetExact(logicalKey, ContentEntryMatch.Full, kind, out entry) && !baseShadowed.Contains(entry!))
                    return new LayerResolution(Base, entry, shadowedAtRequested);
            }
            return new LayerResolution(null, null, shadowedAtRequested);
        }

        // 単位の列に上書きを重ねた登録の解決。base と上書きの規則の base を「索引が決める key の単位の層」に置き換えた物:
        // 上書きの要求の表現 → key の単位の要求の表現（影なら飛ばす）→ 要求が Full でなければ上書きの Full → key の単位の Full（影なら飛ばす）。
        // 上書きにだけある root（索引に無い key）は、索引を引く前に上書きで答える。key の単位が未登録の時、上書きに要求の表現そのものが
        // あれば上書きで答え、無ければ索引がその単位に引く表現（要求の表現、次に Full）があると示す時だけ未登録の単位の結果を返す
        // （供給が足してから引き直す）。これで答えは登録した単位の集合に依らない（単位の列の不変）。
        private LayerResolution ResolveUnitsWithOverlay(Layer overlay, string logicalKey, BuildContentKind kind, string representation)
        {
            var shadowed = _shadowed;
            var requested = ContentEntryMatch.EffectiveRepresentation(representation);
            if (overlay.Index!.TryGetExact(logicalKey, requested, kind, out var entry))
                return new LayerResolution(overlay, entry, false);
            var unit = _units!.Index.FindUnitOf(kind, logicalKey, representation);
            Layer? layer = null;
            if (unit != null && !_unitLayers.TryGetValue(unit, out layer))
            {
                if (IndexHas(unit, logicalKey, kind, requested)) return new LayerResolution(null, null, false, unit);
                layer = null;
            }
            var shadowedAtRequested = false;
            if (layer != null && layer.Index!.TryGetExact(logicalKey, requested, kind, out entry))
            {
                if (!shadowed.Contains(entry!)) return new LayerResolution(layer, entry, false);
                shadowedAtRequested = true;
            }
            if (!string.Equals(requested, ContentEntryMatch.Full, StringComparison.Ordinal))
            {
                if (overlay.Index.TryGetExact(logicalKey, ContentEntryMatch.Full, kind, out entry))
                    return new LayerResolution(overlay, entry, shadowedAtRequested);
                if (unit != null && layer == null && IndexHas(unit, logicalKey, kind, ContentEntryMatch.Full))
                    return new LayerResolution(null, null, false, unit);
                if (layer != null && layer.Index!.TryGetExact(logicalKey, ContentEntryMatch.Full, kind, out entry) && !shadowed.Contains(entry!))
                    return new LayerResolution(layer, entry, shadowedAtRequested);
            }
            return new LayerResolution(null, null, shadowedAtRequested);
        }

        // 索引の単位の root の一覧に (logical key, kind, 実効の表現) が在るか（登録の前に、その単位が要求の表現を持つかを知る）。
        private bool IndexHas(string unit, string logicalKey, BuildContentKind kind, string effectiveRepresentation)
            => _units!.Index.FindUnit(unit)!.Roots.Any(x => string.Equals(x.logicalKey, logicalKey, StringComparison.Ordinal)
                && string.Equals(x.kind, kind.ToString(), StringComparison.Ordinal)
                && string.Equals(ContentEntryMatch.EffectiveRepresentation(x.representation), effectiveRepresentation, StringComparison.Ordinal));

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
                for (var i = _ledger.Count - 1; i >= 0; i--)
                {
                    var layer = _ledger[i];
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
    /// <see cref="ContentDirectoryLayers.AppendUnits"/> の結果。<see cref="Failure"/> が null なら公開した。
    /// <see cref="Retained"/> は巻き戻しの解除が失敗し、層を後始末の台帳と登録の lease に残したこと（呼び手は session を止める）。
    /// <see cref="RegisterCalls"/> はこの区間の native の登録の呼び出しの回数（観測用）。
    /// </summary>
    internal readonly struct AppendResult
    {
        internal AppendResult(Exception? failure, bool retained, int registerCalls)
        { Failure = failure; Retained = retained; RegisterCalls = registerCalls; }

        internal Exception? Failure { get; }
        internal bool Retained { get; }
        internal int RegisterCalls { get; }
    }

    // 単位の root の entry の native の id の集合（Scene は loadable scene id、Object は loadable object id。種別をまたいでは比べない）。
    // 比べ方は SameNativeId と同じ値の Equals（id は値の型なので、object の集合でも値で比べる）。
    internal sealed class NativeIds
    {
        private readonly HashSet<object> _scenes;
        private readonly HashSet<object> _objects;

        internal NativeIds() : this(new HashSet<object>(), new HashSet<object>()) { }

        private NativeIds(HashSet<object> scenes, HashSet<object> objects) { _scenes = scenes; _objects = objects; }

        internal NativeIds Copy() => new(new HashSet<object>(_scenes), new HashSet<object>(_objects));

        internal BuildContentEntry? FindAny(IEnumerable<BuildContentEntry> entries)
        {
            foreach (var entry in entries)
            {
                if (entry.Kind == BuildContentKind.Scene ? _scenes.Contains(entry.SceneId)
                    : entry.Object != null && _objects.Contains(entry.Object.LoadableObjectId)) return entry;
            }
            return null;
        }

        internal void AddAll(IEnumerable<BuildContentEntry> entries)
        {
            foreach (var entry in entries)
            {
                if (entry.Kind == BuildContentKind.Scene) _scenes.Add(entry.SceneId);
                else if (entry.Object != null) _objects.Add(entry.Object.LoadableObjectId);
            }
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
