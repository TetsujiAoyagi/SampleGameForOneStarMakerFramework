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

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// bootstrap の組の取得（AC-A5）と組の進捗（AC-A6）。期待は publish した索引の bytes と fixture の file から test が独立に導き、
    /// 製品の <see cref="ContentRevisionIndex.WithAncestors"/> を期待に使わない。
    /// </summary>
    public sealed class ContentUnitSetAcquisitionTests
    {
        private OriginFixture _fixture = null!;
        private string _origin = null!;
        private byte[] _index = null!;
        private string _indexSha = null!;

        [SetUp]
        public void SetUp()
        {
            _fixture = new OriginFixture();
            _origin = _fixture.OriginRoot(1);
        }

        [TearDown] public void TearDown() => _fixture.Dispose();

        private void Publish(Func<string, int>? sizes = null)
        {
            _index = UnitOriginFixture.Publish(_origin, payloadBytesOf: sizes);
            _indexSha = ContentDeliveryFiles.Sha256(_index);
        }

        // 索引の JSON の親の欄だけから、単位の祖先の閉包（祖先 → 子の順）を導く。
        private string[] Closure(string unit)
        {
            var file = JsonUtility.FromJson<ContentRevisionIndexFile>(System.Text.Encoding.UTF8.GetString(_index));
            var parents = file.units.ToDictionary(x => x.name, x => x.parent);
            var chain = new List<string>();
            for (var current = unit; current.Length != 0; current = parents[current]) chain.Insert(0, current);
            return chain.ToArray();
        }

        private Task<ContentUnitAcquisitionResult> Acquire(RecordingOrigin recording, string[] units, IProgress<ContentUnitAcquisitionProgress>? progress = null,
            Action? afterIndexSaved = null)
            => ContentUnitAcquisition.AcquireAsync(UnitOriginFixture.Request(_indexSha, units), recording.IndexSource(_origin),
                new[] { OriginFixture.Accept(recording) }, _fixture.Store(), CancellationToken.None, progress, afterIndexSaved);

        private RecordingOrigin Origin() => new(ContentOrigins.Directory("o1", _origin));

        private string ReceiptPath(string unit)
            => Path.Combine(_fixture.CacheRoot, "installed", OriginFixture.Set, UnitOriginFixture.Identity(unit), "receipt.json");

        private string[] InstalledByReceipt()
            => UnitOriginFixture.Tree.Select(x => x.Name).Where(x => File.Exists(ReceiptPath(x))).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        private string IndexCopy() => Path.Combine(_fixture.CacheRoot, "indexes", OriginFixture.Set, UnitOriginFixture.Revision + ".json");

        [Test]
        public async Task EmptyCache_ChoosingBoot_InstallsOnlyItsClosureAndTouchesNothingElse()
        {
            Publish();
            var expected = Closure("boot");
            Assert.That(expected, Is.EqualTo(new[] { "common", "boot" }), "fixture の木");
            var recording = Origin();

            var result = await Acquire(recording, new[] { "boot" });

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
            Assert.That(InstalledByReceipt(), Is.EqualTo(expected.OrderBy(x => x, StringComparer.Ordinal).ToArray()));
            var allowed = expected.Select(UnitOriginFixture.Identity).ToArray();
            Assert.That(recording.Queries.All(allowed.Contains), Is.True, string.Join(",", recording.Queries));
            Assert.That(recording.Opened.All(x => x == UnitOriginFixture.Revision + "/revision.json" || allowed.Any(a => x.StartsWith(a + "/"))),
                Is.True, string.Join(",", recording.Opened));
        }

        [Test]
        public async Task CacheWithCommonOnly_TakesOnlyBootAndLeavesCommonUntouched()
        {
            Publish();
            Assert.That((await Acquire(Origin(), new[] { "common" })).State, Is.EqualTo(ContentUnitAcquisitionState.Acquired));
            var commonReceipt = File.ReadAllBytes(ReceiptPath("common"));
            var recording = Origin();

            var result = await Acquire(recording, new[] { "boot" });

            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
            var common = UnitOriginFixture.Identity("common");
            Assert.That(recording.Queries.Where(x => x == common), Is.Empty, "common を照会しない");
            Assert.That(recording.Opened.Where(x => x.StartsWith(common + "/")), Is.Empty, "common の file を開かない");
            Assert.That(recording.Queries, Is.EqualTo(new[] { UnitOriginFixture.Identity("boot") }));
            Assert.That(File.ReadAllBytes(ReceiptPath("common")), Is.EqualTo(commonReceipt), "common を取り直さない");
            Assert.That(InstalledByReceipt(), Is.EqualTo(new[] { "boot", "common" }));
        }

        [Test]
        public async Task UnitRemovedAfterTheIndexCopyWasSaved_IsIncomplete()
        {
            Publish();
            var calls = 0;
            var copyPresent = false;
            var result = await Acquire(Origin(), new[] { "boot" }, afterIndexSaved: () =>
            {
                calls++;
                copyPresent = File.Exists(IndexCopy());
                Directory.Delete(Path.GetDirectoryName(ReceiptPath("boot"))!, true);
            });

            Assert.That(calls, Is.EqualTo(1));
            Assert.That(copyPresent, Is.True, "hook は索引の写しを置いた後に呼ばれる");
            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Incomplete), result.Reason);
            Assert.That(File.Exists(ReceiptPath("boot")), Is.False);
            Assert.That(result.Cache, Is.Not.Null);
            Assert.That(result.Cache!.IsInstalled("boot"), Is.False, "結果の cache の状態が欠けを示す");
            Assert.That(result.Cache.IsInstalled("common"), Is.True);
        }

        [Test]
        public async Task CacheLockHeldWhileConfirming_IsIncompleteWithoutThrowing()
        {
            Publish();
            FileStream? held = null;
            var calls = 0;
            // 待ちの上限 0 で「待っても取れない」を即座に作る。
            using var noWait = ContentCacheTestWaiting.NoWait();
            try
            {
                var result = await Acquire(Origin(), new[] { "boot" }, afterIndexSaved: () =>
                {
                    calls++;
                    held = new FileStream(Path.Combine(_fixture.CacheRoot, "control", "transaction.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                });
                Assert.That(calls, Is.EqualTo(1));
                Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Incomplete), result.Reason);
                Assert.That(result.Cache, Is.Null);
            }
            finally { held?.Dispose(); }
        }

        // ─── 進捗（AC-A6） ───

        private static readonly Dictionary<string, int> Sizes = new() { ["common"] = 64, ["boot"] = 128, ["group"] = 256, ["u1"] = 512, ["u2"] = 96 };

        private long FileSize(string unit)
            => new FileInfo(Path.Combine(_origin, UnitOriginFixture.Identity(unit), "content", "payload.bin")).Length;

        private sealed class Recorder : IProgress<ContentUnitAcquisitionProgress>
        {
            internal List<ContentUnitAcquisitionProgress> Reports { get; } = new();
            public void Report(ContentUnitAcquisitionProgress value) { lock (Reports) Reports.Add(value); }
        }

        private void AssertReports(IReadOnlyList<ContentUnitAcquisitionProgress> reports, string[] set, string[] pending)
        {
            var total = pending.Sum(FileSize);
            Assert.That(reports, Is.Not.Empty);
            foreach (var report in reports)
            {
                Assert.That(pending, Does.Contain(report.Unit), "installed の単位は報告しない");
                Assert.That(report.UnitTotalBytes, Is.EqualTo(FileSize(report.Unit)), report.Unit);
                Assert.That(report.SetTotalBytes, Is.EqualTo(total));
                Assert.That(report.UnitCount, Is.EqualTo(set.Length));
                Assert.That(report.UnitPosition, Is.EqualTo(Array.IndexOf(set, report.Unit) + 1), report.Unit);
                var before = pending.TakeWhile(x => x != report.Unit).Sum(FileSize);
                Assert.That(report.SetDeliveredBytes, Is.EqualTo(before + report.UnitDeliveredBytes), report.Unit);
            }
            var last = reports[reports.Count - 1];
            Assert.That(last.SetDeliveredBytes, Is.EqualTo(total));
            Assert.That(last.SetTotalBytes, Is.EqualTo(total));
            Assert.That(reports.Select(x => x.Unit).Distinct(), Is.EqualTo(pending), "単位の順に報告する");
        }

        [Test]
        public async Task Progress_EmptyCache_SumsTheSetAndEndsAtTheTotal()
        {
            Publish(x => Sizes[x]);
            var set = Closure("u1");
            var recorder = new Recorder();
            var result = await Acquire(Origin(), new[] { "u1" }, recorder);
            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
            AssertReports(recorder.Reports, set, set);
        }

        [Test]
        public async Task Progress_PartialCache_LeavesTheInstalledUnitOutOfTheTotal()
        {
            Publish(x => Sizes[x]);
            Assert.That((await Acquire(Origin(), new[] { "common" })).State, Is.EqualTo(ContentUnitAcquisitionState.Acquired));
            var set = Closure("u1");
            var recorder = new Recorder();
            var result = await Acquire(Origin(), new[] { "u1" }, recorder);
            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
            AssertReports(recorder.Reports, set, set.Where(x => x != "common").ToArray());
        }

        [Test]
        public async Task Progress_AllInstalled_ReportsNothing()
        {
            Publish(x => Sizes[x]);
            Assert.That((await Acquire(Origin(), new[] { "u1" })).State, Is.EqualTo(ContentUnitAcquisitionState.Acquired));
            var recorder = new Recorder();
            var result = await Acquire(Origin(), new[] { "u1" }, recorder);
            Assert.That(result.State, Is.EqualTo(ContentUnitAcquisitionState.Acquired), result.Reason);
            Assert.That(recorder.Reports.Where(x => x.SetTotalBytes != 0), Is.Empty);
        }
    }
}
