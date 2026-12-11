#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>予約の生存（生存の file を開こうとした結果だけで決める）。</summary>
    internal enum ContentReservationLiveness
    {
        /// <summary>持ち主が生存の file を開いたまま持つ（共有違反）。</summary>
        Live,
        /// <summary>生存の file が無い、または開けた（持ち主がいない）。</summary>
        Dead,
        /// <summary>共有違反以外の I/O の失敗で、判定できない。消さない。</summary>
        Undetermined,
    }

    /// <summary>予約の記録の読みの状態。</summary>
    internal enum ContentReservationRecordState { Valid, Missing, Unreadable }

    /// <summary>予約の記録の種類。</summary>
    internal static class ContentReservationKinds
    {
        /// <summary>転送の予約（容量を確保し、staging の directory を持つ）。</summary>
        internal const string Transfer = "transfer";
        /// <summary>修理の所有（同じ identity の取得を 1 つに決めるだけ。予約の bytes は 0 で、directory を持たない）。</summary>
        internal const string Repair = "repair";
    }

    /// <summary>
    /// 予約の記録 <c>staging/&lt;guid&gt;.reservation.json</c>。admission の lock の中で書いて閉じ、以後は書かない
    /// （修理の所有を転送の予約に置き換える 1 回を除く。置き換えは一時 file と rename）。
    /// </summary>
    [Serializable]
    internal sealed class ContentReservationRecord
    {
        public int version = 1;
        public string kind = "";
        public string contentSet = "";
        public string revision = "";
        public string digest = "";
        public string target = "";
        /// <summary><see cref="ContentAcquisitionIntent"/> の名前。用途は容量の持ち主の <see cref="ContentCapacityHolder.Speculative"/> だけ。</summary>
        public string intent = "";
        public long bytes;

        internal bool Speculative => intent == nameof(ContentAcquisitionIntent.Speculative);
        internal bool IsTransfer => kind == ContentReservationKinds.Transfer;

        internal bool Valid => version == 1 && (kind == ContentReservationKinds.Transfer || kind == ContentReservationKinds.Repair)
                               && ContentManifestValidation.Segment(contentSet) && ContentManifestValidation.Segment(revision)
                               && ContentManifestValidation.Hash(digest) && target.Length != 0 && bytes >= 0
                               && (kind == ContentReservationKinds.Transfer || bytes == 0);
    }

    /// <summary>
    /// <c>staging/</c> の 1 つの guid の物（生存の file・予約の記録・staging の directory と、記録の置き換えの一時 file）。
    /// 対応は guid の名前だけで取り、絶対 path を比べない（path の別名で開いた store でも同じ対応になる）。
    /// </summary>
    internal sealed class ContentStagingGroup
    {
        internal ContentStagingGroup(string guid) => Guid = guid;
        internal string Guid { get; }
        internal string? LockPath { get; set; }
        internal string? RecordPath { get; set; }
        internal string? DirectoryPath { get; set; }
        internal List<string> TemporaryPaths { get; } = new();
        internal ContentReservationLiveness Liveness { get; set; }
        internal ContentReservationRecordState RecordState { get; set; }
        internal ContentReservationRecord? Record { get; set; }

        /// <summary>生きているか、判定できない（どちらも消さない）。</summary>
        internal bool Kept => Liveness != ContentReservationLiveness.Dead;

        /// <summary>予約の bytes が分かる生きている予約（使用量に予約の bytes を数える）。</summary>
        internal bool Known => Liveness == ContentReservationLiveness.Live && RecordState == ContentReservationRecordState.Valid;
    }

    /// <summary><c>staging/</c> の直下の観測（lock の中で読む）。</summary>
    internal sealed class ContentStagingCensus
    {
        internal ContentStagingCensus(IReadOnlyList<ContentStagingGroup> groups, IReadOnlyList<string> others)
        {
            Groups = groups;
            Others = others;
        }

        internal static readonly ContentStagingCensus Empty = new(Array.Empty<ContentStagingGroup>(), Array.Empty<string>());

        internal IReadOnlyList<ContentStagingGroup> Groups { get; }
        /// <summary>guid の名前でない物（前の版の staging を含む）。印に依らず片付けが消す。</summary>
        internal IReadOnlyList<string> Others { get; }

        /// <summary>使用量が分からない予約（生きていて記録が読めない、または生存を判定できない）が在る。新しい予約を作らない。</summary>
        internal bool UsageUnknown => Groups.Any(x => x.Kept && !x.Known);

        internal long ReservedBytes
        {
            get
            {
                long total = 0;
                foreach (var group in Groups.Where(x => x.Known)) total = checked(total + group.Record!.bytes);
                return total;
            }
        }

        /// <summary>同じ identity の生きている予約（記録の読める物）。</summary>
        internal ContentStagingGroup? LiveFor(string contentSet, string revision)
            => Groups.FirstOrDefault(x => x.Known && x.Record!.contentSet == contentSet && x.Record.revision == revision);

        /// <summary>
        /// 合流できる生きている予約: 同じ identity・digest・target で記録の読める物。install の admission の合流と、組の確認の合流の credit
        /// （<paramref name="transferOnly"/> が真。容量を持つ転送の予約だけ）が同じ探索を使う。同じ identity に digest の違う予約が並んでも、
        /// 最初の 1 件だけを見て判断しない（credit した単位が admission で合流せず、予約を二重に作らないため）。
        /// admission は修理の所有にも合流する（隔離の後、記録を転送の予約に置き換えるまでの間に、同じ内容を別に取りに行かないため）。
        /// </summary>
        internal ContentStagingGroup? JoinableFor(string contentSet, string revision, string digest, string target, bool transferOnly = false)
            => Groups.FirstOrDefault(x => x.Known && (!transferOnly || x.Record!.IsTransfer) && x.Record!.contentSet == contentSet
                                          && x.Record.revision == revision && x.Record.digest == digest && x.Record.target == target);
    }

    /// <summary>
    /// 1 つの予約の持ち主の側（HANDOFF CONTENT_CACHE_LOCK の A1-2）。生存の file <c>staging/&lt;guid&gt;.lock</c> を
    /// <see cref="FileShare.None"/>・<see cref="FileOptions.DeleteOnClose"/> で開いたまま持ち、持ち主が落ちれば OS が handle を閉じて file が消える。
    /// 作成は admission の lock の中で、生存の file → 記録 → staging の directory の順。
    /// 記録と生存の file は使用量に数えない（数百 bytes と 0 bytes で、予算の保証の対象から外す）。
    /// </summary>
    internal sealed class ContentStagingReservation : IDisposable
    {
        internal const string LockSuffix = ".lock";
        internal const string RecordSuffix = ".reservation.json";

        private FileStream? _liveness;

        private ContentStagingReservation(string stagingRoot, string guid, FileStream liveness)
        {
            Guid = guid;
            StagingRoot = stagingRoot;
            _liveness = liveness;
        }

        internal string Guid { get; }
        internal string StagingRoot { get; }
        internal string DirectoryPath => Path.Combine(StagingRoot, Guid);
        internal string LockPath => Path.Combine(StagingRoot, Guid + LockSuffix);
        internal string RecordPath => Path.Combine(StagingRoot, Guid + RecordSuffix);
        internal bool Holding => _liveness != null;

        /// <summary>生存の file を作って開いたまま持つ（lock の中で呼ぶ）。</summary>
        internal static ContentStagingReservation Open(string stagingRoot, string guid)
        {
            Directory.CreateDirectory(stagingRoot);
            var stream = new FileStream(Path.Combine(stagingRoot, guid + LockSuffix), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 1,
                FileOptions.DeleteOnClose);
            return new ContentStagingReservation(stagingRoot, guid, stream);
        }

        /// <summary>記録を書いて閉じる（lock の中で呼ぶ）。</summary>
        internal void WriteRecord(ContentReservationRecord record) => ContentDeliveryFiles.WriteJson(RecordPath, record);

        /// <summary>修理の所有を転送の予約に置き換える（lock の中で、一時 file と rename。生存の file は閉じない）。</summary>
        internal void ReplaceRecord(ContentReservationRecord record)
        {
            var temporary = RecordPath + "." + System.Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                ContentDeliveryFiles.WriteJson(temporary, record);
                if (File.Exists(RecordPath)) File.Replace(temporary, RecordPath, null);
                else File.Move(temporary, RecordPath);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        internal void CreateDirectory() => Directory.CreateDirectory(DirectoryPath);

        /// <summary>
        /// 失敗・取消・修理の所有の返却の後片付け: 生存の file を持ったまま staging と記録を消し、最後に生存の file を閉じる。
        /// 消せなかった物は、生存の file が閉じた後の片付けが死んだ予約として消す。投げない（消せなかった path を返す）。
        /// </summary>
        internal string? Abandon()
        {
            string? leftover = null;
            try { if (Directory.Exists(DirectoryPath)) Directory.Delete(DirectoryPath, true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { leftover = DirectoryPath; }
            try { if (File.Exists(RecordPath)) File.Delete(RecordPath); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { leftover ??= RecordPath; }
            Dispose();
            return leftover;
        }

        /// <summary>生存の file を閉じる（DeleteOnClose で消える）。何度呼んでもよい。</summary>
        public void Dispose()
        {
            var stream = System.Threading.Interlocked.Exchange(ref _liveness, null);
            try { stream?.Dispose(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* 閉じた後の file は片付けが死んだ予約として消す */ }
        }

        /// <summary>生存の判定（記録の中身は使わない）。</summary>
        internal static ContentReservationLiveness Probe(string lockPath)
        {
            try
            {
                using (new FileStream(lockPath, FileMode.Open, FileAccess.Read, FileShare.None)) { }
                return ContentReservationLiveness.Dead;
            }
            catch (FileNotFoundException) { return ContentReservationLiveness.Dead; }
            catch (DirectoryNotFoundException) { return ContentReservationLiveness.Dead; }
            catch (IOException ex) when ((ex.HResult & 0xffff) is 32 or 33) { return ContentReservationLiveness.Live; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return ContentReservationLiveness.Undetermined; }
        }

        internal static bool IsGuid(string name) => name.Length == 32 && name.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');

        /// <summary>
        /// <c>staging/</c> の直下を guid ごとにまとめ、生存と記録を読む（lock の中で呼ぶ）。列挙できなければ投げる。
        /// 生存の file の無い guid（記録だけ、directory だけ）は死んでいる。
        /// </summary>
        internal static ContentStagingCensus Census(string stagingRoot)
        {
            if (!Directory.Exists(stagingRoot)) return ContentStagingCensus.Empty;
            var groups = new Dictionary<string, ContentStagingGroup>(StringComparer.Ordinal);
            var others = new List<string>();
            ContentStagingGroup Group(string guid) => groups.TryGetValue(guid, out var found) ? found : groups[guid] = new ContentStagingGroup(guid);
            foreach (var item in Directory.GetFileSystemEntries(stagingRoot).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                var name = Path.GetFileName(item);
                var guid = name.Length >= 32 ? name.Substring(0, 32) : string.Empty;
                if (!IsGuid(guid)) { others.Add(item); continue; }
                var rest = name.Substring(32);
                var directory = Directory.Exists(item);
                if (rest.Length == 0 && directory) Group(guid).DirectoryPath = item;
                else if (rest == LockSuffix && !directory) Group(guid).LockPath = item;
                else if (rest == RecordSuffix && !directory) Group(guid).RecordPath = item;
                else if (rest.StartsWith(RecordSuffix + ".", StringComparison.Ordinal) && rest.EndsWith(".tmp", StringComparison.Ordinal) && !directory)
                    Group(guid).TemporaryPaths.Add(item);
                else others.Add(item);
            }
            foreach (var group in groups.Values)
            {
                group.Liveness = group.LockPath == null ? ContentReservationLiveness.Dead : Probe(group.LockPath);
                (group.RecordState, group.Record) = ReadRecord(group.RecordPath);
            }
            return new ContentStagingCensus(groups.Values.OrderBy(x => x.Guid, StringComparer.Ordinal).ToArray(), others);
        }

        private static (ContentReservationRecordState, ContentReservationRecord?) ReadRecord(string? path)
        {
            if (path == null) return (ContentReservationRecordState.Missing, null);
            try
            {
                var record = ContentDeliveryFiles.ReadJson<ContentReservationRecord>(path);
                return record.Valid ? (ContentReservationRecordState.Valid, record) : (ContentReservationRecordState.Unreadable, null);
            }
            catch (ContentDeliveryException) { return (ContentReservationRecordState.Unreadable, null); }
        }
    }
}
