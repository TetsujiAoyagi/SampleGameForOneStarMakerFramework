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
            var request = new ContentUnitAcquisitionRequest("otherset", OriginFixture.Target, OriginFixture.UnityVersion, 2, UnitOriginFixture.Revision,
                _indexSha, new[] { "u1" }, 1024 * 1024);
            var result = await ContentUnitAcquisition.AcquireAsync(request, _recording.IndexSource(_origin), new[] { OriginFixture.Accept(_recording) },
                _fixture.Store(), CancellationToken.None);
            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.IndexInvalid));
            Assert.That(InstalledUnits(), Is.Empty);
            Assert.Throws<ArgumentException>(() => UnitOriginFixture.Request(_indexSha, Array.Empty<string>()));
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
