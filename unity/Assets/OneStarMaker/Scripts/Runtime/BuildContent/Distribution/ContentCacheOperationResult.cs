#nullable enable

using System.Collections.Generic;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    public enum ContentCacheOperationStatus { Completed, LimitNotReached, Canceled, Busy, Unavailable }
    public enum ContentCacheSweepWriteStatus { NotAttempted, Written, Busy, Failed }

    /// <summary>今回実行した操作の結果。途中で止まっても実行済みの行を保持する。</summary>
    public sealed class ContentCacheOperationResult
    {
        internal ContentCacheOperationResult(ContentCacheOperationStatus status, string? reason,
            IReadOnlyList<ContentDeleteResult> deletions, IReadOnlyList<ContentVerifyResult> verification,
            ContentCacheSweepWriteStatus record, string? recordReason, long? limit, long? usedBytes,
            IReadOnlyList<ContentCacheHolder> holders, ContentCacheObservationStatus? observation = null)
        {
            Status = status;
            Reason = reason;
            Deletions = deletions;
            Verification = verification;
            Record = record;
            RecordReason = recordReason;
            Limit = limit;
            UsedBytes = usedBytes;
            Holders = holders;
            Observation = observation;
        }

        public ContentCacheOperationStatus Status { get; }
        public string? Reason { get; }
        public IReadOnlyList<ContentDeleteResult> Deletions { get; }
        public IReadOnlyList<ContentVerifyResult> Verification { get; }
        public ContentCacheSweepWriteStatus Record { get; }
        public string? RecordReason { get; }
        public long? Limit { get; }
        /// <summary>最後の区間で計測が完了した時点の bytes。測れなかった場合は null。</summary>
        public long? UsedBytes { get; }
        public IReadOnlyList<ContentCacheHolder> Holders { get; }
        internal ContentCacheObservationStatus? Observation { get; }
    }
}
