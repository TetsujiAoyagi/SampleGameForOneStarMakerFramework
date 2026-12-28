#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    // 明示の操作（Clear・Verify）。根と保持を越えて消すのと全 hash は利用者の意思でだけ起きる（HANDOFF S4-3c-2 の UC2・UC3・A1-10）。
    // 変更理由は明示の操作の形（S5 の menu・取消・進捗）で、自動の片付け（ContentCacheStore.Sweep.cs）とは別に変わる。
    // どちらも transaction を entry ごとの短い区間で取る（HANDOFF CONTENT_CACHE_LOCK の A1-9）。全 hash は lock の外で読みの lease の中で行うので、
    // その間の観測と別の取得は lock を待って進む。
    public sealed partial class ContentCacheStore
    {
        /// <summary>
        /// test だけが使う通知: <see cref="Clear"/>・<see cref="Verify"/> が entry を 1 つ処理した後に、その path で、lock の外で呼ぶ
        /// （途中の取消を作る、途中で止めて他の操作が進むことを見る）。
        /// </summary>
        internal Action<string>? MaintenanceEntryProcessed { get; set; }

        // entry の一覧を 1 つの区間で読み、entry ごとに区間を取り、最後の片付けと記録を 1 つの区間で行う。取消は entry の間で見る（今までと同じ）。
        private IReadOnlyList<TResult> Maintain<TResult>(CancellationToken cancellationToken, List<ContentDeleteResult> deletions,
            Func<string, string, string, TResult> entry, Func<string, string, string, TResult> canceledEntry)
            => Normalize(() =>
            {
                var results = new List<TResult>();
                var finished = false;
                try
                {
                    var canceled = false;
                    foreach (var (set, name, path) in Execute(() => InstalledItems().ToArray()))
                    {
                        canceled |= cancellationToken.IsCancellationRequested;
                        if (canceled)
                        {
                            results.Add(canceledEntry(set, name, path));
                            continue;
                        }
                        results.Add(entry(set, name, path));
                        MaintenanceEntryProcessed?.Invoke(path);
                    }
                    // 取消の後は残りの置き場にも手を付けない（未着手の entry の写しを残す）。
                    Execute(() =>
                    {
                        if (!canceled && !cancellationToken.IsCancellationRequested)
                            SweepUnsafe(deletions, SweepStages.Staging | SweepStages.Tombstones | SweepStages.Indexes | SweepStages.Control);
                        WriteLastSweep(deletions);
                        return true;
                    });
                    finished = true;
                    return (IReadOnlyList<TResult>)results;
                }
                finally
                {
                    // 途中で投げた時も、そこまでの結果を最後の片付けの記録に残す（記録は写しで、書けなくても投げない）。
                    if (!finished)
                        try { Execute(() => { WriteLastSweep(deletions); return true; }); }
                        catch (ContentDeliveryException) { }
                }
            });

        /// <summary>
        /// 使用中の entry を除いて、installed（別の版の物を含む）・staging・tombstone・写しを全て消す。使用中の entry とその revision の写しは残し、
        /// <see cref="ContentDeleteStatus.DeferredBusy"/> を返す。名前が同定できない・reparse point を含む entry は消さずに
        /// <see cref="ContentDeleteStatus.Undetermined"/>。取消は entry の間で見て、手を付けていない entry は消さずに Undetermined で返す。
        /// </summary>
        public IReadOnlyList<ContentDeleteResult> Clear(CancellationToken cancellationToken)
        {
            // 結果の列は installed の entry の結果の後に片付けの結果が続く（今までと同じ並び）。片付けの記録も同じ列。
            var all = new List<ContentDeleteResult>();
            Maintain(cancellationToken, all, (set, name, path) =>
                {
                    var result = Execute(() => Directory.Exists(path) && ContentManifestValidation.Segment(set) && ContentManifestValidation.Segment(name)
                        ? QuarantineUnsafe(set, name, ContentQuarantineMode.Explicit, null)
                        : new ContentDeleteResult(ContentDeleteStatus.Undetermined, name, "The entry cannot be identified.",
                            ContentCacheArea.Installed, set, Relative(path)));
                    all.Add(result);
                    return result;
                },
                (set, name, path) =>
                {
                    var result = new ContentDeleteResult(ContentDeleteStatus.Undetermined, name, "Canceled before this entry.",
                        ContentCacheArea.Installed, set, Relative(path));
                    all.Add(result);
                    return result;
                });
            return all.ToArray();
        }

        /// <summary>
        /// 全ての installed の entry を、それ自身の receipt の digest で全 hash し、確定した破損を隔離する。entry ごとに
        /// <see cref="ContentVerifyStatus"/> を返す（<see cref="ContentVerifyStatus.Valid"/> は全 hash を通った物だけ）。取消は entry の間で見て、
        /// 手を付けていない entry は消さずに Undetermined で返す。取消の無い時は、最後に staging・tombstone・写し・control を片付ける。
        /// </summary>
        public IReadOnlyList<ContentVerifyResult> Verify(CancellationToken cancellationToken)
        {
            var deletions = new List<ContentDeleteResult>();
            return Maintain(cancellationToken, deletions, (set, name, path) => VerifyEntry(set, name, path, deletions),
                (set, name, path) => new ContentVerifyResult(set, name, Relative(path), ContentVerifyStatus.Undetermined, "Canceled before this entry."));
        }

        // 1 つの entry の検証（cache の lock の外）。全 hash は読みの lease の中で行い、確定した破損の時だけ削除の lease の中で判定をやり直して、
        // 1 つの短い区間で隔離する（修理の所有は作らない。削除の lease が拒まれたら待たずに DeferredBusy）。
        private ContentVerifyResult VerifyEntry(string set, string name, string path, List<ContentDeleteResult> deletions)
        {
            var relative = Relative(path);
            if (!Directory.Exists(path) || !ContentManifestValidation.Segment(set) || !ContentManifestValidation.Segment(name))
                return new ContentVerifyResult(set, name, relative, ContentVerifyStatus.Undetermined, "The entry cannot be identified.");
            var judgement = ClassifyInstalledUnsafe(set, name, null, verifyContent: true, takeReadLease: true);
            switch (judgement.Verdict)
            {
                case ContentCacheVerdict.Valid:
                    return new ContentVerifyResult(set, name, relative, ContentVerifyStatus.Valid, judgement.Reason);
                case ContentCacheVerdict.Foreign:
                    return new ContentVerifyResult(set, name, relative, ContentVerifyStatus.Foreign, judgement.Reason);
                case ContentCacheVerdict.Confirmed:
                    // 判定の読みの lease は ClassifyInstalledUnsafe が返している。隔離は削除の lease の下で全 hash の判定をやり直す。
                    var deleted = QuarantineVerified(set, name, null);
                    deletions.Add(deleted);
                    var status = deleted.Status switch
                    {
                        ContentDeleteStatus.Deleted => ContentVerifyStatus.Quarantined,
                        ContentDeleteStatus.DeferredBusy => ContentVerifyStatus.DeferredBusy,
                        ContentDeleteStatus.DeleteFailed => ContentVerifyStatus.DeleteFailed,
                        ContentDeleteStatus.Foreign => ContentVerifyStatus.Foreign,
                        _ => ContentVerifyStatus.Undetermined,
                    };
                    return new ContentVerifyResult(set, name, relative, status, judgement.Reason + " " + deleted.Reason);
                default:
                    return new ContentVerifyResult(set, name, relative, ContentVerifyStatus.Undetermined, judgement.Reason);
            }
        }

        public ContentCacheOperationResult ClearDetailed(CancellationToken cancellationToken = default)
            => RunDetailed(CacheCommand.Clear, 0, cancellationToken);

        public ContentCacheOperationResult VerifyDetailed(CancellationToken cancellationToken = default)
            => RunDetailed(CacheCommand.Verify, 0, cancellationToken);

        internal Action<string>? VerifyReadLeaseReleased { get; set; }

        private void RunDetailedMaintenance(CacheCommand command, CacheBatch batch, CancellationToken token)
        {
            foreach (var entry in batch.Entries)
            {
                token.ThrowIfCancellationRequested();
                if (command == CacheCommand.Clear)
                {
                    batch.Deletions.Add(Execute(() => entry.Stamp == null || !ValidName(entry) || !Directory.Exists(entry.Path)
                        ? EntryRefusal(entry, "The entry cannot be identified.")
                        : QuarantineUnsafe(entry.Set, entry.Name, ContentQuarantineMode.Explicit, null,
                            () => entry.CloseMatchingStamp(token)), token, "Clear"));
                }
                else batch.Verification.Add(VerifyDetailedEntry(entry, batch.Deletions, token));
                entry.Dispose();
                MaintenanceEntryProcessed?.Invoke(entry.Path);
            }
        }

        private ContentVerifyResult VerifyDetailedEntry(CapturedEntry entry, List<ContentDeleteResult> deletions, CancellationToken token)
        {
            var relative = Relative(entry.Path);
            ContentVerifyResult Result(ContentVerifyStatus status, string reason)
                => new(entry.Set, entry.Name, relative, status, reason);

            if (entry.Stamp == null || !ValidName(entry))
                return Result(ContentVerifyStatus.Undetermined, "The entry cannot be identified.");

            ContentEntryJudgement judgement;
            IDisposable read;
            try { read = ContentRevisionGate.AcquireRead(entry.Name, SupportedTarget, Path.Combine(entry.Path, "content")); }
            catch (ContentDirectoryException ex)
            {
                var denied = Rejected(entry.Name, ex.Code, ContentCacheArea.Installed, entry.Set, relative);
                return Result(denied.Status == ContentDeleteStatus.DeferredBusy
                    ? ContentVerifyStatus.DeferredBusy : ContentVerifyStatus.Undetermined, ex.Message);
            }
            using (read)
            {
                if (!entry.Stamp.Matches(entry.Path))
                    return Result(ContentVerifyStatus.Undetermined, "The entry changed after enumeration.");
                judgement = ClassifyInstalledUnsafe(entry.Set, entry.Name, null, verifyContent: true, takeReadLease: false);
            }

            if (judgement.Verdict != ContentCacheVerdict.Confirmed)
                return Result(judgement.Verdict switch
                {
                    ContentCacheVerdict.Valid => ContentVerifyStatus.Valid,
                    ContentCacheVerdict.Foreign => ContentVerifyStatus.Foreign,
                    _ => ContentVerifyStatus.Undetermined,
                }, judgement.Reason);

            VerifyReadLeaseReleased?.Invoke(entry.Path);
            token.ThrowIfCancellationRequested();
            var deleted = QuarantineVerified(entry.Set, entry.Name, null, () => entry.Stamp.Matches(entry.Path),
                () => entry.CloseMatchingStamp(token), token);
            deletions.Add(deleted);
            return Result(deleted.Status switch
            {
                ContentDeleteStatus.Deleted => ContentVerifyStatus.Quarantined,
                ContentDeleteStatus.DeferredBusy => ContentVerifyStatus.DeferredBusy,
                ContentDeleteStatus.DeleteFailed => ContentVerifyStatus.DeleteFailed,
                ContentDeleteStatus.Foreign => ContentVerifyStatus.Foreign,
                _ => ContentVerifyStatus.Undetermined,
            }, judgement.Reason + " " + deleted.Reason);
        }

        // installed の下の全ての物（set の directory の直下の file と、Segment を通らない名前を含む）を、set と名前の順に。
        private IEnumerable<(string Set, string Name, string Path)> InstalledItems()
        {
            var items = new List<(string, string, string)>();
            foreach (var setItem in ListOrThrow(System.IO.Path.Combine(_root, "installed")))
            {
                var set = System.IO.Path.GetFileName(setItem);
                if (!Directory.Exists(setItem))
                {
                    items.Add((string.Empty, set, setItem));
                    continue;
                }
                items.AddRange(ListOrThrow(setItem).Select(x => (set, System.IO.Path.GetFileName(x), x)));
            }
            return items;
        }
    }
}
