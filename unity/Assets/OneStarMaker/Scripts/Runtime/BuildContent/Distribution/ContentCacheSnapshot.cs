#nullable enable

using System;
using System.Collections.Generic;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>最後に片付けを走らせた操作の時刻と結果（<c>control/last-sweep.json</c> の写し。失っても作り直せる）。</summary>
    public sealed class ContentCacheSweepRecord
    {
        internal ContentCacheSweepRecord(DateTime utc, IReadOnlyList<ContentDeleteResult> results)
        {
            Utc = utc;
            Results = results;
        }
        public DateTime Utc { get; }
        public IReadOnlyList<ContentDeleteResult> Results { get; }
    }

    /// <summary>
    /// cache の観測値。削除の許可ではない。<see cref="Entries"/> は receipt の構造が読めた entry で、正常（全 hash を通った）と確かめた物ではない。
    /// </summary>
    public sealed class ContentCacheSnapshot
    {
        internal ContentCacheSnapshot(IReadOnlyList<ContentCacheEntry> entries, IReadOnlyList<string> corruptPaths)
            : this(entries, corruptPaths, Array.Empty<string>(), Array.Empty<string>(), 0, 0, true, null)
        {
        }

        internal ContentCacheSnapshot(IReadOnlyList<ContentCacheEntry> entries, IReadOnlyList<string> corruptPaths,
            IReadOnlyList<string> unverifiedPaths, IReadOnlyList<string> foreignPaths, long usedBytes, long garbageBytes, bool usageComplete,
            ContentCacheSweepRecord? lastSweep, IReadOnlyList<ContentCacheRootInfo>? roots = null, long? budgetBytes = null, long reclaimableBytes = 0,
            IReadOnlyList<ContentCacheReservation>? reservations = null, long reservedBytes = 0)
        {
            Reservations = reservations ?? Array.Empty<ContentCacheReservation>();
            ReservedBytes = reservedBytes;
            Roots = roots ?? Array.Empty<ContentCacheRootInfo>();
            BudgetBytes = budgetBytes;
            ReclaimableBytes = reclaimableBytes;
            Entries = entries;
            CorruptPaths = corruptPaths;
            UnverifiedPaths = unverifiedPaths;
            ForeignPaths = foreignPaths;
            UsedBytes = usedBytes;
            GarbageBytes = garbageBytes;
            UsageComplete = usageComplete;
            LastSweep = lastSweep;
        }
        public IReadOnlyList<ContentCacheEntry> Entries { get; }
        /// <summary>確定した破損の entry の receipt の path（自動の片付けが隔離する物）。</summary>
        public IReadOnlyList<string> CorruptPaths { get; }
        /// <summary>判定できない entry の path（一時的な読みの失敗、reparse point、同定できない名前）。消さずに次の機会に判定し直す。</summary>
        public IReadOnlyList<string> UnverifiedPaths { get; }
        /// <summary>別の版の OSM が書いたかもしれない entry の path。自動では消さない。</summary>
        public IReadOnlyList<string> ForeignPaths { get; }
        /// <summary>
        /// 使用量: installed・tombstone・indexes と死んだ予約の staging の物理の bytes（reparse point は辿らず 0）に、生きている予約の bytes
        /// （<see cref="ReservedBytes"/>）を足した値。生きている予約の staging の directory と、予約の記録・生存の file は歩かない。
        /// <see cref="UsageComplete"/> が偽なら測れた分の下限。
        /// </summary>
        public long UsedBytes { get; }
        /// <summary>
        /// 次の片付けで回収する物の bytes（死んだ予約の staging・tombstone・確定した破損・写しのごみ・同定できない物）。
        /// 生きている予約の staging は数えない。
        /// </summary>
        public long GarbageBytes { get; }
        /// <summary>
        /// 書き込み中の予約（install が admission で確保し、まだ公開していない物）。生存が判定できない予約も入る（<see cref="ContentCacheReservation.IsLive"/> が偽）。
        /// 書き込み中の物は <see cref="Entries"/> に出ない。
        /// </summary>
        public IReadOnlyList<ContentCacheReservation> Reservations { get; }
        /// <summary>bytes の分かる生きている予約の bytes の和（<see cref="UsedBytes"/> に含まれる）。</summary>
        public long ReservedBytes { get; }
        /// <summary>使用量を全て測れた時だけ真。偽の間、新しい bytes の予約は <see cref="ContentDeliveryFailureCode.UsageUnknown"/> で失敗する。</summary>
        public bool UsageComplete { get; }
        /// <summary>最後の片付けの記録。無い・読めない時は null。</summary>
        public ContentCacheSweepRecord? LastSweep { get; }
        /// <summary>
        /// 根の記録（<c>control/roots.json</c>）に在る根の一覧。期限の切れた根も、記録から落ちるまでは <see cref="ContentCacheRootInfo.IsActive"/> が偽で在る。
        /// 記録が無い・読めない時は空。観測で、Play の候補の選択に使わない（根は選択を変えない）。
        /// </summary>
        public IReadOnlyList<ContentCacheRootInfo> Roots { get; }
        /// <summary>cache root の予算の記録（<c>control/budget.json</c>）。無い・読めない時は null（容量の確保は呼び手が渡した値を使う）。</summary>
        public long? BudgetBytes { get; }
        /// <summary>
        /// 回収できる量: 根が守る entry を除く正常な entry の bytes に、installed の単位が全てそれに当たる単位の revision の写しの bytes を足した値。
        /// 使用中（lease）は数えから外さない。根の記録が読めない時は 0。
        /// </summary>
        public long ReclaimableBytes { get; }
    }

    /// <summary>
    /// 書き込み中の予約の観測（<see cref="ContentCacheSnapshot.Reservations"/>）。予約は install の持ち主が生きている間だけ在り、持ち主が落ちれば
    /// 次の片付けがごみとして回収する。
    /// </summary>
    public sealed class ContentCacheReservation
    {
        internal ContentCacheReservation(string contentSet, string revision, long? bytes, bool isLive, bool speculative)
        {
            ContentSet = contentSet;
            Revision = revision;
            Bytes = bytes;
            IsLive = isLive;
            Speculative = speculative;
        }

        /// <summary>予約の記録の contentSet（記録が読めない時は空）。</summary>
        public string ContentSet { get; }
        /// <summary>予約の記録の revision か単位の identity（記録が読めない時は空）。</summary>
        public string Revision { get; }
        /// <summary>予約の bytes（公開した後の entry の大きさ。修理の所有は 0）。記録が読めない時は null（その間、新しい予約は作られない）。</summary>
        public long? Bytes { get; }
        /// <summary>持ち主が生きている。偽なら生存を判定できない（消さずに残す）。</summary>
        public bool IsLive { get; }
        /// <summary>先読みの取得の予約。</summary>
        public bool Speculative { get; }
    }

    public sealed class ContentCacheEntry
    {
        internal ContentCacheEntry(string root, ContentInstallReceipt receipt, long bytes)
        {
            RevisionRoot = root;
            ContentSet = receipt.contentSet;
            Revision = receipt.revision;
            Target = receipt.target;
            ManifestSha256 = receipt.manifestSha256;
            Bytes = bytes;
            InstalledMark = receipt.installedUtc;
            InstalledUtc = DateTime.Parse(receipt.installedUtc, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.RoundtripKind);
        }

        /// <summary>保持の欄を足した写し（記録は entry の観測の後に当てる）。</summary>
        internal ContentCacheEntry With(ContentRetentionClass retentionClass, long useOrder, DateTime? lastUsedUtc, IReadOnlyList<string> rootOwners)
            => new(this, retentionClass, useOrder, lastUsedUtc, rootOwners);

        private ContentCacheEntry(ContentCacheEntry source, ContentRetentionClass retentionClass, long useOrder, DateTime? lastUsedUtc,
            IReadOnlyList<string> rootOwners)
        {
            RevisionRoot = source.RevisionRoot;
            ContentSet = source.ContentSet;
            Revision = source.Revision;
            Target = source.Target;
            ManifestSha256 = source.ManifestSha256;
            Bytes = source.Bytes;
            InstalledMark = source.InstalledMark;
            InstalledUtc = source.InstalledUtc;
            Class = retentionClass;
            UseOrder = useOrder;
            LastUsedUtc = lastUsedUtc;
            RootOwners = rootOwners;
        }
        public string RevisionRoot { get; }
        public string ContentSet { get; }
        public string Revision { get; }
        public string Target { get; }
        public string ManifestSha256 { get; }
        public long Bytes { get; }
        public DateTime InstalledUtc { get; }
        /// <summary>receipt の <c>installedUtc</c> の文字列そのまま（利用の行の印と比べる）。</summary>
        internal string InstalledMark { get; }
        /// <summary>分類（利用の記録が無い・印が合わない entry は利用済み）。</summary>
        public ContentRetentionClass Class { get; } = ContentRetentionClass.Used;
        /// <summary>利用の順（cache root の通し番号。記録が無い entry は 0）。小さいほど先に回収される。</summary>
        public long UseOrder { get; }
        /// <summary>最後に使った時刻（観測だけ。順には使わない）。記録が無ければ null。</summary>
        public DateTime? LastUsedUtc { get; }
        /// <summary>この entry を守る有効な根の持ち主（守られていなければ空）。</summary>
        public IReadOnlyList<string> RootOwners { get; } = Array.Empty<string>();
    }

    public enum ContentCacheObservationStatus { Available, Busy, Unavailable }

    public enum ContentCacheRecordState { Recorded, Missing, Corrupt, Unreadable, Foreign }

    public enum ContentCacheUse { Unknown, Reading, Registered, Deletion, IdentityConflict }

    public enum ContentCacheHolderKind { Root, Lease, Reservation, Unknown }

    internal enum ContentCacheHolderDetail
    {
        None, NotProbed, UsageUnknown, RootsUnreadable, ItemUndetermined, ItemDeleteFailed
    }

    public sealed class ContentCacheHolder
    {
        internal ContentCacheHolder(ContentCacheHolderKind kind, string path, long? bytes, string reason,
            ContentCacheHolderDetail detail = ContentCacheHolderDetail.None)
            => (Kind, Path, Bytes, Reason, Detail) = (kind, path, bytes, reason, detail);

        internal ContentCacheHolderDetail Detail { get; }
        public ContentCacheHolderKind Kind { get; }
        public string Path { get; }
        public long? Bytes { get; }
        public string Reason { get; }
    }

    public sealed class ContentCacheObservedEntry
    {
        internal ContentCacheObservedEntry(ContentCacheEntry entry, ContentCacheUse use)
            => (Entry, Use) = (entry, use);

        public ContentCacheEntry Entry { get; }
        public ContentCacheUse Use { get; }
    }

    /// <summary>管理の観測。値は Available の時だけあり、削除や使用量の返却を保証しない。</summary>
    public sealed class ContentCacheObservation
    {
        internal ContentCacheObservation(ContentCacheObservationStatus status, string? reason = null)
            => (Status, Reason) = (status, reason);

        internal ContentCacheObservation(DateTime utc, bool rootExists, ContentCacheSnapshot snapshot,
            ContentCacheRecordState budget, ContentCacheRecordState roots, ContentCacheRecordState usage, ContentCacheRecordState sweep,
            IReadOnlyList<ContentCacheObservedEntry> entries, IReadOnlyList<ContentCacheHolder> holders)
            : this(ContentCacheObservationStatus.Available)
        {
            Utc = utc;
            RootExists = rootExists;
            Snapshot = snapshot;
            Budget = budget;
            Roots = roots;
            Usage = usage;
            Sweep = sweep;
            Entries = entries;
            Holders = holders;
        }

        public ContentCacheObservationStatus Status { get; }
        public string? Reason { get; }
        public DateTime? Utc { get; }
        public bool RootExists { get; }
        public ContentCacheSnapshot? Snapshot { get; }
        public ContentCacheRecordState? Budget { get; }
        public ContentCacheRecordState? Roots { get; }
        /// <summary>利用記録全体の状態。観測できなかった時は null。</summary>
        public ContentCacheRecordState? Usage { get; }
        public ContentCacheRecordState? Sweep { get; }
        public IReadOnlyList<ContentCacheObservedEntry> Entries { get; } = Array.Empty<ContentCacheObservedEntry>();
        public IReadOnlyList<ContentCacheHolder> Holders { get; } = Array.Empty<ContentCacheHolder>();
    }
}
