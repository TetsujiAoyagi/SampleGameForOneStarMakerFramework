#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>削除・片付けの 1 件の結果。値の順を変えない（末尾にだけ足す）。</summary>
    public enum ContentDeleteStatus
    {
        Deleted, DeferredBusy, DeleteFailed, Protected,
        /// <summary>判定できない・同定できない・削除の前の安全の確認が成り立たない物。消していない。</summary>
        Undetermined,
        /// <summary>別の版の OSM が書いたかもしれない物。自動では消さない（<see cref="ContentCacheStore.Clear"/> でだけ消す）。</summary>
        Foreign,
    }

    /// <summary>cache root の下の置き場。</summary>
    public enum ContentCacheArea { Installed, Staging, Tombstone, Index, Control }

    public sealed class ContentDeleteResult
    {
        internal ContentDeleteResult(ContentDeleteStatus status, string key, string reason)
            : this(status, key, reason, ContentCacheArea.Installed, string.Empty, string.Empty)
        {
        }

        internal ContentDeleteResult(ContentDeleteStatus status, string key, string reason, ContentCacheArea area, string contentSet, string path)
        {
            Status = status;
            Key = key;
            Reason = reason;
            Area = area;
            ContentSet = contentSet;
            Path = path;
        }
        public ContentDeleteStatus Status { get; }
        /// <summary>revision の名前か directory（今までの意味のまま）。</summary>
        public string Key { get; }
        public string Reason { get; }
        public ContentCacheArea Area { get; }
        /// <summary>分かる時の contentSet（無ければ空）。</summary>
        public string ContentSet { get; }
        /// <summary>cache root からの相対 path（無ければ空）。</summary>
        public string Path { get; }
    }

    /// <summary><see cref="ContentCacheStore.Verify"/> の entry ごとの結果。</summary>
    public enum ContentVerifyStatus { Valid, Quarantined, DeferredBusy, Undetermined, Foreign, DeleteFailed }

    public sealed class ContentVerifyResult
    {
        internal ContentVerifyResult(string contentSet, string revision, string path, ContentVerifyStatus status, string reason)
        {
            ContentSet = contentSet;
            Revision = revision;
            Path = path;
            Status = status;
            Reason = reason;
        }
        public string ContentSet { get; }
        public string Revision { get; }
        /// <summary>cache root からの相対 path。</summary>
        public string Path { get; }
        public ContentVerifyStatus Status { get; }
        public string Reason { get; }
    }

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
            ContentCacheSweepRecord? lastSweep)
        {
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
        /// <summary>installed・staging・tombstone・indexes の物理の bytes（reparse point は辿らず 0）。<see cref="UsageComplete"/> が偽なら測れた分の下限。</summary>
        public long UsedBytes { get; }
        /// <summary>次の片付けで回収する物の bytes（staging・tombstone・確定した破損・写しのごみ・同定できない物）。</summary>
        public long GarbageBytes { get; }
        /// <summary>使用量を全て測れた時だけ真。偽の間、新しい bytes の予約は <see cref="ContentDeliveryFailureCode.UsageUnknown"/> で失敗する。</summary>
        public bool UsageComplete { get; }
        /// <summary>最後の片付けの記録。無い・読めない時は null。</summary>
        public ContentCacheSweepRecord? LastSweep { get; }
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
            InstalledUtc = DateTime.Parse(receipt.installedUtc, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.RoundtripKind);
        }
        public string RevisionRoot { get; }
        public string ContentSet { get; }
        public string Revision { get; }
        public string Target { get; }
        public string ManifestSha256 { get; }
        public long Bytes { get; }
        public DateTime InstalledUtc { get; }
    }

    public sealed partial class ContentCacheStore
    {
        private readonly string _root;
        private const string SupportedTarget = ContentCacheDamage.SupportedTarget;

        // store は root 値だけを保持する。各操作は transaction → revision lease の順で取り、
        // session 側に transaction を要求しないので、利用者の終了を待つ循環は作らない。
        public ContentCacheStore(string cacheRoot)
        {
            if (string.IsNullOrWhiteSpace(cacheRoot) || !System.IO.Path.IsPathRooted(cacheRoot))
                throw new ArgumentException("Cache root must be absolute.", nameof(cacheRoot));
            _root = System.IO.Path.GetFullPath(cacheRoot).TrimEnd(System.IO.Path.DirectorySeparatorChar);
            if (_root.Length < System.IO.Path.GetPathRoot(cacheRoot)!.Length) _root = System.IO.Path.GetPathRoot(cacheRoot)!;
            ContentDeliveryFiles.RejectReparseAncestors(System.IO.Path.GetPathRoot(_root)!, _root);
            ContentLocalNtfs.Require(_root, "DIST cache requires local NTFS.");
        }

        public string RootPath => _root;

        // 同じ volume の directory の移動（installer の staging → final の公開と、削除の tombstone への移動）。
        // 開発の PC の監視 tool が一瞬 file を開くと rename が拒まれるので、一時的な失敗だけを ContentStagingMove の規則で移し直す。
        // test だけが差し替える（一時的な失敗を k 回返す移動を ContentStagingMove に渡して、再試行の経路を通す）。
        internal Action<string, string> MoveDirectory { get; set; } = ContentStagingMove.Move;

        /// <summary>
        /// 登録の前の検証: 期待の digest で全 hash を 1 回走らせ、検証済みの manifest を返す（判定は <see cref="ClassifyInstalledUnsafe"/> と同じ）。
        /// 同じ名前で digest の違う entry は <see cref="ContentDeliveryFailureCode.IntegrityMismatch"/>、別の版は
        /// <see cref="ContentDeliveryFailureCode.CompatibilityMismatch"/> で拒む。
        /// </summary>
        public ContentInstallResult ValidateInstalled(string revisionRoot, string digest, string contentSet, string revision, string target)
            => Execute(() => ValidateInstalledUnsafe(revisionRoot, digest, contentSet, revision, target));

        private ContentInstallResult ValidateInstalledUnsafe(string revisionRoot, string digest, string contentSet, string revision, string target)
        {
            var expectedRoot = RevisionRoot(contentSet, revision);
            if (!SamePath(expectedRoot, revisionRoot))
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InstallConflict, "Installed revision is outside this cache root.");
            if (!string.Equals(target, SupportedTarget, StringComparison.Ordinal))
                throw new ContentDeliveryException(ContentDeliveryFailureCode.IntegrityMismatch, "Installed receipt does not match the requested revision.");
            var judgement = ClassifyInstalledUnsafe(contentSet, revision, digest, verifyContent: true, takeReadLease: true);
            if (judgement.Verdict != ContentCacheVerdict.Valid)
                throw judgement.ToException(ContentDeliveryFailureCode.IntegrityMismatch);
            return new ContentInstallResult(expectedRoot, System.IO.Path.Combine(expectedRoot, "content"), judgement.Manifest!, true);
        }

        /// <summary>
        /// 取得の調停の到着点の観測: 1 つの entry を期待の digest で判定する（全 hash を含む。隔離はしない）。
        /// 観測と隔離の間に lock の無い窓があるので、隔離は installer が transaction の中で判定し直してから行う。
        /// </summary>
        internal ContentEntryJudgement JudgeInstalled(string contentSet, string revision, string digest)
            => Execute(() => ClassifyInstalledUnsafe(contentSet, revision, digest, verifyContent: true, takeReadLease: true));

        internal string RevisionRoot(string set, string revision)
        {
            if (!ContentManifestValidation.Segment(set) || !ContentManifestValidation.Segment(revision))
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Invalid cache identity segment.");
            return System.IO.Path.Combine(_root, "installed", set, revision);
        }

        internal IDisposable AcquireTransaction()
        {
            try
            {
                var directory = System.IO.Path.Combine(_root, "control");
                var path = System.IO.Path.Combine(directory, "transaction.lock");
                ContentDeliveryFiles.RejectReparseAncestors(System.IO.Path.GetPathRoot(_root)!, path);
                Directory.CreateDirectory(directory);
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException ex)
            {
                var code = (ex.HResult & 0xffff) is 32 or 33 ? ContentDeliveryFailureCode.Busy : ContentDeliveryFailureCode.LockUnavailable;
                throw new ContentDeliveryException(code, "Content cache lock is unavailable.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new ContentDeliveryException(ContentDeliveryFailureCode.LockUnavailable, "Content cache lock is unavailable.", ex);
            }
        }

        private T Execute<T>(Func<T> operation)
        {
            try { using (AcquireTransaction()) return operation(); }
            catch (ContentDeliveryException) { throw; }
            catch (ContentDirectoryException ex)
            {
                var busy = ex.Code is ContentDirectoryFailureCode.RevisionBusy or ContentDirectoryFailureCode.DeletionInProgress;
                throw new ContentDeliveryException(busy ? ContentDeliveryFailureCode.Busy : ContentDeliveryFailureCode.LockUnavailable,
                    "Revision lease is unavailable.", ex);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or OverflowException)
            {
                throw new ContentDeliveryException(ContentDeliveryFailureCode.IoFailure, "Content cache operation failed.", ex);
            }
        }

        // snapshot は観測値であり削除許可ではない。候補確定後にも receipt と gate を再確認する。
        // 壊れた entry・読めない部分木・reparse point があっても投げない（それぞれ一覧と UsageComplete で返す）。
        // 投げるのは cache の lock が取れない時だけ（transaction の間の他の取得は Busy で、取得の途中にも Busy になりうる）。
        public ContentCacheSnapshot Inspect() => Execute(InspectUnsafe);

        internal ContentCacheSnapshot InspectUnsafe()
        {
            var entries = new List<ContentCacheEntry>();
            var corrupt = new List<string>();
            var unverified = new List<string>();
            var foreign = new List<string>();
            long garbage = 0;
            var installed = System.IO.Path.Combine(_root, "installed");
            foreach (var setItem in ListOrReport(installed, unverified))
            {
                var set = System.IO.Path.GetFileName(setItem);
                if (!Directory.Exists(setItem) || !ContentManifestValidation.Segment(set))
                {
                    unverified.Add(setItem);
                    garbage = checked(garbage + Measure(setItem).Bytes);
                    continue;
                }
                foreach (var entryItem in ListOrReport(setItem, unverified))
                {
                    var name = System.IO.Path.GetFileName(entryItem);
                    if (!Directory.Exists(entryItem) || !ContentManifestValidation.Segment(name))
                    {
                        // 同定できない物（installed/<set> の直下の file、Segment を通らない名前）は消さずに残し、ごみとして数える。
                        unverified.Add(entryItem);
                        garbage = checked(garbage + Measure(entryItem).Bytes);
                        continue;
                    }
                    var judgement = ClassifyInstalledUnsafe(set, name, null, verifyContent: false, takeReadLease: false);
                    switch (judgement.Verdict)
                    {
                        case ContentCacheVerdict.Valid:
                            entries.Add(new ContentCacheEntry(entryItem, judgement.Receipt!, Measure(entryItem).Bytes));
                            break;
                        case ContentCacheVerdict.Confirmed:
                            corrupt.Add(System.IO.Path.Combine(entryItem, "receipt.json"));
                            garbage = checked(garbage + Measure(entryItem).Bytes);
                            break;
                        case ContentCacheVerdict.Foreign:
                            foreign.Add(entryItem);
                            break;
                        default:
                            unverified.Add(entryItem);
                            break;
                    }
                }
            }
            garbage = checked(garbage + Measure(System.IO.Path.Combine(_root, "staging")).Bytes
                + Measure(System.IO.Path.Combine(_root, "tombstone")).Bytes);
            foreach (var item in IndexGarbage())
                garbage = checked(garbage + Measure(item).Bytes);
            var usage = MeasureManagedUsage();
            return new ContentCacheSnapshot(entries, corrupt, unverified, foreign, usage.Bytes, garbage, usage.Complete, ReadLastSweep());
        }

        public void MarkKnownGood(ContentInstallResult result)
        {
            Execute(() =>
            {
                // 成功した load の判定自体は caller が所有する。ここでは他cacheの結果や
                // 検証後に削除・破損した結果を pin へ昇格させない。
                ValidateInstalledUnsafe(result.RevisionRoot, result.ManifestSha256, result.ContentSet, result.Revision, result.Target);
                var read = ReadPinFile();
                // 判定できない・別の版の記録は上書きしない（他の set の記録や別の版の記録を消さない）。確定した破損は保護の意思を表さないので置き換える。
                if (read.Verdict is ContentCacheVerdict.Undetermined or ContentCacheVerdict.Foreign)
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.InstallConflict,
                        "Known-good metadata cannot be read safely and is left unchanged.");
                var map = read.Verdict == ContentCacheVerdict.Valid ? read.Value! : new KnownGoodFile();
                var items = map.items.Where(x => x.contentSet != result.ContentSet).ToList();
                items.Add(new KnownGood { contentSet = result.ContentSet, revision = result.Revision, digest = result.ManifestSha256 });
                map.items = items.ToArray();
                ReplaceControlFile(ContentCacheDamage.KnownGoodName, map);
                return true;
            });
        }

        /// <summary>片付け（sweep の全ての段）の後に、予算に入るまで通常の追い出しを行う。<c>long.MaxValue</c> なら片付けだけ。</summary>
        public IReadOnlyList<ContentDeleteResult> Evict(long budgetBytes)
            => Execute<IReadOnlyList<ContentDeleteResult>>(() => MakeRoom(0, budgetBytes, null));

        // protectedRevisions は同じ contentSet の revision で、今回の対象と同じく追い出さない（単位の取得が、同じ組の先に入れた単位を守る）。
        // evict が偽なら何も追い出さない。reclaimFirst は同じ contentSet の revision で、追い出す時に今の規則の候補より先に回収する。
        // acquireOrder は同じ contentSet の revision の論理の取得順（先頭が最も早い）で、今の規則の候補のうち列の revision を列の順で最後に並べる
        // （ContentEvictionPolicy）。どれもこの 1 回の容量の確保にだけ効き、永続しない。
        internal void EnsureCapacityUnsafe(long requestedBytes, long budgetBytes, string requestedSet, string requestedRevision,
            IEnumerable<string>? protectedRevisions = null, bool evict = true, IEnumerable<string>? reclaimFirst = null,
            IEnumerable<string>? acquireOrder = null)
            => MakeRoom(requestedBytes, budgetBytes, requestedSet + "\n" + requestedRevision,
                (protectedRevisions ?? Array.Empty<string>()).Select(x => requestedSet + "\n" + x), evict,
                (reclaimFirst ?? Array.Empty<string>()).Select(x => requestedSet + "\n" + x),
                (acquireOrder ?? Array.Empty<string>()).Select(x => requestedSet + "\n" + x).ToArray());

        /// <param name="evict">
        /// installed を変えてよいか（HANDOFF S4-3c-2 の A1-4）。偽なら installed の content を 1 つも消さず（追い出しも、sweep の (3)(4)(5) もしない。
        /// <c>known-good.json</c> も読まない）、staging と tombstone の片付けだけを行い、予算に収まらなければ
        /// <see cref="ContentDeliveryFailureCode.BudgetUnsatisfied"/> を投げる。要求されていない先読みの取得が cache を減らさないため。
        /// </param>
        /// <param name="reclaimFirstKeys">
        /// 追い出す時に、今の規則（<see cref="ContentEvictionPolicy"/>）の候補より先に回収する key。pin・今回の対象・保護の key は守る。
        /// それでも足りない時だけ今の規則の候補へ進む。
        /// </param>
        /// <param name="acquireOrderKeys">今の規則の候補の順に渡す論理の取得順の key（<see cref="ContentEvictionPolicy.Select"/>）。既定は空。</param>
        private List<ContentDeleteResult> MakeRoom(long requestedBytes, long budgetBytes, string? requestedKey,
            IEnumerable<string>? protectedKeys = null, bool evict = true, IEnumerable<string>? reclaimFirstKeys = null,
            IReadOnlyList<string>? acquireOrderKeys = null)
        {
            if (requestedBytes < 0 || budgetBytes < 0)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.BudgetUnsatisfied, "Disk budget cannot be negative.");
            var results = new List<ContentDeleteResult>();
            try
            {
                SweepUnsafe(results, evict ? SweepStages.All : SweepStages.Leftovers);
                var pins = new HashSet<string>(StringComparer.Ordinal);
                // 保護の意思が読めない時（判定できない・別の版）は、その回の確保で正常な entry を 1 つも追い出さない（I8）。
                var protectAll = false;
                if (evict)
                {
                    var pinRead = ReadPinFile();
                    if (pinRead.Verdict == ContentCacheVerdict.Valid)
                        foreach (var item in pinRead.Value!.items) pins.Add(item.contentSet + "\n" + item.revision);
                    else protectAll = pinRead.Verdict != ContentCacheVerdict.Confirmed;
                }
                if (requestedKey != null) pins.Add(requestedKey);
                foreach (var key in protectedKeys ?? Array.Empty<string>()) pins.Add(key);
                var snapshot = InspectUnsafe();
                var usage = MeasureManagedUsage();
                // 新しい bytes の予約は、未知の量を 0 として行わない（I6）。片付けの段はもう走っている。
                if (!usage.Complete && requestedBytes > 0)
                    throw WithResults(new ContentDeliveryException(ContentDeliveryFailureCode.UsageUnknown,
                        "Part of the cache could not be measured, so new bytes are not reserved."), results);
                long required;
                try { required = checked(usage.Bytes + requestedBytes); }
                catch (OverflowException ex)
                {
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.BudgetUnsatisfied, "Cache byte total overflowed.", ex,
                        long.MaxValue, budgetBytes);
                }
                var first = new HashSet<string>(reclaimFirstKeys ?? Array.Empty<string>(), StringComparer.Ordinal);
                var candidates = !evict || protectAll || !usage.Complete ? Array.Empty<ContentCacheEntry>()
                    : snapshot.Entries.Where(x => first.Contains(x.ContentSet + "\n" + x.Revision) && !pins.Contains(x.ContentSet + "\n" + x.Revision))
                        .OrderBy(x => x.InstalledUtc).ThenBy(x => x.Revision, StringComparer.Ordinal)
                        .Concat(ContentEvictionPolicy.Select(snapshot.Entries, pins, required > budgetBytes ? required - budgetBytes : 0, acquireOrderKeys)
                            .Where(x => !first.Contains(x.ContentSet + "\n" + x.Revision)))
                        .ToArray();
                foreach (var entry in candidates)
                {
                    if (required <= budgetBytes) break;
                    results.Add(EvictEntry(entry));
                    // 物理削除が部分失敗した場合にも、tombstone の残量を含む実 bytes で再計算する。
                    usage = MeasureManagedUsage();
                    if (!usage.Complete) break;
                    required = checked(usage.Bytes + requestedBytes);
                }
                if (required > budgetBytes)
                    throw WithResults(new ContentDeliveryException(ContentDeliveryFailureCode.BudgetUnsatisfied,
                        "Protected, busy, or undeletable content prevents the requested budget.", requiredBytes: required, availableBytes: budgetBytes), results);
                return results;
            }
            finally { WriteLastSweep(results); }
        }

        private static ContentDeliveryException WithResults(ContentDeliveryException failure, List<ContentDeleteResult> results)
        {
            failure.Data["DeletionResults"] = results.ToArray();
            return failure;
        }

        // 通常の追い出しの 1 件。削除の lease の下で receipt が候補を選んだ時と同じことと、削除の前の安全の確認（reparse point を含まない、
        // root の包含、名前が Segment を通る）を確かめる。計測の walk が 0 と数えた link を削除の許可にしない。
        private ContentDeleteResult EvictEntry(ContentCacheEntry entry)
        {
            var relative = Relative(entry.RevisionRoot);
            if (!ContentRevisionGate.TryAcquireDelete(entry.Revision, entry.Target, System.IO.Path.Combine(entry.RevisionRoot, "content"),
                    out var lease, out var rejection))
                return Rejected(entry.Revision, rejection, ContentCacheArea.Installed, entry.ContentSet, relative);
            try
            {
                if (!SafeToDelete(entry.RevisionRoot, out var unsafeReason))
                    return new ContentDeleteResult(ContentDeleteStatus.Undetermined, entry.Revision, unsafeReason, ContentCacheArea.Installed, entry.ContentSet, relative);
                var receipt = ContentDeliveryFiles.ReadJson<ContentInstallReceipt>(System.IO.Path.Combine(entry.RevisionRoot, "receipt.json"));
                ValidateReceipt(receipt, entry.ContentSet, entry.Revision);
                if (receipt.target != entry.Target || receipt.manifestSha256 != entry.ManifestSha256)
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.InstallConflict, "Receipt changed after candidate selection.");
                DeleteEntry(entry.RevisionRoot, entry.ContentSet, entry.Revision, entry.ManifestSha256);
                var result = new ContentDeleteResult(ContentDeleteStatus.Deleted, entry.Revision, "Deleted.", ContentCacheArea.Installed, entry.ContentSet, relative);
                // 単位の revision の最後の単位なら、同じ transaction の中で索引の写しも消す。消せなかった写しは次の片付けの (4) が続ける
                // （写しは使用量に数え続けるので、次の確保の計算からは外れない）。
                try { RemoveRevisionIndexIfLastUnitUnsafe(entry.ContentSet, entry.Revision); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* (4) が回収する */ }
                return result;
            }
            catch (Exception ex)
            {
                return new ContentDeleteResult(ContentDeleteStatus.DeleteFailed, entry.Revision, ex.Message, ContentCacheArea.Installed, entry.ContentSet, relative);
            }
            finally { lease!.Dispose(); }
        }

        private static ContentDeleteResult Rejected(string key, ContentDirectoryFailureCode rejection, ContentCacheArea area, string contentSet, string path)
        {
            var status = rejection is ContentDirectoryFailureCode.RevisionBusy or ContentDirectoryFailureCode.DeletionInProgress
                or ContentDirectoryFailureCode.PathInUse ? ContentDeleteStatus.DeferredBusy : ContentDeleteStatus.DeleteFailed;
            return new ContentDeleteResult(status, key, rejection.ToString(), area, contentSet, path);
        }

        /// <summary>
        /// <c>known-good.json</c> の読み（HANDOFF S4-3c-2 の A1-8）。投げずに分類を返す: 無い・正しい → <see cref="ContentCacheVerdict.Valid"/>（無い時は空）、
        /// 中身の誤り → 確定した破損（保護の意思を表さない）、読めない → 判定できない、版 2 以上 → 別の版。
        /// 「無い」は親の列挙で確かめた時だけ（<see cref="ControlRecordPresence"/>）。読めない記録を空の保護として通常の追い出しへ渡さない（I8）。
        /// </summary>
        private (ContentCacheVerdict Verdict, KnownGoodFile? Value) ReadPinFile()
        {
            var directory = System.IO.Path.Combine(_root, "control");
            var path = System.IO.Path.Combine(directory, ContentCacheDamage.KnownGoodName);
            switch (ControlRecordPresence(directory, ContentCacheDamage.KnownGoodName))
            {
                case false: return (ContentCacheVerdict.Valid, new KnownGoodFile());
                case null: return (ContentCacheVerdict.Undetermined, null);
            }
            KnownGoodFile value;
            try { value = ContentDeliveryFiles.ReadJson<KnownGoodFile>(path); }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // 列挙の後、読みの間に消えたと列挙で確かめ直した時だけ記録なし。それ以外は分類のとおり（確定した破損は中身の誤り）。
                var vanished = false;
                var verdict = ContentCacheDamage.ClassifyFailure(ex,
                    () => vanished = ContentCacheDamage.AbsentByListing(directory, ContentCacheDamage.KnownGoodName));
                if (vanished) return (ContentCacheVerdict.Valid, new KnownGoodFile());
                return (verdict, null);
            }
            var sets = new HashSet<string>(StringComparer.Ordinal);
            var contentValid = value.items != null && value.items.All(item => item != null && ContentManifestValidation.Segment(item.contentSet)
                && ContentManifestValidation.Segment(item.revision) && ContentManifestValidation.Hash(item.digest) && sets.Add(item.contentSet));
            var classified = ContentCacheDamage.ClassifyRecord(value.version, contentValid);
            return (classified, classified == ContentCacheVerdict.Valid ? value : null);
        }

        /// <summary>
        /// <c>control/</c> の記録が在るか: 親の列挙に名前が在れば真、列挙に成功して名前が無ければ偽、列挙できなければ null（判定できない）。
        /// <see cref="File.Exists(string)"/> は使わない: 権限が足りない・属性が読めない時も偽を返すので、在るが読めない記録を「記録なし」と読む。
        /// </summary>
        private static bool? ControlRecordPresence(string directory, string name)
        {
            try { return !ContentCacheDamage.AbsentByListing(directory, name); }
            catch (Exception ex) when (ex is not OutOfMemoryException) { return null; }
        }

        // control/ の記録を一時 file から置き換える（途中で落ちた一時 file は sweep の (5) が消す）。
        private void ReplaceControlFile<T>(string name, T value)
        {
            var path = System.IO.Path.Combine(_root, "control", name);
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                ContentDeliveryFiles.WriteJson(temporary, value);
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        private static bool SamePath(string left, string right)
            => string.Equals(System.IO.Path.GetFullPath(left).TrimEnd(System.IO.Path.DirectorySeparatorChar),
                System.IO.Path.GetFullPath(right).TrimEnd(System.IO.Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);

        // receipt の値の判定は ContentCacheDamage の 1 か所に置き、ここは「正しい receipt でなければ投げる」だけにする。
        private static void ValidateReceipt(ContentInstallReceipt receipt, string set, string revision)
        {
            if (ContentCacheDamage.ClassifyReceipt(receipt, set, revision) != ContentCacheVerdict.Valid)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Installed receipt is semantically invalid.");
        }

        private string Relative(string path)
        {
            var full = System.IO.Path.GetFullPath(path);
            return full.StartsWith(_root + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                ? full.Substring(_root.Length + 1).Replace('\\', '/') : full;
        }

        [Serializable]
        private sealed class KnownGoodFile
        {
            public int version = 1;
            public KnownGood[] items = Array.Empty<KnownGood>();
        }

        [Serializable]
        private sealed class KnownGood
        {
            public string contentSet = "";
            public string revision = "";
            public string digest = "";
        }

        [Serializable]
        private sealed class Tombstone
        {
            public int version;
            public string cacheRoot = "";
            public string revisionRoot = "";
            public string contentPath = "";
            public string contentSet = "";
            public string revision = "";
            public string target = "";
            // 隔離した entry の digest は分からないことがある（壊れた receipt）。空を許し、片付けの所有の確認には使わない。
            public string digest = "";
        }
    }
}
