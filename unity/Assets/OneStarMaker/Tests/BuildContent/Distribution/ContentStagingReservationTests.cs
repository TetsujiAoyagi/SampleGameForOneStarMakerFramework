#nullable enable

using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>予約の生存の判定と記録の読み（HANDOFF CONTENT_CACHE_LOCK の A1-2・§2.1 の表）。test が生存の file の handle を直接持つ。</summary>
    public sealed class ContentStagingReservationTests
    {
        private string _root = null!;
        private ContentCacheConcurrencyTests.Acl _acl = null!;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "osm-rsv", Guid.NewGuid().ToString("N").Substring(0, 10), "staging");
            Directory.CreateDirectory(_root);
            _acl = new ContentCacheConcurrencyTests.Acl();
        }

        [TearDown]
        public void TearDown()
        {
            _acl.Dispose();
            Directory.Delete(Path.GetDirectoryName(_root)!, true);
        }

        private static ContentReservationRecord Record(string kind = ContentReservationKinds.Transfer, long bytes = 10) => new()
        {
            kind = kind, contentSet = "set", revision = "r1", digest = new string('a', 64), target = "StandaloneWindows64-Player",
            intent = "Demand", bytes = bytes,
        };

        [Test]
        public void Liveness_IsJudgedByTheLivenessFileOnly()
        {
            var guid = Guid.NewGuid().ToString("N");
            var lockPath = Path.Combine(_root, guid + ContentStagingReservation.LockSuffix);
            using (var owner = ContentStagingReservation.Open(_root, guid))
            {
                Assert.That(ContentStagingReservation.Probe(lockPath), Is.EqualTo(ContentReservationLiveness.Live), "持ち主が開いたまま");
            }
            Assert.That(Directory.GetFiles(_root), Is.Empty, "閉じれば DeleteOnClose で消える");
            Assert.That(ContentStagingReservation.Probe(lockPath), Is.EqualTo(ContentReservationLiveness.Dead), "file が無い");
            File.WriteAllBytes(lockPath, Array.Empty<byte>());
            Assert.That(ContentStagingReservation.Probe(lockPath), Is.EqualTo(ContentReservationLiveness.Dead), "開けた（持ち主がいない）");
            _acl.Deny(lockPath, "F");
            Assert.That(ContentStagingReservation.Probe(lockPath), Is.EqualTo(ContentReservationLiveness.Undetermined), "共有違反以外の失敗");
        }

        [Test]
        public void Census_GroupsByGuidName_AndReadsTheRecord()
        {
            using var owner = ContentStagingReservation.Open(_root, new string('1', 32));
            owner.WriteRecord(Record());
            owner.CreateDirectory();
            var corrupt = new string('2', 32);
            File.WriteAllText(Path.Combine(_root, corrupt + ContentStagingReservation.RecordSuffix), "{ not json");
            var otherVersion = new string('3', 32);
            var other = Record();
            other.version = 2;
            File.WriteAllText(Path.Combine(_root, otherVersion + ContentStagingReservation.RecordSuffix), JsonUtility.ToJson(other));
            var repairWithBytes = new string('4', 32);
            File.WriteAllText(Path.Combine(_root, repairWithBytes + ContentStagingReservation.RecordSuffix),
                JsonUtility.ToJson(Record(ContentReservationKinds.Repair, 5)));
            Directory.CreateDirectory(Path.Combine(_root, "legacy"));

            var census = ContentStagingReservation.Census(_root);

            Assert.That(census.Others.Select(Path.GetFileName), Is.EqualTo(new[] { "legacy" }));
            var groups = census.Groups.ToDictionary(x => x.Guid);
            Assert.That((groups[owner.Guid].Liveness, groups[owner.Guid].RecordState, groups[owner.Guid].Record!.bytes),
                Is.EqualTo((ContentReservationLiveness.Live, ContentReservationRecordState.Valid, 10L)));
            Assert.That(groups[owner.Guid].DirectoryPath, Is.Not.Null);
            Assert.That(groups[corrupt].RecordState, Is.EqualTo(ContentReservationRecordState.Unreadable));
            Assert.That(groups[otherVersion].RecordState, Is.EqualTo(ContentReservationRecordState.Unreadable), "別の版の記録は読めない物として扱う");
            Assert.That(groups[repairWithBytes].RecordState, Is.EqualTo(ContentReservationRecordState.Unreadable), "修理の所有は容量を持たない");
            Assert.That(groups.Values.Where(x => x.Guid != owner.Guid).Select(x => x.Liveness), Is.All.EqualTo(ContentReservationLiveness.Dead),
                "生存の file の無い guid は死んでいる");
            Assert.That(census.ReservedBytes, Is.EqualTo(10));
            Assert.That(census.UsageUnknown, Is.False);
        }

        [Test]
        public void LiveReservationWithoutReadableRecord_MakesUsageUnknown()
        {
            using var owner = ContentStagingReservation.Open(_root, new string('5', 32));
            Assert.That(ContentStagingReservation.Census(_root).UsageUnknown, Is.True, "生きていて記録が欠落");
            File.WriteAllText(owner.RecordPath, "{ not json");
            Assert.That(ContentStagingReservation.Census(_root).UsageUnknown, Is.True, "生きていて記録が壊れた");
        }

        [Test]
        public void Abandon_RemovesStagingAndRecordThenClosesTheLivenessFile()
        {
            var owner = ContentStagingReservation.Open(_root, new string('6', 32));
            owner.WriteRecord(Record());
            owner.CreateDirectory();
            File.WriteAllText(Path.Combine(owner.DirectoryPath, "x.bin"), "x");
            Assert.That(owner.Abandon(), Is.Null);
            Assert.That(Directory.GetFileSystemEntries(_root), Is.Empty);
            Assert.That(owner.Holding, Is.False);
        }
    }
}
