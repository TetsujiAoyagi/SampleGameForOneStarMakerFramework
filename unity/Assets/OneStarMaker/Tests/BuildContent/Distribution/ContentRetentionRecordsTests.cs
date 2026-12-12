#nullable enable

using System;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>保持の記録の値の規則の表（記録の検査、期限、根と entry の照合、行の印）。file も Unity の API も使わない。</summary>
    public sealed class ContentRetentionRecordsTests
    {
        private static readonly string Digest = new('a', 64);
        private static readonly string Other = new('b', 64);
        private static readonly DateTime T0 = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        private static ContentRootsFile Roots(params ContentRootOwnerRecord[] owners) => new() { owners = owners };

        private static ContentRootOwnerRecord Owner(string name, params ContentRootRecord[] roots) => new()
            { owner = name, lastActivityUtc = T0.ToString("O"), lifetimeSeconds = 14 * 86400, roots = roots };

        private static ContentRootRecord Root(string kind, string set = "set", string revision = "r1", string? digest = null, params string[] units) => new()
            { kind = kind, contentSet = set, revision = revision, digest = digest ?? Digest, units = units };

        [Test]
        public void RootsContent_IsCheckedAsAWhole()
        {
            Assert.That(ContentRetentionRecords.RootsContentValid(Roots(Owner("a", Root("Selection"), Root("Launch", units: "u1")), Owner("d:/x y"))), Is.True);
            Assert.That(ContentRetentionRecords.RootsContentValid(Roots()), Is.True);
            Assert.That(ContentRetentionRecords.RootsContentValid(Roots(Owner(""))), Is.False, "空の持ち主");
            Assert.That(ContentRetentionRecords.RootsContentValid(Roots(Owner("a"), Owner("a"))), Is.False, "重複した持ち主");
            Assert.That(ContentRetentionRecords.RootsContentValid(Roots(Owner("a", Root("Selection"), Root("Selection", revision: "r2")))), Is.False,
                "同じ持ち主と contentSet に選択の根が 2 件");
            Assert.That(ContentRetentionRecords.RootsContentValid(Roots(Owner("a", Root("Selection"), Root("Selection", set: "s2")))), Is.True);
            Assert.That(ContentRetentionRecords.RootsContentValid(Roots(Owner("a", Root("Pinned")))), Is.False, "知らない種別");
            Assert.That(ContentRetentionRecords.RootsContentValid(Roots(Owner("a", Root("Selection", digest: "x")))), Is.False, "digest の形");
            Assert.That(ContentRetentionRecords.RootsContentValid(Roots(Owner("a", Root("Selection", revision: "r1.u.a")))), Is.False, "根は revision");
            Assert.That(ContentRetentionRecords.RootsContentValid(Roots(Owner("a", Root("Selection", units: "u1")))), Is.False, "選択の根は名指しを持たない");
            var expired = Owner("a");
            expired.lifetimeSeconds = 0;
            Assert.That(ContentRetentionRecords.RootsContentValid(Roots(expired)), Is.False, "期限が 0");
            var undated = Owner("a");
            undated.lastActivityUtc = "yesterday";
            Assert.That(ContentRetentionRecords.RootsContentValid(Roots(undated)), Is.False, "読めない時刻");
        }

        [Test]
        public void UsageContent_RejectsNegativeOrInconsistentOrders()
        {
            ContentUsageFile File(long next, params (string Name, long Order)[] rows)
            {
                var items = Array.ConvertAll(rows, x => new ContentUsageRow { contentSet = "set", name = x.Name, installedUtc = T0.ToString("O"), order = x.Order });
                return new ContentUsageFile { next = next, rows = items };
            }
            Assert.That(ContentRetentionRecords.UsageContentValid(File(3, ("a", 1), ("b", 2))), Is.True);
            Assert.That(ContentRetentionRecords.UsageContentValid(File(1)), Is.True);
            Assert.That(ContentRetentionRecords.UsageContentValid(File(3, ("a", -1))), Is.False, "負の番号");
            Assert.That(ContentRetentionRecords.UsageContentValid(File(3, ("a", 3))), Is.False, "次の番号以上");
            Assert.That(ContentRetentionRecords.UsageContentValid(File(3, ("a", 1), ("a", 2))), Is.False, "同じ entry の行が 2 件");
            Assert.That(ContentRetentionRecords.UsageContentValid(File(0)), Is.False, "次の番号が 1 未満");
        }

        [Test]
        public void Budget_MustBePositive()
        {
            Assert.That(ContentRetentionRecords.BudgetContentValid(new ContentBudgetFile { bytes = 1 }), Is.True);
            Assert.That(ContentRetentionRecords.BudgetContentValid(new ContentBudgetFile { bytes = 0 }), Is.False);
        }

        // 期限の前後と逆行（逆行は大きさに依らず有効）。落とすのは期限の 2 倍の後。
        [TestCase(0, true)]
        [TestCase(14, true)]
        [TestCase(15, false)]
        [TestCase(-1, true)]
        [TestCase(-400, true)]
        public void Activity_DecidesWhetherARootIsActive(int days, bool active)
            => Assert.That(ContentRetentionRecords.IsActive(T0, TimeSpan.FromDays(14), T0.AddDays(days)), Is.EqualTo(active));

        [TestCase(28, false)]
        [TestCase(29, true)]
        [TestCase(-100, false)]
        public void Owner_IsDroppedOnlyAfterTwiceTheLifetime(int days, bool droppable)
            => Assert.That(ContentRetentionRecords.IsDroppable(T0, TimeSpan.FromDays(14), T0.AddDays(days)), Is.EqualTo(droppable));

        [TestCase("Selection", "set", "r1", "", "set", "r1", "a", "Used", true, TestName = "Whole entry with the root digest")]
        [TestCase("Selection", "set", "r1", "", "set", "r1", "b", "Used", false, TestName = "Whole entry with another digest")]
        [TestCase("Selection", "set", "r1", "", "set", "r1.u.x", "b", "Used", true, TestName = "Unit entry by prefix")]
        [TestCase("Selection", "set", "r1", "", "set", "r10.u.x", "a", "Used", false, TestName = "Other revision with a longer name")]
        [TestCase("Selection", "set", "r1", "", "set", "r1.u.x", "a", "Speculative", false, TestName = "Speculative unit is not protected")]
        [TestCase("Launch", "set", "r1", "x", "set", "r1.u.x", "a", "Speculative", true, TestName = "Named launched unit is protected")]
        [TestCase("Launch", "set", "r1", "x", "set", "r1.u.y", "a", "Speculative", false, TestName = "Unnamed speculative unit is not protected")]
        [TestCase("Selection", "set", "r1", "", "other", "r1", "a", "Used", false, TestName = "Another content set")]
        public void Root_MatchesEntries(string kind, string rootSet, string rootRevision, string named, string entrySet, string entryName, string digest,
            string entryClass, bool protects)
        {
            var units = named.Length == 0 ? Array.Empty<string>() : new[] { named };
            Assert.That(ContentRetentionRecords.Protects((ContentRootKind)Enum.Parse(typeof(ContentRootKind), kind), rootSet, rootRevision, Digest, units,
                entrySet, entryName, digest == "a" ? Digest : Other, (ContentRetentionClass)Enum.Parse(typeof(ContentRetentionClass), entryClass)),
                Is.EqualTo(protects));
        }

        [Test]
        public void UsageRow_AppliesOnlyWithTheSameInstallMark()
        {
            var row = new ContentUsageRow { installedUtc = T0.ToString("O") };
            Assert.That(ContentRetentionRecords.RowApplies(row, T0.ToString("O")), Is.True);
            Assert.That(ContentRetentionRecords.RowApplies(row, T0.AddTicks(1).ToString("O")), Is.False);
        }

        [Test]
        public void OwnerName_RejectsOnlyEmptyAndLineBreaks()
        {
            Assert.That(ContentRetentionRecords.OwnerNameValid("d:/work/checkout a"), Is.True);
            Assert.That(ContentRetentionRecords.OwnerNameValid(@"C:\a\b"), Is.True);
            Assert.That(ContentRetentionRecords.OwnerNameValid(""), Is.False);
            Assert.That(ContentRetentionRecords.OwnerNameValid("a\nb"), Is.False);
        }
    }
}
