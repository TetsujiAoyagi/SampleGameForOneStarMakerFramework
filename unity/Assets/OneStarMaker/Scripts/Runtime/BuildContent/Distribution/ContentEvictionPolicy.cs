#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    internal static class ContentEvictionPolicy
    {
        // 候補順は、acquireOrder に無い entry をインストール日時と固定 tie-break（ContentSet → Revision）で並べた後に、acquireOrder の entry を
        // 列の順で並べる。acquireOrder は単位の供給が渡す「この session で要求が初めて取った単位」の論理の取得順（key は ContentSet + 改行 + Revision）で、
        // 壁時計に依らずに session の entry を取得の順で並べ、session の前からある entry より後に置く。既定は空で、日時と tie-break だけの順。
        // 利用中かどうかはここで推測せず、物理削除側が gate lease を取得して判断する。
        internal static IReadOnlyList<ContentCacheEntry> Select(
            IReadOnlyList<ContentCacheEntry> entries, ISet<string> pins, long required, IReadOnlyList<string>? acquireOrder = null)
        {
            if (required <= 0) return Array.Empty<ContentCacheEntry>();
            var rank = new Dictionary<string, int>(StringComparer.Ordinal);
            if (acquireOrder != null)
                for (var i = 0; i < acquireOrder.Count; i++)
                    if (!rank.ContainsKey(acquireOrder[i])) rank.Add(acquireOrder[i], i);
            int Rank(ContentCacheEntry x) => rank.TryGetValue(x.ContentSet + "\n" + x.Revision, out var r) ? r : -1;
            return entries.Where(x => !pins.Contains(x.ContentSet + "\n" + x.Revision))
                .OrderBy(Rank)
                .ThenBy(x => x.InstalledUtc)
                .ThenBy(x => x.ContentSet, StringComparer.Ordinal)
                .ThenBy(x => x.Revision, StringComparer.Ordinal)
                .ToArray();
        }
    }
}
