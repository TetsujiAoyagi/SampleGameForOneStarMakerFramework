#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    // 保持の記録（control/roots.json・usage.json・budget.json）の形。どれも失っても作り直せる写しで、正は host の入力（pin・選んだ base・設定）にある。
    // JsonUtility で読み書きするので、欄は public の field にする（null を持たない形にし、欠けた欄は ReadJson の欄の検査が確定した破損にする）。

    [Serializable]
    internal sealed class ContentRootsFile
    {
        public int version = 1;
        public ContentRootOwnerRecord[] owners = Array.Empty<ContentRootOwnerRecord>();
    }

    [Serializable]
    internal sealed class ContentRootOwnerRecord
    {
        public string owner = "";
        /// <summary>持ち主が根の口を最後に呼んだ時刻（UTC の "O" 形式）。</summary>
        public string lastActivityUtc = "";
        /// <summary>持ち主の期限（秒）。書いた人の値で、他の持ち主の判定に使わない。</summary>
        public long lifetimeSeconds;
        public ContentRootRecord[] roots = Array.Empty<ContentRootRecord>();
    }

    [Serializable]
    internal sealed class ContentRootRecord
    {
        /// <summary><see cref="ContentRootKind"/> の名前。</summary>
        public string kind = "";
        public string contentSet = "";
        public string revision = "";
        public string digest = "";
        /// <summary>起動の根が名指しした単位の名前（選択の根は空）。</summary>
        public string[] units = Array.Empty<string>();
    }

    [Serializable]
    internal sealed class ContentUsageFile
    {
        public int version = 1;
        /// <summary>次に渡す利用の順（cache root に 1 つの通し番号。時計を読まない）。</summary>
        public long next = 1;
        public ContentUsageRow[] rows = Array.Empty<ContentUsageRow>();
    }

    [Serializable]
    internal sealed class ContentUsageRow
    {
        public string contentSet = "";
        public string name = "";
        /// <summary>行の印: 行を書いた時の entry の receipt の <c>installedUtc</c>。receipt と合わない行は読まない（取り直した entry に古い分類を渡さない）。</summary>
        public string installedUtc = "";
        public bool speculative;
        public long order;
        /// <summary>最後に使った時刻（観測にだけ使う。順には使わない）。</summary>
        public string lastUsedUtc = "";
    }

    [Serializable]
    internal sealed class ContentBudgetFile
    {
        public int version = 1;
        public long bytes;
    }

    /// <summary>
    /// 保持の記録の値の規則（状態を持たない）: 記録の検査、根の期限、根と entry の照合、利用の行の印の照合。
    /// file も Unity の API も使わないので、値の表で試せる。
    /// </summary>
    internal static class ContentRetentionRecords
    {
        internal const string RootsName = "roots.json";
        internal const string UsageName = "usage.json";
        internal const string BudgetName = "budget.json";
        /// <summary>この版が退役させた記録の名前（前の版の保護の記録。片付けが消す）。</summary>
        internal const string RetiredKnownGoodName = "known-good.json";

        internal static readonly TimeSpan DefaultLifetime = TimeSpan.FromDays(14);

        // ─── 記録の検査（中身の誤りは確定した破損。版の分類は ContentCacheDamage.ClassifyRecord） ───

        internal static bool RootsContentValid(ContentRootsFile? value)
        {
            if (value?.owners == null) return false;
            var owners = new HashSet<string>(StringComparer.Ordinal);
            foreach (var owner in value.owners)
            {
                if (owner == null || !OwnerNameValid(owner.owner) || !owners.Add(owner.owner)) return false;
                if (!TryParseUtc(owner.lastActivityUtc, out _) || owner.lifetimeSeconds <= 0 || owner.roots == null) return false;
                var slots = new HashSet<string>(StringComparer.Ordinal);
                foreach (var root in owner.roots)
                {
                    if (root == null || !Enum.TryParse<ContentRootKind>(root.kind, false, out var kind) || !Enum.IsDefined(typeof(ContentRootKind), kind)
                        || !ContentManifestValidation.Segment(root.contentSet) || !ContentManifestValidation.Segment(root.revision)
                        || ContentRevisionIndex.IsUnitIdentity(root.revision) || !ContentManifestValidation.Hash(root.digest) || root.units == null)
                        return false;
                    // 同じ持ち主と contentSet に、同じ種別の根が 2 件在る記録は、どちらが今の根か分からない。
                    if (!slots.Add(kind + "\n" + root.contentSet)) return false;
                    if (root.units.Any(x => !ContentRevisionIndex.IsValidUnitName(x))) return false;
                    if (kind == ContentRootKind.Selection && root.units.Length != 0) return false;
                }
            }
            return true;
        }

        internal static bool UsageContentValid(ContentUsageFile? value)
        {
            if (value?.rows == null || value.next < 1) return false;
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in value.rows)
            {
                if (row == null || !ContentManifestValidation.Segment(row.contentSet) || !ContentManifestValidation.Segment(row.name)
                    || string.IsNullOrEmpty(row.installedUtc) || row.order < 1 || row.order >= value.next
                    || !names.Add(row.contentSet + "\n" + row.name))
                    return false;
                if (!string.IsNullOrEmpty(row.lastUsedUtc) && !TryParseUtc(row.lastUsedUtc, out _)) return false;
            }
            return true;
        }

        internal static bool BudgetContentValid(ContentBudgetFile? value) => value != null && value.bytes > 0;

        /// <summary>持ち主の名前: 空でなく、改行を含まない（それ以外は検査しない。path の文字を拒まない）。</summary>
        internal static bool OwnerNameValid(string? owner)
            => !string.IsNullOrEmpty(owner) && owner!.IndexOf('\n') < 0 && owner.IndexOf('\r') < 0;

        // ─── 期限 ───

        /// <summary>
        /// 持ち主の根が効いているか。今の時刻が最後の活動より前（時計の逆行）なら、逆行の大きさに依らず有効とする。
        /// 期限は持ち主の値で判定する（書いた人の期限で他の持ち主を判定しない）。
        /// </summary>
        internal static bool IsActive(DateTime lastActivityUtc, TimeSpan lifetime, DateTime nowUtc)
            => nowUtc < lastActivityUtc || nowUtc - lastActivityUtc <= lifetime;

        /// <summary>記録から落としてよいか（期限の 2 倍を過ぎた持ち主。それまでは期限切れの根として観測に出す）。</summary>
        internal static bool IsDroppable(DateTime lastActivityUtc, TimeSpan lifetime, DateTime nowUtc)
            => nowUtc >= lastActivityUtc && nowUtc - lastActivityUtc > lifetime + lifetime;

        // ─── 根と entry の照合 ───

        /// <summary>
        /// 根が entry を守るか。根の contentSet の中で、名前が revision と同じで receipt の digest が根の digest と同じ物（目的 build）と、
        /// 名前が <c>&lt;revision&gt;.u.</c> で始まる物（単位。digest を照合しない）を、投機でない時だけ守る。
        /// 起動の根が名指しした単位は分類に依らず守る。
        /// </summary>
        internal static bool Protects(ContentRootKind kind, string rootSet, string rootRevision, string rootDigest, IReadOnlyCollection<string> namedUnits,
            string entrySet, string entryName, string entryDigest, ContentRetentionClass entryClass)
        {
            if (!string.Equals(rootSet, entrySet, StringComparison.Ordinal)) return false;
            var prefix = rootRevision + ContentRevisionIndex.UnitSeparator;
            if (kind == ContentRootKind.Launch && entryName.StartsWith(prefix, StringComparison.Ordinal)
                && namedUnits.Contains(entryName.Substring(prefix.Length), StringComparer.Ordinal))
                return true;
            if (entryClass == ContentRetentionClass.Speculative) return false;
            if (string.Equals(entryName, rootRevision, StringComparison.Ordinal))
                return string.Equals(entryDigest, rootDigest, StringComparison.Ordinal);
            return entryName.StartsWith(prefix, StringComparison.Ordinal);
        }

        // ─── 利用の行の照合 ───

        /// <summary>行の印が entry の receipt の <c>installedUtc</c> と同じ時だけ、その行を entry の分類と順に使う。</summary>
        internal static bool RowApplies(ContentUsageRow row, string receiptInstalledUtc)
            => string.Equals(row.installedUtc, receiptInstalledUtc, StringComparison.Ordinal);

        // ─── 時刻 ───

        internal static string FormatUtc(DateTime utc) => utc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

        internal static bool TryParseUtc(string? value, out DateTime utc)
        {
            utc = default;
            if (string.IsNullOrEmpty(value)
                || !DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed)) return false;
            utc = parsed.ToUniversalTime();
            return true;
        }
    }
}
