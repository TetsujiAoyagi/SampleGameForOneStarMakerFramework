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
        /// 全ての単位の取得の後に、組を登録に使える形で揃えられなかった: 読み直しで組の一部が installed でなかった（他の操作が消した等）か、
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
            IReadOnlyList<string> selected, IReadOnlyList<ContentUnitAcquisitionUnitResult> units, ContentRevisionCacheState? cache)
        { State = state; Reason = reason; Index = index; Selected = selected; Units = units; Cache = cache; }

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
    }

    /// <summary>
    /// 選んだ単位の取得: 索引を取って pin した digest で照合し、選んだ単位にその祖先の単位を足し（子は祖先の物を key で引きうるので、
    /// 祖先を欠いた組を作らない）、単位ごとに今の取得（<see cref="ContentAcquisition"/>）を pin（単位の identity と索引の manifest の digest）で呼ぶ。
    /// </summary>
    /// <remarks>
    /// 取得の間は、組の全ての単位をこの取得自身の install の追い出しから守る（1 回の呼び出しの間だけで、永続しない）。別の操作
    /// （別の取得、明示の Evict、掃除）が組の単位を消すことは止めず、最後の読み直しと、登録の予約の中の再検証が欠けを見つけて
    /// fail-closed にする。途中の単位で失敗したら残りを始めない（install 済みの単位は cache に残る）。選んでいない単位の照会・file は開かない。
    /// 取得元の head と pin の file から revision を見つけること、取得の合流・取消の粒度・進捗の集計は後段の役割で、ここでは持たない。
    /// </remarks>
    public static class ContentUnitAcquisition
    {
        public static async Task<ContentUnitAcquisitionResult> AcquireAsync(ContentUnitAcquisitionRequest request, IContentArtifactSource indexSource,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken)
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
            var run = await AcquireUnitsAsync(index, selected, request.ContentSet, request.Target, request.UnityVersion, request.RootSchemaVersion,
                request.DiskBudgetBytes, protectedRevisions, origins, store, cancellationToken);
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
            if (indexFailure != null)
            {
                if (state == ContentUnitAcquisitionState.Acquired)
                {
                    state = ContentUnitAcquisitionState.Incomplete;
                    notes = "The units " + string.Join(", ", selected) + " were installed, but the revision index copy could not be saved (" +
                            indexFailure + "); registration needs it. Acquire again with the same index digest.";
                }
                else notes += " (The revision index copy could not be saved: " + indexFailure + ")";
            }
            // 写しの保存は容量の確保で組に無い単位を追い出しうるので、cache の状態は保存の後に必ず読み直す（保存の前の値を返さない）。
            return new ContentUnitAcquisitionResult(state, notes, index, selected, run.Started, TryInspect(store, index));
        }

        /// <summary>
        /// 検証済みの索引の単位の組を取得し、組の最後の読み直しの後に組の各単位の read lease を取って結果に持たせる（要求の時点の供給が使う）。
        /// 索引は取得元から読み直さず、写しも置かない（写しは最初の登録が既に使った物で、登録の検証は渡した索引を使う）。
        /// </summary>
        /// <remarks>
        /// <para>
        /// lease は取得の終わりから登録の予約の延長までの間、組の単位の削除の許可を拒む（今の「予約の中の再検証」と同じ強さにする）。
        /// lease の中の検証と登録の延長は呼び手が行い、延長の後に呼び手が lease を返す。成功でない結果は lease を持たない。
        /// </para>
        /// <para>
        /// 組（<paramref name="units"/>）は呼び手が欠けた分だけを登録の順で渡す（索引の祖先を自動で足さない）。
        /// <paramref name="protectedRevisions"/> は容量の確保で追い出さない単位の identity（組と登録済みの単位）。
        /// </para>
        /// </remarks>
        internal static async Task<ContentUnitLeasedAcquisition> AcquireLeasedAsync(ContentRevisionIndex index, IReadOnlyList<string> units,
            string unityVersion, int rootSchemaVersion, long diskBudgetBytes, IReadOnlyList<string> protectedRevisions,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken)
        {
            if (index == null || !index.IsValid) throw new ArgumentException("A verified revision index is required.", nameof(index));
            if (units == null || units.Count == 0) throw new ArgumentException("Choose at least one unit.", nameof(units));
            if (units.Any(x => index.FindUnit(x) == null)) throw new ArgumentException("The revision index has no such unit.", nameof(units));
            if (origins == null || origins.Any(x => x == null)) throw new ArgumentNullException(nameof(origins));
            if (store == null) throw new ArgumentNullException(nameof(store));
            var run = await AcquireUnitsAsync(index, units, index.ContentSet, index.Target, unityVersion, rootSchemaVersion, diskBudgetBytes,
                protectedRevisions ?? throw new ArgumentNullException(nameof(protectedRevisions)), origins, store, cancellationToken);
            if (run.State != ContentUnitAcquisitionState.Acquired)
                return new ContentUnitLeasedAcquisition(new ContentUnitAcquisitionResult(run.State, run.Reason, index, units, run.Started, TryInspect(store, index)),
                    Array.Empty<IDisposable>());
            var leases = new List<IDisposable>(units.Count);
            try
            {
                foreach (var name in units)
                {
                    var unit = index.FindUnit(name)!;
                    leases.Add(ContentRevisionGate.AcquireRead(unit.Identity, index.Target,
                        Path.Combine(store.RootPath, "installed", index.ContentSet, unit.Identity, "content")));
                }
            }
            catch (ContentDirectoryException ex)
            {
                for (var i = leases.Count - 1; i >= 0; i--) leases[i].Dispose();
                return new ContentUnitLeasedAcquisition(new ContentUnitAcquisitionResult(ContentUnitAcquisitionState.Incomplete,
                    "The read lease of the acquired units could not be taken (" + ex.Code + "): " + ex.Message, index, units, run.Started,
                    TryInspect(store, index)), Array.Empty<IDisposable>());
            }
            return new ContentUnitLeasedAcquisition(new ContentUnitAcquisitionResult(run.State, run.Reason, index, units, run.Started, run.Cache), leases);
        }

        // 組の単位を順に今の取得（pin は単位の identity と索引の manifest の digest）で呼び、最後に cache を読み直す。途中の単位で失敗したら残りを始めない。
        private static async Task<UnitRun> AcquireUnitsAsync(ContentRevisionIndex index, IReadOnlyList<string> selected, string contentSet, string target,
            string unityVersion, int rootSchemaVersion, long diskBudgetBytes, IReadOnlyList<string> protectedRevisions,
            IReadOnlyList<ContentAcquisitionOrigin> origins, ContentCacheStore store, CancellationToken cancellationToken)
        {
            var started = new List<ContentUnitAcquisitionUnitResult>();
            var anyInstalled = false;
            try
            {
                foreach (var name in selected)
                {
                    var unit = index.FindUnit(name)!;
                    var result = await ContentAcquisition.AcquireAsync(new ContentAcquisitionRequest(contentSet, target, unityVersion,
                            rootSchemaVersion, diskBudgetBytes, new ContentPin(unit.Identity, unit.ManifestSha256), protectedRevisions),
                        origins, store, cancellationToken);
                    started.Add(new ContentUnitAcquisitionUnitResult(name, unit.Identity, result));
                    if (result.State == ContentAcquisitionState.Canceled)
                        return new UnitRun(ContentUnitAcquisitionState.Canceled, "Canceled by the caller while acquiring unit " + name + ".", started, anyInstalled, null);
                    if (result.State != ContentAcquisitionState.Acquired && result.State != ContentAcquisitionState.AlreadyInstalled)
                        return new UnitRun(ContentUnitAcquisitionState.UnitFailed, "Unit " + name + " was not acquired (" + result.State + "): " + result.Reason,
                            started, anyInstalled, null);
                    anyInstalled = true;
                }
                var cache = Inspect(store, index);
                var missing = selected.Where(x => !cache.IsInstalled(x)).ToArray();
                return missing.Length == 0
                    ? new UnitRun(ContentUnitAcquisitionState.Acquired, "Acquired " + string.Join(", ", selected) + ".", started, anyInstalled, cache)
                    : new UnitRun(ContentUnitAcquisitionState.Incomplete, "Units " + string.Join(", ", missing) +
                        " are not installed after the acquisition; acquire again with the same index digest.", started, anyInstalled, cache);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return new UnitRun(ContentUnitAcquisitionState.Canceled, "Canceled by the caller.", started, anyInstalled, null);
            }
        }

        private static ContentRevisionCacheState? TryInspect(ContentCacheStore store, ContentRevisionIndex index)
        {
            try { return Inspect(store, index); }
            catch (ContentDeliveryException) { return null; }
        }

        private sealed class UnitRun
        {
            internal UnitRun(ContentUnitAcquisitionState state, string reason, List<ContentUnitAcquisitionUnitResult> started, bool anyInstalled,
                ContentRevisionCacheState? cache)
            { State = state; Reason = reason; Started = started.ToArray(); AnyInstalled = anyInstalled; Cache = cache; }

            internal ContentUnitAcquisitionState State { get; }
            internal string Reason { get; }
            internal IReadOnlyList<ContentUnitAcquisitionUnitResult> Started { get; }
            internal bool AnyInstalled { get; }
            internal ContentRevisionCacheState? Cache { get; }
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
