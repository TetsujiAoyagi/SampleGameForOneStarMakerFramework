#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// 選んだ単位の取得（Local の取得元）。選んだ単位に祖先を足し、単位ごとに今の取得を pin で呼ぶ。
    /// 一覧の差の検査は、他に cache へ書く者がいない temp の cache で行う。
    /// </summary>
    public sealed class ContentUnitAcquisitionTests
    {
        private OriginFixture _fixture = null!;
        private string _origin = null!;
        private byte[] _index = null!;
        private string _indexSha = null!;
        private RecordingOrigin _recording = null!;

        [SetUp]
        public void SetUp()
        {
            _fixture = new OriginFixture();
            _origin = _fixture.OriginRoot(1);
            _index = UnitOriginFixture.Publish(_origin);
            _indexSha = ContentDeliveryFiles.Sha256(_index);
            _recording = new RecordingOrigin(ContentOrigins.Directory("o1", _origin));
        }

        [TearDown] public void TearDown() => _fixture.Dispose();

        private Task<ContentUnitAcquisitionResult> Acquire(string[] units, string? indexSha = null, ContentCacheStore? store = null, long budget = 1024 * 1024)
            => ContentUnitAcquisition.AcquireAsync(UnitOriginFixture.Request(indexSha ?? _indexSha, units, budget), _recording.IndexSource(_origin),
                new[] { OriginFixture.Accept(_recording) }, store ?? _fixture.Store(), CancellationToken.None);

        private ContentRevisionIndex Index() => ContentRevisionIndex.Read(_index, _indexSha);

        private string[] InstalledUnits(string? cacheRoot = null)
        {
            var directory = Path.Combine(cacheRoot ?? _fixture.CacheRoot, "installed", OriginFixture.Set);
            return Directory.Exists(directory)
                ? Directory.GetDirectories(directory).Select(Path.GetFileName).Where(x => x.Contains(".u.")).Select(x => x.Substring(x.LastIndexOf('.') + 1))
                    .OrderBy(x => x, StringComparer.Ordinal).ToArray()
                : Array.Empty<string>();
        }

        private string IndexCopy(string? cacheRoot = null)
            => Path.Combine(cacheRoot ?? _fixture.CacheRoot, "indexes", OriginFixture.Set, UnitOriginFixture.Revision + ".json");

        [Test]
        public async Task ChoosingU1_InstallsItsAncestorsAndNeverTouchesU2()
        {
            var result = await Acquire(new[] { "u1" });

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
            Assert.That(result.Selected, Is.EqualTo(new[] { "common", "boot", "group", "u1" }));
            Assert.That(InstalledUnits(), Is.EqualTo(new[] { "boot", "common", "group", "u1" }));
            var u2 = UnitOriginFixture.Identity("u2");
            Assert.That(_recording.Queries.Where(x => x.Contains(u2)), Is.Empty, "u2 の単位の identity を照会しない");
            Assert.That(_recording.Opened.Where(x => x.Contains(u2)), Is.Empty, "u2 の file（manifest を含む）を開かない");
            var allowed = new[] { "common", "boot", "group", "u1" }.Select(UnitOriginFixture.Identity).ToArray();
            Assert.That(_recording.Queries.All(x => allowed.Contains(x)), Is.True, string.Join(",", _recording.Queries));
            Assert.That(_recording.Opened.All(x => x == UnitOriginFixture.Revision + "/revision.json" || allowed.Any(a => x.StartsWith(a + "/"))),
                Is.True, string.Join(",", _recording.Opened));
            Assert.That(_recording.Opened, Does.Contain(UnitOriginFixture.Revision + "/revision.json"));
            Assert.That(File.ReadAllBytes(IndexCopy()), Is.EqualTo(_index), "取得で単位が入ったので索引の写しを置く");
            Assert.That(result.Cache!.Presence, Is.EqualTo(ContentRevisionPresence.Partial));
        }

        [Test]
        public async Task CacheStates_GoFromNoneToPartialToWholeAndBack()
        {
            var store = _fixture.Store();
            Assert.That(ContentUnitAcquisition.Inspect(store, Index()).Presence, Is.EqualTo(ContentRevisionPresence.None));

            await Acquire(new[] { "u1" });
            var partial = ContentUnitAcquisition.Inspect(store, Index());
            Assert.That(partial.Presence, Is.EqualTo(ContentRevisionPresence.Partial));
            Assert.That(partial.Units.Select(x => x.Key + "=" + x.Value), Is.EqualTo(new[]
            {
                "common=True", "boot=True", "group=True", "u2=False", "u1=True"
            }));

            Assert.That((await Acquire(new[] { "u2" })).State, Is.EqualTo(ContentUnitAcquisitionState.Acquired));
            Assert.That(ContentUnitAcquisition.Inspect(store, Index()).Presence, Is.EqualTo(ContentRevisionPresence.Whole));

            // common だけを追い出す（追い出しは古い順なので、common の receipt を一番古くする）。
            MakeOldest(UnitOriginFixture.Identity("common"));
            store.Evict(ManagedBytes() - 1);
            var afterEvict = ContentUnitAcquisition.Inspect(store, Index());
            Assert.That(afterEvict.Presence, Is.EqualTo(ContentRevisionPresence.Partial));
            Assert.That(afterEvict.IsInstalled("common"), Is.False);
            Assert.That(afterEvict.IsInstalled("u1"), Is.True);
        }

        /// <summary>
        /// 索引の版と単位の manifest の版が互いに違い、どちらも実行中の Unity と違う revision を取得できる（OSM は Unity の版で拒まない）。
        /// 公開の組の取得と、供給が使う lease の取得の両方で見る（どちらも索引と単位の manifest を照合しない）。
        /// </summary>
        [Test]
        public async Task AcquiresUnitWhoseManifestUnityDiffersFromIndex()
        {
            const string indexUnity = "6000.5.0f1", manifestUnity = "6000.7.0a1";
            Assume.That(UnityEngine.Application.unityVersion, Is.Not.EqualTo(indexUnity).And.Not.EqualTo(manifestUnity));
            var origin = _fixture.OriginRoot(2);
            var index = UnitOriginFixture.Publish(origin, x => x.unityVersion = indexUnity, manifestUnityVersion: manifestUnity);
            var indexSha = ContentDeliveryFiles.Sha256(index);
            var recording = new RecordingOrigin(ContentOrigins.Directory("o2", origin));

            var result = await ContentUnitAcquisition.AcquireAsync(UnitOriginFixture.Request(indexSha, new[] { "u1" }), recording.IndexSource(origin),
                new[] { OriginFixture.Accept(recording) }, _fixture.Store(), CancellationToken.None);
            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
            Assert.That(InstalledUnits(), Is.EqualTo(new[] { "boot", "common", "group", "u1" }));

            var parsed = ContentRevisionIndex.Read(index, indexSha);
            Assert.That(parsed.UnityVersion, Is.EqualTo(indexUnity));
            using var leased = await ContentUnitAcquisition.AcquireLeasedAsync(parsed, new[] { "u2" }, 2, 1024 * 1024,
                new[] { UnitOriginFixture.Identity("common"), UnitOriginFixture.Identity("boot"), UnitOriginFixture.Identity("u2") },
                new[] { OriginFixture.Accept(recording) }, _fixture.Store(), CancellationToken.None);
            Assert.That(leased.Result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), leased.Result.Reason);
        }

        [Test]
        public async Task IndexDigestMismatch_InstallsNothing()
        {
            var result = await Acquire(new[] { "u1" }, new string('0', 64));
            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.IndexInvalid));
            StringAssert.Contains("DigestMismatch", result.Reason);
            Assert.That(result.Units, Is.Empty);
            Assert.That(InstalledUnits(), Is.Empty);
            Assert.That(File.Exists(IndexCopy()), Is.False);
        }

        [Test]
        public async Task UnitFromAnotherPublication_FailsThatUnitAndStartsNoLaterUnit()
        {
            // boot の公開物を、同じ名前の別の publish の bytes に差し替える（索引の manifest の digest と違う）。
            var boot = Path.Combine(_origin, UnitOriginFixture.Identity("boot"));
            var payload = System.Text.Encoding.UTF8.GetBytes("another publication");
            File.WriteAllBytes(Path.Combine(boot, "content", "payload.bin"), payload);
            File.WriteAllBytes(Path.Combine(boot, "transport.json"), OriginFixture.ManifestBytes(UnitOriginFixture.Identity("boot"), payload));

            var result = await Acquire(new[] { "u1" });

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.UnitFailed));
            Assert.That(result.Units.Select(x => x.Unit + ":" + x.Result.State), Is.EqualTo(new[] { "common:Acquired", "boot:IntegrityFailure" }));
            Assert.That(InstalledUnits(), Is.EqualTo(new[] { "common" }), "install 済みの単位は cache に残る");
            Assert.That(result.Cache!.Presence, Is.EqualTo(ContentRevisionPresence.Partial));
        }

        [Test]
        public async Task TamperedUnitContent_IsNotInstalled()
        {
            var group = Path.Combine(_origin, UnitOriginFixture.Identity("group"), "content", "payload.bin");
            var bytes = File.ReadAllBytes(group);
            bytes[0] ^= 0xff;
            File.WriteAllBytes(group, bytes);

            var result = await Acquire(new[] { "u1" });

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.UnitFailed));
            Assert.That(result.Units.Last().Unit, Is.EqualTo("group"));
            Assert.That(InstalledUnits(), Is.EqualTo(new[] { "boot", "common" }));
            Assert.That(result.Units.Select(x => x.Unit), Has.No.Member("u1"));
        }

        [Test]
        public async Task NoUnitInstalled_LeavesNoIndexCopy()
        {
            var common = Path.Combine(_origin, UnitOriginFixture.Identity("common"), "content", "payload.bin");
            File.WriteAllText(common, "tampered");

            var result = await Acquire(new[] { "u1" });

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.UnitFailed));
            Assert.That(InstalledUnits(), Is.Empty);
            Assert.That(File.Exists(IndexCopy()), Is.False);
            Assert.That(_fixture.Store().WriteRevisionIndex(OriginFixture.Set, UnitOriginFixture.Revision, _index, 1024 * 1024, Array.Empty<string>()), Is.False,
                "単位の無い revision の写しは cache も書かない");
        }

        [Test]
        public async Task OwnInstalls_DoNotEvictUnitsOfTheSameSet()
        {
            // 予算を 4 つの単位と索引の写しがちょうど入る大きさにし、無関係の revision を「一番新しい」ものとして置く（追い出しは古い順なので、
            // 保護が無ければ先に入れた祖先の単位が追い出される）。
            var (fourUnits, indexCopy) = await TrialSizes();
            var other = _fixture.OriginRoot(2);
            var otherDigest = OriginFixture.Publish(other, "unrelated", new string('x', 200));
            var store = _fixture.Store();
            var otherResult = await ContentAcquisition.AcquireAsync(_fixture.Request(new ContentPin("unrelated", otherDigest)),
                new[] { OriginFixture.Accept(ContentOrigins.Directory("o2", other)) }, store, CancellationToken.None);
            Assert.That(otherResult.State, Is.EqualTo(ContentAcquisitionState.Acquired));
            SetInstalledUtc("unrelated", new DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Utc));

            var result = await Acquire(new[] { "u1" }, store: store, budget: fourUnits + indexCopy);

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
            Assert.That(InstalledUnits(), Is.EqualTo(new[] { "boot", "common", "group", "u1" }));
            Assert.That(Directory.Exists(Path.Combine(_fixture.CacheRoot, "installed", OriginFixture.Set, "unrelated")), Is.False);
            Assert.That(File.ReadAllBytes(IndexCopy()), Is.EqualTo(_index));
        }

        [Test]
        public async Task BudgetHoldingTheUnitsAndTheIndexCopy_Acquires()
        {
            // 境界の正例: 4 つの単位と索引の写しがちょうど入る予算。成功の後の実使用量も予算に収まる。
            var (fourUnits, indexCopy) = await TrialSizes();

            var result = await Acquire(new[] { "u1" }, budget: fourUnits + indexCopy);

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
            Assert.That(File.ReadAllBytes(IndexCopy()), Is.EqualTo(_index));
            Assert.That(ManagedBytes(), Is.LessThanOrEqualTo(fourUnits + indexCopy));
            Assert.That((await Acquire(new[] { "u1" }, budget: fourUnits + indexCopy)).State, Is.EqualTo(ContentUnitAcquisitionState.Acquired),
                "取り直しは同じ写しを書き直さず、余分な空きを求めない");
        }

        [Test]
        public async Task BudgetHoldingOnlyTheUnits_IsNotAcquired()
        {
            // 境界の負例: 単位の payload だけが入る予算。単位の install は全て通るが、索引の写しが入らないので成功にしない。
            var (fourUnits, indexCopy) = await TrialSizes();

            var result = await Acquire(new[] { "u1" }, budget: fourUnits);

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Incomplete), result.Reason);
            StringAssert.Contains("BudgetUnsatisfied", result.Reason);
            Assert.That(result.Units.Select(x => x.Result.State), Is.All.EqualTo(ContentAcquisitionState.Acquired));
            Assert.That(InstalledUnits(), Is.EqualTo(new[] { "boot", "common", "group", "u1" }), "部分取得の payload は消さない");
            Assert.That(File.Exists(IndexCopy()), Is.False);
            Assert.That(ManagedBytes(), Is.LessThanOrEqualTo(fourUnits));

            var again = await Acquire(new[] { "u1" }, budget: fourUnits + indexCopy);
            Assert.That(again.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), again.Reason);
            Assert.That(File.ReadAllBytes(IndexCopy()), Is.EqualTo(_index), "同じ索引の digest の取り直しで写しだけを置き直せる");
        }

        [Test]
        public async Task IndexCopyThatCannotBeWritten_IsNotAcquired()
        {
            // 写しの path を directory で塞ぎ、写しの書き込みを IO の失敗にする。
            Directory.CreateDirectory(IndexCopy());

            var result = await Acquire(new[] { "u1" });

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Incomplete), result.Reason);
            StringAssert.Contains("IoFailure", result.Reason);
            Assert.That(InstalledUnits(), Is.EqualTo(new[] { "boot", "common", "group", "u1" }), "部分取得の payload は消さない");
            Assert.That(File.Exists(IndexCopy()), Is.False);
        }

        [Test]
        public async Task BudgetThatCannotHoldTheSet_FailsInsteadOfEvictingAnAncestor()
        {
            var trial = Path.Combine(_fixture.Root, "trial");
            await Acquire(new[] { "u1" }, store: new ContentCacheStore(trial));
            var fourUnits = TreeBytes(Path.Combine(trial, "installed"));

            var result = await Acquire(new[] { "u1" }, budget: fourUnits - 1);

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.UnitFailed));
            Assert.That(result.Units.Last().Unit, Is.EqualTo("u1"));
            StringAssert.Contains("BudgetUnsatisfied", result.Units.Last().Result.Reason);
            Assert.That(InstalledUnits(), Is.EqualTo(new[] { "boot", "common", "group" }), "祖先の単位を追い出さない");
        }

        [Test]
        public async Task ProtectionEndsWithTheAcquisition_AndTheIndexCopyLeavesWithTheLastUnit()
        {
            var store = _fixture.Store();
            await Acquire(new[] { "u1" });
            var installed = TreeBytes(Path.Combine(_fixture.CacheRoot, "installed"));
            Assert.That(new FileInfo(IndexCopy()).Length, Is.GreaterThan(0));

            // 写しは使用量に数える: installed の bytes ちょうどの予算でも、写しの分だけ追い出しが要る。
            var partial = store.Evict(installed);
            Assert.That(partial.Count(x => x.Status == ContentDeleteStatus.Deleted), Is.GreaterThan(0));
            Assert.That(InstalledUnits(), Is.Not.Empty);
            Assert.That(File.Exists(IndexCopy()), Is.True, "単位が 1 つでも残る間は写しが残る");

            // 保護は取得の呼び出しの間だけ: 取得の後の予算 0 の追い出しは、登録していない単位を全て消せる。
            store.Evict(0);
            Assert.That(InstalledUnits(), Is.Empty);
            Assert.That(File.Exists(IndexCopy()), Is.False, "最後の単位を消した transaction の後に写しが無い");
        }

        [Test]
        public async Task UnknownUnitOrMismatchedRequest_IsRejectedBeforeInstalling()
        {
            Assert.That((await Acquire(new[] { "nowhere" })).State, Is.EqualTo(ContentUnitAcquisitionState.IndexInvalid));
            var request = new ContentUnitAcquisitionRequest("otherset", OriginFixture.Target, 2, UnitOriginFixture.Revision,
                _indexSha, new[] { "u1" }, 1024 * 1024);
            var result = await ContentUnitAcquisition.AcquireAsync(request, _recording.IndexSource(_origin), new[] { OriginFixture.Accept(_recording) },
                _fixture.Store(), CancellationToken.None);
            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.IndexInvalid));
            Assert.That(InstalledUnits(), Is.Empty);
            Assert.Throws<ArgumentException>(() => UnitOriginFixture.Request(_indexSha, Array.Empty<string>()));
        }

        // ─── 組の確認（HANDOFF S4-3c-3 の I2・A1-11） ───

        private void Republish(Func<string, int>? sizeOf = null, Action<ContentRevisionIndexFile>? change = null)
        {
            _index = UnitOriginFixture.Publish(_origin, change, 64, sizeOf);
            _indexSha = ContentDeliveryFiles.Sha256(_index);
        }

        // 単位の組と同じ cache に、目的 build の entry（回収の候補）を製品の取得で入れる。
        private async Task InstallWhole(string name, int payload)
        {
            var digest = OriginFixture.Publish(_origin, name, new string('w', payload));
            var result = await ContentAcquisition.AcquireAsync(_fixture.Request(new ContentPin(name, digest), 64L * 1024 * 1024),
                new[] { OriginFixture.Accept(ContentOrigins.Directory("o1", _origin)) }, _fixture.Store(), CancellationToken.None);
            Assert.That(result.State, Is.EqualTo(ContentAcquisitionState.Acquired), result.Reason);
        }

        private string EntryPath(string name) => Path.Combine(_fixture.CacheRoot, "installed", OriginFixture.Set, name);

        private string UnitEntry(string unit) => EntryPath(UnitOriginFixture.Identity(unit));

        // 供給の要求の入口（写しを置かない）。組は索引の祖先を足した登録の順で渡す。
        private async Task<ContentUnitAcquisitionResult> AcquireLeased(string[] units, long budget)
        {
            var index = Index();
            var selected = index.WithAncestors(units);
            using var leased = await ContentUnitAcquisition.AcquireLeasedAsync(index, selected, 2, budget,
                selected.Select(x => index.FindUnit(x)!.Identity).ToArray(), new[] { OriginFixture.Accept(_recording) }, _fixture.Store(),
                CancellationToken.None, ContentAcquisitionIntent.Demand);
            return leased.Result;
        }

        private string[] Evicted()
            => _fixture.Store().Inspect().LastSweep!.Results
                .Where(x => x.Area == ContentCacheArea.Installed && x.Status == ContentDeleteStatus.Deleted && x.Reason.StartsWith("Evicted", StringComparison.Ordinal))
                .Select(x => x.Key).ToArray();

        // (c) u1 相当の最初の単位は候補を 1 件回収すれば入るが、組の下限は候補を全て回収しても入らない → 追い出し 0 件、単位も入らずに失敗する。
        // 公開の組の取得と供給の要求の両方の入口。
        [TestCase("PublicSet")]
        [TestCase("SupplyDemand")]
        public async Task InfeasibleSet_EvictsNothingAndInstallsNothing(string entry)
        {
            Republish(name => name switch { "common" => 500, "boot" => 500, "u2" => 5000, _ => 64 });
            await InstallWhole("c1", 600);
            var used = ManagedBytes();
            var c1 = TreeBytes(EntryPath("c1"));
            var budget = used + 1000;
            Assert.That(used + 500 + 1400 - c1, Is.LessThanOrEqualTo(budget), "前提: 最初の単位（common）は c1 を回収すれば入る");
            Assert.That(used + 500 + 500 + 5000 - c1, Is.GreaterThan(budget), "前提: 組の下限は候補を全て回収しても入らない");

            var result = entry == "PublicSet" ? await Acquire(new[] { "u2" }, budget: budget) : await AcquireLeased(new[] { "u2" }, budget);

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.UnitFailed), result.Reason);
            Assert.That(result.Units, Is.Empty, "単位の取得を始めていない");
            StringAssert.Contains("BudgetUnsatisfied", result.Reason);
            Assert.That(result.CapacityHolders.Select(x => x.Name), Does.Contain("c1"));
            Assert.That(Evicted(), Is.Empty);
            Assert.That(Directory.Exists(EntryPath("c1")), Is.True);
            Assert.That(InstalledUnits(), Is.Empty);
        }

        // (e) 確定した破損の大きな entry が在る cache で、片付けの後なら入る組 → 組の確認が拒まない（確認は片付けの後の使用量で行う）。
        [Test]
        public async Task SetCheck_RunsAfterTheSweep()
        {
            await InstallWhole("rbad", 30000);
            File.WriteAllText(Path.Combine(EntryPath("rbad"), "receipt.json"), "{ broken");
            var damaged = TreeBytes(EntryPath("rbad"));
            var budget = ManagedBytes() - damaged + 12000;
            Assert.That(ManagedBytes() + 4 * 64 + _index.LongLength, Is.GreaterThan(budget), "前提: 片付けの前の使用量では入らない");

            var result = await Acquire(new[] { "u1" }, budget: budget);

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
            Assert.That(Directory.Exists(EntryPath("rbad")), Is.False, "片付けが隔離した");
        }

        // (f) 組の単位が全て正常に installed で、同じ bytes の索引の写しも在り、使用量が既に予算を超えている → 確認は拒まず、組は成功する。
        [Test]
        public async Task SetCheck_ReservesNothingForAFullyInstalledSet()
        {
            Assert.That((await Acquire(new[] { "u1" })).State, Is.EqualTo(ContentUnitAcquisitionState.Acquired));
            var budget = ManagedBytes() - 1;

            var again = await Acquire(new[] { "u1" }, budget: budget);
            var leased = await AcquireLeased(new[] { "u1" }, budget);

            Assert.That(again.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), again.Reason);
            Assert.That(leased.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), leased.Reason);
            Assert.That(again.Units.Select(x => x.Result.State), Is.All.EqualTo(ContentAcquisitionState.AlreadyInstalled));
        }

        // (g) 索引の予約は WriteRevisionIndex と同じ規則で、片付けの後の状態から数える。予算は「組の content の bytes だけなら候補を回収して入るが、
        // 索引の bytes を足すと候補を全て回収しても入らない」値。(g1) 同じ bytes の写しが在る → 予約 0 で成功。(g2) 違う bytes の写し → 追い出し 0 件で失敗。
        // (g3) その revision の最後の単位が確定した破損で、片付けが隔離して写しも消える → 追い出し 0 件で失敗。
        // (g4) 同じ bytes の写しが在り（予約 0）、その revision の installed の単位が全て候補（組の単位と祖先は installed でない。祖先が前に回収された後の形）
        // → 写しを「残る（予約 0）」と「消える（回収できる）」の両方には数えない。候補を全て回収すると写しも消えて索引の書き直しが要る、入らない組なので、
        // 追い出し 0 件で失敗する（両方に数えると、候補を消して単位を入れてから、索引の写しの確保で失敗する）。
        [TestCase("g1-same-copy")]
        [TestCase("g2-different-copy")]
        [TestCase("g3-copy-swept-with-the-last-unit")]
        [TestCase("g4-same-copy-of-a-revision-whose-units-are-all-candidates")]
        public async Task SetCheck_ReservesTheIndexLikeWriteRevisionIndex(string shape)
        {
            // 索引の bytes を単位ごとの上乗せ（manifest・receipt・marker）より十分大きくする（u1 の root を足して索引を太らせる）。
            Republish(change: file =>
            {
                var u1 = file.units.Single(x => x.name == "u1");
                u1.roots = u1.roots.Concat(Enumerable.Range(0, 1500).Select(i => new ContentTransportIndexEntry
                    { logicalKey = "Pad" + i.ToString("D4"), kind = "Object", representation = "Full" })).ToArray();
            });
            Assert.That((await Acquire(new[] { "u1" }, budget: 64L * 1024 * 1024)).State, Is.EqualTo(ContentUnitAcquisitionState.Acquired));
            await InstallWhole("c1", 600);
            var copy = IndexCopy();
            Assert.That(File.ReadAllBytes(copy), Is.EqualTo(_index), "前提: 同じ bytes の写しが在る");
            var installedUnits = new[] { "common", "boot", "group", "u1" };
            long candidates;
            long usedAfterSweep;
            int pendingUnits;
            long copies = 0;
            var unitRecords = Path.Combine(_fixture.CacheRoot, "indexes", OriginFixture.Set, UnitOriginFixture.Revision + ".units");
            if (shape.StartsWith("g4", StringComparison.Ordinal))
            {
                // 組 [u2] の単位（common・boot・u2）は installed でなく、その revision に残る単位（group・u1）は全て候補。
                foreach (var unit in new[] { "common", "boot" }) Directory.Delete(UnitEntry(unit), true);
                usedAfterSweep = ManagedBytes();
                candidates = TreeBytes(EntryPath("c1")) + TreeBytes(UnitEntry("group")) + TreeBytes(UnitEntry("u1"));
                copies = new FileInfo(copy).Length + TreeBytes(unitRecords);
                pendingUnits = 3;
            }
            else if (shape.StartsWith("g3", StringComparison.Ordinal))
            {
                foreach (var unit in installedUnits) File.WriteAllText(Path.Combine(UnitEntry(unit), "receipt.json"), "{ broken");
                usedAfterSweep = ManagedBytes() - installedUnits.Sum(x => TreeBytes(UnitEntry(x))) - new FileInfo(copy).Length;
                candidates = TreeBytes(EntryPath("c1"));
                pendingUnits = 3;
            }
            else
            {
                if (shape.StartsWith("g2", StringComparison.Ordinal))
                {
                    var changed = File.ReadAllBytes(copy);
                    changed[0] ^= 0x20;
                    File.WriteAllBytes(copy, changed);
                }
                usedAfterSweep = ManagedBytes();
                candidates = TreeBytes(EntryPath("c1")) + TreeBytes(UnitEntry("group")) + TreeBytes(UnitEntry("u1"));
                pendingUnits = 1;
            }
            var pendingContent = pendingUnits * 64L;
            var allowance = 1500L * pendingUnits + 500;
            var budget = usedAfterSweep + pendingContent - candidates - copies + allowance;
            if (shape.StartsWith("g4", StringComparison.Ordinal))
            {
                Assert.That(usedAfterSweep + pendingContent - candidates - copies, Is.LessThanOrEqualTo(budget),
                    "前提: 写しを予約 0 と回収できる量の両方に数えると、確認を通る");
                Assert.That(usedAfterSweep + pendingContent - candidates, Is.GreaterThan(budget), "前提: 写しを残すなら、候補を全て回収しても入らない");
                Assert.That(usedAfterSweep + pendingContent - candidates - copies + _index.LongLength, Is.GreaterThan(budget),
                    "前提: 写しも消えるなら、索引の書き直しの予約で入らない");
            }
            else
            {
                Assert.That(usedAfterSweep + pendingContent - candidates, Is.LessThanOrEqualTo(budget), "前提: content だけなら候補を回収して入る");
                Assert.That(usedAfterSweep + pendingContent + _index.LongLength - candidates, Is.GreaterThan(budget), "前提: 索引を足すと入らない");
            }
            var c1Before = TreeBytes(EntryPath("c1"));

            var result = await Acquire(new[] { "u2" }, budget: budget);

            if (shape.StartsWith("g1", StringComparison.Ordinal))
            {
                Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
                Assert.That(TreeBytes(UnitEntry("u2")) - 64, Is.LessThanOrEqualTo(allowance), "成功する側の実際の予約（上乗せ）も予算に入る");
                return;
            }
            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.UnitFailed), result.Reason);
            StringAssert.Contains("BudgetUnsatisfied", result.Reason);
            Assert.That(result.Units, Is.Empty, "始めた単位は 0 件");
            Assert.That(Evicted(), Is.Empty, "追い出しは 0 件");
            Assert.That(TreeBytes(EntryPath("c1")), Is.EqualTo(c1Before), "正常な候補は bytes が同じまま在る");
            if (shape.StartsWith("g3", StringComparison.Ordinal))
            {
                Assert.That(InstalledUnits(), Is.Empty, "片付けが壊れた単位を隔離した");
                Assert.That(File.Exists(copy), Is.False, "最後の単位と一緒に写しも消えた");
            }
            else if (shape.StartsWith("g4", StringComparison.Ordinal))
            {
                Assert.That(InstalledUnits(), Is.EqualTo(new[] { "group", "u1" }), "その revision の候補の単位も消えていない");
                Assert.That(File.ReadAllBytes(copy), Is.EqualTo(_index), "写しも残る");
            }
            else Assert.That(InstalledUnits(), Is.EqualTo(new[] { "boot", "common", "group", "u1" }));
        }

        // (i) 単位が installed かは、名前の在否でなく receipt の digest と target の一致で数える（digest の違う同名の entry は「installed でない」）。
        [Test]
        public async Task SetCheck_CountsUnitsByReceiptDigest()
        {
            Republish(name => name == "u2" ? 20000 : 64);
            var other = _fixture.OriginRoot(2);
            var otherDigest = OriginFixture.Publish(other, UnitOriginFixture.Identity("u2"), "another publication");
            var otherResult = await ContentAcquisition.AcquireAsync(_fixture.Request(new ContentPin(UnitOriginFixture.Identity("u2"), otherDigest)),
                new[] { OriginFixture.Accept(ContentOrigins.Directory("o2", other)) }, _fixture.Store(), CancellationToken.None);
            Assert.That(otherResult.State, Is.EqualTo(ContentAcquisitionState.Acquired), "前提: 同じ名前で digest の違う entry");
            var budget = ManagedBytes() + 2 * 64 + _index.LongLength + 4000;

            var result = await Acquire(new[] { "u2" }, budget: budget);

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.UnitFailed), result.Reason);
            StringAssert.Contains("BudgetUnsatisfied", result.Reason);
            Assert.That(result.Units, Is.Empty, "名前で数えると確認を通り、単位の取得が始まる");
        }

        // (j) 確認の失敗は、公開の組の取得の実際の結果（UnitFailed・Units が 0 件・CapacityHolders が 1 件以上）から読める。
        [Test]
        public async Task SetCheckFailure_IsReadFromTheResult()
        {
            await InstallWhole("c1", 600);
            var store = _fixture.Store();
            var c1Digest = OriginFixture.Publish(_origin, "c1", new string('w', 600));
            Assert.That(store.DeclareSelection("owner", OriginFixture.Set, new ContentRetentionRoot(OriginFixture.Set, "c1", c1Digest)),
                Is.EqualTo(ContentRootWriteStatus.Written));

            var result = await Acquire(new[] { "u1" }, budget: ManagedBytes());

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.UnitFailed), result.Reason);
            Assert.That(result.Units, Is.Empty);
            var holder = result.CapacityHolders.Single(x => x.Name == "c1");
            Assert.That(holder.Kind, Is.EqualTo(ContentCapacityHolderKind.Root));
            Assert.That(holder.RootOwners, Is.EqualTo(new[] { "owner" }));
            Assert.That(holder.Bytes, Is.EqualTo(TreeBytes(EntryPath("c1"))));
        }

        // AC8（I3）: 確認を通る組の最後の単位の確保で回収する候補の削除を、別の process の模擬の lease が拒む → 組は失敗し、入った単位は検証を通り、
        // 先の単位の確保で消えた entry は戻らず、staging は次の片付けの後に空。
        [Test]
        public async Task SetFailingAfterTheCheck_IsNotRolledBack()
        {
            Republish(name => name switch { "common" => 4000, "boot" => 100, "u2" => 4000, _ => 64 });
            await InstallWhole("c1", 4000);
            await InstallWhole("c2", 4000);
            using (OneStarMaker.Runtime.BuildContent.RevisionProcessLease.AcquireRead("c2", OriginFixture.Target, Path.Combine(EntryPath("c2"), "content")))
            {
                var result = await Acquire(new[] { "u2" }, budget: ManagedBytes() + 2000);

                Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.UnitFailed), result.Reason);
                Assert.That(result.Units.Select(x => x.Unit + ":" + x.Result.State).Take(2), Is.EqualTo(new[] { "common:Acquired", "boot:Acquired" }));
                Assert.That(result.Units.Last().Unit, Is.EqualTo("u2"));
                Assert.That(result.Units.Last().Result.State, Is.Not.EqualTo(ContentAcquisitionState.Acquired));
            }
            Assert.That(InstalledUnits(), Is.EqualTo(new[] { "boot", "common" }), "入った単位は巻き戻さない");
            var store = _fixture.Store();
            foreach (var unit in new[] { "common", "boot" })
            {
                var identity = UnitOriginFixture.Identity(unit);
                Assert.DoesNotThrow(() => store.ValidateInstalled(UnitEntry(unit), Index().FindUnit(unit)!.ManifestSha256, OriginFixture.Set, identity,
                    OriginFixture.Target));
            }
            Assert.That(Directory.Exists(EntryPath("c1")), Is.False, "先の単位の確保で消えた entry は戻らない");
            Assert.That(Directory.Exists(EntryPath("c2")), Is.True);
            store.Evict(long.MaxValue);
            Assert.That(_fixture.Staging(), Is.Empty);
        }

        // 別の cache root で u1 を取り、4 つの単位の installed の bytes と索引の写しの bytes を測る（root の path の長さは cache と同じ）。
        private async Task<(long Units, long IndexCopy)> TrialSizes()
        {
            var trial = Path.Combine(_fixture.Root, "trial");
            var result = await Acquire(new[] { "u1" }, store: new ContentCacheStore(trial));
            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
            var units = TreeBytes(Path.Combine(trial, "installed"));
            var indexCopy = new FileInfo(IndexCopy(trial)).Length;
            Assert.That(indexCopy, Is.EqualTo(_index.LongLength));
            return (units, indexCopy);
        }

        private long ManagedBytes()
            => new[] { "installed", "staging", "tombstone", "indexes" }.Sum(x => TreeBytes(Path.Combine(_fixture.CacheRoot, x)));

        private static long TreeBytes(string root)
            => Directory.Exists(root) ? Directory.GetFiles(root, "*", SearchOption.AllDirectories).Sum(x => new FileInfo(x).Length) : 0;

        private void MakeOldest(string revision) => SetInstalledUtc(revision, new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        private void SetInstalledUtc(string revision, DateTime value)
        {
            var path = Path.Combine(_fixture.CacheRoot, "installed", OriginFixture.Set, revision, "receipt.json");
            var receipt = UnityEngine.JsonUtility.FromJson<ContentInstallReceipt>(File.ReadAllText(path));
            receipt.installedUtc = value.ToString("O");
            File.WriteAllText(path, UnityEngine.JsonUtility.ToJson(receipt, true));
        }
    }
}
