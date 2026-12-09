#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// 回収の順と回収できる量の表（file も Unity の API も使わない純粋な test）。entry は receipt の値から作り、分類と利用の順を直に当てる。
    /// </summary>
    public sealed class ContentEvictionPolicyTests
    {
        private static readonly DateTime T0 = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        private static ContentCacheEntry Entry(string name, ContentRetentionClass retentionClass, long order, int installedMinutes = 0,
            string set = "set", long bytes = 100)
        {
            var receipt = new ContentInstallReceipt
            {
                manifestSha256 = new string('a', 64), contentSet = set, revision = name, target = "StandaloneWindows64-Player",
                installedUtc = T0.AddMinutes(installedMinutes).ToString("O"),
            };
            return new ContentCacheEntry("C:\\cache\\installed\\" + set + "\\" + name, receipt, bytes)
                .With(retentionClass, order, null, Array.Empty<string>());
        }

        private static string[] Names(IEnumerable<ContentCacheEntry> entries) => entries.Select(x => x.Revision).ToArray();

        // AC4 (b): 投機（利用の順の小さい順）→ 利用済み（利用の順の小さい順）。番号だけで並べない。
        [Test]
        public void Order_IsSpeculativeThenUsedByUseOrder()
        {
            var entries = new[]
            {
                Entry("e1", ContentRetentionClass.Used, 2),
                Entry("s2", ContentRetentionClass.Speculative, 7),
                Entry("e2", ContentRetentionClass.Used, 9),
                Entry("s1", ContentRetentionClass.Speculative, 5),
            };

            Assert.That(Names(ContentEvictionPolicy.Order(entries)), Is.EqualTo(new[] { "s1", "s2", "e1", "e2" }));
        }

        // 同じ順（記録の無い entry は順 0）の中は InstalledUtc → ContentSet → Revision。記録の無い entry は記録の在る利用済みより先。
        [Test]
        public void SameOrder_FallsBackToInstallTimeThenNames()
        {
            var entries = new[]
            {
                Entry("recorded", ContentRetentionClass.Used, 1, installedMinutes: -100),
                Entry("rb", ContentRetentionClass.Used, 0, installedMinutes: 5),
                Entry("rz", ContentRetentionClass.Used, 0, installedMinutes: 1),
                Entry("ra", ContentRetentionClass.Used, 0, installedMinutes: 5),
                Entry("rc", ContentRetentionClass.Used, 0, installedMinutes: 5, set: "another"),
            };

            Assert.That(Names(ContentEvictionPolicy.Order(entries)), Is.EqualTo(new[] { "rz", "rc", "ra", "rb", "recorded" }));
        }

        // 回収できる量: 候補の bytes に、installed の単位が全て候補である単位の revision の写しを足す。正常でない単位が残る revision の写しは数えない。
        [Test]
        public void Reclaimable_CountsCopiesOnlyWhenEveryInstalledUnitIsACandidate()
        {
            var candidates = new[]
            {
                Entry("r1.u.a", ContentRetentionClass.Used, 1, bytes: 10),
                Entry("r1.u.b", ContentRetentionClass.Used, 2, bytes: 20),
                Entry("r2.u.a", ContentRetentionClass.Used, 3, bytes: 40),
                Entry("whole", ContentRetentionClass.Used, 4, bytes: 80),
            };
            var installed = new Dictionary<string, string[]>
            {
                ["r1"] = new[] { "r1.u.a", "r1.u.b" },
                ["r2"] = new[] { "r2.u.a", "r2.u.unreadable" },
            };

            var total = ContentEvictionPolicy.Reclaimable(candidates, (set, revision) => installed[revision], (set, revision) => revision == "r1" ? 1000 : 3000);

            Assert.That(total, Is.EqualTo(10 + 20 + 40 + 80 + 1000));
        }

        // 容量の持ち主: 消した entry を除き、保護の列 → 根 → それ以外（消せなかった・消さなかった候補）。
        [Test]
        public void Holders_NameWhyEachEntryStays()
        {
            var rooted = Entry("rr", ContentRetentionClass.Used, 1).With(ContentRetentionClass.Used, 1, null, new[] { "owner" });
            var entries = new[] { rooted, Entry("rp", ContentRetentionClass.Used, 2), Entry("rx", ContentRetentionClass.Used, 3), Entry("rd", ContentRetentionClass.Used, 4) };
            var deleted = new[] { new ContentDeleteResult(ContentDeleteStatus.Deleted, "rd", "Evicted.", ContentCacheArea.Installed, "set", "installed/set/rd") };

            var holders = ContentEvictionPolicy.Holders(entries, new HashSet<string> { "set\nrp" }, false, deleted);

            Assert.That(holders.Select(x => x.Name + ":" + x.Kind + ":" + string.Join(",", x.RootOwners)), Is.EqualTo(new[]
            {
                "rr:Root:owner", "rp:Protected:", "rx:NotReclaimed:",
            }));
            Assert.That(ContentEvictionPolicy.Holders(entries, new HashSet<string>(), true, deleted).Select(x => x.Kind),
                Is.All.EqualTo(ContentCapacityHolderKind.Root), "根の記録が読めない時は全てを根として守った");
        }
    }
}
