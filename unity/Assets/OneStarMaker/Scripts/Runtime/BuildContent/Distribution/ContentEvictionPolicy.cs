#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>
    /// 何を先に消すか（状態を持たない）。候補は、根が守る entry・今回の対象・呼び手の保護の列を除いた正常な entry で、
    /// 使用中かどうか（lease）はここで推測せず、物理削除の側が gate の lease を取って決める。
    /// </summary>
    internal static class ContentEvictionPolicy
    {
        /// <summary>
        /// 回収の順: 投機（利用の順の小さい順）→ 利用済み（利用の順の小さい順）。同じ順（記録の無い entry は順 0）の中は
        /// <c>InstalledUtc</c> → <c>ContentSet</c> → <c>Revision</c> の固定の tie-break。順は時計を読まない通し番号なので、壁時計の逆行・同値に依らない。
        /// </summary>
        internal static IReadOnlyList<ContentCacheEntry> Order(IEnumerable<ContentCacheEntry> candidates)
            => candidates
                .OrderBy(x => x.Class == ContentRetentionClass.Speculative ? 0 : 1)
                .ThenBy(x => x.UseOrder)
                .ThenBy(x => x.InstalledUtc)
                .ThenBy(x => x.ContentSet, StringComparer.Ordinal)
                .ThenBy(x => x.Revision, StringComparer.Ordinal)
                .ToArray();

        /// <summary>
        /// 回収できる量: 候補の bytes の和に、installed の単位が全て候補である単位の revision の写し（索引の写しと単位の記録の写し）の bytes を足す。
        /// 最後の単位を消すと同じ transaction で写しも消えるので、数えないと入る取得を拒む。
        /// </summary>
        /// <param name="installedUnits">contentSet と revision から、installed の単位の entry の名前（directory の名前。正常かを問わない）。</param>
        /// <param name="copyBytes">contentSet と revision から、その revision の写しの bytes。</param>
        internal static long Reclaimable(IReadOnlyCollection<ContentCacheEntry> candidates,
            Func<string, string, IEnumerable<string>> installedUnits, Func<string, string, long> copyBytes)
        {
            long total = 0;
            foreach (var entry in candidates) total = checked(total + entry.Bytes);
            var names = new HashSet<string>(candidates.Select(x => x.ContentSet + "\n" + x.Revision), StringComparer.Ordinal);
            var revisions = candidates
                .Select(x => (Set: x.ContentSet, Separator: x.Revision.IndexOf(ContentRevisionIndex.UnitSeparator, StringComparison.Ordinal), Name: x.Revision))
                .Where(x => x.Separator > 0)
                .Select(x => (x.Set, Revision: x.Name.Substring(0, x.Separator)))
                .Distinct()
                .ToArray();
            foreach (var (set, revision) in revisions)
            {
                // 正常でない（判定できない・別の版の）単位の directory が残る revision は、最後の正常な単位を消しても写しが消えない。
                if (installedUnits(set, revision).All(x => names.Contains(set + "\n" + x)))
                    total = checked(total + copyBytes(set, revision));
            }
            return total;
        }

        /// <summary>
        /// 容量が足りない確保の後も残る正常な entry と、残る理由（今回の対象と保護の列 → 根 → それ以外は消せなかった・消さなかった候補）。
        /// <paramref name="rootsUnreadable"/> が真なら、根の記録が読めないので全ての entry を根として守った。
        /// 書き込み中の転送の予約（<paramref name="reservations"/>）は <see cref="ContentCapacityHolderKind.Reserved"/> で末尾に足す。
        /// </summary>
        internal static ContentCapacityHolder[] Holders(IReadOnlyList<ContentCacheEntry> entries, ISet<string> pins, bool rootsUnreadable,
            IReadOnlyList<ContentDeleteResult> results, IEnumerable<ContentReservationRecord>? reservations = null)
        {
            var deleted = new HashSet<string>(results.Where(x => x.Status == ContentDeleteStatus.Deleted && x.Area == ContentCacheArea.Installed)
                .Select(x => x.ContentSet + "\n" + x.Key), StringComparer.Ordinal);
            return entries
                .Where(x => !deleted.Contains(x.ContentSet + "\n" + x.Revision))
                .Select(x => new ContentCapacityHolder(
                    pins.Contains(x.ContentSet + "\n" + x.Revision) ? ContentCapacityHolderKind.Protected
                    : x.RootOwners.Count != 0 || rootsUnreadable ? ContentCapacityHolderKind.Root
                    : ContentCapacityHolderKind.NotReclaimed,
                    x.ContentSet, x.Revision, x.Bytes, x.RootOwners))
                .Concat((reservations ?? Array.Empty<ContentReservationRecord>()).Select(x => new ContentCapacityHolder(
                    ContentCapacityHolderKind.Reserved, x.contentSet, x.revision, x.bytes, Array.Empty<string>(), x.Speculative)))
                .ToArray();
        }
    }
}
