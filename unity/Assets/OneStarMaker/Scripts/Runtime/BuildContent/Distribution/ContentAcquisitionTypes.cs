#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>
    /// bytes と別の経路で得た revision と期待 digest の組。pin がある取得は、取得元の head と申告を使わない。
    /// <see cref="ManifestSha256"/> は「その revision の入口の file の SHA-256」: 単位に分けない目的 build なら <c>&lt;revision&gt;/transport.json</c>、
    /// 単位に分けた revision なら索引（<c>&lt;revision&gt;/revision.json</c>）の digest。<see cref="ContentAcquisition"/> へ渡す pin は目的 build の
    /// digest（単位の取得は単位の identity と索引の manifest の digest の pin を自分で作る）で、単位の revision の pin は呼び手（host）が
    /// <see cref="ContentUnitAcquisition.FindIndexAsync"/> で索引の digest として照合する。SHA-256 の衝突は無いと置くので、1 つの digest は 1 つの形にだけ当たる。
    /// </summary>
    public sealed class ContentPin
    {
        public ContentPin(string revision, string manifestSha256)
        {
            Revision = ContentOriginQuery.RequireSegment(revision, nameof(revision));
            if (!ContentManifestValidation.Hash(manifestSha256))
                throw new ArgumentException("Pinned digest must be 64 lowercase hex characters.", nameof(manifestSha256));
            ManifestSha256 = manifestSha256;
        }

        public string Revision { get; }
        public string ManifestSha256 { get; }
    }

    /// <summary>host が渡す取得元の列の 1 件。列の順が当たる順（遅い取得元を最後に置ける）。</summary>
    public sealed class ContentAcquisitionOrigin
    {
        public ContentAcquisitionOrigin(IContentOrigin origin, ContentOriginTrust trust)
        {
            Origin = origin ?? throw new ArgumentNullException(nameof(origin));
            if (!Enum.IsDefined(typeof(ContentOriginTrust), trust)) throw new ArgumentOutOfRangeException(nameof(trust));
            Trust = trust;
        }

        public IContentOrigin Origin { get; }
        public ContentOriginTrust Trust { get; }
    }

    public sealed class ContentAcquisitionRequest
    {
        /// <param name="protectedRevisions">
        /// この取得自身の install の容量の確保が追い出さない revision（同じ contentSet の identity）。1 回の取得の呼び出しの間だけ効き、
        /// 永続しない（取得が終われば、後の <see cref="ContentCacheStore.Evict"/> や別の取得は消しうる）。別の操作の削除は止めない。
        /// 単位の取得（<see cref="ContentUnitAcquisition"/>）が、同じ組の先に入れた単位を後の単位の install から守るために渡す。
        /// </param>
        public ContentAcquisitionRequest(string contentSet, string target, string unityVersion, int rootSchemaVersion,
            long diskBudgetBytes, ContentPin? pin = null, IEnumerable<string>? protectedRevisions = null)
        {
            ContentSet = ContentOriginQuery.RequireSegment(contentSet, nameof(contentSet));
            Target = ContentOriginQuery.RequireSegment(target, nameof(target));
            UnityVersion = string.IsNullOrWhiteSpace(unityVersion) ? throw new ArgumentException("Unity version is required.", nameof(unityVersion)) : unityVersion;
            RootSchemaVersion = rootSchemaVersion;
            if (diskBudgetBytes <= 0) throw new ArgumentOutOfRangeException(nameof(diskBudgetBytes));
            DiskBudgetBytes = diskBudgetBytes;
            Pin = pin;
            ProtectedRevisions = Array.AsReadOnly((protectedRevisions ?? Array.Empty<string>())
                .Select(x => ContentOriginQuery.RequireSegment(x, nameof(protectedRevisions))).Distinct(StringComparer.Ordinal).ToArray());
        }

        public string ContentSet { get; }
        public string Target { get; }
        public string UnityVersion { get; }
        public int RootSchemaVersion { get; }
        public long DiskBudgetBytes { get; }
        public ContentPin? Pin { get; }
        /// <summary>この取得の install が追い出さない revision（同じ contentSet）。空なら今までどおり、今回の対象だけを守る。</summary>
        public IReadOnlyList<string> ProtectedRevisions { get; }

        /// <summary>
        /// 取得の意図。<see cref="ContentAcquisitionIntent.Speculative"/>（単位の供給の先読みだけが渡す）なら、この取得の install の容量の確保は
        /// installed の content を 1 つも追い出さず、予算に収まらなければ何も消さずに失敗し（staging と tombstone の掃除は今どおり）、
        /// 公開した entry は投機として記録される。既定は <see cref="ContentAcquisitionIntent.Demand"/>（要求の取得。着いた entry は利用済みになる）。
        /// </summary>
        internal ContentAcquisitionIntent Intent { get; set; } = ContentAcquisitionIntent.Demand;
    }

    /// <summary>取得の終わり方。取得の成否だけで、Play が使う revision は呼び手（host）が別に確かめる。</summary>
    public enum ContentAcquisitionState
    {
        /// <summary>取得元から取得・検証して、この呼び出しが install を公開した。</summary>
        Acquired,
        /// <summary>対象の組が既に到着点にあり、再検証が通った（bytes を得た取得元は空）。</summary>
        AlreadyInstalled,
        /// <summary>対象が決まらない、または全ての取得元が対象を持たない・届かない。</summary>
        NotFound,
        /// <summary>取得元が尽き、少なくとも 1 つの取得元の bytes が対象の digest と違った。</summary>
        IntegrityFailure,
        /// <summary>digest は対象と同じだが、manifest が壊れている・identity か target が違う・互換でない（どの取得元でも同じ bytes）。</summary>
        TargetUnusable,
        /// <summary>到着点に同じ revision が違う digest で入っている。上書きしない。</summary>
        ArrivalDigestConflict,
        /// <summary>到着点（cache）の側の失敗。取得元を替えても直らない。</summary>
        ArrivalFailure,
        /// <summary>呼び手の token の取消。取得元が自分で投げた取消はここに入らない。</summary>
        Canceled,
        /// <summary>
        /// pin の無い取得で、調停が選んだ head が単位に分けた revision を指した。install はしていない。<see cref="ContentAcquisitionResult.Revision"/> と
        /// <see cref="ContentAcquisitionResult.IndexSha256"/>（索引の digest）、<see cref="ContentAcquisitionResult.TargetOriginId"/> を持ち、
        /// 呼び手は <see cref="ContentUnitAcquisition"/> で組を取る。下位の取得元の head へは移っていない。
        /// </summary>
        UnitRevision,
    }

    public enum ContentAcquisitionStage { Target = 1, Arrival = 2, Fetch = 3 }

    /// <summary>
    /// 取得の進捗: 1 つの取得元から installer へ渡した content の file の bytes の累計と、対象の manifest の content の全体の bytes。
    /// 取得元ごとに 0 から数える（次の取得元へ進むと、その取得元の最初の報告は 0）。<c>transport.json</c> は数えない。
    /// 到着点に既に在る時（<see cref="ContentAcquisitionState.AlreadyInstalled"/>）は報告しない。
    /// </summary>
    public sealed class ContentAcquisitionProgress
    {
        public ContentAcquisitionProgress(string originId, long deliveredBytes, long totalBytes)
        {
            OriginId = originId ?? throw new ArgumentNullException(nameof(originId));
            DeliveredBytes = deliveredBytes;
            TotalBytes = totalBytes;
        }

        public string OriginId { get; }
        public long DeliveredBytes { get; }
        public long TotalBytes { get; }
    }

    /// <summary>1 つの取得元に当たった 1 回の記録。</summary>
    public sealed class ContentAcquisitionAttempt
    {
        internal ContentAcquisitionAttempt(ContentAcquisitionStage stage, string originId, string outcome, string reason, bool readManifest)
        {
            Stage = stage;
            OriginId = originId;
            Outcome = outcome;
            Reason = reason;
            ReadManifest = readManifest;
        }

        public ContentAcquisitionStage Stage { get; }
        public string OriginId { get; }
        /// <summary>試行の結果の短い名前（<c>Target</c>、<c>NotFound</c>、<c>Unavailable</c>、<c>Unreachable</c>、<c>Integrity</c>、<c>Installed</c> など）。</summary>
        public string Outcome { get; }
        public string Reason { get; }
        /// <summary>この取得元から <c>transport.json</c> を読んだか（自分が install を公開したとは限らない）。</summary>
        public bool ReadManifest { get; }
    }

    /// <summary>
    /// 取得の結果と、取得が検証した entry の読みの lease の保持（<see cref="ContentAcquisition.AcquireHeldAsync"/>・
    /// <see cref="ContentUnitAcquisition.AcquireHeldAsync"/>）。保持の間、どの process の追い出し・隔離・<see cref="ContentCacheStore.Clear"/> も
    /// その entry を消さない。成功でない結果は何も持たない。
    /// <para>
    /// 返却の責任は呼び手にある: host は取得の結果を使い終えた時（選択の根の宣言の呼び出しが返った後、その状態に依らず）に
    /// <see cref="Dispose"/> する。宣言まで運ぶ間に取消・例外・停止で終わる経路でも返す。<see cref="Dispose"/> は何度呼んでもよく、
    /// どの thread から呼んでもよい。
    /// </para>
    /// </summary>
    public sealed class ContentHeld<T> : IDisposable where T : class
    {
        private IReadOnlyList<IDisposable>? _leases;

        internal ContentHeld(T result, IReadOnlyList<IDisposable> leases)
        {
            Result = result ?? throw new ArgumentNullException(nameof(result));
            _leases = leases ?? throw new ArgumentNullException(nameof(leases));
        }

        public T Result { get; }

        /// <summary>まだ返していない lease を持つか。</summary>
        public bool IsHolding => System.Threading.Volatile.Read(ref _leases) is { Count: > 0 };

        /// <summary>lease を別の持ち主へ移す（以後この保持の Dispose は返さない）。</summary>
        internal IReadOnlyList<IDisposable> TakeLeases()
            => System.Threading.Interlocked.Exchange(ref _leases, null) ?? Array.Empty<IDisposable>();

        public void Dispose()
        {
            var leases = System.Threading.Interlocked.Exchange(ref _leases, null);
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

    public sealed class ContentAcquisitionResult
    {
        internal ContentAcquisitionResult(ContentAcquisitionState state, string reason, ContentInstallResult? install, string? revision,
            string? manifestSha256, string? targetOriginId, string? bytesOriginId, ContentDigestAuthority? authority,
            IReadOnlyList<ContentAcquisitionAttempt> attempts, IReadOnlyList<string> removedInstalls, IReadOnlyList<string> diagnostics,
            string? indexSha256 = null, bool repaired = false, IReadOnlyList<ContentCapacityHolder>? capacityHolders = null,
            ContentUsageRecordOutcome usageRecord = ContentUsageRecordOutcome.None, ContentExhaustedClass exhausted = ContentExhaustedClass.None)
        {
            Exhausted = exhausted;
            CapacityHolders = capacityHolders ?? Array.Empty<ContentCapacityHolder>();
            UsageRecord = usageRecord;
            Repaired = repaired;
            IndexSha256 = indexSha256;
            State = state;
            Reason = reason;
            Install = install;
            Revision = revision;
            ManifestSha256 = manifestSha256;
            TargetOriginId = targetOriginId;
            BytesOriginId = bytesOriginId;
            DigestAuthority = authority;
            Attempts = attempts;
            RemovedInstalls = removedInstalls;
            Diagnostics = diagnostics;
        }

        public ContentAcquisitionState State { get; }
        public string Reason { get; }
        /// <summary><see cref="ContentAcquisitionState.Acquired"/> と <see cref="ContentAcquisitionState.AlreadyInstalled"/> の時の install（再利用の印を含む）。</summary>
        public ContentInstallResult? Install { get; }
        /// <summary>対象の組（決まった時だけ）。</summary>
        public string? Revision { get; }
        /// <summary>目的 build の <c>transport.json</c> の digest（決まった時だけ。<see cref="ContentAcquisitionState.UnitRevision"/> では null）。</summary>
        public string? ManifestSha256 { get; }
        /// <summary><see cref="ContentAcquisitionState.UnitRevision"/> の時だけ在る、head が申告した索引（<c>&lt;revision&gt;/revision.json</c>）の digest。</summary>
        public string? IndexSha256 { get; }
        /// <summary>対象を決めた取得元（pin の時は null）。</summary>
        public string? TargetOriginId { get; }
        /// <summary>bytes を得て、この呼び出しが install を公開した取得元（install 済みの時は null）。</summary>
        public string? BytesOriginId { get; }
        public ContentDigestAuthority? DigestAuthority { get; }
        public IReadOnlyList<ContentAcquisitionAttempt> Attempts { get; }
        /// <summary>
        /// 取得の前後で cache から消えた install（<c>&lt;contentSet&gt;/&lt;revision&gt;</c>）。installer の容量の確保が消しうる。
        /// cache の transaction の外で読んだ観測の差で、他の操作の削除も入りうる（原因の帰属ではない）。
        /// </summary>
        public IReadOnlyList<string> RemovedInstalls { get; }
        /// <summary>結果を変えない診断（片付けに失敗した staging の path、観測できなかった事実、隔離した壊れた entry）。</summary>
        public IReadOnlyList<string> Diagnostics { get; }
        /// <summary>
        /// この呼び出しが、対象の revision の確定した破損の entry を隔離してから取り直した（<see cref="Diagnostics"/> に隔離の 1 行がある）。
        /// 登録はこの値を再検証の代わりにしない（予約の中で再検証する）。
        /// </summary>
        public bool Repaired { get; }
        /// <summary>
        /// 容量が足りずに失敗した時（cache の失敗が <see cref="ContentDeliveryFailureCode.BudgetUnsatisfied"/>）、容量を持っている entry と残る理由
        /// （根・今回の対象と保護・消せなかった物）。それ以外は空。
        /// </summary>
        public IReadOnlyList<ContentCapacityHolder> CapacityHolders { get; }
        /// <summary>
        /// 取得が着いた entry の利用の記録の成否。<see cref="ContentUsageRecordOutcome.Failed"/> の時も取得の結果は変えない
        /// （その entry は古い分類のまま、根が在っても投機なら守られない。次に要求の取得が着いた時にもう一度書く）。
        /// </summary>
        internal ContentUsageRecordOutcome UsageRecord { get; }

        /// <summary>
        /// 取得元が尽きて終わった時の分類の印（<see cref="ContentAcquisitionRules.ClassifyExhausted"/>）。状態だけでは 404 と届かないが
        /// 同じ <see cref="ContentAcquisitionState.NotFound"/> になるので、単位の供給の失敗の報告がこの印で分ける。尽きずに終わった時は
        /// <see cref="ContentExhaustedClass.None"/>。
        /// </summary>
        internal ContentExhaustedClass Exhausted { get; }
    }
}
