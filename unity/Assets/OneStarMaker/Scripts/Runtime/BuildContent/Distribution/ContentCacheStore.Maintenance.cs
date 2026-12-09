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
    // どちらも transaction を操作の全体で持つ（その間の他の取得は Busy になる。entry ごとに区間を切る形は lock を狭める行が決める）。
    public sealed partial class ContentCacheStore
    {
        /// <summary>test だけが使う通知: <see cref="Clear"/>・<see cref="Verify"/> が entry を 1 つ処理した後に、その path で呼ぶ（途中の取消を作る）。</summary>
        internal Action<string>? MaintenanceEntryProcessed { get; set; }

        /// <summary>
        /// 使用中の entry を除いて、installed（別の版の物を含む）・staging・tombstone・写しを全て消す。使用中の entry とその revision の写しは残し、
        /// <see cref="ContentDeleteStatus.DeferredBusy"/> を返す。名前が同定できない・reparse point を含む entry は消さずに
        /// <see cref="ContentDeleteStatus.Undetermined"/>。取消は entry の間で見て、手を付けていない entry は消さずに Undetermined で返す。
        /// </summary>
        public IReadOnlyList<ContentDeleteResult> Clear(CancellationToken cancellationToken)
            => Execute<IReadOnlyList<ContentDeleteResult>>(() =>
            {
                var results = new List<ContentDeleteResult>();
                try
                {
                    var canceled = false;
                    foreach (var (set, name, path) in InstalledItems())
                    {
                        canceled |= cancellationToken.IsCancellationRequested;
                        if (canceled)
                        {
                            results.Add(new ContentDeleteResult(ContentDeleteStatus.Undetermined, name, "Canceled before this entry.",
                                ContentCacheArea.Installed, set, Relative(path)));
                            continue;
                        }
                        results.Add(Directory.Exists(path) && ContentManifestValidation.Segment(set) && ContentManifestValidation.Segment(name)
                            ? QuarantineUnsafe(set, name, ContentQuarantineMode.Explicit, null)
                            : new ContentDeleteResult(ContentDeleteStatus.Undetermined, name, "The entry cannot be identified.",
                                ContentCacheArea.Installed, set, Relative(path)));
                        MaintenanceEntryProcessed?.Invoke(path);
                    }
                    // 取消の後は残りの置き場にも手を付けない（未着手の entry の写しを残す）。
                    if (!canceled && !cancellationToken.IsCancellationRequested)
                        SweepUnsafe(results, SweepStages.Staging | SweepStages.Tombstones | SweepStages.Indexes | SweepStages.Control);
                    return results;
                }
                finally { WriteLastSweep(results); }
            });

        /// <summary>
        /// 全ての installed の entry を、それ自身の receipt の digest で全 hash し、確定した破損を隔離する。entry ごとに
        /// <see cref="ContentVerifyStatus"/> を返す（<see cref="ContentVerifyStatus.Valid"/> は全 hash を通った物だけ）。取消は entry の間で見て、
        /// 手を付けていない entry は消さずに Undetermined で返す。取消の無い時は、最後に staging・tombstone・写し・control を片付ける。
        /// </summary>
        public IReadOnlyList<ContentVerifyResult> Verify(CancellationToken cancellationToken)
            => Execute<IReadOnlyList<ContentVerifyResult>>(() =>
            {
                var results = new List<ContentVerifyResult>();
                var deletions = new List<ContentDeleteResult>();
                try
                {
                    var canceled = false;
                    foreach (var (set, name, path) in InstalledItems())
                    {
                        canceled |= cancellationToken.IsCancellationRequested;
                        if (canceled)
                        {
                            results.Add(new ContentVerifyResult(set, name, Relative(path), ContentVerifyStatus.Undetermined, "Canceled before this entry."));
                            continue;
                        }
                        results.Add(VerifyEntry(set, name, path, deletions));
                        MaintenanceEntryProcessed?.Invoke(path);
                    }
                    if (!canceled && !cancellationToken.IsCancellationRequested)
                        SweepUnsafe(deletions, SweepStages.Staging | SweepStages.Tombstones | SweepStages.Indexes | SweepStages.Control);
                    return results;
                }
                finally { WriteLastSweep(deletions); }
            });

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
                    var deleted = QuarantineUnsafe(set, name, ContentQuarantineMode.Verified, null);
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
