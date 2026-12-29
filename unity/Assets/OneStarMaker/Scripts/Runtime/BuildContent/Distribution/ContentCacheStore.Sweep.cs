#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>隔離の削除の許可（lease の下でやり直す内容）。</summary>
    internal enum ContentQuarantineMode
    {
        /// <summary>sweep の (3): 構造の判定（receipt の構文と置き場）をやり直し、まだ確定した破損の時だけ消す。</summary>
        Structural,
        /// <summary><c>Verify</c> と取得の修理: 全 hash を含む判定をやり直し、まだ確定した破損の時だけ消す。</summary>
        Verified,
        /// <summary><c>Clear</c>: 破損の判定はしない（lease、root の包含、reparse point、名前は確かめる）。</summary>
        Explicit,
    }

    /// <summary>1 つの installed の entry の判定の結果（<see cref="ContentCacheStore.ClassifyInstalledUnsafe"/>）。</summary>
    internal sealed class ContentEntryJudgement
    {
        internal ContentEntryJudgement(ContentCacheVerdict verdict, string reason, ContentInstallReceipt? receipt = null,
            ValidatedContentManifest? manifest = null, Exception? failure = null)
        {
            Verdict = verdict;
            Reason = reason;
            Receipt = receipt;
            Manifest = manifest;
            Failure = failure;
        }
        internal ContentCacheVerdict Verdict { get; }
        internal string Reason { get; }
        /// <summary>receipt の構造が読めた時の receipt（衝突の時は entry 自身の digest を示す）。</summary>
        internal ContentInstallReceipt? Receipt { get; }
        /// <summary>全 hash まで通った時（<see cref="ContentCacheVerdict.Valid"/> で content を検証した時）の manifest。</summary>
        internal ValidatedContentManifest? Manifest { get; }
        internal Exception? Failure { get; }

        /// <summary>判定を呼び手の失敗にする。元の失敗が <see cref="ContentDeliveryException"/> なら code を保つ。</summary>
        internal ContentDeliveryException ToException(ContentDeliveryFailureCode collisionCode)
        {
            if (Verdict == ContentCacheVerdict.IdentityCollision) return new ContentDeliveryException(collisionCode, Reason);
            // 列挙で不在を確かめた receipt・manifest（I/O の失敗として読んだ物）は、破損として返す。
            if (Failure is ContentDeliveryException delivery)
                return new ContentDeliveryException(Verdict == ContentCacheVerdict.Confirmed && delivery.Code == ContentDeliveryFailureCode.IoFailure
                    ? ContentDeliveryFailureCode.InvalidManifest : delivery.Code, Reason, delivery);
            var code = Verdict switch
            {
                ContentCacheVerdict.Foreign => ContentDeliveryFailureCode.CompatibilityMismatch,
                ContentCacheVerdict.Confirmed => ContentDeliveryFailureCode.InvalidManifest,
                _ => ContentDeliveryFailureCode.IoFailure,
            };
            return new ContentDeliveryException(code, Reason, Failure);
        }
    }

    // 自動の片付け: sweep の段、1 つの entry の判定と隔離、計測、最後の片付けの記録（HANDOFF S4-3c-2 の §2.1・A1-3・A1-5・A1-9・A1-11）。
    // 変更理由は「自動で何を片付けてよいか・どう片付けるか」で、容量の確保の規則（ContentCacheStore.cs）と明示の操作
    // （ContentCacheStore.Maintenance.cs）とは別に変わる。全 hash を含む隔離（QuarantineVerified）を除き、全ての関数は transaction の中で呼ぶ。
    public sealed partial class ContentCacheStore
    {
        [Flags]
        private enum SweepStages
        {
            Staging = 1, Tombstones = 2, Installed = 4, Indexes = 8, Control = 16,
            /// <summary>先読みの確保: installed を変えない段だけ。</summary>
            Leftovers = Staging | Tombstones,
            All = Staging | Tombstones | Installed | Indexes | Control,
        }

        /// <summary>test だけが使う通知: 隔離の削除の lease を取った直後に、entry の path で呼ぶ（lease の下の判定のやり直しを試す）。</summary>
        internal Action<string>? QuarantineLeaseAcquired { get; set; }

        // sweep: 冪等な片付け。1 つの段の失敗は後の段を止めず、消せなかった物は結果に残して次の sweep が続ける。file を hash しない。
        private void SweepUnsafe(List<ContentDeleteResult> results, SweepStages stages)
        {
            if ((stages & SweepStages.Staging) != 0) Stage(results, ContentCacheArea.Staging, () => SweepStaging(results));
            if ((stages & SweepStages.Tombstones) != 0) Stage(results, ContentCacheArea.Tombstone, () => SweepTombstones(results));
            if ((stages & SweepStages.Installed) != 0) Stage(results, ContentCacheArea.Installed, () => SweepInstalled(results));
            if ((stages & SweepStages.Indexes) != 0) Stage(results, ContentCacheArea.Index, () => SweepIndexes(results));
            if ((stages & SweepStages.Control) != 0) Stage(results, ContentCacheArea.Control, () => SweepControl(results));
        }

        private static void Stage(List<ContentDeleteResult> results, ContentCacheArea area, Action stage)
        {
            try { stage(); }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                results.Add(new ContentDeleteResult(ContentDeleteStatus.DeleteFailed, area.ToString(), "Sweep stage failed: " + ex.Message, area,
                    string.Empty, string.Empty));
            }
        }

        // (1) staging は guid ごとに予約の生存で分ける（HANDOFF CONTENT_CACHE_LOCK の §2.1 の表と A1-8）。install は lock の外で staging に書くので、
        // 生きている・判定できない予約の物（staging・記録・生存の file）は記録の有無・状態に依らず残し、DeferredBusy・Undetermined に載せる。
        // 死んでいると確定した guid の物と、生存の file の無い guid の物と、guid でない物は、印（staging-owner.json）に依らず消す。
        // 予約と staging の対応は guid の名前だけで取り、絶対 path を比べない（path の別名で開いた store も生きている staging を消さない）。
        private void SweepStaging(List<ContentDeleteResult> results)
        {
            var staging = Path.Combine(_root, "staging");
            ContentDeliveryFiles.RejectReparseAncestors(Path.GetPathRoot(_root)!, staging);
            var census = ContentStagingReservation.Census(staging);
            foreach (var item in census.Others)
                results.Add(DeleteLeftover(item, ContentCacheArea.Staging, Path.GetFileName(item), string.Empty, null));
            foreach (var group in census.Groups)
            {
                var set = group.Record?.contentSet ?? string.Empty;
                if (group.Kept)
                {
                    results.Add(StagingKept(group));
                    continue;
                }
                // 死んだ予約: staging → 記録の一時 file → 記録 → 生存の file の残り（持ち主が落ちれば DeleteOnClose で普通は無い）。
                foreach (var item in new[] { group.DirectoryPath }.Concat(group.TemporaryPaths).Concat(new[] { group.RecordPath, group.LockPath }))
                    if (item != null) results.Add(DeleteLeftover(item, ContentCacheArea.Staging, group.Guid, set, null));
            }
        }

        private ContentDeleteResult StagingKept(ContentStagingGroup group)
            => new(group.Liveness == ContentReservationLiveness.Live ? ContentDeleteStatus.DeferredBusy : ContentDeleteStatus.Undetermined,
                group.Guid, group.Liveness == ContentReservationLiveness.Live
                    ? "A live install owns this reservation (" + group.RecordState + " record)."
                    : "The liveness of this reservation cannot be judged; it is kept.",
                ContentCacheArea.Staging, group.Record?.contentSet ?? "",
                Relative(group.DirectoryPath ?? group.LockPath ?? group.RecordPath ?? group.TemporaryPaths[0]));

        // (2) 印の読める tombstone は元の path の削除の lease を取ってから消す（元の identity を取り直して登録中なら待つ）。
        // 印の読めない tombstone は lease 無しで消す（tombstone の path は登録できないので、登録・読みの lease の対象にならない）。
        private void SweepTombstones(List<ContentDeleteResult> results)
        {
            foreach (var item in ListOrThrow(Path.Combine(_root, "tombstone")))
                results.Add(SweepTombstoneItem(item));
        }

        private ContentDeleteResult SweepTombstoneItem(string item, Func<bool>? checkGeneration = null, Action<string>? beforeChange = null)
        {
            var marker = Directory.Exists(item) ? ReadTombstoneMarker(item) : null;
            ContentDeletionLease? lease = null;
            if (marker != null && !ContentRevisionGate.TryAcquireDelete(marker.revision, marker.target, marker.contentPath, out lease, out var rejection))
                return Rejected(marker.revision, rejection, ContentCacheArea.Tombstone, marker.contentSet, Relative(item));

            using (lease)
            {
                var key = marker?.revision ?? Path.GetFileName(item);
                var set = marker?.contentSet ?? "";
                if (checkGeneration != null && !checkGeneration())
                    return new ContentDeleteResult(ContentDeleteStatus.Undetermined, key, "The tombstone changed after enumeration.",
                        ContentCacheArea.Tombstone, set, Relative(item));
                return DeleteLeftover(item, ContentCacheArea.Tombstone, key, set, marker == null ? null : DeleteTombstone, beforeChange);
            }
        }

        private Tombstone? ReadTombstoneMarker(string directory)
        {
            try
            {
                var marker = ContentDeliveryFiles.ReadJson<Tombstone>(Path.Combine(directory, "marker.json"));
                var original = RevisionRoot(marker.contentSet, marker.revision);
                return marker.version == 1 && SamePath(marker.cacheRoot, _root) && SamePath(marker.revisionRoot, original)
                       && SamePath(marker.contentPath, Path.Combine(original, "content")) && marker.target == SupportedTarget
                    ? marker : null;
            }
            catch (Exception ex) when (ex is ContentDeliveryException or IOException or UnauthorizedAccessException or ArgumentException) { return null; }
        }

        // staging・tombstone・写しの物理の削除。削除の前の安全の確認（reparse point を含まない、root の包含）が成り立たなければ消さない。
        private ContentDeleteResult DeleteLeftover(string item, ContentCacheArea area, string key, string contentSet,
            Action<string>? deleteDirectory, Action<string>? beforeChange = null)
        {
            var relative = Relative(item);
            try
            {
                if (!SafeToDelete(item, out var reason))
                    return new ContentDeleteResult(ContentDeleteStatus.Undetermined, key, reason, area, contentSet, relative);
                var directory = Directory.Exists(item);
                beforeChange?.Invoke(item);
                if (directory)
                {
                    if (deleteDirectory != null) deleteDirectory(item);
                    else Directory.Delete(item, true);
                }
                else File.Delete(item);
                ContentCacheLog.Add(relative, area + " cleanup", renamed: false, removed: true);
                return new ContentDeleteResult(ContentDeleteStatus.Deleted, key, area + " cleanup completed.", area, contentSet, relative);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ContentDeliveryException)
            {
                return new ContentDeleteResult(ContentDeleteStatus.DeleteFailed, key, ex.Message, area, contentSet, relative);
            }
        }

        // (3) installed の下で構造の判定（receipt の構文と置き場。hash しない）が確定した破損の entry を、削除の lease が取れた時だけ隔離する。
        // receipt の digest を期待の値と比べない（期待の値を持たないので、衝突と破損を取り違えない）。
        private void SweepInstalled(List<ContentDeleteResult> results)
        {
            foreach (var setItem in ListOrThrow(Path.Combine(_root, "installed")))
            {
                var set = Path.GetFileName(setItem);
                if (!Directory.Exists(setItem) || !ContentManifestValidation.Segment(set)) continue;
                foreach (var entryItem in ListOrThrow(setItem))
                {
                    var name = Path.GetFileName(entryItem);
                    if (!Directory.Exists(entryItem) || !ContentManifestValidation.Segment(name)) continue;
                    var judgement = ClassifyInstalledUnsafe(set, name, null, verifyContent: false, takeReadLease: false);
                    if (judgement.Verdict == ContentCacheVerdict.Confirmed)
                        results.Add(QuarantineUnsafe(set, name, ContentQuarantineMode.Structural, null));
                }
            }
        }

        // (4) indexes の下の一時 file と、installed の単位が 0 の revision の写し（索引の写しと単位の記録の写し）。
        private void SweepIndexes(List<ContentDeleteResult> results)
        {
            foreach (var item in IndexGarbage())
                results.Add(DeleteLeftover(item, ContentCacheArea.Index, Path.GetFileName(item), Path.GetFileName(Path.GetDirectoryName(item)) ?? string.Empty, null));
        }

        private List<string> IndexGarbage()
        {
            var garbage = new List<string>();
            var indexes = Path.Combine(_root, "indexes");
            if (!Directory.Exists(indexes)) return garbage;
            foreach (var setItem in SafeList(indexes) ?? Array.Empty<string>())
            {
                var set = Path.GetFileName(setItem);
                if (!Directory.Exists(setItem)) continue;
                foreach (var item in SafeList(setItem) ?? Array.Empty<string>())
                {
                    var name = Path.GetFileName(item);
                    if (name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) { garbage.Add(item); continue; }
                    var directory = Directory.Exists(item);
                    var suffix = directory ? ".units" : ".json";
                    if (!name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) continue;
                    var revision = name.Substring(0, name.Length - suffix.Length);
                    if (!ContentManifestValidation.Segment(set) || !ContentManifestValidation.Segment(revision)) continue;
                    bool orphan;
                    try { orphan = !InstalledUnitsUnsafe(set, revision).Any(); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ContentDeliveryException) { continue; }
                    if (orphan) garbage.Add(item);
                    else if (directory)
                        garbage.AddRange((SafeList(item) ?? Array.Empty<string>()).Where(x => x.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)));
                }
            }
            return garbage;
        }

        // (5) control の下の確定した破損の記録、一時 file、この版が退役させた名前。判定できない・別の版の記録と、この版が知らない file は消さない。
        private void SweepControl(List<ContentDeleteResult> results)
        {
            var directory = Path.Combine(_root, "control");
            if (!Directory.Exists(directory)) return;
            foreach (var item in ListOrThrow(directory))
                if (CanSweepControl(item)) results.Add(DeleteLeftover(item, ContentCacheArea.Control, Path.GetFileName(item), string.Empty, null));
        }

        private bool CanSweepControl(string item)
        {
            if (Directory.Exists(item)) return false;
            return ContentCacheDamage.ClassifyControlName(Path.GetFileName(item)) switch
            {
                ContentControlFile.Temporary => true,
                // known-good.json は製品の書き手を持たず、この版で退役した。
                ContentControlFile.Retired => true,
                ContentControlFile.Roots => ReadRootsFile().Verdict == ContentCacheVerdict.Confirmed,
                ContentControlFile.Usage => ReadUsageFile().Verdict == ContentCacheVerdict.Confirmed,
                ContentControlFile.Budget => ReadBudgetFile().Verdict == ContentCacheVerdict.Confirmed,
                ContentControlFile.LastSweep => ReadLastSweepFile().Verdict == ContentCacheVerdict.Confirmed,
                _ => false,
            };
        }

        /// <summary>
        /// 1 つの installed の entry を判定する（HANDOFF S4-3c-2 の A1-3）。判定の順は「receipt の構文と置き場 → receipt の digest と
        /// <c>transport.json</c> の自己一致 → 期待の digest との比較 → 木と manifest」で固定する。<paramref name="verifyContent"/> が偽なら
        /// 1 段目だけ（構造の判定。<see cref="ContentCacheVerdict.Valid"/> は「構造が読めた」の意味で、正常と確かめた物ではない）。
        /// 投げない。<paramref name="revision"/> は directory の名前。どの段の例外も型で選ばずに捕まえて <see cref="ContentCacheDamage.ClassifyFailure"/> に渡す
        /// （表に無い型の例外は判定できないになり、この entry の判定に留まる。1 つの entry の想定外の失敗で cache 全体の操作を止めない）。
        /// </summary>
        internal ContentEntryJudgement ClassifyInstalledUnsafe(string set, string revision, string? expectedDigest, bool verifyContent, bool takeReadLease)
        {
            if (!ContentManifestValidation.Segment(set) || !ContentManifestValidation.Segment(revision))
                return new ContentEntryJudgement(ContentCacheVerdict.Undetermined, "The entry name cannot be identified.");
            var root = Path.Combine(_root, "installed", set, revision);
            try { ContentDeliveryFiles.RejectReparseAncestors(Path.GetPathRoot(_root)!, root); }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            { return new ContentEntryJudgement(ContentCacheVerdict.Undetermined, ex.Message, failure: ex); }

            ContentInstallReceipt receipt;
            try { receipt = ContentDeliveryFiles.ReadJson<ContentInstallReceipt>(Path.Combine(root, "receipt.json")); }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                var verdict = ContentCacheDamage.ClassifyFailure(ex, () => ContentCacheDamage.AbsentByListing(root, "receipt.json"));
                return new ContentEntryJudgement(verdict, "The installed " + revision + " has an unreadable or corrupt receipt: " + ex.Message, failure: ex);
            }
            var receiptVerdict = ContentCacheDamage.ClassifyReceipt(receipt, set, revision);
            if (receiptVerdict != ContentCacheVerdict.Valid)
                return new ContentEntryJudgement(receiptVerdict, receiptVerdict == ContentCacheVerdict.Foreign
                    ? "The installed " + revision + " has a receipt from another version of the cache."
                    : "The installed " + revision + " has a receipt that does not match its place.");
            if (!verifyContent) return new ContentEntryJudgement(ContentCacheVerdict.Valid, "The receipt is readable.", receipt);

            string transportDigest;
            try
            {
                var transport = Path.Combine(root, "transport.json");
                ContentDeliveryFiles.RejectReparseAncestors(Path.GetPathRoot(_root)!, transport);
                transportDigest = ContentDeliveryFiles.Sha256(File.ReadAllBytes(transport));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                var verdict = ContentCacheDamage.ClassifyFailure(ex, () => ContentCacheDamage.AbsentByListing(root, "transport.json"));
                return new ContentEntryJudgement(verdict, "The installed " + revision + " has an unreadable transport manifest: " + ex.Message, receipt, failure: ex);
            }
            var digestVerdict = ContentCacheDamage.ClassifyDigests(receipt.manifestSha256, transportDigest, expectedDigest);
            if (digestVerdict == ContentCacheVerdict.IdentityCollision)
                return new ContentEntryJudgement(digestVerdict, "The installed " + revision + " has digest " + receipt.manifestSha256
                    + ", not the target " + expectedDigest + ".", receipt);
            if (digestVerdict != ContentCacheVerdict.Valid)
                return new ContentEntryJudgement(digestVerdict, "The installed " + revision + " has a transport manifest that differs from its receipt.", receipt);

            try
            {
                var verified = InstalledRevisionVerifier.VerifyWithManifest(root, receipt.manifestSha256, set, revision, SupportedTarget, takeReadLease);
                return new ContentEntryJudgement(ContentCacheVerdict.Valid, "The installed " + revision + " was verified.", receipt, verified.Manifest);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                var verdict = ContentCacheDamage.ClassifyFailure(ex);
                return new ContentEntryJudgement(verdict, "The installed " + revision + " failed verification: " + ex.Message, receipt, failure: ex);
            }
        }

        /// <summary>
        /// 1 つの entry を隔離する（削除の lease → lease の下で判定のやり直し → tombstone へ rename → 物理の削除）。
        /// lease の identity は receipt に依らず置き場の path から作る（壊れた receipt の自己申告で別の identity の lease を取らない）。
        /// 呼び手は同じ process の読みの lease を、これを呼ぶ前に返しておく（読みの台帳が自分の削除を拒むため）。
        /// installed の path が空いたが tombstone が残った時は <see cref="ContentDeleteStatus.DeleteFailed"/>（残りは次の sweep の (2) が消す）。
        /// </summary>
        internal ContentDeleteResult QuarantineUnsafe(string set, string revision, ContentQuarantineMode mode, string? expectedDigest,
            Func<bool>? checkGeneration = null)
        {
            var root = Path.Combine(_root, "installed", set, revision);
            var relative = Relative(root);
            if (!ContentManifestValidation.Segment(set) || !ContentManifestValidation.Segment(revision))
                return new ContentDeleteResult(ContentDeleteStatus.Undetermined, revision, "The entry name cannot be identified.", ContentCacheArea.Installed, set, relative);
            if (!ContentRevisionGate.TryAcquireDelete(revision, SupportedTarget, Path.Combine(root, "content"), out var lease, out var rejection))
                return Rejected(revision, rejection, ContentCacheArea.Installed, set, relative);
            try
            {
                QuarantineLeaseAcquired?.Invoke(root);
                if (mode == ContentQuarantineMode.Verified)
                    throw new InvalidOperationException("The verified quarantine hashes outside the cache lock; use QuarantineVerified.");
                string digest = string.Empty;
                var auditReason = "Explicit clear under the deletion lease.";
                if (mode != ContentQuarantineMode.Explicit)
                {
                    // 古い判定の結果や reason の文字列を削除の許可にしない。lease の下でやり直した判定（構造だけ。hash しない）が確定した破損の時だけ消す。
                    var again = ClassifyInstalledUnsafe(set, revision, expectedDigest, verifyContent: false, takeReadLease: false);
                    if (again.Verdict != ContentCacheVerdict.Confirmed) return NotQuarantined(set, revision, again, relative);
                    digest = again.Receipt?.manifestSha256 ?? string.Empty;
                    auditReason = again.Reason;
                }
                return QuarantineHeldUnsafe(set, revision, digest, mode == ContentQuarantineMode.Explicit ? "Cleared." : "Quarantined.",
                    checkGeneration: checkGeneration, auditReason: auditReason);
            }
            finally { lease!.Dispose(); }
        }

        private ContentDeleteResult NotQuarantined(string set, string revision, ContentEntryJudgement again, string relative)
            => new(again.Verdict == ContentCacheVerdict.Foreign ? ContentDeleteStatus.Foreign : ContentDeleteStatus.Undetermined,
                revision, "Not quarantined; the judgement under the deletion lease is " + again.Verdict + ": " + again.Reason,
                ContentCacheArea.Installed, set, relative);

        /// <summary>test だけが使う通知: 隔離の区間（tombstone への rename・利用の行の削除・物理の削除）の中で、区間の番号で呼ぶ。</summary>
        internal Action<long>? QuarantineSectionEntered { get; set; }

        /// <summary>
        /// test だけが使う通知: 隔離の区間の中で、tombstone への rename・物理の削除・利用の行の削除を終えた後（区間を出る前）に、区間の番号で呼ぶ。
        /// <see cref="QuarantineSectionEntered"/> と同じ区間の番号で呼ばれ、その間に区間が増えないことで、3 つの操作が 1 つの区間に在ることを test が見る。
        /// </summary>
        internal Action<long>? QuarantineSectionLeaving { get; set; }

        /// <summary>
        /// 隔離の区間の中身（呼び手が削除の lease と transaction を持つ）: 削除の前の安全の確認、tombstone への rename、利用の行の削除、物理の削除を
        /// 1 つの区間で行う（区間の長さは 1 つの entry の物理の削除の長さ）。投げない。
        /// </summary>
        internal ContentDeleteResult QuarantineHeldUnsafe(string set, string revision, string digest, string deletedReason, long section = 0,
            Func<bool>? checkGeneration = null, string? auditReason = null)
        {
            var root = Path.Combine(_root, "installed", set, revision);
            var relative = Relative(root);
            var renamed = false;
            try
            {
                QuarantineSectionEntered?.Invoke(section);
                if (!SafeToDelete(root, out var unsafeReason))
                    return new ContentDeleteResult(ContentDeleteStatus.Undetermined, revision, unsafeReason, ContentCacheArea.Installed, set, relative);
                if (checkGeneration != null && !checkGeneration())
                    return new ContentDeleteResult(ContentDeleteStatus.Undetermined, revision, "The entry changed after enumeration.",
                        ContentCacheArea.Installed, set, relative);
                DeleteEntry(root, set, revision, digest, auditReason ?? deletedReason, out renamed);
                // 隔離・明示の削除も、同じ transaction で利用の行を消す（取り直した entry に古い分類を渡さない）。
                ForgetUsageRowUnsafe(set, revision);
                QuarantineSectionLeaving?.Invoke(section);
                return new ContentDeleteResult(ContentDeleteStatus.Deleted, revision, deletedReason, ContentCacheArea.Installed, set, relative);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ContentDeliveryException or ArgumentException)
            {
                return new ContentDeleteResult(ContentDeleteStatus.DeleteFailed, revision,
                    (renamed ? "The entry was moved to a tombstone that could not be removed: " : "") + ex.Message, ContentCacheArea.Installed, set, relative);
            }
        }

        /// <summary>
        /// 全 hash を含む隔離（<see cref="Verify"/>）: 削除の lease を取り（待たない。拒まれたら <see cref="ContentDeleteStatus.DeferredBusy"/>）、
        /// lease の中・cache の lock の外で判定をやり直し、確定した破損の時だけ 1 つの短い区間で隔離する。呼び手は lock を持たない。
        /// </summary>
        internal ContentDeleteResult QuarantineVerified(string set, string revision, string? expectedDigest,
            Func<bool>? sameGeneration = null, Func<bool>? checkGeneration = null, CancellationToken token = default)
        {
            using var events = ContentCacheLog.Begin("Verify");
            var root = Path.Combine(_root, "installed", set, revision);
            var relative = Relative(root);
            if (!ContentManifestValidation.Segment(set) || !ContentManifestValidation.Segment(revision))
                return new ContentDeleteResult(ContentDeleteStatus.Undetermined, revision, "The entry name cannot be identified.", ContentCacheArea.Installed, set, relative);
            if (!ContentRevisionGate.TryAcquireDelete(revision, SupportedTarget, Path.Combine(root, "content"), out var lease, out var rejection))
                return Rejected(revision, rejection, ContentCacheArea.Installed, set, relative);
            try
            {
                QuarantineLeaseAcquired?.Invoke(root);
                if (sameGeneration != null && !sameGeneration())
                    return new ContentDeleteResult(ContentDeleteStatus.Undetermined, revision, "The entry changed after the read lease was released.",
                        ContentCacheArea.Installed, set, relative);
                token.ThrowIfCancellationRequested();
                var again = ClassifyInstalledUnsafe(set, revision, expectedDigest, verifyContent: true, takeReadLease: false);
                if (again.Verdict != ContentCacheVerdict.Confirmed) return NotQuarantined(set, revision, again, relative);
                var digest = again.Receipt?.manifestSha256 ?? string.Empty;
                try { return Execute(section => QuarantineHeldUnsafe(set, revision, digest, "Quarantined.", section, checkGeneration, again.Reason), token); }
                catch (ContentDeliveryException ex) when (checkGeneration == null)
                {
                    return new ContentDeleteResult(ex.Code == ContentDeliveryFailureCode.Busy ? ContentDeleteStatus.DeferredBusy : ContentDeleteStatus.DeleteFailed,
                        revision, ex.Message, ContentCacheArea.Installed, set, relative);
                }
            }
            finally { lease!.Dispose(); }
        }

        // tombstone へ rename してから物理に消す。rename は 1 点なので、途中で落ちても installed には完成した entry か無いかのどちらかが残る。
        // Verification can stop after rename and inject a physical failure without changing the recovery path.
        internal Action<string>? BeforePhysicalRemoval { get; set; }

        private void DeleteEntry(string root, string set, string revision, string digest, string reason, out bool renamed)
        {
            renamed = false;
            var tombRoot = Path.Combine(_root, "tombstone", Guid.NewGuid().ToString("N"));
            // 移し先の置き場（tombstone/）そのものが junction なら、installed の entry を cache の外へ移してしまう（source の側の SafeToDelete は移し先を見ない）。
            RequireWritablePlace(tombRoot);
            Directory.CreateDirectory(tombRoot);
            var marker = new Tombstone
            {
                version = 1, cacheRoot = _root, revisionRoot = root, contentPath = Path.Combine(root, "content"),
                contentSet = set, revision = revision, target = SupportedTarget, digest = digest,
            };
            ContentDeliveryFiles.WriteJson(Path.Combine(tombRoot, "marker.json"), marker);
            MoveDirectory(root, Path.Combine(tombRoot, "revision"));
            renamed = true;
            var removed = false;
            try
            {
                BeforePhysicalRemoval?.Invoke(tombRoot);
                DeleteTombstone(tombRoot);
                removed = true;
            }
            finally { ContentCacheLog.Add(Relative(root), reason, renamed: true, removed); }
        }

        private static void DeleteTombstone(string directory)
        {
            // payload 削除に失敗しても marker を先に消さず、次回の所有確認を可能にする。
            var payload = Path.Combine(directory, "revision");
            if (Directory.Exists(payload)) Directory.Delete(payload, true);
            var marker = Path.Combine(directory, "marker.json");
            if (File.Exists(marker)) File.Delete(marker);
            Directory.Delete(directory, true);
        }

        /// <summary>
        /// 削除の前の安全の確認（計測の walk とは別の契約）: root の包含、祖先と木の全てに reparse point を含まないこと、木を列挙できること。
        /// 成り立たなければ消さない（計測で 0 と数えた link を削除の許可にしない）。
        /// </summary>
        private bool SafeToDelete(string path, out string reason)
        {
            reason = string.Empty;
            var full = Path.GetFullPath(path);
            if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                reason = "The path is outside the cache root.";
                return false;
            }
            try
            {
                ContentDeliveryFiles.RejectReparseAncestors(Path.GetPathRoot(_root)!, full);
                if (!Directory.Exists(full)) return true;
                var pending = new Stack<string>();
                pending.Push(full);
                while (pending.Count != 0)
                    foreach (var item in Directory.GetFileSystemEntries(pending.Pop()))
                    {
                        var attributes = File.GetAttributes(item);
                        if ((attributes & FileAttributes.ReparsePoint) != 0)
                        {
                            reason = "The entry contains a reparse point and is never deleted automatically.";
                            return false;
                        }
                        if ((attributes & FileAttributes.Directory) != 0) pending.Push(item);
                    }
                return true;
            }
            catch (Exception ex) when (ex is ContentDeliveryException or IOException or UnauthorizedAccessException)
            {
                reason = "The entry cannot be checked before deletion: " + ex.Message;
                return false;
            }
        }

        /// <summary>
        /// 書き込みの前の置き場の確認（計測の walk とは別の契約）: 書き先が cache root に含まれ、cache root から書き先までの祖先に reparse point が無いこと。
        /// 成り立たなければ投げる（何も作らない）。計測は置き場そのものの junction を 0 bytes と数えて先へ進むので、その link を書き込みの許可にしない。
        /// 呼び手は staging・final・tombstone の作成と rename の前に呼ぶ。
        /// </summary>
        internal void RequireWritablePlace(string path)
        {
            var full = Path.GetFullPath(path);
            if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InstallConflict, "The write target is outside the cache root.");
            ContentDeliveryFiles.RejectReparseAncestors(Path.GetPathRoot(_root)!, full);
        }

        private long MeasureManagedBytes() => MeasureManagedUsage().Bytes;

        private (long Bytes, bool Complete) MeasureManagedUsage() => MeasureManagedUsage(StagingCensusUnsafe());

        /// <summary>
        /// 使用量（HANDOFF CONTENT_CACHE_LOCK の A1-2 の会計）: installed・tombstone・indexes の物理の bytes + 死んだ予約と guid でない物の staging の
        /// 物理の bytes + 生きている予約の bytes。生きている予約と使用量の分からない予約の staging の directory は歩かず（lock の外で書かれている）、
        /// 予約の記録と生存の file は生死に依らず数えない。使用量の分からない予約が在れば Complete は偽（新しい予約は UsageUnknown）。
        /// </summary>
        private (long Bytes, bool Complete) MeasureManagedUsage(ContentStagingCensus? census)
        {
            long total = 0;
            var complete = true;
            foreach (var name in new[] { "installed", "tombstone", "indexes" })
            {
                var part = Measure(Path.Combine(_root, name));
                total = checked(total + part.Bytes);
                complete &= part.Complete;
            }
            var staging = MeasureStaging(census);
            return (checked(total + staging.Physical + staging.Reserved), complete && staging.Complete);
        }

        private (long Physical, long Reserved, bool Complete) MeasureStaging(ContentStagingCensus? census)
        {
            if (census == null) return (0, 0, false);
            long physical = 0;
            var complete = !census.UsageUnknown;
            foreach (var item in census.Others)
            {
                var part = Measure(item);
                physical = checked(physical + part.Bytes);
                complete &= part.Complete;
            }
            foreach (var group in census.Groups.Where(x => !x.Kept && x.DirectoryPath != null))
            {
                var part = Measure(group.DirectoryPath!);
                physical = checked(physical + part.Bytes);
                complete &= part.Complete;
            }
            return (physical, census.ReservedBytes, complete);
        }

        /// <summary>
        /// <c>staging/</c> の観測（lock の中で呼ぶ。投げない）。staging が無い・reparse point（その link 自身は 0 bytes と数える。計測と同じ）なら空、
        /// 列挙できなければ null（使用量を測れない）。
        /// </summary>
        internal ContentStagingCensus? StagingCensusUnsafe()
        {
            var staging = Path.Combine(_root, "staging");
            try
            {
                if (!Directory.Exists(staging)) return ConfirmedAbsent(staging) ? ContentStagingCensus.Empty : null;
                if ((File.GetAttributes(staging) & FileAttributes.ReparsePoint) != 0) return ContentStagingCensus.Empty;
                return ContentStagingReservation.Census(staging);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ContentDeliveryException) { return null; }
        }

        /// <summary>test だけが使う通知: <see cref="Measure"/> の 1 回ごとに、歩く前に呼ぶ（木を歩かない口が 0 回であることを数える）。</summary>
        internal static Action? MeasureObserved { get; set; }

        /// <summary>
        /// test だけが使う通知: <see cref="Measure"/> が 1 つの directory を列挙した後、列挙の値を使う前に、その directory の path で呼ぶ
        /// （列挙の後の変更が、その回の値に入らない境界を本物の file system で試す）。
        /// </summary>
        internal static Action<string>? MeasureListed { get; set; }

        /// <summary>
        /// 計測の walk（投げない）。物理に在る bytes を数え、reparse point は辿らずその link 自身を 0 と数える（先の bytes は置き場の外）。
        /// 列挙・属性・大きさの読みが失敗した部分木は数えずに <c>Complete</c> を偽にする（0 と数えたことにしない）。削除の許可は示さない。
        /// <para>
        /// 属性と大きさは列挙が item ごとに返す値（列挙の時点の写し）を使い、item ごとに OS へ問い直さない（問い直しが待ちのほぼ全てだった）。
        /// 列挙の後に消えた・伸びた file は、その回の値に列挙の時の大きさで入る。lock の外の製品の書き手は生きている予約の staging だけで、
        /// 計測はそこを歩かない（予約の bytes で数える）。それ以外の書き手は transaction の中で走り、この walk も同じ lock の中で走るので、
        /// 協調する書き手との間でこの差は生じない。
        /// </para>
        /// </summary>
        private static (long Bytes, bool Complete) Measure(string root)
        {
            MeasureObserved?.Invoke();
            long total = 0;
            var complete = true;
            try
            {
                if (File.Exists(root)) return (new FileInfo(root).Length, true);
                // Exists の偽は不在の根拠にしない（属性の読みが拒まれた在る置き場も偽になる）。親の列挙で無いと確かめた時だけ 0・完全。
                if (!Directory.Exists(root)) return (0, ConfirmedAbsent(root));
                if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0) return (0, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return (0, false); }
            // 再帰は自前の stack で行う（再帰の指定は junction の先へ進む）。
            var pending = new Stack<DirectoryInfo>();
            pending.Push(new DirectoryInfo(root));
            while (pending.Count != 0)
            {
                var directory = pending.Pop();
                FileSystemInfo[] items;
                try { items = directory.GetFileSystemInfos(); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { complete = false; continue; }
                MeasureListed?.Invoke(directory.FullName);
                foreach (var item in items)
                    try
                    {
                        var attributes = item.Attributes;
                        if ((attributes & FileAttributes.ReparsePoint) != 0) continue;
                        if ((attributes & FileAttributes.Directory) != 0) pending.Push((DirectoryInfo)item);
                        else total = checked(total + ((FileInfo)item).Length);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { complete = false; }
            }
            return (total, complete);
        }

        // 在否の確定（§2.1 の「無い」と同じ規則）: 親の列挙に名前が無い時だけ真。列挙できない・名前が在る時は偽（不明）。
        private static bool ConfirmedAbsent(string path)
        {
            try
            {
                var trimmed = path.TrimEnd(Path.DirectorySeparatorChar);
                var parent = Path.GetDirectoryName(trimmed);
                return parent != null && ContentCacheDamage.AbsentByListing(parent, Path.GetFileName(trimmed));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException) { return false; }
        }

        // 片付けの段の列挙。祖先に reparse point があれば投げる（その段は Stage が失敗として記録し、後の段へ進む）。
        private string[] ListOrThrow(string directory)
        {
            ContentDeliveryFiles.RejectReparseAncestors(Path.GetPathRoot(_root)!, directory);
            if (!Directory.Exists(directory)) return Array.Empty<string>();
            return Directory.GetFileSystemEntries(directory).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        // 観測の列挙。読めなければ path を判定できない物として記録し、空として続ける。
        private static string[] ListOrReport(string directory, List<string> unverified)
        {
            var items = SafeList(directory);
            if (items == null) unverified.Add(directory);
            return items ?? Array.Empty<string>();
        }

        private static string[]? SafeList(string directory)
        {
            try
            {
                if (!Directory.Exists(directory)) return Array.Empty<string>();
                if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0) return null;
                return Directory.GetFileSystemEntries(directory).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
        }

        private static string[] Directories(string root)
        {
            ContentDeliveryFiles.RejectReparseAncestors(Path.GetPathRoot(Path.GetFullPath(root))!, root);
            if (!Directory.Exists(root)) return Array.Empty<string>();
            var directories = Directory.GetDirectories(root);
            foreach (var directory in directories)
                ContentDeliveryFiles.RejectReparseAncestors(root, directory);
            return directories;
        }

        // ─── 最後の片付けの記録（control/last-sweep.json。失っても作り直せる写しで、書けなくても片付けと取得を失敗にしない） ───

        private void WriteLastSweep(IReadOnlyList<ContentDeleteResult> results)
        {
            try { WriteLastSweepUnsafe(results); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ContentDeliveryException) { /* 記録は写しで、失敗を取得へ伝えない */ }
        }

        private void WriteLastSweepUnsafe(IReadOnlyList<ContentDeleteResult> results)
            => ReplaceControlFile(ContentCacheDamage.LastSweepName, new SweepFile
            {
                version = 1,
                utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                results = results.Select(x => new SweepItem
                {
                    status = x.Status.ToString(), area = x.Area.ToString(), contentSet = x.ContentSet, key = x.Key, path = x.Path, reason = x.Reason,
                }).ToArray(),
            });

        private ContentCacheSweepRecord? ReadLastSweep()
        {
            var read = ReadLastSweepFile();
            return read.Verdict == ContentCacheVerdict.Valid ? read.Value : null;
        }

        private (ContentCacheVerdict Verdict, ContentCacheSweepRecord? Value) ReadLastSweepFile()
        {
            var read = ReadControlRecord<SweepFile>(ContentCacheDamage.LastSweepName, x => x.version, x => ToSweepRecord(x) != null);
            return (read.Verdict, read.Value == null ? null : ToSweepRecord(read.Value));
        }

        private static ContentCacheSweepRecord? ToSweepRecord(SweepFile file)
        {
            if (!DateTime.TryParse(file.utc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var utc) || file.results == null) return null;
            var results = new List<ContentDeleteResult>();
            foreach (var item in file.results)
            {
                if (item == null || !Enum.TryParse<ContentDeleteStatus>(item.status, out var status)
                    || !Enum.TryParse<ContentCacheArea>(item.area, out var area)) return null;
                results.Add(new ContentDeleteResult(status, item.key ?? "", item.reason ?? "", area, item.contentSet ?? "", item.path ?? ""));
            }
            return new ContentCacheSweepRecord(utc.ToUniversalTime(), results);
        }

        [Serializable]
        private sealed class SweepFile
        {
            public int version = 1;
            public string utc = "";
            public SweepItem[] results = Array.Empty<SweepItem>();
        }

        [Serializable]
        private sealed class SweepItem
        {
            public string status = "";
            public string area = "";
            public string contentSet = "";
            public string key = "";
            public string path = "";
            public string reason = "";
        }
    }
}
