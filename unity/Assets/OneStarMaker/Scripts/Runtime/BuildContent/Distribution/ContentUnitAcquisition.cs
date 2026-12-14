#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>単位の取得の request。revision と索引の digest は publish の結果から写す（pin と同じ種類の値）。</summary>
    public sealed class ContentUnitAcquisitionRequest
    {
        /// <param name="units">取る単位の名前。祖先の単位は索引から自動で足すので含めなくてよい。</param>
        public ContentUnitAcquisitionRequest(string contentSet, string target, string unityVersion, int rootSchemaVersion,
            string revision, string indexSha256, IEnumerable<string> units, long diskBudgetBytes)
        {
            ContentSet = ContentOriginQuery.RequireSegment(contentSet, nameof(contentSet));
            Target = ContentOriginQuery.RequireSegment(target, nameof(target));
            UnityVersion = string.IsNullOrWhiteSpace(unityVersion) ? throw new ArgumentException("Unity version is required.", nameof(unityVersion)) : unityVersion;
            RootSchemaVersion = rootSchemaVersion;
            Revision = ContentOriginQuery.RequireSegment(revision, nameof(revision));
            if (ContentRevisionIndex.IsUnitIdentity(revision))
                throw new ArgumentException("The revision must be the revision, not a unit identity.", nameof(revision));
            if (!ContentManifestValidation.Hash(indexSha256))
                throw new ArgumentException("The index digest must be 64 lowercase hex characters.", nameof(indexSha256));
            IndexSha256 = indexSha256;
            Units = Array.AsReadOnly((units ?? throw new ArgumentNullException(nameof(units)))
                .Select(x => x ?? throw new ArgumentException("Unit names cannot be null.", nameof(units))).Distinct(StringComparer.Ordinal).ToArray());
            if (Units.Count == 0) throw new ArgumentException("Choose at least one unit.", nameof(units));
            if (diskBudgetBytes <= 0) throw new ArgumentOutOfRangeException(nameof(diskBudgetBytes));
            DiskBudgetBytes = diskBudgetBytes;
        }

        public string ContentSet { get; }
        public string Target { get; }
        public string UnityVersion { get; }
        public int RootSchemaVersion { get; }
        public string Revision { get; }
        public string IndexSha256 { get; }
        public IReadOnlyList<string> Units { get; }
        public long DiskBudgetBytes { get; }
    }

    public enum ContentUnitAcquisitionState
    {
        /// <summary>選んだ単位とその祖先が全て installed で索引の digest と一致し、索引の写しを cache に置いた（登録に使える）。</summary>
        Acquired,
        /// <summary>索引を取得元から読めなかった。</summary>
        IndexUnavailable,
        /// <summary>索引が pin した digest と違う、壊れている、または request（contentSet・target・revision・単位の名前）と合わない。</summary>
        IndexInvalid,
        /// <summary>ある単位の取得が失敗し、残りの単位を始めなかった（<see cref="ContentUnitAcquisitionResult.Units"/> の最後の結果が理由）。</summary>
        UnitFailed,
        /// <summary>
        /// 全ての単位の取得の後に、組を登録に使える形で揃えられなかった: 写しを置いた後の読み直しで組の一部が installed でなかった
        /// （他の操作や写しの容量の確保が消した等）か、読み直しが cache の lock を取れなかった（組の完全さを確かめられない）か、
        /// 索引の写しを置けなかった（予算が足りない・IO の失敗）。install 済みの単位は cache に残り、同じ索引の digest で取り直す。
        /// </summary>
        Incomplete,
        /// <summary>呼び手の取消。</summary>
        Canceled,
    }

    public enum ContentRevisionPresence { None, Partial, Whole }

    /// <summary>索引に対する cache の状態（単位ごとの installed と、revision として全体・一部・無い）。</summary>
    public sealed class ContentRevisionCacheState
    {
        internal ContentRevisionCacheState(IReadOnlyList<KeyValuePair<string, bool>> units)
        {
            Units = units;
            var installed = units.Count(x => x.Value);
            Presence = installed == 0 ? ContentRevisionPresence.None : installed == units.Count ? ContentRevisionPresence.Whole : ContentRevisionPresence.Partial;
        }

        /// <summary>索引の単位の順（登録の順）に、installed（receipt の digest が索引と一致）か。</summary>
        public IReadOnlyList<KeyValuePair<string, bool>> Units { get; }
        public ContentRevisionPresence Presence { get; }
        public bool IsInstalled(string unit) => Units.Any(x => x.Key == unit && x.Value);
    }

    /// <summary>
    /// 組の取得の進捗。組（<see cref="ContentUnitAcquisitionResult.Selected"/>）の各単位について、installer へ渡した content の bytes を報告する。
    /// <para>
    /// 組の total は取得を始める時に installed でない単位の索引の content の bytes の和、組の delivered は終わった単位の和と今の単位の delivered の和。
    /// 取得元の切り替えで今の単位の delivered が戻ることがある（単調を約束しない）。単位が終わるたびに、その単位の delivered = total の報告を 1 回出すので、
    /// 組が全て取れた時の最後の報告は組の delivered = 組の total になる。組が全て installed（total 0）なら報告しない。
    /// </para>
    /// </summary>
    public sealed class ContentUnitAcquisitionProgress
    {
        public ContentUnitAcquisitionProgress(string unit, int unitPosition, int unitCount, long unitDeliveredBytes, long unitTotalBytes,
            long setDeliveredBytes, long setTotalBytes)
        {
            Unit = unit ?? throw new ArgumentNullException(nameof(unit));
            UnitPosition = unitPosition;
            UnitCount = unitCount;
            UnitDeliveredBytes = unitDeliveredBytes;
            UnitTotalBytes = unitTotalBytes;
            SetDeliveredBytes = setDeliveredBytes;
            SetTotalBytes = setTotalBytes;
        }

        /// <summary>今の単位の名前。</summary>
        public string Unit { get; }
        /// <summary>今の単位の、組（登録の順）の中の番号（1 から）。</summary>
        public int UnitPosition { get; }
        /// <summary>組の単位の数（installed の単位を含む）。</summary>
        public int UnitCount { get; }
        public long UnitDeliveredBytes { get; }
        /// <summary>今の単位の content の bytes（索引の値）。</summary>
        public long UnitTotalBytes { get; }
        public long SetDeliveredBytes { get; }
        public long SetTotalBytes { get; }
    }

    public sealed class ContentUnitAcquisitionUnitResult
    {
        internal ContentUnitAcquisitionUnitResult(string unit, string identity, ContentAcquisitionResult result)
        { Unit = unit; Identity = identity; Result = result; }

        public string Unit { get; }
        public string Identity { get; }
        public ContentAcquisitionResult Result { get; }
    }

    public sealed class ContentUnitAcquisitionResult
    {
        internal ContentUnitAcquisitionResult(ContentUnitAcquisitionState state, string reason, ContentRevisionIndex? index,
            IReadOnlyList<string> selected, IReadOnlyList<ContentUnitAcquisitionUnitResult> units, ContentRevisionCacheState? cache,
            IReadOnlyList<ContentCapacityHolder>? capacityHolders = null)
        {
            State = state; Reason = reason; Index = index; Selected = selected; Units = units; Cache = cache;
            CapacityHolders = capacityHolders ?? Array.Empty<ContentCapacityHolder>();
        }

        public ContentUnitAcquisitionState State { get; }
        public string Reason { get; }
        /// <summary>検証した索引（読めて digest が一致した時だけ）。</summary>
        public ContentRevisionIndex? Index { get; }
        /// <summary>取る単位（選んだ単位とその祖先。登録の順）。索引を検証できなかった時は空。</summary>
        public IReadOnlyList<string> Selected { get; }
        /// <summary>始めた単位の取得の結果（始めた順）。</summary>
        public IReadOnlyList<ContentUnitAcquisitionUnitResult> Units { get; }
        /// <summary>終わりの時点の cache の状態（索引を検証できた時だけ）。</summary>
        public ContentRevisionCacheState? Cache { get; }
        public bool IsSuccess => State == ContentUnitAcquisitionState.Acquired;
        /// <summary>
        /// 組が容量の不足で失敗した時、容量を持っている entry と残る理由。組の確認（最初の単位の前）で拒んだ時は <see cref="State"/> が
        /// <see cref="ContentUnitAcquisitionState.UnitFailed"/>・<see cref="Units"/> が空・<see cref="Reason"/> が <c>BudgetUnsatisfied</c> を含み、
        /// どの entry も追い出していない。単位の取得が容量で失敗した時は、その単位の結果の値。それ以外は空。
        /// </summary>
        public IReadOnlyList<ContentCapacityHolder> CapacityHolders { get; }
    }

    public enum ContentUnitRecordsState
    {
        /// <summary>索引の全ての単位の記録の写しが cache に在る（置いた、または同じ bytes が既に在った）。</summary>
        Stored,
        /// <summary>一部の単位の記録を取得元から読めなかった・digest が合わなかった。他の単位の写しは置いた。</summary>
        Incomplete,
        /// <summary>
        /// 写しを置けなかった。何が残るかは cache が返した失敗の code で 2 つに分かれる。
        /// (i) 予算の不足（<see cref="ContentDeliveryFailureCode.BudgetUnsatisfied"/>。予約は書く前に行う）と、その revision の単位が 1 つも
        /// installed でない時（<see cref="ContentUnitRecordsResult.FailureCode"/> は null）は、どの写しも置いていない。
        /// (ii) それ以外の code（<see cref="ContentDeliveryFailureCode.IoFailure"/> ほか）は、失敗の前に置いた検証済みの写しが残りうる
        /// （写しは file ごとに置き換えるので巻き戻さない。読む側は写しを索引の digest で照合し直すので、残った写しが誤った記録にはならない）。
        /// </summary>
        Failed,
        /// <summary>呼び手の取消（最後の点は写しを置く直前）。どの写しも置いていない。</summary>
        Canceled,
    }

    public sealed class ContentUnitRecordResult
    {
        internal ContentUnitRecordResult(string unit, bool stored, string reason) { Unit = unit; Stored = stored; Reason = reason; }

        public string Unit { get; }
        /// <summary>索引の digest と一致する bytes を得た（写しを置けたかは <see cref="ContentUnitRecordsResult.State"/> で読む）。</summary>
        public bool Stored { get; }
        public string Reason { get; }
    }

    /// <summary><see cref="ContentUnitAcquisition.StoreUnitRecordsAsync"/> の結果。</summary>
    public sealed class ContentUnitRecordsResult
    {
        internal ContentUnitRecordsResult(ContentUnitRecordsState state, string reason, ContentDeliveryFailureCode? failureCode,
            IReadOnlyList<ContentUnitRecordResult> units)
        { State = state; Reason = reason; FailureCode = failureCode; Units = units; }

        public ContentUnitRecordsState State { get; }
        public string Reason { get; }
        /// <summary>cache の書き込みの失敗の code（<see cref="ContentUnitRecordsState.Failed"/> で cache が投げた時だけ）。</summary>
        public ContentDeliveryFailureCode? FailureCode { get; }
        /// <summary>読んだ単位ごとの結果（索引の順。取消の時は途中まで）。</summary>
        public IReadOnlyList<ContentUnitRecordResult> Units { get; }
        public bool IsSuccess => State == ContentUnitRecordsState.Stored;
    }

    /// <summary>
    /// 選んだ単位の取得: 索引を取って pin した digest で照合し、選んだ単位にその祖先の単位を足し（子は祖先の物を key で引きうるので、
    /// 祖先を欠いた組を作らない）、単位ごとに今の取得（<see cref="ContentAcquisition"/>）を pin（単位の identity と索引の manifest の digest）で呼ぶ。
    /// </summary>
    /// <remarks>
    /// 取得の間は、組の全ての単位をこの取得自身の install の追い出しから守る（1 回の呼び出しの間だけで、永続しない）。別の操作
    /// （別の取得、明示の Evict、掃除）が組の単位を消すことは止めず、最後の読み直しと、登録の予約の中の再検証が欠けを見つけて
    /// fail-closed にする。途中の単位で失敗したら残りを始めない（install 済みの単位は cache に残る）。選んでいない単位の照会・file は開かない。
    /// 組の完全さは、索引の写しを置いた後の 1 回の読み直しだけで決める（写しの容量の確保が組の単位を追い出しうるので、保存の前の読みは根拠にしない）。
    /// 取得元の head と pin の file から revision を見つけること、取得の合流・取消の粒度は呼び手の役割で、ここでは持たない
    /// （索引の所在は <see cref="FindIndexAsync"/> が探す）。
    /// </remarks>
    public static partial class ContentUnitAcquisition
    {
        public static Task<ContentUnitAcquisitionResult> AcquireAsync(ContentUnitAcquisitionRequest request, IContentArtifactSource indexSource,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken)
            => AcquireAsync(request, indexSource, origins, store, cancellationToken, null, null);

        /// <param name="progress">組の進捗（<see cref="ContentUnitAcquisitionProgress"/>）を受ける。読みの thread から同期に呼ばれる
        /// （同期 context へ移さない。表示へ移すのは受け手の仕事）。</param>
        public static Task<ContentUnitAcquisitionResult> AcquireAsync(ContentUnitAcquisitionRequest request, IContentArtifactSource indexSource,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken,
            IProgress<ContentUnitAcquisitionProgress>? progress)
            => AcquireAsync(request, indexSource, origins, store, cancellationToken, progress, null);

        /// <param name="afterIndexSaved">test だけが渡す。全ての単位を取り終え、索引の写しを置いた後・組の読み直しの前に 1 回呼ばれる
        /// （欠けと cache の lock の失敗を決定的に作るため）。製品の口は渡さない。</param>
        internal static async Task<ContentUnitAcquisitionResult> AcquireAsync(ContentUnitAcquisitionRequest request, IContentArtifactSource indexSource,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken,
            IProgress<ContentUnitAcquisitionProgress>? progress, Action? afterIndexSaved)
        {
            // 公開の口は結果を返す前に単位の lease を返す（今の寿命）。
            using var held = await AcquireHeldCoreAsync(request, indexSource, origins, store, cancellationToken, progress, afterIndexSaved);
            return held.Result;
        }

        /// <summary>
        /// <see cref="AcquireAsync(ContentUnitAcquisitionRequest, IContentArtifactSource, IReadOnlyList{ContentAcquisitionOrigin}, ContentCacheStore, CancellationToken)"/>
        /// と同じ取得をして、成功（<see cref="ContentUnitAcquisitionState.Acquired"/>）なら組の各単位の読みの lease を保持に持たせて返す。
        /// 単位の lease は各単位の取得が検証した時に受け取り、組の最後に取り直さない（先に取った単位も、後の単位の取得の間に消えない）。
        /// 成功でない結果は何も持たない（取った lease は返してから戻る）。host は根の宣言の後に保持を返す。
        /// </summary>
        public static Task<ContentHeld<ContentUnitAcquisitionResult>> AcquireHeldAsync(ContentUnitAcquisitionRequest request, IContentArtifactSource indexSource,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken,
            IProgress<ContentUnitAcquisitionProgress>? progress = null)
            => AcquireHeldCoreAsync(request, indexSource, origins, store, cancellationToken, progress, null);

        private static async Task<ContentHeld<ContentUnitAcquisitionResult>> AcquireHeldCoreAsync(ContentUnitAcquisitionRequest request,
            IContentArtifactSource indexSource, IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store,
            CancellationToken cancellationToken, IProgress<ContentUnitAcquisitionProgress>? progress, Action? afterIndexSaved)
        {
            var leases = new List<IDisposable>();
            try
            {
                var result = await AcquireUnitSetAsync(request, indexSource, origins, store, cancellationToken, progress, afterIndexSaved, leases);
                if (result.State != ContentUnitAcquisitionState.Acquired) Release(leases);
                return new ContentHeld<ContentUnitAcquisitionResult>(result, leases.ToArray());
            }
            catch
            {
                Release(leases);
                throw;
            }
        }

        private static void Release(List<IDisposable> leases)
        {
            for (var i = leases.Count - 1; i >= 0; i--)
            {
                try { leases[i].Dispose(); }
                catch (Exception ex) when (ex is not OutOfMemoryException) { /* 返せなかった lease は process の終わりで外れる */ }
            }
            leases.Clear();
        }

        private static async Task<ContentUnitAcquisitionResult> AcquireUnitSetAsync(ContentUnitAcquisitionRequest request, IContentArtifactSource indexSource,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken,
            IProgress<ContentUnitAcquisitionProgress>? progress, Action? afterIndexSaved, List<IDisposable> leases)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (indexSource == null) throw new ArgumentNullException(nameof(indexSource));
            if (origins == null || origins.Any(x => x == null)) throw new ArgumentNullException(nameof(origins));
            if (store == null) throw new ArgumentNullException(nameof(store));
            var none = Array.Empty<string>();
            var started = new List<ContentUnitAcquisitionUnitResult>();
            byte[] bytes;
            try { bytes = await ReadIndexAsync(indexSource, request.Revision + "/" + ContentRevisionIndex.FileName, cancellationToken); }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return new ContentUnitAcquisitionResult(ContentUnitAcquisitionState.Canceled, "Canceled by the caller.", null, none, started, null);
            }
            catch (Exception ex) when (ex is ContentDeliveryException or IOException or UnauthorizedAccessException)
            {
                return new ContentUnitAcquisitionResult(ContentUnitAcquisitionState.IndexUnavailable,
                    "The revision index could not be read: " + ex.Message, null, none, started, null);
            }
            var index = ContentRevisionIndex.Read(bytes, request.IndexSha256);
            if (!index.IsValid)
                return new ContentUnitAcquisitionResult(ContentUnitAcquisitionState.IndexInvalid, index.Failure + ": " + index.Detail, null, none, started, null);
            var mismatch = !string.Equals(index.ContentSet, request.ContentSet, StringComparison.Ordinal) ? "content set"
                : !string.Equals(index.Revision, request.Revision, StringComparison.Ordinal) ? "revision"
                : !string.Equals(index.Target, request.Target, StringComparison.Ordinal) ? "target"
                : null;
            var unknown = request.Units.Where(x => index.FindUnit(x) == null).ToArray();
            if (mismatch != null || unknown.Length != 0)
                return new ContentUnitAcquisitionResult(ContentUnitAcquisitionState.IndexInvalid, mismatch != null
                    ? "The revision index " + mismatch + " does not match the request."
                    : "The revision index has no unit named " + string.Join(", ", unknown) + ".", index, none, started, null);

            var selected = index.WithAncestors(request.Units);
            var protectedRevisions = selected.Select(x => index.FindUnit(x)!.Identity).ToArray();
            var meter = progress == null ? null : SetProgress.Start(index, selected, store, progress);
            // 索引の写しを置く入口なので、組の確認は索引の bytes の予約を含める（WriteRevisionIndex と同じ規則）。
            var run = await AcquireUnitsAsync(index, selected, request.ContentSet, request.Target, request.UnityVersion, request.RootSchemaVersion,
                request.DiskBudgetBytes, protectedRevisions, origins, store, cancellationToken, meter, ContentAcquisitionIntent.Demand, bytes);
            leases.AddRange(run.Leases);
            var state = run.State;
            var notes = run.Reason;
            // 索引の写しは、この取得で単位が 1 つ以上 installed になった時だけ置く（cache 側も単位が無ければ書かない）。
            // 写しは登録の検証が読む（無ければ「索引が無い」で登録できない）ので、成功は写しを置けた時だけにする。
            // 置けなかった時も install 済みの単位は消さない（部分取得の payload と同じ扱い。取り直しで写しだけを置き直せる）。
            string? indexFailure = null;
            if (run.AnyInstalled)
            {
                try
                {
                    if (!store.WriteRevisionIndex(index.ContentSet, index.Revision, bytes, request.DiskBudgetBytes, protectedRevisions))
                        indexFailure = "no unit of the revision is installed";
                }
                catch (ContentDeliveryException ex) { indexFailure = ex.Code + ": " + ex.Message; }
            }
            if (state != ContentUnitAcquisitionState.Acquired)
            {
                if (indexFailure != null) notes += " (The revision index copy could not be saved: " + indexFailure + ")";
                return new ContentUnitAcquisitionResult(state, notes, index, selected, run.Started, TryInspect(store, index), run.CapacityHolders);
            }
            if (indexFailure != null)
                return new ContentUnitAcquisitionResult(ContentUnitAcquisitionState.Incomplete, "The units " + string.Join(", ", selected) +
                    " were installed, but the revision index copy could not be saved (" + indexFailure + "); registration needs it. " +
                    "Acquire again with the same index digest.", index, selected, run.Started, TryInspect(store, index));
            afterIndexSaved?.Invoke();
            // 組の完全さはここの 1 回の読み直しだけで決める。写しの保存は容量の確保で組の単位を追い出しうるので、保存の前の読みは使わない。
            // 読み直しが cache の lock を取れない時は組の完全さを確かめられないので、例外を外へ漏らさずに Incomplete にする。
            ContentRevisionCacheState cache;
            try { cache = Inspect(store, index); }
            catch (ContentDeliveryException ex)
            {
                return new ContentUnitAcquisitionResult(ContentUnitAcquisitionState.Incomplete, "The units " + string.Join(", ", selected) +
                    " were installed, but the content cache could not be read to confirm the set (" + ex.Code + ": " + ex.Message +
                    "). Acquire again with the same index digest.", index, selected, run.Started, null);
            }
            var missing = selected.Where(x => !cache.IsInstalled(x)).ToArray();
            return missing.Length == 0
                ? new ContentUnitAcquisitionResult(ContentUnitAcquisitionState.Acquired, notes, index, selected, run.Started, cache)
                : new ContentUnitAcquisitionResult(ContentUnitAcquisitionState.Incomplete, "Units " + string.Join(", ", missing) +
                    " are not installed after the acquisition; acquire again with the same index digest.", index, selected, run.Started, cache);
        }

        /// <summary>
        /// 検証済みの索引の単位の組を取得し、組の各単位の read lease を結果に持たせる（要求の時点の供給が使う）。
        /// 索引は取得元から読み直さず、写しも置かない（写しは最初の登録が既に使った物で、登録の検証は渡した索引を使う）。
        /// </summary>
        /// <remarks>
        /// <para>
        /// lease は単位ごとの取得が検証した時（到着点で既に在ると判定した時も）に受け取り、組の最後に取り直さない。先に取った単位は、後の単位の
        /// 取得の間と組の終わりから登録の予約の延長までの間、どの process の確保・隔離・Clear からも消えない。
        /// lease の中の検証と登録の延長は呼び手が行い、延長の後に呼び手が lease を返す。成功でない結果は lease を持たない（取った lease は返してから戻る）。
        /// </para>
        /// <para>
        /// 組（<paramref name="units"/>）は呼び手が欠けた分だけを登録の順で渡す（索引の祖先を自動で足さない）。
        /// <paramref name="protectedRevisions"/> は容量の確保で追い出さない単位の identity（組と登録済みの単位）。
        /// <paramref name="intent"/> が先読みなら、容量の確保は installed の content を 1 つも追い出さず、予算に収まらなければ何も消さずに失敗し
        /// （要求されていない先読みの取得）、公開した単位は投機として記録される。要求なら、最初の単位の前に組の確認をする（写しを置かないので
        /// 索引の bytes は足さない）。回収の順は cache の利用の記録が決め、呼び手の memory を渡さない。
        /// </para>
        /// <para>
        /// <paramref name="progress"/> は組の進捗（公開の組の取得と同じ <see cref="ContentUnitAcquisitionProgress"/>）を受ける。読みの thread から同期に呼ばれる。
        /// </para>
        /// </remarks>
        internal static async Task<ContentUnitLeasedAcquisition> AcquireLeasedAsync(ContentRevisionIndex index, IReadOnlyList<string> units,
            string unityVersion, int rootSchemaVersion, long diskBudgetBytes, IReadOnlyList<string> protectedRevisions,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken,
            ContentAcquisitionIntent intent = ContentAcquisitionIntent.Demand, IProgress<ContentUnitAcquisitionProgress>? progress = null)
        {
            if (index == null || !index.IsValid) throw new ArgumentException("A verified revision index is required.", nameof(index));
            if (units == null || units.Count == 0) throw new ArgumentException("Choose at least one unit.", nameof(units));
            if (units.Any(x => index.FindUnit(x) == null)) throw new ArgumentException("The revision index has no such unit.", nameof(units));
            if (origins == null || origins.Any(x => x == null)) throw new ArgumentNullException(nameof(origins));
            if (store == null) throw new ArgumentNullException(nameof(store));
            var run = await AcquireUnitsAsync(index, units, index.ContentSet, index.Target, unityVersion, rootSchemaVersion, diskBudgetBytes,
                protectedRevisions ?? throw new ArgumentNullException(nameof(protectedRevisions)), origins, store, cancellationToken,
                progress == null ? null : SetProgress.Start(index, units, store, progress), intent, null);
            var leases = run.Leases.ToList();
            try
            {
                if (run.State == ContentUnitAcquisitionState.Acquired)
                {
                    // 組の最後の読み直し（ここでは写しを置かないので、取り終えた直後の読みが最後の読み）。単位は lease で守られているので、
                    // 欠けは取得の外（製品でない process）の削除だけ。
                    var cache = Inspect(store, index);
                    var missing = units.Where(x => !cache.IsInstalled(x)).ToArray();
                    run = missing.Length == 0 ? run.With(ContentUnitAcquisitionState.Acquired, run.Reason, cache)
                        : run.With(ContentUnitAcquisitionState.Incomplete, "Units " + string.Join(", ", missing) +
                            " are not installed after the acquisition; acquire again with the same index digest.", cache);
                }
                if (run.State != ContentUnitAcquisitionState.Acquired)
                {
                    Release(leases);
                    return new ContentUnitLeasedAcquisition(new ContentUnitAcquisitionResult(run.State, run.Reason, index, units, run.Started,
                        TryInspect(store, index), run.CapacityHolders), Array.Empty<IDisposable>());
                }
                return new ContentUnitLeasedAcquisition(new ContentUnitAcquisitionResult(run.State, run.Reason, index, units, run.Started, run.Cache),
                    leases.ToArray());
            }
            catch
            {
                Release(leases);
                throw;
            }
        }

        // 組の単位を順に今の取得（pin は単位の identity と索引の manifest の digest）で呼ぶ。途中の単位で失敗したら残りを始めない。
        // 全ての単位が Acquired・AlreadyInstalled なら Acquired を返すが、これは組の完全さの判定ではない（判定は呼び手の最後の読み直しが持つ）。
        // 要求の取得は、最初の単位の前に組の確認をする（I2: 回収できる量を全て回収しても組の下限が入らなければ、何も追い出さずに UnitFailed）。
        // indexBytes は索引の写しを置く入口（公開の組の取得）だけが渡す。供給の要求は写しを置かないので null。
        private static async Task<UnitRun> AcquireUnitsAsync(ContentRevisionIndex index, IReadOnlyList<string> selected, string contentSet, string target,
            string unityVersion, int rootSchemaVersion, long diskBudgetBytes, IReadOnlyList<string> protectedRevisions,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken, SetProgress? meter,
            ContentAcquisitionIntent intent, byte[]? indexBytes)
        {
            var started = new List<ContentUnitAcquisitionUnitResult>();
            var anyInstalled = false;
            // 単位ごとに受け取った lease。組が成功（Acquired）で終わる時だけ UnitRun に載せ、それ以外の終わり方（失敗・取消・例外）では返してから戻る。
            var leases = new List<IDisposable>();
            if (intent == ContentAcquisitionIntent.Demand)
            {
                var units = selected.Select(x => index.FindUnit(x)!)
                    .Select(x => new ContentDemandUnit(x.Identity, x.ManifestSha256, target, x.ContentBytes)).ToArray();
                try { store.CheckDemandFits(contentSet, index.Revision, units, indexBytes, diskBudgetBytes, protectedRevisions); }
                catch (ContentDeliveryException ex) when (ex.Code == ContentDeliveryFailureCode.BudgetUnsatisfied)
                {
                    return new UnitRun(ContentUnitAcquisitionState.UnitFailed, "The unit set " + string.Join(", ", selected) + " does not fit the cache budget ("
                        + ex.Code + ": " + ex.Message + " required " + ex.RequiredBytes + ", available " + ex.AvailableBytes + "); nothing was evicted.",
                        started, anyInstalled, null, ContentCapacityHolder.From(ex));
                }
                // それ以外の失敗（lock・IO）は確認を飛ばし、単位の取得がそれぞれの失敗を返す（確認は追い出しを増やさない側にだけ効く）。
                catch (ContentDeliveryException) { }
            }
            var finished = false;
            try
            {
                for (var position = 0; position < selected.Count; position++)
                {
                    var name = selected[position];
                    var unit = index.FindUnit(name)!;
                    ContentAcquisitionResult result;
                    using (var held = await ContentAcquisition.AcquireLeasedAsync(new ContentAcquisitionRequest(contentSet, target, unityVersion,
                                   rootSchemaVersion, diskBudgetBytes, new ContentPin(unit.Identity, unit.ManifestSha256), protectedRevisions)
                               { Intent = intent },
                               origins, store, cancellationToken, meter?.ForUnit(position), null))
                    {
                        result = held.Result;
                        leases.AddRange(held.TakeLeases());
                    }
                    started.Add(new ContentUnitAcquisitionUnitResult(name, unit.Identity, result));
                    if (result.State == ContentAcquisitionState.Canceled)
                        return new UnitRun(ContentUnitAcquisitionState.Canceled, "Canceled by the caller while acquiring unit " + name + ".", started, anyInstalled, null);
                    if (result.State != ContentAcquisitionState.Acquired && result.State != ContentAcquisitionState.AlreadyInstalled)
                        return new UnitRun(ContentUnitAcquisitionState.UnitFailed, "Unit " + name + " was not acquired (" + result.State + "): " + result.Reason,
                            started, anyInstalled, null, result.CapacityHolders);
                    anyInstalled = true;
                    meter?.Completed(position);
                }
                finished = true;
                return new UnitRun(ContentUnitAcquisitionState.Acquired, "Acquired " + string.Join(", ", selected) + ".", started, anyInstalled, null)
                    { Leases = leases.ToArray() };
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return new UnitRun(ContentUnitAcquisitionState.Canceled, "Canceled by the caller.", started, anyInstalled, null);
            }
            finally { if (!finished) Release(leases); }
        }

        private static ContentRevisionCacheState? TryInspect(ContentCacheStore store, ContentRevisionIndex index)
        {
            try { return Inspect(store, index); }
            catch (ContentDeliveryException) { return null; }
        }

        private sealed class UnitRun
        {
            internal UnitRun(ContentUnitAcquisitionState state, string reason, List<ContentUnitAcquisitionUnitResult> started, bool anyInstalled,
                ContentRevisionCacheState? cache, IReadOnlyList<ContentCapacityHolder>? capacityHolders = null)
            {
                State = state; Reason = reason; Started = started.ToArray(); AnyInstalled = anyInstalled; Cache = cache;
                CapacityHolders = capacityHolders ?? Array.Empty<ContentCapacityHolder>();
            }

            private UnitRun(ContentUnitAcquisitionState state, string reason, IReadOnlyList<ContentUnitAcquisitionUnitResult> started, bool anyInstalled,
                ContentRevisionCacheState? cache, IReadOnlyList<ContentCapacityHolder> capacityHolders)
            { State = state; Reason = reason; Started = started; AnyInstalled = anyInstalled; Cache = cache; CapacityHolders = capacityHolders; }

            internal UnitRun With(ContentUnitAcquisitionState state, string reason, ContentRevisionCacheState? cache)
                => new(state, reason, Started, AnyInstalled, cache, CapacityHolders) { Leases = Leases };

            internal IReadOnlyList<ContentCapacityHolder> CapacityHolders { get; }
            /// <summary>組の各単位の読みの lease（組が成功した時だけ。持ち主は呼び手）。</summary>
            internal IReadOnlyList<IDisposable> Leases { get; set; } = Array.Empty<IDisposable>();

            internal ContentUnitAcquisitionState State { get; }
            internal string Reason { get; }
            internal IReadOnlyList<ContentUnitAcquisitionUnitResult> Started { get; }
            internal bool AnyInstalled { get; }
            internal ContentRevisionCacheState? Cache { get; }
        }

        // 組の進捗の集計。組の total は始めた時点で installed でない単位の和で、installed の単位（読めなければ全て取ると置く）は数えない。
        private sealed class SetProgress
        {
            private readonly IProgress<ContentUnitAcquisitionProgress> _target;
            private readonly IReadOnlyList<ContentRevisionIndexUnit> _units;
            private readonly bool[] _pending;
            private readonly long _total;
            private long _completed;

            private SetProgress(IProgress<ContentUnitAcquisitionProgress> target, IReadOnlyList<ContentRevisionIndexUnit> units, bool[] pending)
            {
                _target = target;
                _units = units;
                _pending = pending;
                for (var i = 0; i < units.Count; i++) if (pending[i]) _total += units[i].ContentBytes;
            }

            internal static SetProgress Start(ContentRevisionIndex index, IReadOnlyList<string> selected, ContentCacheStore store,
                IProgress<ContentUnitAcquisitionProgress> target)
            {
                var units = selected.Select(x => index.FindUnit(x)!).ToArray();
                // 読めない cache は全ての単位を取る前提で数える（installed なら AlreadyInstalled で終わり、Completed で同じ分を足す）。
                var cache = TryInspect(store, index);
                return new SetProgress(target, units, selected.Select(x => cache == null || !cache.IsInstalled(x)).ToArray());
            }

            internal IProgress<ContentAcquisitionProgress>? ForUnit(int position) => _total == 0 || !_pending[position] ? null : new UnitMeter(this, position);

            internal void Completed(int position)
            {
                if (_total == 0 || !_pending[position]) return;
                var bytes = _units[position].ContentBytes;
                _completed += bytes;
                Report(position, bytes, _completed);
            }

            private void Report(int position, long unitDelivered, long setDelivered)
                => _target.Report(new ContentUnitAcquisitionProgress(_units[position].Name, position + 1, _units.Count, unitDelivered,
                    _units[position].ContentBytes, setDelivered, _total));

            // installer の読みの thread から同期に呼ばれる。取得元の切り替えで delivered は 0 から数え直す（単調を約束しない）。
            private sealed class UnitMeter : IProgress<ContentAcquisitionProgress>
            {
                private readonly SetProgress _owner;
                private readonly int _position;
                internal UnitMeter(SetProgress owner, int position) { _owner = owner; _position = position; }
                public void Report(ContentAcquisitionProgress value) => _owner.Report(_position, value.DeliveredBytes, _owner._completed + value.DeliveredBytes);
            }
        }

        /// <summary>
        /// 索引の全ての単位の記録（単位の <c>transport.json</c>）を取得元の列から読み、索引の manifestSha256 で照合して cache に写しとして置く。
        /// 上書きの計画が、bootstrap の組の外の単位の記録（sourceFiles・sourceClosure・index）を読むために使う。
        /// </summary>
        /// <remarks>
        /// <para>
        /// 保証: 単位の content（<c>content/</c> の下）を開かない。費用: 全ての単位の <c>transport.json</c>（metadata）を読む。
        /// 単位ごとに列の先頭から読み、digest が索引の値と等しい最初の bytes を使う（受信した bytes の hash を根拠にしない）。
        /// どの取得元でも読めない・合わない単位は結果に失敗として残し、他の単位の写しは置く。
        /// </para>
        /// <para>
        /// 写しは 1 回の transaction・1 回の予約でまとめて置き、予算が足りなければどれも置かない（<see cref="ContentUnitRecordsState.Failed"/>）。
        /// 予約の後の置き換えは file ごとなので、途中の IO の失敗では先に置いた写しが残りうる（同じ <see cref="ContentUnitRecordsState.Failed"/> で、
        /// <c>Reason</c> は残りうると書く）。取消は各 source を読む前と、写しを置く直前に見る。置き始めた後は見ない（cache の transaction の中で止めない）。
        /// 予約の容量の確保は <paramref name="protectedUnits"/>（呼び手の組と登録済みの単位の名前）を追い出さない。
        /// その revision の単位が 1 つも installed でなければ置かない（写しだけを残さない）。同じ bytes の写しは書き直さない。
        /// 単位の取得（<see cref="AcquireAsync(ContentUnitAcquisitionRequest, IContentArtifactSource, IReadOnlyList{ContentAcquisitionOrigin}, ContentCacheStore, CancellationToken)"/>）
        /// の結果を変えない別の段で、呼び手は組の取得が成功した後に呼ぶ。
        /// </para>
        /// </remarks>
        public static async Task<ContentUnitRecordsResult> StoreUnitRecordsAsync(IReadOnlyList<IContentArtifactSource> sources, ContentCacheStore store,
            ContentRevisionIndex index, long diskBudgetBytes, IReadOnlyList<string> protectedUnits, CancellationToken cancellationToken)
        {
            if (sources == null || sources.Any(x => x == null)) throw new ArgumentNullException(nameof(sources));
            if (store == null) throw new ArgumentNullException(nameof(store));
            if (index == null || !index.IsValid) throw new ArgumentException("A verified revision index is required.", nameof(index));
            if (diskBudgetBytes <= 0) throw new ArgumentOutOfRangeException(nameof(diskBudgetBytes));
            if (protectedUnits == null) throw new ArgumentNullException(nameof(protectedUnits));
            var protectedRevisions = protectedUnits.Select(x => (index.FindUnit(x) ?? throw new ArgumentException(
                "The revision index has no unit named " + x + ".", nameof(protectedUnits))).Identity).ToArray();
            var outcomes = new List<ContentUnitRecordResult>(index.Units.Count);
            var verified = new List<KeyValuePair<string, byte[]>>(index.Units.Count);
            try
            {
                foreach (var unit in index.Units)
                {
                    var skipped = new List<string>();
                    byte[]? accepted = null;
                    for (var i = 0; i < sources.Count && accepted == null; i++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        byte[] bytes;
                        try { bytes = await ReadIndexAsync(sources[i], unit.Identity + "/transport.json", cancellationToken); }
                        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
                        catch (Exception ex)
                        {
                            // 不在・不通・上限を超える大きさ・取得口の例外は、この source に記録が無いのと同じく次へ進む。
                            skipped.Add("source " + i + ": " + ex.Message);
                            continue;
                        }
                        if (string.Equals(ContentDeliveryFiles.Sha256(bytes), unit.ManifestSha256, StringComparison.Ordinal)) accepted = bytes;
                        else skipped.Add("source " + i + ": the bytes have another digest");
                    }
                    if (accepted == null)
                    {
                        outcomes.Add(new ContentUnitRecordResult(unit.Name, false, "No source had the record with the index digest (" +
                            string.Join("; ", skipped) + ")."));
                        continue;
                    }
                    verified.Add(new KeyValuePair<string, byte[]>(unit.Name, accepted));
                    outcomes.Add(new ContentUnitRecordResult(unit.Name, true, "Verified."));
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return new ContentUnitRecordsResult(ContentUnitRecordsState.Canceled, "Canceled by the caller; no record copy was saved.", null, outcomes);
            }
            if (verified.Count != 0)
            {
                // 最後の取消の点。最後の source を読み終えた後の取消を書き込みへ進めない。WriteUnitRecords を呼んだ後は見ない
                // （置き始めた写しを Canceled と報告しない）。検証できた単位が 0 件なら書かないので、今の結果（Incomplete）のまま。
                if (cancellationToken.IsCancellationRequested)
                    return new ContentUnitRecordsResult(ContentUnitRecordsState.Canceled, "Canceled by the caller; no record copy was saved.", null, outcomes);
                try
                {
                    if (!store.WriteUnitRecords(index.ContentSet, index.Revision, verified, diskBudgetBytes, protectedRevisions))
                        return new ContentUnitRecordsResult(ContentUnitRecordsState.Failed, "No unit of the revision is installed; no record copy was saved.",
                            null, outcomes);
                }
                catch (ContentDeliveryException ex)
                {
                    // 予算の不足は書く前の予約で止まるので何も置いていない。それ以外（IO の失敗ほか）は file ごとの置き換えの途中でありうるので、
                    // 先に置いた写しが残りうると書く（書く前の失敗も含めて「残りうる」は偽にならない）。
                    var saved = ex.Code == ContentDeliveryFailureCode.BudgetUnsatisfied
                        ? "no record copy was saved"
                        : "copies saved before the failure may remain";
                    return new ContentUnitRecordsResult(ContentUnitRecordsState.Failed,
                        "The record copies could not be saved (" + ex.Code + "); " + saved + ": " + ex.Message, ex.Code, outcomes);
                }
            }
            var failed = outcomes.Where(x => !x.Stored).Select(x => x.Unit).ToArray();
            return failed.Length == 0
                ? new ContentUnitRecordsResult(ContentUnitRecordsState.Stored, "Saved the records of " + string.Join(", ", outcomes.Select(x => x.Unit)) + ".",
                    null, outcomes)
                : new ContentUnitRecordsResult(ContentUnitRecordsState.Incomplete, "The records of " + string.Join(", ", failed) +
                    " were not available; the others were saved. Acquire again to retry.", null, outcomes);
        }

        /// <summary>
        /// 索引の単位ごとの記録の bytes（登録の順）。写しか installed の <c>transport.json</c> を索引の digest で照合し直し、
        /// どちらも無い・合わない単位は null（「記録なし」）。呼ぶのは上書きの計画（Editor）だけ。
        /// </summary>
        internal static IReadOnlyList<KeyValuePair<string, byte[]?>> ReadUnitRecords(ContentCacheStore store, ContentRevisionIndex index)
        {
            if (store == null) throw new ArgumentNullException(nameof(store));
            if (index == null || !index.IsValid) throw new ArgumentException("A verified revision index is required.", nameof(index));
            return store.ReadUnitRecords(index);
        }

        /// <summary>索引に対して、cache の単位ごとの状態と revision の全体・一部・無いを返す。content の file は開かない。</summary>
        public static ContentRevisionCacheState Inspect(ContentCacheStore store, ContentRevisionIndex index)
        {
            if (store == null) throw new ArgumentNullException(nameof(store));
            if (index == null) throw new ArgumentNullException(nameof(index));
            if (!index.IsValid) throw new ArgumentException("The revision index is not valid.", nameof(index));
            var states = store.ReadUnitStates(index);
            return new ContentRevisionCacheState(index.Units.Select((x, i) => new KeyValuePair<string, bool>(x.Name, states[i])).ToArray());
        }

        private static async Task<byte[]> ReadIndexAsync(IContentArtifactSource source, string relativePath, CancellationToken token)
        {
            using var stream = await source.OpenReadAsync(relativePath, token);
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            while (true)
            {
                var read = await stream.ReadAsync(chunk, 0, chunk.Length, token);
                if (read == 0) break;
                if (buffer.Length + read > ContentManifestValidation.MaxManifestBytes)
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "The revision index exceeds its byte limit.");
                buffer.Write(chunk, 0, read);
            }
            return buffer.ToArray();
        }
    }

    /// <summary>
    /// 要求の時点の取得の結果と、成功した時だけ持つ組の各単位の read lease。lease は呼び手が登録の延長の後に返す
    /// （<see cref="Dispose"/> は何度呼んでもよい）。
    /// </summary>
    internal sealed class ContentUnitLeasedAcquisition : IDisposable
    {
        private IReadOnlyList<IDisposable>? _leases;

        internal ContentUnitLeasedAcquisition(ContentUnitAcquisitionResult result, IReadOnlyList<IDisposable> leases)
        { Result = result; _leases = leases; }

        internal ContentUnitAcquisitionResult Result { get; }

        public void Dispose()
        {
            var leases = Interlocked.Exchange(ref _leases, null);
            if (leases == null) return;
            Exception? failure = null;
            for (var i = leases.Count - 1; i >= 0; i--)
            {
                try { leases[i].Dispose(); }
                catch (Exception ex) { failure ??= ex; }
            }
            if (failure != null) throw failure;
        }
    }
}
