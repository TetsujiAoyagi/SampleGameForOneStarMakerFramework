#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;
using C = OneStarMaker.Tests.BuildContent.Distribution.ContentRetentionTestCache;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// 保持の根と最終利用（HANDOFF S4-3c-3）の store の受け入れ条件。cache は一時 directory で、時刻は store の時計の口で進める。
    /// 期待は fixture が入れた順と大きさから手で決まり、製品の method で算出しない（観測は削除の記録・<c>installed/</c> と <c>control/</c> の file・Inspect）。
    /// 「予算を超える取得」は、明示しない限り、同じ形の候補を 1 件回収すれば入る大きさ（<see cref="C.BudgetFreeingOne"/>）。
    /// </summary>
    public sealed class ContentCacheRetentionTests
    {
        private const string A = C.SetA;
        private const string B = C.SetB;
        private const string OwnerA = "owner-a";
        private const string OwnerB = "owner-b";
        private static readonly string AnyDigest = new('a', 64);
        private C _c = null!;

        [SetUp] public void SetUp() => _c = new C();
        [TearDown] public void TearDown() => _c.Dispose();

        private ContentRetentionRoot RootOf(string set, string revision) => C.RootOf(set, revision, _c.Digest(set, revision));

        private async Task<ContentAcquisitionResult> AcquireFreeingOne(string set, string target, string sameShapeEntry, string? sameShapeSet = null)
        {
            var budget = _c.BudgetFreeingOne(_c.EntryBytes(sameShapeSet ?? set, sameShapeEntry));
            return await _c.Acquire(set, target, budget);
        }

        // ─── AC1（S1・I1） ───

        // (a) 選択の根、(b) 起動の根、(c) 単位の revision の根。根の無い新しい entry が消え、根の古い entry が残る。
        [TestCase("Selection")]
        [TestCase("Launch")]
        [TestCase("UnitRoot")]
        public async Task RootedOlderEntry_SurvivesAndUnrootedNewerIsEvicted(string kind)
        {
            string[] rooted;
            string newer;
            if (kind == "UnitRoot")
            {
                rooted = new[] { "r1.u.a", "r1.u.b" };
                newer = "r2.u.a";
            }
            else
            {
                rooted = new[] { "ra" };
                newer = "rb";
            }
            foreach (var name in rooted) await _c.Install(A, name);
            await _c.Install(A, newer);
            var store = _c.Store();
            switch (kind)
            {
                case "Selection":
                    Assert.That(store.DeclareSelection(OwnerA, A, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
                    break;
                case "Launch":
                    Assert.That(store.MarkLaunched(OwnerA, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
                    // 起動の根は ra を利用済みにして順を進めるので、rb にもう一度要求を着けて rb を後ろにする（順だけなら ra が先に消える形）。
                    await _c.Install(A, newer, expected: ContentAcquisitionState.AlreadyInstalled);
                    break;
                default:
                    Assert.That(store.DeclareSelection(OwnerA, A, C.RootOf(A, "r1", AnyDigest)), Is.EqualTo(ContentRootWriteStatus.Written));
                    break;
            }

            var result = await AcquireFreeingOne(A, "rc", newer);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/" + newer }));
            foreach (var name in rooted) Assert.That(_c.Installed(), Does.Contain(A + "/" + name));
        }

        // (d) 根の digest が receipt の digest と違う目的 build の根は、その entry を守らない。
        [Test]
        public async Task WholeRootWithAnotherDigest_DoesNotProtect()
        {
            await _c.Install(A, "ra");
            await _c.Install(A, "rb");
            Assert.That(_c.Store().DeclareSelection(OwnerA, A, C.RootOf(A, "ra", _c.Digest(A, "rb"))), Is.EqualTo(ContentRootWriteStatus.Written));

            var result = await AcquireFreeingOne(A, "rc", "rb");

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/ra" }));
        }

        // (e) contentSet A の根が守る entry は、別の contentSet B の取得の確保でも残る。
        [Test]
        public async Task Root_ProtectsAcrossContentSets()
        {
            await _c.Install(A, "ra");
            await _c.Install(B, "ob");
            Assert.That(_c.Store().DeclareSelection(OwnerA, A, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));

            var result = await AcquireFreeingOne(B, "oc", "ob");

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { B + "/ob" }));
            Assert.That(_c.Installed(), Does.Contain(A + "/ra"));
        }

        // (f) 形を持たない根 1 つが、同じ名前の目的 build の entry（digest が合う）と <revision>.u. の単位の両方を守る。
        [Test]
        public async Task FormlessRoot_ProtectsWholeAndUnitEntries()
        {
            await _c.Install(A, "rf");
            await _c.Install(A, "rf.u.a");
            await _c.Install(A, "rx");
            await _c.Install(A, "ry");
            Assert.That(_c.Store().DeclareSelection(OwnerA, A, RootOf(A, "rf")), Is.EqualTo(ContentRootWriteStatus.Written));
            var entry = _c.EntryBytes(A, "rx");
            // 候補を 2 件回収すれば入り、1 件では入らない予算。
            var budget = _c.Managed() + entry / 2 - entry;

            var result = await _c.Acquire(A, "rz", budget);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/rx", A + "/ry" }));
            Assert.That(_c.Installed(), Is.SupersetOf(new[] { A + "/rf", A + "/rf.u.a" }));
        }

        // ─── AC2（S2） ───

        [TestCase("Whole")]
        [TestCase("Units")]
        public async Task RootedRevision_ValidatesWithoutAnyOrigin(string form)
        {
            var store = _c.Store();
            string? indexSha = null;
            if (form == "Whole")
            {
                await _c.Install(A, "ra");
                Assert.That(store.DeclareSelection(OwnerA, A, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
            }
            else
            {
                var index = UnitOriginFixture.Publish(_c.OriginRoot);
                indexSha = ContentDeliveryFiles.Sha256(index);
                var units = await ContentUnitAcquisition.AcquireAsync(UnitOriginFixture.Request(indexSha, new[] { "u1" }, 64L * 1024 * 1024),
                    new LocalContentArtifactSource(_c.OriginRoot), new[] { OriginFixture.Accept(ContentOrigins.Directory("o1", _c.OriginRoot)) },
                    store, CancellationToken.None);
                Assert.That(units.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), units.Reason);
                Assert.That(store.DeclareSelection(OwnerA, A, C.RootOf(A, UnitOriginFixture.Revision, indexSha)), Is.EqualTo(ContentRootWriteStatus.Written));
            }
            await _c.Install(A, "rb");
            var result = await AcquireFreeingOne(A, "rc", "rb");
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/rb" }));

            Directory.Delete(_c.OriginRoot, true);

            if (form == "Whole")
                Assert.DoesNotThrow(() => _c.Store().ValidateInstalled(_c.Entry(A, "ra"), _c.Digest(A, "ra"), A, "ra", C.Target));
            else
            {
                var verified = ContentUnitAcquisition.VerifyInstalledSet(_c.Store(), A, C.Target, UnitOriginFixture.Revision, indexSha!, null);
                Assert.That(verified.IsValid, Is.True, verified.Reason);
            }
        }

        // ─── AC3（S3・I6・I7） ───

        // (c) 投機の単位を、取得を経ずに起動に使う → 利用済み・順が 0 より大きい・根の行に名前・予算を超える取得で消えない。
        [Test]
        public async Task LaunchedSpeculativeUnit_BecomesUsedAndRooted()
        {
            await _c.Install(A, "r1.u.s", ContentAcquisitionIntent.Speculative);
            Assert.That(_c.InspectEntry(A, "r1.u.s").Class, Is.EqualTo(ContentRetentionClass.Speculative), "前提: 先読みが入れた単位");

            Assert.That(_c.Store().MarkLaunched(OwnerA, C.RootOf(A, "r1", AnyDigest), new[] { "s" }), Is.EqualTo(ContentRootWriteStatus.Written));

            var snapshot = _c.Store().Inspect();
            var launched = snapshot.Entries.Single(x => x.Revision == "r1.u.s");
            Assert.That(launched.Class, Is.EqualTo(ContentRetentionClass.Used));
            Assert.That(launched.UseOrder, Is.GreaterThan(0));
            var root = snapshot.Roots.Single(x => x.Owner == OwnerA && x.Kind == ContentRootKind.Launch);
            Assert.That(root.LaunchedUnits, Is.EqualTo(new[] { "s" }));
            await _c.Install(A, "rx");
            var result = await AcquireFreeingOne(A, "rz", "rx");
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/rx" }));
        }

        // (d)（I7）usage.json の置き換えだけが失敗しても、起動の根の名指しが u を守る。名指しされない投機の v は守らない。
        [Test]
        public async Task LaunchedUnit_StaysProtectedWhenOnlyTheUsageWriteFails()
        {
            await _c.Install(A, "r1.u.u", ContentAcquisitionIntent.Speculative);
            await _c.Install(A, "r1.u.v", ContentAcquisitionIntent.Speculative);
            await _c.Install(A, "r2.u.w");
            var usage = _c.Control("usage.json");
            var store = _c.Store();
            // 注入なしの対照: 同じ操作で usage.json の bytes が変わる（w を利用済みにし直す）。対照の根は外す。
            var control = C.ReadBytes(usage);
            Assert.That(store.MarkLaunched(OwnerB, C.RootOf(A, "r2", AnyDigest), new[] { "w" }), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(C.ReadBytes(usage), Is.Not.EqualTo(control), "対照: 注入が無ければ usage.json は書き換わる");
            Assert.That(store.ReleaseOwner(OwnerB), Is.EqualTo(ContentRootWriteStatus.Written));
            var before = C.ReadBytes(usage);
            _c.HoldAgainstReplace(usage);

            var status = store.MarkLaunched(OwnerA, C.RootOf(A, "r1", AnyDigest), new[] { "u" });

            Assert.That(status, Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(C.ReadBytes(usage), Is.EqualTo(before), "注入が効いた: usage.json は前と同じ");
            StringAssert.Contains("\"u\"", File.ReadAllText(_c.Control("roots.json")));
            _c.Release();

            var first = await _c.Acquire(A, "rt", _c.BudgetFreeingOne(_c.EntryBytes(A, "r1.u.v")));
            Assert.That(first.State, Is.EqualTo(ContentAcquisitionState.Acquired), first.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/r1.u.v" }), "名指しされない投機は根に守られない");
            Assert.That(_c.Installed(), Is.SupersetOf(new[] { A + "/r1.u.u", A + "/r2.u.w" }));

            var second = await _c.Acquire(A, "ru", _c.BudgetFreeingOne(_c.EntryBytes(A, "r2.u.w")));
            Assert.That(second.State, Is.EqualTo(ContentAcquisitionState.Acquired), second.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/r2.u.w" }));
            Assert.That(_c.Installed(), Does.Contain(A + "/r1.u.u"));
        }

        // ─── AC4（S4） ───

        // (a) 新しい store で（番号が cache root の記録から続く）e1 に要求の取得がもう一度着く → 次に消えるのは e2。
        [Test]
        public async Task DemandArrival_MovesTheEntryToTheBack()
        {
            await _c.Install(A, "e1");
            await _c.Install(A, "e2");
            await _c.Install(A, "e3");
            await _c.Install(A, "e1", expected: ContentAcquisitionState.AlreadyInstalled);

            var result = await AcquireFreeingOne(A, "e4", "e2");

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/e2" }));
        }

        // (c) 利用の記録の無い entry 2 つは InstalledUtc の古い方が先（名前の順ではない）。
        [Test]
        public async Task UnrecordedEntries_FallBackToInstallTime()
        {
            await _c.Install(A, "rz");
            await _c.Install(A, "ra");
            File.Delete(_c.Control("usage.json"));
            Assert.That(_c.Store().Inspect().Entries.Select(x => x.UseOrder), Is.All.EqualTo(0), "前提: 記録が無い");

            var result = await AcquireFreeingOne(A, "rc", "ra");

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/rz" }));
        }

        // (d) 投機の s1 に要求の取得が着く → 利用済みになり、最も後ろへ回る。
        [Test]
        public async Task DemandArrival_PromotesASpeculativeEntry()
        {
            await _c.Install(A, "s1", ContentAcquisitionIntent.Speculative);
            await _c.Install(A, "e1");
            await _c.Install(A, "s1", expected: ContentAcquisitionState.AlreadyInstalled);
            var promoted = _c.InspectEntry(A, "s1");
            Assert.That(promoted.Class, Is.EqualTo(ContentRetentionClass.Used));
            Assert.That(promoted.UseOrder, Is.GreaterThan(_c.InspectEntry(A, "e1").UseOrder));

            var result = await AcquireFreeingOne(A, "rc", "e1");

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/e1" }));
        }

        // (e) 投機の s1 の削除が lease で拒まれた時、次に消えるのは根の無い利用済みで、有効な根が守る entry は消えない（足りなければ BudgetUnsatisfied）。
        [Test]
        public async Task RefusedSpeculativeEntry_IsReplacedOnlyByUnrootedEntries()
        {
            await _c.Install(A, "rr");
            await _c.Install(A, "s1", ContentAcquisitionIntent.Speculative);
            await _c.Install(A, "e1");
            Assert.That(_c.Store().DeclareSelection(OwnerA, A, RootOf(A, "rr")), Is.EqualTo(ContentRootWriteStatus.Written));
            _c.HoldProcessLease(A, "s1");

            var first = await AcquireFreeingOne(A, "t1", "e1");
            Assert.That(first.State, Is.EqualTo(ContentAcquisitionState.Acquired), first.Reason);
            var sweep = _c.Store().Inspect().LastSweep!.Results.Where(x => x.Area == ContentCacheArea.Installed).ToArray();
            Assert.That(sweep.Select(x => x.Key + ":" + x.Status), Is.EqualTo(new[] { "s1:DeferredBusy", "e1:Deleted" }));

            // 候補（s1 は拒まれる、t1）を回収しても足りない取得: 根の rr は消えずに BudgetUnsatisfied。
            var entry = _c.EntryBytes(A, "t1");
            var second = await _c.Acquire(A, "t2", _c.Managed() + entry / 2 - entry);
            Assert.That(second.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), second.Reason);
            StringAssert.Contains("BudgetUnsatisfied", string.Join("\n", second.Attempts.Select(x => x.Reason)));
            Assert.That(_c.Installed(), Is.SupersetOf(new[] { A + "/rr", A + "/s1" }));
            Assert.That(second.CapacityHolders.Single(x => x.Name == "rr").Kind, Is.EqualTo(ContentCapacityHolderKind.Root));
        }

        // ─── AC5（S5・I1） ───

        [TestCase("a-expired")]
        [TestCase("b-rewritten")]
        [TestCase("c-back-1-day")]
        [TestCase("c-back-20-days")]
        [TestCase("d-launch-only-null-declare")]
        [TestCase("g-dropped-after-twice-the-lifetime")]
        public async Task Root_ExpiresAfterTheOwnerStopsWriting(string step)
        {
            var start = _c.Now;
            await _c.Install(A, "ra");
            await _c.Install(A, "rb");
            var store = _c.Store();
            if (step.StartsWith("d-"))
            {
                Assert.That(store.MarkLaunched(OwnerA, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
                await _c.Install(A, "rb", expected: ContentAcquisitionState.AlreadyInstalled);
            }
            else Assert.That(store.DeclareSelection(OwnerA, A, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));

            string expectedDeleted;
            switch (step)
            {
                case "a-expired":
                    _c.Now = start.AddDays(15);
                    expectedDeleted = "ra";
                    break;
                case "b-rewritten":
                    _c.Now = start.AddDays(13);
                    Assert.That(_c.Store().DeclareSelection(OwnerA, A, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
                    _c.Now = start.AddDays(26);
                    expectedDeleted = "rb";
                    break;
                case "c-back-1-day":
                    _c.Now = start.AddDays(-1);
                    expectedDeleted = "rb";
                    break;
                case "c-back-20-days":
                    _c.Now = start.AddDays(-20);
                    expectedDeleted = "rb";
                    break;
                case "d-launch-only-null-declare":
                    _c.Now = start.AddDays(13);
                    Assert.That(_c.Store().DeclareSelection(OwnerA, A, null), Is.EqualTo(ContentRootWriteStatus.Written));
                    _c.Now = start.AddDays(26);
                    expectedDeleted = "rb";
                    break;
                default:
                    // 期限の切れた根は、記録から落ちるまで期限切れとして Inspect に出る。期限の 2 倍を過ぎた持ち主は、次に誰かが書いた時に落ちる。
                    _c.Now = start.AddDays(15);
                    Assert.That(_c.Store().Inspect().Roots.Single(x => x.Owner == OwnerA).IsActive, Is.False);
                    _c.Now = start.AddDays(29);
                    Assert.That(_c.Store().Inspect().Roots.Select(x => x.Owner), Does.Contain(OwnerA), "書くまでは記録に在る");
                    Assert.That(_c.Store().DeclareSelection(OwnerB, A, null), Is.EqualTo(ContentRootWriteStatus.Written));
                    Assert.That(File.ReadAllText(_c.Control("roots.json")), Does.Not.Contain(OwnerA));
                    Assert.That(File.ReadAllText(_c.Control("roots.json")), Does.Contain(OwnerB));
                    return;
            }

            var result = await AcquireFreeingOne(A, "rc", "rb");

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/" + expectedDeleted }));
        }

        // (e) 期限は持ち主ごと。A（1 日）と B（30 日）: 2 日進めると A の根だけが外れる。B が書いても A は戻らず、A が書いても B の期限は変わらない。
        [Test]
        public async Task Lifetime_IsPerOwner()
        {
            var start = _c.Now;
            await _c.Install(A, "ra");
            await _c.Install(A, "rb");
            await _c.Install(A, "rc");
            var store = _c.Store();
            Assert.That(store.DeclareSelection(OwnerA, A, RootOf(A, "ra"), TimeSpan.FromDays(1)), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(store.DeclareSelection(OwnerB, A, RootOf(A, "rb"), TimeSpan.FromDays(30)), Is.EqualTo(ContentRootWriteStatus.Written));
            _c.Now = start.AddDays(2);

            var result = await AcquireFreeingOne(A, "rd", "rc");
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/ra" }));

            Assert.That(_c.Store().DeclareSelection(OwnerB, A, RootOf(A, "rb"), TimeSpan.FromDays(30)), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(_c.Store().Inspect().Roots.Single(x => x.Owner == OwnerA).IsActive, Is.False, "B が書いても A の根は戻らない");
            var bBefore = _c.Store().Inspect().Roots.Single(x => x.Owner == OwnerB);
            _c.Now = start.AddDays(3);
            Assert.That(_c.Store().DeclareSelection(OwnerA, A, RootOf(A, "rc"), TimeSpan.FromDays(1)), Is.EqualTo(ContentRootWriteStatus.Written));
            var bAfter = _c.Store().Inspect().Roots.Single(x => x.Owner == OwnerB);
            Assert.That(bAfter.Lifetime, Is.EqualTo(TimeSpan.FromDays(30)));
            Assert.That(bAfter.LastActivityUtc, Is.EqualTo(bBefore.LastActivityUtc), "A が書いても B の期限は変わらない");
        }

        // (f) 時計を 1 年進めて A が宣言し、時計を戻して B が宣言する → A の最後の活動は B が書いた時刻に丸められ、そこから 15 日で外れる。
        [Test]
        public async Task FutureActivity_IsClampedOnTheNextWrite()
        {
            var start = _c.Now;
            await _c.Install(A, "ra");
            await _c.Install(A, "rb");
            await _c.Install(A, "rc");
            _c.Now = start.AddDays(365);
            Assert.That(_c.Store().DeclareSelection(OwnerA, A, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
            _c.Now = start;
            Assert.That(_c.Store().DeclareSelection(OwnerB, A, RootOf(A, "rb")), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(_c.Store().Inspect().Roots.Single(x => x.Owner == OwnerA).LastActivityUtc, Is.EqualTo(start));
            _c.Now = start.AddDays(15);
            // B の根も期限で外れないように B だけが書き直す。
            Assert.That(_c.Store().DeclareSelection(OwnerB, A, RootOf(A, "rb")), Is.EqualTo(ContentRootWriteStatus.Written));

            var result = await AcquireFreeingOne(A, "rd", "rc");

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/ra" }));
        }

        // ─── AC6（S6） ───

        // (a)(g) 2 人の持ち主の根はどちらも守られる（持ち主の名前は path の形でもよい）。
        [TestCase("owner-a")]
        [TestCase("d:/work/checkout a")]
        public async Task RootsOfTwoOwners_AreBothProtected(string ownerA)
        {
            await _c.Install(A, "ra");
            await _c.Install(A, "rb");
            Assert.That(_c.Store().DeclareSelection(ownerA, A, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(_c.Store().DeclareSelection(OwnerB, A, RootOf(A, "rb")), Is.EqualTo(ContentRootWriteStatus.Written));

            var result = await AcquireFreeingOne(A, "rc", "rb");

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), result.Reason);
            StringAssert.Contains("BudgetUnsatisfied", string.Join("\n", result.Attempts.Select(x => x.Reason)));
            Assert.That(_c.LastDeleted(), Is.Empty);
            Assert.That(_c.Installed(), Is.EqualTo(new[] { A + "/ra", A + "/rb" }));
        }

        // (b)(c) 持ち主が選択の根を変えた・外した時、古い選択の根はその場で外れる。
        [TestCase("replace")]
        [TestCase("clear")]
        public async Task ReplacedOrClearedSelectionRoot_IsReleasedAtOnce(string change)
        {
            await _c.Install(A, "ra");
            await _c.Install(A, "rb");
            Assert.That(_c.Store().DeclareSelection(OwnerA, A, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(_c.Store().DeclareSelection(OwnerB, A, RootOf(A, "rb")), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(_c.Store().DeclareSelection(OwnerA, A, change == "replace" ? C.RootOf(A, "rd", AnyDigest) : null),
                Is.EqualTo(ContentRootWriteStatus.Written));

            var result = await AcquireFreeingOne(A, "rc", "rb");

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/ra" }));
        }

        // (d) A の起動の根が ra なら、選択の根を変えても ra は守られる。
        [Test]
        public async Task LaunchedRoot_SurvivesASelectionChange()
        {
            await _c.Install(A, "ra");
            await _c.Install(A, "rb");
            Assert.That(_c.Store().MarkLaunched(OwnerA, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(_c.Store().DeclareSelection(OwnerA, A, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(_c.Store().DeclareSelection(OwnerB, A, RootOf(A, "rb")), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(_c.Store().DeclareSelection(OwnerA, A, C.RootOf(A, "rd", AnyDigest)), Is.EqualTo(ContentRootWriteStatus.Written));

            var result = await AcquireFreeingOne(A, "rc", "rb");

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), result.Reason);
            Assert.That(_c.Installed(), Is.EqualTo(new[] { A + "/ra", A + "/rb" }));
        }

        // (e) ReleaseOwner(A) は A の根を全て外し、B の根を変えない。
        [Test]
        public async Task ReleaseOwner_RemovesOnlyThatOwner()
        {
            await _c.Install(A, "ra");
            await _c.Install(A, "rb");
            Assert.That(_c.Store().DeclareSelection(OwnerA, A, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(_c.Store().MarkLaunched(OwnerA, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(_c.Store().DeclareSelection(OwnerB, A, RootOf(A, "rb")), Is.EqualTo(ContentRootWriteStatus.Written));
            var bBefore = _c.Store().Inspect().Roots.Where(x => x.Owner == OwnerB).Select(x => x.Kind + ":" + x.Revision).ToArray();

            Assert.That(_c.Store().ReleaseOwner(OwnerA), Is.EqualTo(ContentRootWriteStatus.Written));

            var roots = _c.Store().Inspect().Roots;
            Assert.That(roots.Select(x => x.Owner).Distinct(), Is.EqualTo(new[] { OwnerB }));
            Assert.That(roots.Select(x => x.Kind + ":" + x.Revision), Is.EqualTo(bBefore));
            var result = await AcquireFreeingOne(A, "rc", "rb");
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/ra" }));
        }

        // (f) contentSet c1 の宣言と MarkLaunched は、同じ持ち主の c2 の根を変えない。
        [Test]
        public async Task RootWrites_AreScopedToOneContentSet()
        {
            await _c.Install(A, "ra");
            await _c.Install(B, "ob");
            var store = _c.Store();
            Assert.That(store.DeclareSelection(OwnerA, A, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(store.DeclareSelection(OwnerA, B, RootOf(B, "ob")), Is.EqualTo(ContentRootWriteStatus.Written));

            Assert.That(store.DeclareSelection(OwnerA, A, null), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(store.MarkLaunched(OwnerA, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));

            var roots = _c.Store().Inspect().Roots.Where(x => x.Owner == OwnerA).Select(x => x.Kind + ":" + x.ContentSet + ":" + x.Revision).ToArray();
            Assert.That(roots, Is.EquivalentTo(new[] { "Selection:" + B + ":ob", "Launch:" + A + ":ra" }));
            Assert.That(_c.InspectEntry(B, "ob").RootOwners, Is.EqualTo(new[] { OwnerA }));
        }

        // (g) 持ち主の名前は path の形でも受け取る。空・改行を含む名前は引数の誤り。
        [Test]
        public async Task OwnerName_AcceptsPathsAndRejectsEmptyOrMultiline()
        {
            await _c.Install(A, "ra");
            var store = _c.Store();
            Assert.That(store.DeclareSelection("d:/work/checkout a", A, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(store.MarkLaunched(@"C:\Users\dev\project (2)", RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
            foreach (var bad in new[] { "", "a\nb", "a\rb" })
            {
                Assert.Throws<ArgumentException>(() => store.DeclareSelection(bad, A, null), bad);
                Assert.Throws<ArgumentException>(() => store.MarkLaunched(bad, RootOf(A, "ra")), bad);
                Assert.Throws<ArgumentException>(() => store.ReleaseOwner(bad), bad);
            }
            Assert.That(_c.Store().Inspect().Roots.Select(x => x.Owner).Distinct(), Is.EquivalentTo(new[] { "d:/work/checkout a", @"C:\Users\dev\project (2)" }));
        }

        // ─── AC7（I2）の store の確保 ───

        // (a) 根が守る entry と今回の対象だけで予算を超える取得、(b) 候補を全て回収しても入らない取得 → 追い出し 0 件、容量の持ち主を返す。
        [TestCase("RootsOnly")]
        [TestCase("CandidatesNotEnough")]
        public async Task InfeasibleRequest_EvictsNothingAndNamesTheHolders(string shape)
        {
            await _c.Install(A, "ra");
            if (shape == "CandidatesNotEnough") await _c.Install(A, "rb");
            Assert.That(_c.Store().DeclareSelection(OwnerA, A, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
            var installed = _c.Installed();
            // RootsOnly: 空きが 0（新しい entry の分だけ超える）。CandidatesNotEnough: 候補 rb を回収しても新しい entry の分に足りない。
            var budget = shape == "RootsOnly" ? _c.Managed() : _c.Managed() - _c.EntryBytes(A, "rb");

            var result = await _c.Acquire(A, "rc", budget);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), result.Reason);
            StringAssert.Contains("BudgetUnsatisfied", string.Join("\n", result.Attempts.Select(x => x.Reason)));
            Assert.That(_c.LastDeleted(), Is.Empty, "追い出しは 0 件");
            Assert.That(_c.Installed(), Is.EqualTo(installed));
            var root = result.CapacityHolders.Single(x => x.Name == "ra");
            Assert.That(root.Kind, Is.EqualTo(ContentCapacityHolderKind.Root));
            Assert.That(root.RootOwners, Is.EqualTo(new[] { OwnerA }));
            Assert.That(root.Bytes, Is.EqualTo(_c.EntryBytes(A, "ra")));
            if (shape == "CandidatesNotEnough")
                Assert.That(result.CapacityHolders.Single(x => x.Name == "rb").Kind, Is.EqualTo(ContentCapacityHolderKind.NotReclaimed));
        }

        // (d) 候補が他の単位の revision の最後の単位 q（10 MiB）とその写し。空ける量が q の bytes より大きく、q と写しの和以下 → 拒まれずに Acquired。
        [Test]
        public async Task Feasibility_CountsCopiesOfFullyReclaimableRevisions()
        {
            _c.Publish(A, "rq.u.q", 10 * 1024 * 1024);
            await _c.Install(A, "rq.u.q");
            var copy = Path.Combine(_c.CacheRoot, "indexes", A, "rq.json");
            var records = Path.Combine(_c.CacheRoot, "indexes", A, "rq.units", "q.json");
            C.Write(copy, new string('i', 512 * 1024));
            C.Write(records, new string('j', 512 * 1024));
            var q = _c.EntryBytes(A, "rq.u.q");
            var copies = C.Bytes(copy) + C.Bytes(Path.GetDirectoryName(records)!);
            Assert.That(_c.Store().Inspect().ReclaimableBytes, Is.EqualTo(q + copies), "回収できる量は写しを含む（AC15）");
            // 新しい entry（payload 600 bytes）の予約の見積もり。誤差（数百 bytes）は写しの半分（512 KiB）より十分小さい。
            const long estimatedNew = C.Payload + 1500;
            var budget = _c.Managed() + estimatedNew - (q + copies / 2);
            Assert.That(_c.Managed() + estimatedNew - budget, Is.GreaterThan(q), "前提: q だけでは足りない");

            var result = await _c.Acquire(A, "rt", budget);

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(_c.LastDeleted(), Is.EqualTo(new[] { A + "/rq.u.q" }));
            Assert.That(File.Exists(copy), Is.False, "最後の単位と同じ transaction で写しも消える");
        }

        // ─── AC9（I4） ───

        [TestCase("roots.json", "Missing")]
        [TestCase("roots.json", "Corrupt")]
        [TestCase("usage.json", "Missing")]
        [TestCase("usage.json", "Corrupt")]
        [TestCase("budget.json", "Missing")]
        [TestCase("budget.json", "Corrupt")]
        public async Task MissingOrCorruptRecord_NeverFailsAcquisitionOrValidation(string recordFile, string state)
        {
            await _c.Install(A, "ra");
            var store = _c.Store();
            Assert.That(store.DeclareSelection(OwnerA, A, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(store.SetBudget(64L * 1024 * 1024), Is.EqualTo(ContentRootWriteStatus.Written));
            var path = _c.Control(recordFile);
            Assert.That(File.Exists(path), Is.True, "前提: 記録が在る");
            if (state == "Missing") File.Delete(path);
            else File.WriteAllText(path, "{ broken");

            var result = await _c.Acquire(A, "rb");

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.DoesNotThrow(() => _c.Store().ValidateInstalled(_c.Entry(A, "ra"), _c.Digest(A, "ra"), A, "ra", C.Target));
            if (state == "Corrupt")
            {
                Assert.That(_c.Store().Inspect().LastSweep!.Results.Any(x => x.Area == ContentCacheArea.Control && x.Key == recordFile
                    && x.Status == ContentDeleteStatus.Deleted), Is.True, "その取得の確保の片付けが壊れた記録を消す");
                Assert.That(File.Exists(path) ? File.ReadAllText(path) : "", Does.Not.Contain("{ broken"));
            }
        }

        // (c) 判定できない（排他で開いたまま）・版 2・在るが属性の読めない roots.json: 予算を超える取得は正常な entry を消さずに BudgetUnsatisfied、
        // 予算に入る取得は成功、根の口は記録を書き換えずに RecordUnreadable（bytes が同じ）。
        [TestCase("Exclusive")]
        [TestCase("Version2")]
        [TestCase("Hidden")]
        public async Task UnreadableRoots_ProtectEveryValidEntryAndAreNotOverwritten(string form)
        {
            using var f = new ContentCacheFixture();
            await f.InstallAsync("ra", new string('a', 600));
            await f.InstallAsync("rb", new string('b', 600));
            var store = f.Store();
            Assert.That(store.DeclareSelection(OwnerA, ContentCacheFixture.Set,
                new ContentRetentionRoot(ContentCacheFixture.Set, "ra", f.Digest("ra"))), Is.EqualTo(ContentRootWriteStatus.Written));
            var control = Path.Combine(f.CacheRoot, "control");
            var path = Path.Combine(control, "roots.json");
            if (form == "Version2") ContentCacheFixture.Write(path, "{\"version\":2,\"owners\":[]}");
            var original = File.ReadAllBytes(path);
            f.Publish("rbig", new string('g', 600));
            f.Publish("rsmall", new string('s', 10));
            var used = ContentCacheFixture.Bytes(Path.Combine(f.CacheRoot, "installed"));
            IDisposable? held = null;
            if (form == "Exclusive") held = f.Lock(path);
            if (form == "Hidden")
            {
                f.Deny(path, "RD,RA");
                f.DenyListing(control);
                Assert.That(File.Exists(path), Is.False, "前提: File.Exists が在る記録を見ない");
            }
            try
            {
                var big = await f.AcquireAsync("rbig", used + 100);
                Assert.That(big.State, Is.EqualTo(ContentAcquisitionState.ArrivalFailure), big.Reason);
                StringAssert.Contains("BudgetUnsatisfied", string.Join("\n", big.Attempts.Select(x => x.Reason)));
                Assert.That(f.InstalledNames(), Is.EqualTo(new[] { "ra", "rb" }));

                var small = await f.AcquireAsync("rsmall", used + 4000);
                Assert.That(small.State, Is.EqualTo(ContentAcquisitionState.Acquired), small.Reason);

                var root = new ContentRetentionRoot(ContentCacheFixture.Set, "rb", f.Digest("rb"));
                Assert.That(store.DeclareSelection(OwnerA, ContentCacheFixture.Set, root), Is.EqualTo(ContentRootWriteStatus.RecordUnreadable));
                Assert.That(store.MarkLaunched(OwnerA, root), Is.EqualTo(ContentRootWriteStatus.RecordUnreadable));
                Assert.That(store.ReleaseOwner(OwnerA), Is.EqualTo(ContentRootWriteStatus.RecordUnreadable));
            }
            finally
            {
                held?.Dispose();
                f.RemoveDenies();
            }
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(original), "読めない記録は上書きしない");
        }

        // (d) 判定できない・版 2 の usage.json と budget.json: 取得は成功し、記録は書き換えられない。SetBudget は RecordUnreadable。
        [TestCase("usage.json", "Exclusive")]
        [TestCase("usage.json", "Version2")]
        [TestCase("budget.json", "Exclusive")]
        [TestCase("budget.json", "Version2")]
        public async Task UnreadableUsageOrBudget_IsIgnoredAndNotOverwritten(string recordFile, string form)
        {
            await _c.Install(A, "ra");
            Assert.That(_c.Store().SetBudget(64L * 1024 * 1024), Is.EqualTo(ContentRootWriteStatus.Written));
            var path = _c.Control(recordFile);
            if (form == "Version2")
                C.Write(path, recordFile == "usage.json" ? "{\"version\":2,\"next\":1,\"rows\":[]}" : "{\"version\":2,\"bytes\":1}");
            var original = C.ReadBytes(path);
            if (form == "Exclusive") _c.HoldExclusive(path);

            var result = await _c.Acquire(A, "rb");
            var setBudget = _c.Store().SetBudget(32L * 1024 * 1024);
            var snapshot = _c.Store().Inspect();
            _c.Release();

            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
            Assert.That(C.ReadBytes(path), Is.EqualTo(original), "読めない記録は書き換えない");
            if (recordFile == "budget.json")
            {
                Assert.That(setBudget, Is.EqualTo(ContentRootWriteStatus.RecordUnreadable));
                Assert.That(snapshot.BudgetBytes, Is.Null);
            }
            else Assert.That(snapshot.Entries.Select(x => x.UseOrder), Is.All.EqualTo(0), "記録が無い時と同じに読む");
        }

        // (e) 利用の記録の置き換えを失敗させても、install は Acquired、既に在る entry への要求は AlreadyInstalled、先読みの公開は Acquired のまま。
        [TestCase("Install")]
        [TestCase("AlreadyInstalled")]
        [TestCase("SpeculativePublish")]
        public async Task FailedUsageWrite_DoesNotFailTheInstall(string branch)
        {
            await _c.Install(A, "r0");
            if (branch == "AlreadyInstalled") await _c.Install(A, "ra");
            var usage = _c.Control("usage.json");
            var before = C.ReadBytes(usage);
            _c.HoldAgainstReplace(usage);

            var result = branch switch
            {
                "Install" => await _c.Acquire(A, "ra"),
                "AlreadyInstalled" => await _c.Acquire(A, "ra"),
                _ => await _c.Acquire(A, "ra", intent: ContentAcquisitionIntent.Speculative),
            };

            Assert.That(C.ReadBytes(usage), Is.EqualTo(before), "注入が効いた: usage.json は前と同じ");
            _c.Release();
            Assert.That(result.State, Is.EqualTo(branch == "AlreadyInstalled" ? ContentAcquisitionState.AlreadyInstalled : ContentAcquisitionState.Acquired),
                result.Reason);
            Assert.That(result.UsageRecord, Is.EqualTo(ContentUsageRecordOutcome.Failed));

            // 注入なしの対照: 同じ操作で usage.json の bytes が変わる。
            var control = branch switch
            {
                "Install" => await _c.Acquire(A, "rb"),
                "AlreadyInstalled" => await _c.Acquire(A, "ra"),
                _ => await _c.Acquire(A, "rs", intent: ContentAcquisitionIntent.Speculative),
            };
            Assert.That(control.UsageRecord, Is.EqualTo(ContentUsageRecordOutcome.Recorded));
            Assert.That(C.ReadBytes(usage), Is.Not.EqualTo(before));
        }

        // (g) 3 つの記録 × 無い・壊れた・判定できない・版 2 で、Inspect が成功し、読めない記録の欄は「記録なし」の値。
        [Test]
        public async Task Inspect_SucceedsWhateverTheRecordsAre(
            [Values("roots.json", "usage.json", "budget.json")] string recordFile,
            [Values("Missing", "Corrupt", "Exclusive", "Version2")] string state)
        {
            await _c.Install(A, "ra");
            Assert.That(_c.Store().DeclareSelection(OwnerA, A, RootOf(A, "ra")), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(_c.Store().SetBudget(64L * 1024 * 1024), Is.EqualTo(ContentRootWriteStatus.Written));
            var path = _c.Control(recordFile);
            switch (state)
            {
                case "Missing": File.Delete(path); break;
                case "Corrupt": File.WriteAllText(path, "{ broken"); break;
                case "Exclusive": _c.HoldExclusive(path); break;
                default:
                    C.Write(path, recordFile switch
                    {
                        "roots.json" => "{\"version\":2,\"owners\":[]}",
                        "usage.json" => "{\"version\":2,\"next\":1,\"rows\":[]}",
                        _ => "{\"version\":2,\"bytes\":1}",
                    });
                    break;
            }

            ContentCacheSnapshot snapshot = null!;
            Assert.DoesNotThrow(() => snapshot = _c.Store().Inspect());
            _c.Release();

            Assert.That(snapshot.Entries.Select(x => x.Revision), Is.EqualTo(new[] { "ra" }));
            if (recordFile == "roots.json") Assert.That(snapshot.Roots, Is.Empty);
            if (recordFile == "usage.json") Assert.That(snapshot.Entries.Single().UseOrder, Is.Zero);
            if (recordFile == "budget.json") Assert.That(snapshot.BudgetBytes, Is.Null);
        }

        // ─── AC11（I6） ───

        // (b) 投機の u1 を回収した後、要求の取得が取り直す → 利用済み。(c) 利用済みの u1 を回収した後、先読みの取得が取り直す → 投機。
        [TestCase("SpeculativeThenDemand")]
        [TestCase("UsedThenSpeculative")]
        public async Task ReacquiredEntry_TakesItsClassFromTheNewAcquisition(string order)
        {
            var first = order == "SpeculativeThenDemand" ? ContentAcquisitionIntent.Speculative : ContentAcquisitionIntent.Demand;
            var second = order == "SpeculativeThenDemand" ? ContentAcquisitionIntent.Demand : ContentAcquisitionIntent.Speculative;
            await _c.Install(A, "u1", first);
            Assert.DoesNotThrow(() => _c.Store().Evict(0));
            Assert.That(_c.Installed(), Is.Empty, "前提: 回収した");

            await _c.Install(A, "u1", second);

            Assert.That(_c.InspectEntry(A, "u1").Class, Is.EqualTo(second == ContentAcquisitionIntent.Demand
                ? ContentRetentionClass.Used : ContentRetentionClass.Speculative));
        }

        // (d) usage.json の u1 の行の印が receipt と違う（取り直しの後に記録の書き込みが失敗した形）→ その行は読まれず、記録なし。
        [Test]
        public async Task StaleUsageRow_IsNotApplied()
        {
            await _c.Install(A, "u1", ContentAcquisitionIntent.Speculative);
            Assert.That(_c.InspectEntry(A, "u1").Class, Is.EqualTo(ContentRetentionClass.Speculative), "前提");
            var receiptPath = Path.Combine(_c.Entry(A, "u1"), "receipt.json");
            var receipt = JsonUtility.FromJson<ContentInstallReceipt>(File.ReadAllText(receiptPath));
            receipt.installedUtc = new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc).ToString("O");
            File.WriteAllText(receiptPath, JsonUtility.ToJson(receipt, true));

            var entry = _c.InspectEntry(A, "u1");

            Assert.That(entry.Class, Is.EqualTo(ContentRetentionClass.Used));
            Assert.That(entry.UseOrder, Is.Zero);
        }

        // (f) entry の回収・隔離は、同じ transaction でその行を消す。
        [Test]
        public async Task EvictedEntry_LosesItsUsageRow()
        {
            await _c.Install(A, "u1");
            await _c.Install(A, "u2");
            await _c.Install(A, "u3");
            var usage = _c.Control("usage.json");
            StringAssert.Contains("\"u1\"", File.ReadAllText(usage), "前提: 行が在る");

            _c.Store().Evict(_c.Managed() - 1);
            File.WriteAllText(Path.Combine(_c.Entry(A, "u2"), "receipt.json"), "{ broken");
            _c.Store().Evict(long.MaxValue);

            Assert.That(_c.Installed(), Is.EqualTo(new[] { A + "/u3" }));
            var text = File.ReadAllText(usage);
            Assert.That(text, Does.Not.Contain("\"u1\""), "回収した entry の行が無い");
            Assert.That(text, Does.Not.Contain("\"u2\""), "隔離した entry の行が無い");
            Assert.That(text, Does.Contain("\"u3\""));
        }

        // (g) 行の削除が失敗して古い行が残った形（fixture が公開の直前に投機の古い行を明示的に置く）で、要求の取得が u1 を取り直す
        // → 利用済み・順が 0 より大きい・行の印が新しい receipt と同じ（古い行が公開の時に置き換わる）。
        [Test]
        public async Task ReacquiredEntry_ReplacesALeftoverRow()
        {
            await _c.Install(A, "u1", ContentAcquisitionIntent.Speculative);
            var oldMark = JsonUtility.FromJson<ContentInstallReceipt>(File.ReadAllText(Path.Combine(_c.Entry(A, "u1"), "receipt.json"))).installedUtc;
            Assert.DoesNotThrow(() => _c.Store().Evict(0));
            var usage = _c.Control("usage.json");
            var leftover = "{\"version\":1,\"next\":9,\"rows\":[{\"contentSet\":\"" + A + "\",\"name\":\"u1\",\"installedUtc\":\"" + oldMark
                           + "\",\"speculative\":true,\"order\":8,\"lastUsedUtc\":\"\"}]}";
            var source = new LeftoverRowSource(new LocalContentArtifactSource(Path.Combine(_c.OriginRoot, "u1")), () =>
            {
                // 容量の確保（行の掃除を含む）の後、公開の前に、古い行を置く。
                C.Write(usage, leftover);
                StringAssert.Contains(oldMark, File.ReadAllText(usage), "前提: 公開の直前に古い行が在る");
            });
            var store = _c.Store();

            var installed = await new ContentInstaller(store).InstallAsync(new ContentInstallRequest(_c.Digest(A, "u1"), A, "u1", C.Target,
                OriginFixture.UnityVersion, 2, 64L * 1024 * 1024), source, CancellationToken.None);

            Assert.That(installed.AlreadyInstalled, Is.False);
            Assert.That(source.Called, Is.True, "前提: 古い行を置いた");
            var entry = _c.InspectEntry(A, "u1");
            Assert.That(entry.Class, Is.EqualTo(ContentRetentionClass.Used));
            Assert.That(entry.UseOrder, Is.GreaterThan(0));
            var newMark = JsonUtility.FromJson<ContentInstallReceipt>(File.ReadAllText(Path.Combine(_c.Entry(A, "u1"), "receipt.json"))).installedUtc;
            StringAssert.Contains(newMark, File.ReadAllText(usage));
        }

        // ─── AC15（S10） ───

        [Test]
        public async Task Inspect_ReportsClassOwnersOrderRootsBudgetAndReclaimable()
        {
            await _c.Install(A, "rr");
            await _c.Install(A, "s1", ContentAcquisitionIntent.Speculative);
            await _c.Install(A, "e1");
            var store = _c.Store();
            Assert.That(store.DeclareSelection(OwnerA, A, RootOf(A, "rr")), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.That(store.SetBudget(12345678), Is.EqualTo(ContentRootWriteStatus.Written));

            var snapshot = _c.Store().Inspect();

            var rr = snapshot.Entries.Single(x => x.Revision == "rr");
            var s1 = snapshot.Entries.Single(x => x.Revision == "s1");
            var e1 = snapshot.Entries.Single(x => x.Revision == "e1");
            Assert.That(rr.RootOwners, Is.EqualTo(new[] { OwnerA }));
            Assert.That(s1.Class, Is.EqualTo(ContentRetentionClass.Speculative));
            Assert.That(s1.RootOwners, Is.Empty);
            Assert.That(e1.Class, Is.EqualTo(ContentRetentionClass.Used));
            Assert.That(new[] { rr.UseOrder, s1.UseOrder, e1.UseOrder }, Is.Ordered.Ascending.And.All.GreaterThan(0));
            Assert.That(e1.LastUsedUtc, Is.EqualTo(_c.Now));
            var root = snapshot.Roots.Single();
            Assert.That(new object[] { root.Owner, root.Kind, root.ContentSet, root.Revision, root.Digest, root.LastActivityUtc, root.Lifetime, root.IsActive },
                Is.EqualTo(new object[] { OwnerA, ContentRootKind.Selection, A, "rr", _c.Digest(A, "rr"), _c.Now, TimeSpan.FromDays(14), true }));
            Assert.That(snapshot.BudgetBytes, Is.EqualTo(12345678));
            Assert.That(snapshot.ReclaimableBytes, Is.EqualTo(_c.EntryBytes(A, "s1") + _c.EntryBytes(A, "e1")));
        }

        [Test]
        public async Task Evict_ReasonNamesTheClass()
        {
            await _c.Install(A, "s1", ContentAcquisitionIntent.Speculative);
            await _c.Install(A, "e1");

            var results = _c.Store().Evict(0).Where(x => x.Area == ContentCacheArea.Installed).ToArray();

            Assert.That(results.Select(x => x.Key + ":" + x.Status), Is.EqualTo(new[] { "s1:Deleted", "e1:Deleted" }));
            StringAssert.Contains(nameof(ContentRetentionClass.Speculative), results[0].Reason);
            StringAssert.Contains(nameof(ContentRetentionClass.Used), results[1].Reason);
        }

        // ─── AC16（I1・I2） ───

        // Evict(0) は、有効な根が守る entry と lease を持つ entry を残し、他の正常な entry を全て消してから BudgetUnsatisfied（容量の持ち主つき）。
        // 残す物が無ければ成功する。
        [Test]
        public async Task EvictToZero_KeepsRootsAndLeasedEntries()
        {
            await _c.Install(A, "rr");
            await _c.Install(A, "rl");
            await _c.Install(A, "ro");
            Assert.That(_c.Store().DeclareSelection(OwnerA, A, RootOf(A, "rr")), Is.EqualTo(ContentRootWriteStatus.Written));
            _c.HoldProcessLease(A, "rl");

            var failure = Assert.Throws<ContentDeliveryException>(() => _c.Store().Evict(0))!;

            Assert.That(failure.Code, Is.EqualTo(ContentDeliveryFailureCode.BudgetUnsatisfied));
            Assert.That(_c.Installed(), Is.EqualTo(new[] { A + "/rl", A + "/rr" }));
            var holders = (ContentCapacityHolder[])failure.Data["CapacityHolders"]!;
            Assert.That(holders.Select(x => x.Name + ":" + x.Kind).OrderBy(x => x),
                Is.EqualTo(new[] { "rl:" + ContentCapacityHolderKind.NotReclaimed, "rr:" + ContentCapacityHolderKind.Root }));

            _c.Release();
            Assert.That(_c.Store().ReleaseOwner(OwnerA), Is.EqualTo(ContentRootWriteStatus.Written));
            Assert.DoesNotThrow(() => _c.Store().Evict(0));
            Assert.That(_c.Installed(), Is.Empty);
        }

        /// <summary>content の最初の読みの前に 1 回だけ呼び手の処理を走らせる source（公開の直前の状態を fixture が作る）。</summary>
        private sealed class LeftoverRowSource : IContentArtifactSource
        {
            private readonly IContentArtifactSource _inner;
            private readonly Action _beforeContent;
            internal LeftoverRowSource(IContentArtifactSource inner, Action beforeContent) { _inner = inner; _beforeContent = beforeContent; }
            internal bool Called { get; private set; }

            public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                if (!Called && relativePath.StartsWith("content/", StringComparison.Ordinal))
                {
                    Called = true;
                    _beforeContent();
                }
                return _inner.OpenReadAsync(relativePath, cancellationToken);
            }

            public void Dispose() => _inner.Dispose();
        }
    }
}
