#nullable enable

using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetManagement;
using Unity.Loading;
using UnityEngine;
using UnityEngine.SceneManagement;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Runtime.BuildContent
{
    /// <summary>
    /// 一つの登録（base と任意の上書き 1 つの層の列）の発行済み token・処理・後始末と unregister の時点を所有する。
    /// 層の native の登録・解決・逆順の解除は <see cref="ContentDirectoryLayers"/> にあり、ここは数え方と load の入口に留める。
    /// token・処理・後始末は層をまたいで 1 組だけ数える。層ごとに数えると、上書きの物が 0 になった時点で上書きだけを外し、
    /// base から載せた物が残る間に上書きの解除が base の物を壊す順を作ってしまう。
    /// </summary>
    /// <remarks>
    /// AssetManagement を知らない。AssetManagement へ載せる時の変換（token・cache の key・状態の報告・計測・Scene の設定）は
    /// <c>AssetBuildIntegration/ContentDirectoryAssetBackend</c> が行い、数と状態はここだけが持つ。
    /// </remarks>
    internal sealed class ContentDirectorySession
    {
        private readonly ContentDirectoryLayers _layers;
        private int _liveTokens;
        private int _pendingOperations;
        private UniTaskCompletionSource? _operationsDrained;
        private bool _accepting = true;
        private bool _closed;
        private Exception? _closeFailure;
        private readonly List<Func<UniTask>> _failedCleanups = new();
        private Action? _evictCache;

        // 単位の列の session だけが使う: 単位の名前ごとの native の口、要求の時点の供給、足す区間の巻き戻しに失敗して止めた状態、
        // 追加の待ち（足す区間の前に新しい native の処理を止める）。どれも main thread で読み書きする（供給の worker は触らない）。
        private readonly Func<string, IContentNativeDirectory>? _backendFor;
        private volatile VerifiedRevisionUnits? _verifiedUnits;
        private ContentUnitSupply? _supply;
        // 止めた状態は _accepting と別に持つ。_accepting を偽にすると token が 0 になった時点で自動の解除が走り、Play の途中に全ての層を外すので。
        private bool _faulted;
        private bool _appendWaiting;
        private UniTaskCompletionSource? _appendReleased;

        private ContentDirectorySession(ContentDirectoryLayers layers, string target, VerifiedInstalledRevision? verifiedRevision)
        { _layers=layers; BuildIdentity=layers.Base.Identity; Target=target; Declaration=layers.Base.Root!.Declaration; VerifiedRevision=verifiedRevision; }

        // 単位の列の session。BuildIdentity は revision（どの単位の identity でもない）、宣言は全ての単位で同じ値（登録が照合済み）。
        // VerifiedRevision は null のまま（要求時解決は単位の供給元で route を作る）。
        private ContentDirectorySession(ContentDirectoryLayers layers, string target, VerifiedRevisionUnits units, Func<string, IContentNativeDirectory> backendFor)
        { _layers=layers; BuildIdentity=units.Revision; Target=target; Declaration=layers.Base.Root!.Declaration; _verifiedUnits=units; _backendFor=backendFor; }

        public string BuildIdentity { get; }
        public string Target { get; }

        /// <summary>登録した root が持つ宣言。宣言の無い root（旧 build、合成 fixture）では null。起動が設定との不一致を見るために読む。</summary>
        internal BuildContentDeclaration? Declaration { get; }

        /// <summary>
        /// 検証済みの installed revision から登録した時の検証の値（4 欄の identity と manifest の互換の事実。登録の予約の中で検証し直した値）。
        /// 検証済みでない登録（Editor の path 指定、Player に同梱した directory）では null。要求時解決の供給元が使う。
        /// </summary>
        internal VerifiedInstalledRevision? VerifiedRevision { get; }

        /// <summary>
        /// 単位の列から登録した時の検証の値（索引の digest・revision・登録した単位と各単位の検証済みの値。登録の予約の中で検証し直した値）。
        /// 単位を足すたびに「登録済み ∪ 足した単位」（登録の順）の値へ差し替わる。単位の列でない登録では null。
        /// </summary>
        internal VerifiedRevisionUnits? VerifiedUnits => _verifiedUnits;

        /// <summary>新しい load を受け付けているか。close・Play 停止・同期終了・足す区間の巻き戻しの失敗の後は false で、戻らない。</summary>
        internal bool IsAccepting => _accepting && !_closed && !_faulted;

        /// <summary>足す区間の巻き戻しの解除が失敗し、session を止めたか（層は終わりの解除が解除し直す）。</summary>
        internal bool IsFaulted => _faulted;

        /// <summary>その単位を登録して公開したか（単位の列でない登録では常に false）。</summary>
        internal bool HasUnit(string unitName) => _layers.HasUnit(unitName);

        /// <summary>付けた供給（単位の列で付けた時だけ）。</summary>
        internal ContentUnitSupply? Supply => _supply;

        /// <summary>全ての層の解除と予約の返却が済んだか（解除の失敗の後は false。close か、次の登録の前の再試行が済めば true）。</summary>
        internal bool IsClosed => _closed || _layers.IsReleased;

        /// <summary>今の数と停止の別の写し（観測用。native に触らない）。</summary>
        internal (int LiveTokens, int UnreleasedLayers, int PendingOperations, int FailedCleanups, bool ReservationReturnConfirmed,
            bool CloseFailed, bool Faulted, bool Accepting) CaptureRetention()
        {
            var (unreleased, returned) = _layers.CaptureRetention();
            return (Volatile.Read(ref _liveTokens), unreleased,
                Volatile.Read(ref _pendingOperations), _failedCleanups.Count,
                returned, _closeFailure != null, _faulted, _accepting);
        }

        /// <summary>上書きの層。上書きを重ねない登録では null。要求時解決の上書きの供給元が使う。</summary>
        internal ContentDirectoryLayers.Layer? OverlayLayer => _layers.Overlay;

        /// <summary>
        /// 層の解決（native の load はしない）。load の入口と供給元が同じ規則を使う。上書きを重ねない登録の規則は 1 directory のまま
        /// （要求の表現が無ければ Full、空の表現は Full）。
        /// </summary>
        internal LayerResolution ResolveEntry(string logicalKey, BuildContentKind kind, string representation)
            => _layers.Resolve(logicalKey, kind, representation);

        /// <summary>索引で entry を引く（native の load はしない）。層の解決が選んだ entry を返す。</summary>
        internal bool TryFindEntry(string logicalKey, BuildContentKind kind, string representation, out BuildContentEntry? entry)
        {
            entry = ResolveEntry(logicalKey, kind, representation).Entry;
            return entry != null;
        }

        public string CachePrefix => _layers.CachePrefix(Target);

        /// <summary>load が選ぶ object の cache の key の文字列と分類（load と同じ解決。native の load はしない）。</summary>
        internal (string CacheKey, AssetType Category) ResolveObjectKey(string logicalKey, string representation)
        {
            var (layer, entry) = ResolveForLoad(logicalKey, BuildContentKind.Object, representation);
            return (_layers.CacheKey(Target, layer, entry), entry.Category);
        }

        // content 入口の解決。要求の表現の base の entry が上書きの id による影で除かれた時は、別の表現（上書きの Full）へ
        // 読み替えずに拒む。呼び手は base が持つ (key, 表現) を指したが、native の id は上書きの版を読むので、どちらを渡しても要求と違う物になる。
        // 表現を読み替えたい呼び手は Full を明示して呼ぶ（要求時解決の loader は採った候補の表現で呼ぶ）。
        private (ContentDirectoryLayers.Layer Layer, BuildContentEntry Entry) ResolveForLoad(string logicalKey, BuildContentKind kind, string representation)
        {
            var resolution = _layers.Resolve(logicalKey, kind, representation);
            if (resolution.Entry != null
                && (!resolution.BaseShadowedAtRequested
                    || string.Equals(ContentEntryMatch.EffectiveRepresentation(resolution.Entry.Representation),
                        ContentEntryMatch.EffectiveRepresentation(representation), StringComparison.Ordinal)))
                return (resolution.Layer!, resolution.Entry);
            throw new ContentDirectoryException(ContentDirectoryFailureCode.EntryMissing,
                resolution.BaseShadowedAtRequested
                    ? "The base entry for the requested representation is shadowed by the overlay layer."
                    : resolution.UnregisteredUnit != null
                        ? "The entry is in unit " + resolution.UnregisteredUnit + ", which is not registered; acquire and register that unit."
                        : "No matching content entry is registered.",
                BuildIdentity, Target, logicalKey, representation);
        }

        private static string LayerSuffix(ContentDirectoryLayers.Layer layer) => layer.IsOverlay ? " (overlay layer)" : string.Empty;

        public void ConfigureCacheEviction(Action evictRevisionEntries) => _evictCache = evictRevisionEntries;

        internal static ContentDirectorySession Register(string path, string identity, string target)
            => Register(path, identity, target, new UnityContentDirectoryBackend());

        internal static ContentDirectorySession Register(string path, string identity, string target, IContentNativeDirectory backend)
        {
            if (!ContentRevisionGate.TryNormalize(identity, target, path, out var normalized))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Content directory path is invalid.", identity, target);
            if (!Directory.Exists(normalized))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Content directory path must exist.", identity, target);
            if (InstalledRevisionVerifier.LooksManaged(normalized))
            {
                var parent=Directory.GetParent(normalized) ?? throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,"Managed content root is invalid.",identity,target);
                var receipt=ContentDeliveryFiles.ReadJson<ContentInstallReceipt>(Path.Combine(parent.FullName,"receipt.json"));
                var verified=InstalledRevisionVerifier.Verify(parent.FullName,receipt.manifestSha256,receipt.contentSet,identity,target);
                return RegisterVerified(verified,backend);
            }
            return RegisterCore(normalized,identity,target,backend,null,null);
        }

        internal static ContentDirectorySession RegisterVerified(VerifiedInstalledRevision verified, IContentNativeDirectory backend)
            => RegisterCore(verified.ContentPath,verified.Identity,verified.Target,backend,verified,null);

        /// <summary>
        /// 検証済みの base に、上書きの directory を 1 つ重ねて登録する。base → 上書きの順に native へ登録し、上書きの root の base の記録を
        /// base の検証済みの値（予約の中で検証し直した値）と照合し、一致した時だけ層 2 つの session を返す。上書きの target は base の検証済みの target。
        /// 失敗は例外で返し、base だけの session を返さない（上書きを重ねた登録の失敗の後に base だけで続ける道を作らない）。
        /// 層は作った後に足せず、外せない。
        /// </summary>
        internal static ContentDirectorySession RegisterVerifiedWithOverlay(VerifiedInstalledRevision baseRevision, string overlayPath, string overlayIdentity)
            => RegisterVerifiedWithOverlay(baseRevision, new UnityContentDirectoryBackend(), overlayPath, overlayIdentity, new UnityContentDirectoryBackend());

        internal static ContentDirectorySession RegisterVerifiedWithOverlay(VerifiedInstalledRevision baseRevision, IContentNativeDirectory baseBackend,
            string overlayPath, string overlayIdentity, IContentNativeDirectory overlayBackend)
        {
            if (baseRevision == null) throw new ArgumentNullException(nameof(baseRevision));
            if (baseBackend == null) throw new ArgumentNullException(nameof(baseBackend));
            if (overlayBackend == null) throw new ArgumentNullException(nameof(overlayBackend));
            if (!ContentRevisionGate.TryNormalize(overlayIdentity, baseRevision.Target, overlayPath, out var normalized))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Overlay content directory path or identity is invalid.", baseRevision.Identity, baseRevision.Target);
            if (!Directory.Exists(normalized))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Overlay content directory path must exist.", baseRevision.Identity, baseRevision.Target);
            var session = RegisterCore(baseRevision.ContentPath, baseRevision.Identity, baseRevision.Target, baseBackend, baseRevision,
                new ContentDirectoryLayers.Layer(true, normalized, overlayIdentity, overlayBackend));
            // 上書きの root の版は native の登録で root を読んだ後にしか分からないので、session を作った後に知らせる
            // （上書きの native の登録の中で落ちた時は残らない。base の版は予約の中の再検証で native の登録の前に知らせている）。
            WarnIfBuiltWithAnotherUnity("overlay " + overlayIdentity, OverlayUnityVersion(session.OverlayLayer));
            return session;
        }

        /// <summary>
        /// 同じ revision の単位の組を、最初の load の前に 1 つの session として登録する（単位の木の親 → 子、同じ深さは名前の ordinal 順）。
        /// 予約の中で組を検証し直し（cache の索引の写しを pin した digest で照合、祖先の欠け、各単位の receipt と manifest と content）、
        /// native の登録の後に各単位の root を索引と照合する。失敗は例外で返し、登録した単位を逆順に解除し、部分的な session を返さない。
        /// 層は外せない。足せるのは、要求の時点の供給の単位（<see cref="AppendUnitsInSection"/>）と、最初の load の前の上書きの層
        /// （<see cref="AppendOverlayInSection"/>）だけ。登録の口の引数で上書きを重ねない（<paramref name="overlayPath"/> を渡すと拒む）。
        /// </summary>
        internal static ContentDirectorySession RegisterVerifiedUnits(VerifiedRevisionUnits units, string? overlayPath = null)
            => RegisterVerifiedUnits(units, _ => new UnityContentDirectoryBackend(), overlayPath);

        /// <param name="backendFor">単位の名前ごとの native の口（test は fake を渡す）。</param>
        internal static ContentDirectorySession RegisterVerifiedUnits(VerifiedRevisionUnits units, Func<string, IContentNativeDirectory> backendFor,
            string? overlayPath = null)
        {
            if (units == null) throw new ArgumentNullException(nameof(units));
            if (backendFor == null) throw new ArgumentNullException(nameof(backendFor));
            // 単位の列に上書きを足す口は AppendOverlayInSection だけにする（上書きより先に登録する単位を供給で足してから、
            // 最初の load の前の区間で足す）。登録の口の引数では受けない（native の登録の前に拒む）。
            if (overlayPath != null)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "An overlay cannot be stacked on a revision divided into units.", units.Revision, units.Target);
            var layers = new List<ContentDirectoryLayers.Layer>(units.Units.Count);
            for (var i = 0; i < units.Units.Count; i++)
            {
                var unit = units.Units[i];
                if (!ContentRevisionGate.TryNormalize(unit.Identity, unit.Target, unit.ContentPath, out var normalized))
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                        "Unit content directory path is invalid.", units.Revision, units.Target);
                layers.Add(new ContentDirectoryLayers.Layer(units.UnitNames[i], normalized, unit.Identity, backendFor(units.UnitNames[i])));
            }
            var registered = ContentDirectoryLayers.RegisterUnits(units.Target, units, layers,
                () =>
                {
                    var verified = InstalledRevisionUnits.VerifyInsideLease(units);
                    // native の登録の前に知らせる（native が失敗・crash しても log に残る）。単位は索引の版だけを見て、単位の manifest の版は見ない。
                    WarnIfBuiltWithAnotherUnity("revision index " + verified.Revision, verified.Index.UnityVersion);
                    return verified;
                }, out var reverified);
            return new ContentDirectorySession(registered, units.Target, reverified, backendFor);
        }

        /// <summary>
        /// 要求の時点の供給を付ける（起動の配線が作った物を 1 回だけ）。session は停止の全ての経路の最初で供給を止める。
        /// </summary>
        /// <exception cref="ContentDirectoryException">
        /// 単位の列でない、既に付けた、受付を止めた、供給が別の session の物（<see cref="ContentDirectoryFailureCode.InvalidConfiguration"/>）。
        /// </exception>
        internal void AttachUnitSupply(ContentUnitSupply supply)
        {
            if (supply == null) throw new ArgumentNullException(nameof(supply));
            if (_verifiedUnits == null || _supply != null || !IsAccepting || !ReferenceEquals(supply.Session, this))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "A unit supply can be attached once, to the accepting unit session it was created for.", BuildIdentity, Target);
            _supply = supply;
        }

        /// <summary>
        /// 追加の待ちに入る（main thread）。以後の新しい native の load・instantiate は、待ちが終わるまで native の処理を始めない
        /// （発行中の処理が 0 になるのを待つ追加を、絶えない load で飢えさせない）。
        /// </summary>
        internal void BeginAppendWait()
        {
            if (_appendWaiting) return;
            _appendWaiting = true;
            AppendWaitEntries++;
            _appendReleased = new UniTaskCompletionSource();
        }

        /// <summary>追加の待ちに入った回数（main thread。観測用）。先読みの仕事が追加の待ちに入らない（遊びの load を止めない）ことを数える。</summary>
        internal int AppendWaitEntries { get; private set; }

        /// <summary>追加の待ちを終え、待たされた load を起こす（何度呼んでもよい）。待たされた load は受付と解決をやり直してから native へ渡す。</summary>
        internal void EndAppendWait()
        {
            _appendWaiting = false;
            var released = _appendReleased;
            _appendReleased = null;
            released?.TrySetResult();
        }

        /// <summary>発行中の native の処理が 0 になるまで待つ（追加の待ちに入った後に呼ぶ）。</summary>
        internal async UniTask WaitForOperationsDrainedAsync()
        {
            while (Volatile.Read(ref _pendingOperations) != 0)
            {
                var drained = _operationsDrained;
                if (drained == null) return;
                await drained.Task;
            }
        }

        /// <summary>
        /// 追加の区間（main thread、同期）: 受付と供給の停止を確かめ、足す単位を層の列に足す。成功なら検証済みの組を差し替える。
        /// 巻き戻しの解除が失敗した時は session を止めた状態にし、供給も止める。
        /// </summary>
        /// <exception cref="ContentDirectoryException">受付を止めた・供給が止まった（何も登録しない）、または gate の延長の拒否。</exception>
        internal AppendResult AppendUnitsInSection(VerifiedRevisionUnits appended)
        {
            if (appended == null) throw new ArgumentNullException(nameof(appended));
            var registered = _verifiedUnits;
            if (registered == null || _backendFor == null)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Only a session of a revision divided into units can add units.", BuildIdentity, Target);
            if (!IsAccepting || _supply == null || _supply.IsStopped)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.DirectoryNotRegistered,
                    "Content directory is not accepting new units.", BuildIdentity, Target);
            var layers = new List<ContentDirectoryLayers.Layer>(appended.Units.Count);
            for (var i = 0; i < appended.Units.Count; i++)
            {
                var unit = appended.Units[i];
                if (!ContentRevisionGate.TryNormalize(unit.Identity, unit.Target, unit.ContentPath, out var normalized))
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                        "Unit content directory path is invalid.", BuildIdentity, Target);
                layers.Add(new ContentDirectoryLayers.Layer(appended.UnitNames[i], normalized, unit.Identity, _backendFor(appended.UnitNames[i])));
            }
            var result = _layers.AppendUnits(Target, appended, layers);
            if (result.Failure == null) _verifiedUnits = InstalledRevisionUnits.Append(registered, appended);
            else if (result.Retained)
            {
                _faulted = true;
                _supply.Stop();
            }
            return result;
        }

        /// <summary>
        /// 単位の列の session に上書きの層を足す区間（main thread、同期。<c>await</c> を挟まない）。上書きの native は単位の native と同じ作り方
        /// （登録の口が受けた <c>backendFor</c>）に上書きの identity を渡して作る。gate の延長 → native の登録 → 上書きの root の記録と
        /// 単位の revision の identity の照合 → 影 → 層の列と影の差し替え → 延長の commit の順で、失敗は all-or-nothing（<see cref="ContentDirectoryLayers.AppendOverlay"/>）。
        /// 巻き戻しの解除が失敗した時は session を止めた状態にし、供給も止める。
        /// </summary>
        /// <remarks>
        /// 最初の load の前であることを前提の検査にする: 発行中の native の処理か生きている token があれば足さない（13 章の「上書きの登録は
        /// 最初の load の前」を、単位の session でも保つ）。
        /// </remarks>
        /// <exception cref="ContentDirectoryException">
        /// 単位の session でない・上書きの層が既にある・受付を止めた・発行中の処理か生きている token がある・上書きの identity が単位の形・
        /// path か identity が不正（<see cref="ContentDirectoryFailureCode.InvalidConfiguration"/>。何も登録しない）、gate の延長の拒否。
        /// native の登録・照合の失敗は例外にせず、結果で返す。
        /// </exception>
        internal AppendResult AppendOverlayInSection(string overlayPath, string overlayIdentity)
        {
            var units = _verifiedUnits;
            if (units == null || _backendFor == null || _layers.Overlay != null || !IsAccepting
                || Volatile.Read(ref _pendingOperations) != 0 || Volatile.Read(ref _liveTokens) != 0
                || string.IsNullOrWhiteSpace(overlayIdentity) || ContentRevisionIndex.IsUnitIdentity(overlayIdentity))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "An overlay layer can be added once to an accepting unit session before its first load, with an overlay identity that is not a unit identity.",
                    BuildIdentity, Target);
            if (!ContentRevisionGate.TryNormalize(overlayIdentity, Target, overlayPath, out var normalized) || !Directory.Exists(normalized))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Overlay content directory path or identity is invalid, or the path does not exist.", BuildIdentity, Target);
            var result = _layers.AppendOverlay(Target, new ContentDirectoryLayers.Layer(true, normalized, overlayIdentity, _backendFor(overlayIdentity)));
            if (result.Retained)
            {
                _faulted = true;
                _supply?.Stop();
            }
            // 上書きの root の版は native の登録の後にしか分からないので、足せた時だけ知らせる。
            if (result.Failure == null) WarnIfBuiltWithAnotherUnity("overlay " + overlayIdentity, OverlayUnityVersion(_layers.Overlay));
            return result;
        }

        /// <summary>後始末の台帳の snapshot（登録の順の層の identity）。test と判定の実機の case が登録の順を観測するための読み口。</summary>
        internal IReadOnlyList<string> LedgerSnapshot() => _layers.LedgerSnapshot();

        /// <summary>
        /// 単位の列の session の停止の通知（明示 close が load の gate を取る前に呼ぶ）。受付を止め、供給を止め、追加の待ちの load を起こす。
        /// 何度呼んでもよい。単位の列でない session では何もしない（停止は今のまま <see cref="StopAndDrainAsync"/> で行う）。
        /// </summary>
        public void BeginStop()
        {
            if (_verifiedUnits == null) return;
            StopSupply();
        }

        // 停止の全ての経路の最初: 受付を止め、供給を止め（以後の組を始めない。main thread へ渡した組は放棄して取得の lease を返す）、
        // 追加の待ちの load を起こす。受付は待ちを起こす前に止める: UniTask の完了は継続をその場で同期に走らせるので、起こした load は
        // この呼び出しの中で受付を確かめ直す。受付がまだ開いていると native へ渡る。
        private void StopSupply()
        {
            _accepting = false;
            _supply?.Stop();
            EndAppendWait();
        }

        // 追加の待ちの間に来た load は、待ちが終わるか session が止まるまで native の処理を始めない（BeginOperation の前で待つ）。
        private async UniTask WaitWhileAppendingAsync(CancellationToken ct)
        {
            while (_appendWaiting && _appendReleased != null)
                await _appendReleased.Task.AttachExternalCancellation(ct);
        }

        private static ContentDirectorySession RegisterCore(string normalized,string identity,string target,IContentNativeDirectory backend,
            VerifiedInstalledRevision? verified, ContentDirectoryLayers.Layer? overlay)
        {
            // 登録失敗時の native handle は層の列が所有し、gate には予約だけを残す。
            // 別 path への再試行でも先の unregister が成功するまで新規登録しない（層の列の再試行が先に走る）。
            var layers = ContentDirectoryLayers.Register(target, new ContentDirectoryLayers.Layer(false, normalized, identity, backend), overlay,
                () =>
                {
                    if (verified == null) return null;
                    var checkedAgain = InstalledRevisionVerifier.VerifyInsideLease(verified.RevisionRoot,verified.ManifestSha256,verified.ContentSet,verified.Identity,verified.Target);
                    // native の登録の前に知らせる（native が失敗・crash しても log に残る）。
                    WarnIfBuiltWithAnotherUnity("content " + checkedAgain.Identity, checkedAgain.UnityVersion);
                    return checkedAgain;
                },
                out var reverified);
            return new ContentDirectorySession(layers, target, reverified);
        }

        // 上書きの root の記録の Unity の版。root は UnityEngine.Object なので、破棄を見落とさないよう != で確かめる（?. を使わない）。
        private static string? OverlayUnityVersion(ContentDirectoryLayers.Layer? layer)
        {
            if (layer == null) return null;
            var root = layer.Root;
            return root != null ? root.OverlayBase?.UnityVersion : null;
        }

        /// <summary>登録の時の Unity の版の違いの Warning の行の頭。</summary>
        internal const string CompatWarningPrefix = "[ContentCompat]";

        /// <summary>
        /// content を build した Unity の版が実行中の Unity と ordinal で違えば、両方の版を Warning で log に出す。拒まない
        /// （OSM は Unity の版の互換を制限しない。読めるかは Unity に委ね、版の違いは native の crash や黙った誤読みとして出うるので知らせる）。
        /// 投げない: 通知の処理が登録を止めたり、native の登録の失敗を別の例外に替えたりしないため、全ての失敗を飲む。
        /// log は BuildContent の既存の書き方（<c>Debug.LogWarning</c>）に揃える。session は logger を持たず、公開 API に log の型を出さない。
        /// </summary>
        internal static void WarnIfBuiltWithAnotherUnity(string what, string? builtWith)
        {
            try
            {
                var running = Application.unityVersion;
                if (string.IsNullOrEmpty(builtWith) || string.Equals(builtWith, running, StringComparison.Ordinal)) return;
                Debug.LogWarning(CompatWarningPrefix + " Unity version differs: " + what + " was built with " + builtWith + ", running " + running
                    + ". OSM does not restrict Unity versions; if loading fails, rebuild the content with this Unity.");
            }
            catch (Exception)
            {
                // 通知は補助で、失敗しても登録の結果を変えない。
            }
        }

        public async UniTask<IContentAssetToken> LoadAssetAsync<T>(string logicalKey, string representation, CancellationToken ct) where T : UnityEngine.Object
        {
            if (_appendWaiting) await WaitWhileAppendingAsync(ct);
            EnsureAccepting(); ct.ThrowIfCancellationRequested();
            BeginOperation();
            ContentDirectoryLayers.Layer? selected = null;
            try
            {
                // 呼出側の取消は Unity のロード自体を止めない。遅れて成功した資源を回収するまで
                // directory を unregister すると、native handle の寿命が逆転する（観測者が終端まで待って解放する）。
                var (layer, entry) = ResolveForLoad(logicalKey, BuildContentKind.Object, representation);
                selected = layer;
                var native = layer.Native;
                Func<IContentAssetToken, UniTask> cleanup = token => { native.Release(token); return UniTask.CompletedTask; };
                var operation = native.LoadObjectAsync<T>(entry);
                var asset = await AwaitThroughObserver(operation, ct, cleanup);
                if (ct.IsCancellationRequested)
                {
                    await ReclaimAfterHandoffAsync(asset, cleanup);
                    ct.ThrowIfCancellationRequested();
                }
                return new SessionAsset(asset, native, ReleaseToken);
            }
            catch (ContentDirectoryException) { throw; }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                throw new ContentDirectoryException(ContentDirectoryFailureCode.OperationFailed,
                    "Content object load failed" + (selected == null ? "" : LayerSuffix(selected)) + ".", BuildIdentity, Target, logicalKey, representation, ex);
            }
            finally { CompleteOperation(); }
        }

        private bool _playStopping;

        /// <summary>Scene を載せ、有効化まで待つ（有効化を遅らせる load は持たない）。</summary>
        /// <param name="nativeStarted">native の区間の始まり。native の load を呼ぶ直前に 1 回。</param>
        /// <param name="nativeEnded">native の区間の終わり。成功でも失敗でも 1 回。呼び手が取消で先に抜けた時は、native がまだ終わっていないので呼ばない。</param>
        public async UniTask<IContentSceneToken> LoadSceneAsync(string sceneIdentity, string representation, LoadSceneMode mode, CancellationToken ct,
            Action? nativeStarted = null, Action? nativeEnded = null)
        {
            if (_appendWaiting) await WaitWhileAppendingAsync(ct);
            EnsureAccepting(); ct.ThrowIfCancellationRequested();
            BeginOperation();
            ContentDirectoryLayers.Layer? selected = null;
            try
            {
                var (layer, entry) = ResolveForLoad(sceneIdentity, BuildContentKind.Scene, representation);
                selected = layer;
                var native = layer.Native;
                Func<IContentSceneToken, UniTask> cleanup = token => CleanupAbandonedScene(native, token);
                nativeStarted?.Invoke();
                IContentSceneToken scene;
                try
                {
                    var operation = native.LoadSceneAsync(entry, mode);
                    scene = await AwaitThroughObserver(operation, ct, cleanup);
                    nativeEnded?.Invoke();
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch
                {
                    nativeEnded?.Invoke();
                    throw;
                }
                if (ct.IsCancellationRequested)
                {
                    await ReclaimAfterHandoffAsync(scene, cleanup);
                    ct.ThrowIfCancellationRequested();
                }
                return new SessionScene(scene, native, ReleaseToken);
            }
            catch (ContentDirectoryException) { throw; }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                throw new ContentDirectoryException(ContentDirectoryFailureCode.OperationFailed,
                    "Content scene load failed" + (selected == null ? "" : LayerSuffix(selected)) + ".", BuildIdentity, Target, sceneIdentity, representation, ex);
            }
            finally { CompleteOperation(); }
        }

        // Both first cleanup and a queued retry use the current Play stop boundary.
        private UniTask CleanupAbandonedScene(IContentNativeDirectory native, IContentSceneToken scene)
            => _playStopping ? UniTask.CompletedTask : native.UnloadSceneAsync(scene);

        public async UniTask<IContentInstanceToken> InstantiateAsync(string logicalKey, string representation, Transform? parent, bool worldSpace, CancellationToken ct)
        {
            if (_appendWaiting) await WaitWhileAppendingAsync(ct);
            EnsureAccepting(); ct.ThrowIfCancellationRequested();
            BeginOperation();
            ContentDirectoryLayers.Layer? selected = null;
            try
            {
                var (layer, entry) = ResolveForLoad(logicalKey, BuildContentKind.Object, representation);
                selected = layer;
                var native = layer.Native;
                Func<IContentInstanceToken, UniTask> cleanup = token => CleanupAbandonedInstance(native, token);
                var operation = native.InstantiateAsync(entry, parent, worldSpace);
                var instance = await AwaitThroughObserver(operation, ct, cleanup);
                if (ct.IsCancellationRequested)
                {
                    await ReclaimAfterHandoffAsync(instance, cleanup);
                    ct.ThrowIfCancellationRequested();
                }
                return new SessionInstance(instance, native, ReleaseToken);
            }
            catch (ContentDirectoryException) { throw; }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                throw new ContentDirectoryException(ContentDirectoryFailureCode.OperationFailed,
                    "Content prefab instantiation failed" + (selected == null ? "" : LayerSuffix(selected)) + ".", BuildIdentity, Target, logicalKey, representation, ex);
            }
            finally { CompleteOperation(); }
        }

        public async UniTask CloseAsync()
        {
            await StopAndDrainAsync();
            await RetryFailedCleanupsAsync();
            _evictCache?.Invoke();
            if (Volatile.Read(ref _liveTokens) != 0)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.ResourcesInUse, "Content directory still has live asset, scene, cache, or instance tokens.", BuildIdentity, Target);
            CloseNow();
            if (_closeFailure != null)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.OperationFailed,
                    "Content directory unregister failed; the registration is retained for retry.", BuildIdentity, Target,
                    innerException: _closeFailure);
        }

        public async UniTask StopAndDrainAsync()
        {
            StopSupply();
            var drained = _operationsDrained;
            if (Volatile.Read(ref _pendingOperations) != 0 && drained != null) await drained.Task;
            // 明示 close は供給の worker の終わり（取消の後）も待つ。close の後に worker が登録へ進まないことを、close の完了で言えるようにする。
            if (_supply != null) await _supply.WhenWorkerDoneAsync();
        }

        public void EnsureAccepting()
        {
            if (!_accepting || _closed || _faulted) throw new ContentDirectoryException(ContentDirectoryFailureCode.DirectoryNotRegistered,
                "Content directory is not accepting new loads.", BuildIdentity, Target);
        }

        public void BeginSynchronousShutdown() { StopSupply(); if (Volatile.Read(ref _liveTokens)==0 && Volatile.Read(ref _pendingOperations)==0 && _failedCleanups.Count==0) CloseNow(); }

        // native の 1 つの load の task を await するのは観測者だけにし、呼出側は受け渡しの source を 1 回だけ待つ。
        // native の task は continuation を 1 つしか持てないことがある（async UniTask の source。製品の backend がそう）。
        // 呼出側と後始末の 2 か所で await すると 2 回目が例外になり、後始末の finally が走らず、処理の数が 0 に戻らない。
        // 取消は受け渡しを取消すだけで、native の load は止めない（呼出側の待ちは即座に終わり、native の終端は観測者が待つ）。
        private UniTask<TResult> AwaitThroughObserver<TResult>(UniTask<TResult> operation, CancellationToken ct, Func<TResult, UniTask> cleanupAbandoned)
        {
            var handoff = new UniTaskCompletionSource<TResult>();
            ObserveNative(operation, handoff, cleanupAbandoned).Forget();
            return AwaitHandoff(handoff, ct);
        }

        private static async UniTask<TResult> AwaitHandoff<TResult>(UniTaskCompletionSource<TResult> handoff, CancellationToken ct)
        {
            // 登録は待ちを抜ける時に解く。既に取消されていれば登録の中で同期に取消す（受け渡しが先に済んでいれば何もしない）。
            using (ct.Register(() => handoff.TrySetCanceled(ct)))
                return await handoff.Task;
        }

        // 結果の持ち主は受け渡しの TrySetResult の成否の 1 回で決まる（source は状態を 1 回だけ確定する）。成功なら呼出側の token として
        // 数え、取消が先に勝っていれば session が後始末する。数は通知の前に足す（呼出側の continuation は TrySetResult の中で同期に走る）。
        // 処理の数は起動の時に同期に足し、どの終端でも 1 回だけ戻す。close はこの観測者の終端と後始末を待つ。
        private async UniTaskVoid ObserveNative<TResult>(UniTask<TResult> operation, UniTaskCompletionSource<TResult> handoff,
            Func<TResult, UniTask> cleanupAbandoned)
        {
            BeginOperation();
            try
            {
                TResult result;
                try { result = await operation; }
                catch (Exception ex)
                {
                    // native の load 自体の失敗は解放する物を発行していない。取消が先に勝っていれば何もしない。
                    handoff.TrySetException(ex);
                    return;
                }
                Interlocked.Increment(ref _liveTokens);
                if (handoff.TrySetResult(result)) return;
                Interlocked.Decrement(ref _liveTokens);
                try { await cleanupAbandoned(result); }
                catch (Exception) { _failedCleanups.Add(() => cleanupAbandoned(result)); }
            }
            finally { CompleteOperation(); }
        }

        // 受け渡しが成功した後、呼び手へ返す前に取消が見つかった結果を回収する。取消の検査と例外は入口に残す。
        // 観測者は生存数を戻してから回収するが、ここは回収の後に戻す。観測者の 1 は渡せなかった結果の仮の分で、ここの 1 は
        // 呼び手の物として数えた分なので、回収が終わるまで生存と数える。失敗しても戻す（残りは失敗した後始末として数え、close が再試行する）。
        private async UniTask ReclaimAfterHandoffAsync<TResult>(TResult result, Func<TResult, UniTask> cleanup)
        {
            try { await cleanup(result); }
            catch (Exception) { _failedCleanups.Add(() => cleanup(result)); }
            Interlocked.Decrement(ref _liveTokens);
        }

        private static async UniTask CleanupAbandonedInstance(IContentNativeDirectory native, IContentInstanceToken instance)
        {
            // caller に渡す前に取消された実体には GameObject owner がいない。
            // この経路だけ session が破棄し、通常の caller-owned instance は破棄しない。
            var gameObject = instance.Instance;
            if (gameObject != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(gameObject);
                else UnityEngine.Object.DestroyImmediate(gameObject);
                await UniTask.WaitUntil(() => gameObject == null);
            }
            native.Release(instance);
        }
        private async UniTask RetryFailedCleanupsAsync()
        {
            Exception? failure = null;
            for (var i = _failedCleanups.Count - 1; i >= 0; i--)
            {
                try { await _failedCleanups[i](); _failedCleanups.RemoveAt(i); }
                catch (Exception ex) { failure ??= ex; }
            }
            if (failure != null)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.OperationFailed,
                    "Content directory cleanup failed; registration is retained for retry.", BuildIdentity, Target,
                    innerException: failure);
        }
        private void BeginOperation()
        {
            if (Interlocked.Increment(ref _pendingOperations) == 1) _operationsDrained = new UniTaskCompletionSource();
        }
        private void CompleteOperation()
        {
            if (Interlocked.Decrement(ref _pendingOperations) != 0) return;
            _operationsDrained?.TrySetResult();
            if (!_accepting && Volatile.Read(ref _liveTokens) == 0 && _failedCleanups.Count == 0) CloseNow();
        }
        private void ReleaseToken() { if (Interlocked.Decrement(ref _liveTokens)==0 && !_accepting && Volatile.Read(ref _pendingOperations)==0 && _failedCleanups.Count == 0) CloseNow(); }
        private void CloseNow()
        {
            if (_closed || _failedCleanups.Count != 0) return;
            // 層の列の逆順に解除し、全ての層と予約が済んだ時だけ closed にする。途中で失敗した層の列は、close の再試行で
            // 未解除の層から再開する（解除済みの層は再び呼ばない）。
            if (_layers.TryUnregisterAll(out var failure)) { _closed = true; _closeFailure = null; }
            else _closeFailure = failure;
        }

        // token は載せた層の native を持ち、解放はその層へ返す。解放済みの token の解放は、どの種類でも何もしない
        // （2 回数を減らすと生存数が負になり、以後の close がずっと ResourcesInUse になる）。
        private sealed class SessionAsset : IContentAssetToken
        { private IContentAssetToken? _inner; private readonly IContentNativeDirectory _backend; private readonly Action _release; internal SessionAsset(IContentAssetToken inner, IContentNativeDirectory backend, Action release){_inner=inner;_backend=backend;_release=release;} public UnityEngine.Object? Asset=>_inner?.Asset; public bool IsValid=>_inner?.IsValid==true; internal void Release(){if(_inner!=null){_backend.Release(_inner);_inner=null;_release();}} }
        private sealed class SessionInstance : IContentInstanceToken
        { private IContentInstanceToken? _inner; private readonly IContentNativeDirectory _backend; private readonly Action _release; internal SessionInstance(IContentInstanceToken inner,IContentNativeDirectory backend,Action release){_inner=inner;_backend=backend;_release=release;} public GameObject? Instance=>_inner?.Instance; public UnityEngine.Object? Asset=>Instance; public bool IsValid=>_inner?.IsValid==true; internal void Release(){if(_inner!=null){_backend.Release(_inner);_inner=null;_release();}} }
        private sealed class SessionScene : IContentSceneToken
        {
            private IContentSceneToken? _inner;
            private readonly IContentNativeDirectory _backend;
            private readonly Action _release;
            private UniTaskCompletionSource? _unloadCompletion;

            internal SessionScene(IContentSceneToken inner, IContentNativeDirectory backend, Action release)
            { _inner = inner; _backend = backend; _release = release; }

            public bool IsLoaded => _inner?.IsLoaded == true;
            public string Name => _inner?.Name ?? string.Empty;
            public GameObject[] GetRootGameObjects() => _inner?.GetRootGameObjects() ?? Array.Empty<GameObject>();
            internal bool HasPendingUnload => _unloadCompletion != null;

            internal UniTask Unload()
            {
                if (_inner == null) return UniTask.CompletedTask;
                if (_unloadCompletion != null) return _unloadCompletion.Task;
                // 通常 unload・明示 close・同期終了が同じ native terminal を共有する。
                // token は成功した最後の一回だけ返し、失敗時は再試行できるよう保持する。
                var completion = new UniTaskCompletionSource();
                _unloadCompletion = completion;
                UnloadCore(completion).Forget();
                return completion.Task;
            }

            private async UniTaskVoid UnloadCore(UniTaskCompletionSource completion)
            {
                try
                {
                    await _backend.UnloadSceneAsync(_inner!);
                    ReleaseAfterShutdown();
                    _unloadCompletion = null;
                    completion.TrySetResult();
                }
                catch (Exception ex)
                {
                    // 完了通知で再開した caller が即座に retry できるよう、先に単一飛行状態を外す。
                    if (ReferenceEquals(_unloadCompletion, completion)) _unloadCompletion = null;
                    completion.TrySetException(ex);
                }
            }

            internal void ReleaseAfterShutdown()
            {
                if (_inner == null) return;
                _inner = null;
                _release();
            }
        }

        public void Release(IContentAssetToken asset)
        {
            // owner/cache 台帳は callback 前に entry を外す。native Release が失敗した token は
            // session に移して保持し、close retry で再解放するまで gate の予約を返さない。
            if (asset is SessionAsset a)
            {
                try { a.Release(); }
                catch (Exception) { _failedCleanups.Add(() => { a.Release(); return UniTask.CompletedTask; }); }
            }
            else if (asset is SessionInstance i)
            {
                try { i.Release(); }
                catch (Exception) { _failedCleanups.Add(() => { i.Release(); return UniTask.CompletedTask; }); }
            }
        }
        public UniTask UnloadSceneAsync(IContentSceneToken scene) => scene is SessionScene s ? s.Unload() : UniTask.CompletedTask;
        public void ReleaseSceneAfterUnityShutdown(IContentSceneToken scene)
        {
            if (scene is not SessionScene sessionScene) return;
            // Unity が既に解体した Scene は token だけ返す。まだ loaded なら非同期 unload の
            // terminal を監視し、同期終了が先に unregister しないよう pending に数える。
            if (!sessionScene.IsLoaded && !sessionScene.HasPendingUnload)
            { sessionScene.ReleaseAfterShutdown(); return; }
            BeginOperation();
            DrainShutdownScene(sessionScene).Forget();
        }

        public void ReleaseSceneTokenAfterPlayStop(IContentSceneToken scene)
        {
            if (scene is not SessionScene sessionScene) return;
            // Play 停止では Unity が Play Mode ごと Scene を解体する。native UnloadSceneAsync は
            // PlayerLoop が要るのでここでは起こさず、token だけ返して lease 解放へ進む。
            sessionScene.ReleaseAfterShutdown();
        }

        public void CompletePlayStop()
        {
            _playStopping = true;
            // 供給の worker は待たない（取得の途中の worker は取消を見て自分の thread で lease を返す）。
            StopSupply();
            _evictCache?.Invoke();
            // pending native Unload は待たない。quit 中に PlayerLoop で進めると同期待ちは死鎖する。
            CloseNowForPlayStop();
        }

        private void CloseNowForPlayStop()
        {
            if (_closed) return;
            // token も失敗した後始末も待たない（Unity が Play mode ごと解体する）。順（上書き → base）と
            // 「上書きの解除が失敗したら base を解除しない」は層の列が守る。
            if (_layers.TryUnregisterAll(out var failure)) { _closed = true; _closeFailure = null; return; }
            _closeFailure = failure;
            // unregister 失敗のまま lease を返すと、native 登録が残った状態で物理削除が通る。
            // Play 停止後は AssetManagement が session を捨てるので、明示 close の再試行は残らない。
            // 予約は gate に残し、次の登録の前に同じ層の列の未解除の層から再試行する。
            _layers.DeferRollback();
        }

        private async UniTaskVoid DrainShutdownScene(SessionScene scene)
        {
            try { await scene.Unload(); }
            catch (Exception) { _failedCleanups.Add(() => scene.Unload()); }
            finally { CompleteOperation(); }
        }
    }
}
