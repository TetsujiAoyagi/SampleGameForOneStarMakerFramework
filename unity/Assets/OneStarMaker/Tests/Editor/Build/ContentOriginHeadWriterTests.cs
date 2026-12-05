#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Build
{
    /// <summary>
    /// head の書き手（AC3・AC7）。置き換え・待ち・時計は注入し、Win32 の ReplaceFile の部分失敗（head を backup へ移したまま失敗）と、
    /// head が無い時の最初の書き込みが並ぶ場合を作る。
    /// </summary>
    public sealed class ContentOriginHeadWriterTests
    {
        private string _root = "";
        private string _headPath = "";

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "osm-ohw", Guid.NewGuid().ToString("N").Substring(0, 10));
            _headPath = Path.Combine(_root, ".origin", "set", "StandaloneWindows64-Player.json");
            Directory.CreateDirectory(_root);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private string Publish(string revision)
        {
            var directory = Path.Combine(_root, revision);
            Directory.CreateDirectory(Path.Combine(directory, "content"));
            var manifest = new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = "set", revision = revision, target = "StandaloneWindows64-Player",
                unityVersion = "6000.6.9f1", rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                files = new[] { new ContentTransportFile { path = "payload.bin", size = 1, sha256 = new string('0', 64) } },
            };
            File.WriteAllText(Path.Combine(directory, "transport.json"), JsonUtility.ToJson(manifest));
            return directory;
        }

        private static string Digest(string published) => ContentDeliveryFiles.Sha256(File.ReadAllBytes(Path.Combine(published, "transport.json")));

        private ContentOriginHeadFile ReadHead() => ContentOriginHead.Read(File.ReadAllBytes(_headPath), "set", "StandaloneWindows64-Player").Head!;

        private string[] Leftovers() => Directory.GetFiles(Path.GetDirectoryName(_headPath)!).Where(x => x != _headPath).ToArray();

        private static ContentOriginHeadWriter.Operations Ops(Action<string, string, string>? replace = null, Action<string, string>? move = null,
            Action<int>? wait = null, Func<long>? elapsed = null, Action<string, byte[]>? write = null) =>
            new(replace ?? ((s, d, b) => File.Replace(s, d, b, true)), move ?? File.Move, wait ?? (_ => { }), elapsed ?? (() => 0), windows: true, write);

        /// <summary>半分だけ書いてから失敗する書き込み（disk full の模擬）。</summary>
        private static void PartialWrite(string path, byte[] bytes)
        {
            File.WriteAllBytes(path, bytes.Take(bytes.Length / 2).ToArray());
            throw new IOException("fixture disk full");
        }

        [Test]
        public void FirstWrite_CreatesTheHeadPointingAtThePublish()
        {
            var published = Publish("r1");
            var result = ContentOriginHeadWriter.Write(published);
            Assert.That(result.HeadPath, Is.EqualTo(_headPath));
            Assert.That(ReadHead().revision, Is.EqualTo("r1"));
            Assert.That(ReadHead().manifestSha256, Is.EqualTo(Digest(published)));
            Assert.That(ReadHead().path, Is.EqualTo("r1"));
            Assert.That(result.Diagnostics, Is.Empty);
            Assert.That(Leftovers(), Is.Empty);
        }

        // ─── 版 2（単位に分けた revision。AC-A8） ───

        private const string UnitRevision = "20261205T000000000Z-0123456789abcdef0123456789abcdef";

        /// <summary>単位の revision の索引だけを公開先に置き、publish の結果を作る（単位の payload は head の書き手に関係しない）。</summary>
        private ContentUnitPublishResult PublishUnits()
        {
            var file = new ContentRevisionIndexFile
            {
                version = 1, contentSet = "set", revision = UnitRevision, target = "StandaloneWindows64-Player", unityVersion = "6000.6.9f1",
                rootSchemaVersion = 2, bootstrapUnit = "boot", planDigest = new string('a', 64),
                units = new[]
                {
                    new ContentRevisionIndexUnitFile { name = "common", parent = "", identity = UnitRevision + ".u.common", manifestSha256 = new string('1', 64) },
                    new ContentRevisionIndexUnitFile { name = "boot", parent = "common", identity = UnitRevision + ".u.boot", manifestSha256 = new string('2', 64) },
                },
            };
            var directory = Path.Combine(_root, UnitRevision);
            Directory.CreateDirectory(directory);
            var indexPath = Path.Combine(directory, "revision.json");
            File.WriteAllText(indexPath, JsonUtility.ToJson(file, true));
            return new ContentUnitPublishResult(UnitRevision, indexPath, ContentDeliveryFiles.Sha256(File.ReadAllBytes(indexPath)),
                Array.Empty<ContentUnitPublishedUnit>());
        }

        [Test]
        public void WriteUnits_WritesVersionTwoWhoseDigestIsTheIndexBytes()
        {
            var published = PublishUnits();
            var result = ContentOriginHeadWriter.WriteUnits(published);
            Assert.That(result.HeadPath, Is.EqualTo(_headPath));
            // 書いた bytes を test 自身が JSON として読む（製品の読み手を使わない）。
            var head = JsonUtility.FromJson<RawHead>(File.ReadAllText(_headPath));
            Assert.That(head.version, Is.EqualTo(2));
            Assert.That(head.form, Is.EqualTo("units"));
            Assert.That(head.revision, Is.EqualTo(UnitRevision));
            Assert.That(head.path, Is.EqualTo(UnitRevision));
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var expected = string.Concat(sha.ComputeHash(File.ReadAllBytes(Path.Combine(_root, UnitRevision, "revision.json"))).Select(x => x.ToString("x2")));
                Assert.That(head.manifestSha256, Is.EqualTo(expected));
            }
            Assert.That(File.ReadAllText(_headPath), Does.Contain("\"form\""));
            Assert.That(Leftovers(), Is.Empty);
        }

        [Test]
        public void WriteUnits_ReplacesAVersionOneHeadAndWriteReplacesItBack()
        {
            ContentOriginHeadWriter.Write(Publish("r1"));
            ContentOriginHeadWriter.WriteUnits(PublishUnits());
            Assert.That(JsonUtility.FromJson<RawHead>(File.ReadAllText(_headPath)).version, Is.EqualTo(2));
            ContentOriginHeadWriter.Write(Publish("r2"));
            var head = JsonUtility.FromJson<RawHead>(File.ReadAllText(_headPath));
            Assert.That(head.version, Is.EqualTo(1));
            Assert.That(head.revision, Is.EqualTo("r2"));
            Assert.That(File.ReadAllText(_headPath), Does.Not.Contain("\"form\""), "版 1 の bytes は form の欄を持たない");
            Assert.That(Leftovers(), Is.Empty);
        }

        [Test]
        public void WriteUnits_LeavesABrokenExistingHeadUnchanged()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_headPath)!);
            File.WriteAllText(_headPath, "{ broken");
            Assert.Throws<ContentOriginHeadWriteException>(() => ContentOriginHeadWriter.WriteUnits(PublishUnits()));
            Assert.That(File.ReadAllText(_headPath), Is.EqualTo("{ broken"));
        }

        [Test]
        public void WriteUnits_IndexChangedSinceThePublish_IsNotWritten()
        {
            var published = PublishUnits();
            File.AppendAllText(published.IndexPath, " ");
            Assert.Throws<ContentOriginHeadWriteException>(() => ContentOriginHeadWriter.WriteUnits(published));
            Assert.That(File.Exists(_headPath), Is.False);
        }

        [Serializable]
        private sealed class RawHead
        {
            public int version;
            public string revision = "";
            public string form = "";
            public string manifestSha256 = "";
            public string path = "";
        }

        [Test]
        public void SecondWrite_ReplacesTheHead()
        {
            ContentOriginHeadWriter.Write(Publish("r1"));
            ContentOriginHeadWriter.Write(Publish("r2"));
            Assert.That(ReadHead().revision, Is.EqualTo("r2"));
            Assert.That(Leftovers(), Is.Empty);
        }

        [TestCase("{\"version\":2}")]
        [TestCase("{\"version\":3}")]
        [TestCase("{ broken")]
        public void UnsupportedOrBrokenExistingHead_IsLeftUnchanged(string existing)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_headPath)!);
            File.WriteAllText(_headPath, existing);
            Assert.Throws<ContentOriginHeadWriteException>(() => ContentOriginHeadWriter.Write(Publish("r1")));
            Assert.That(File.ReadAllText(_headPath), Is.EqualTo(existing));
            Assert.That(Leftovers(), Is.Empty);
        }

        [Test]
        public void PartialWriteFails_KeepsThePreviousHeadAndLeavesNoTemporaryFile()
        {
            ContentOriginHeadWriter.Write(Publish("r1"));
            var before = File.ReadAllBytes(_headPath);
            var error = Assert.Throws<ContentOriginHeadWriteException>(() => ContentOriginHeadWriter.Write(Publish("r2"), Ops(write: PartialWrite)));
            Assert.That(error!.Message, Does.Contain("fixture disk full"));
            Assert.That(File.ReadAllBytes(_headPath), Is.EqualTo(before));
            Assert.That(Leftovers(), Is.Empty);
        }

        [Test]
        public void PartialFirstWriteFails_LeavesNoHeadAndNoTemporaryFile()
        {
            Assert.Throws<ContentOriginHeadWriteException>(() => ContentOriginHeadWriter.Write(Publish("r1"), Ops(write: PartialWrite)));
            Assert.That(File.Exists(_headPath), Is.False);
            Assert.That(Leftovers(), Is.Empty);
        }

        [Test]
        public void PartialWriteFailsAndTheTemporaryFileCannotBeDeleted_TheMessageCarriesTheCleanupDiagnostic()
        {
            ContentOriginHeadWriter.Write(Publish("r1"));
            FileStream? held = null;
            try
            {
                var error = Assert.Throws<ContentOriginHeadWriteException>(() => ContentOriginHeadWriter.Write(Publish("r2"), Ops(write: (path, bytes) =>
                {
                    File.WriteAllBytes(path, bytes.Take(1).ToArray());
                    held = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None); // 削除できない別名の file
                    throw new IOException("fixture disk full");
                })));
                Assert.That(error!.Diagnostics, Has.Some.Contain("Could not delete"));
                Assert.That(error.Message, Does.Contain("Could not delete"), "batch の originHeadFailure は Message を記録する");
                Assert.That(ReadHead().revision, Is.EqualTo("r1"));
            }
            finally
            {
                held?.Dispose();
            }
        }

        [Test]
        public void ReplaceFails_KeepsThePreviousHeadBytes()
        {
            ContentOriginHeadWriter.Write(Publish("r1"));
            var before = File.ReadAllBytes(_headPath);
            Assert.Throws<ContentOriginHeadWriteException>(() =>
                ContentOriginHeadWriter.Write(Publish("r2"), Ops(replace: (_, _, _) => throw new IOException("fixture replace failure"))));
            Assert.That(File.ReadAllBytes(_headPath), Is.EqualTo(before));
            Assert.That(Leftovers(), Is.Empty);
        }

        [Test]
        public void ReplaceMovesTheHeadToBackupThenFails_TheBackupIsRestored()
        {
            ContentOriginHeadWriter.Write(Publish("r1"));
            var before = File.ReadAllBytes(_headPath);
            var error = Assert.Throws<ContentOriginHeadWriteException>(() => ContentOriginHeadWriter.Write(Publish("r2"),
                Ops(replace: (_, destination, backup) => { File.Move(destination, backup); throw new IOException("ERROR_UNABLE_TO_MOVE_REPLACEMENT_2"); })));
            Assert.That(File.ReadAllBytes(_headPath), Is.EqualTo(before));
            Assert.That(error!.Diagnostics, Is.Empty);
            Assert.That(Leftovers(), Is.Empty);
        }

        [Test]
        public void RestoreAlsoFails_TheHeadIsMissingAndTheBackupPathIsDiagnosed()
        {
            ContentOriginHeadWriter.Write(Publish("r1"));
            var before = File.ReadAllBytes(_headPath);
            var error = Assert.Throws<ContentOriginHeadWriteException>(() => ContentOriginHeadWriter.Write(Publish("r2"), Ops(
                replace: (_, destination, backup) => { File.Move(destination, backup); throw new IOException("partial"); },
                move: (_, _) => throw new IOException("fixture restore failure"))));
            Assert.That(File.Exists(_headPath), Is.False, "壊れた head も、今回の publish を指す head も残らない");
            var backup = Leftovers().Single();
            Assert.That(File.ReadAllBytes(backup), Is.EqualTo(before));
            Assert.That(error!.Diagnostics.Single(), Does.Contain(backup));
        }

        [Test]
        public void PartialFailureWhileAnotherWriterPlacedAHead_DoesNotOverwriteIt()
        {
            ContentOriginHeadWriter.Write(Publish("r1"));
            var other = Publish("r3");
            Assert.Throws<ContentOriginHeadWriteException>(() => ContentOriginHeadWriter.Write(Publish("r2"), Ops(replace: (_, destination, backup) =>
            {
                File.Move(destination, backup);
                ContentOriginHeadWriter.Write(other); // 別の書き手が、head が無い間に書く
                throw new IOException("partial");
            })));
            Assert.That(ReadHead().revision, Is.EqualTo("r3"));
        }

        [Test]
        public void ConcurrentFirstWriters_TheLaterWriterReplaces()
        {
            var first = Publish("r1");
            var result = ContentOriginHeadWriter.Write(Publish("r2"), Ops(move: (source, destination) =>
            {
                if (destination == _headPath && !File.Exists(destination)) ContentOriginHeadWriter.Write(first);
                File.Move(source, destination);
            }));
            Assert.That(result.Head.revision, Is.EqualTo("r2"));
            Assert.That(ReadHead().revision, Is.EqualTo("r2"));
            Assert.That(Leftovers(), Is.Empty);
        }

        [Test]
        public void TransientFailure_IsRetriedWithinTheStagingMoveBudget()
        {
            ContentOriginHeadWriter.Write(Publish("r1"));
            var attempts = 0;
            var waits = 0;
            ContentOriginHeadWriter.Write(Publish("r2"), Ops(replace: (s, d, b) =>
            {
                if (++attempts < 3) throw new IOException("sharing violation", unchecked((int)0x80070020));
                File.Replace(s, d, b, true);
            }, wait: _ => waits++));
            Assert.That(attempts, Is.EqualTo(3));
            Assert.That(waits, Is.EqualTo(2));
            Assert.That(ReadHead().revision, Is.EqualTo("r2"));
        }

        [Test]
        public void TransientFailureBeyondTheBudget_Fails()
        {
            ContentOriginHeadWriter.Write(Publish("r1"));
            long clock = 0;
            Assert.Throws<ContentOriginHeadWriteException>(() => ContentOriginHeadWriter.Write(Publish("r2"), Ops(
                replace: (_, _, _) => throw new IOException("sharing violation", unchecked((int)0x80070020)),
                wait: ms => clock += ms, elapsed: () => clock)));
            Assert.That(ReadHead().revision, Is.EqualTo("r1"));
            Assert.That(clock, Is.LessThanOrEqualTo(ContentStagingMove.BudgetMilliseconds));
        }
    }
}
