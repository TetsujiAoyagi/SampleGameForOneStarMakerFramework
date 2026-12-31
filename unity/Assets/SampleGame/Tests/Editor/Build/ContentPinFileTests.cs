#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// checkout の pin の file の読み。読めない file は例外を漏らさず、理由に file の path を入れて「読めない」と答え、
    /// 「pin なし」と読まない（head へ黙って切り替えない）。
    /// </summary>
    public sealed class ContentPinFileTests
    {
        private const string Digest1 = "1111111111111111111111111111111111111111111111111111111111111111";
        private const string Digest2 = "2222222222222222222222222222222222222222222222222222222222222222";
        private static readonly string Target = VerifyPlayLauncher.Target;

        private string _root = "";
        private string _path = "";

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "osm-pin", Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(_root);
            _path = Path.Combine(_root, "OSMContentPin.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private static string Entry(string contentSet, string target, string revision, string digest) =>
            "{\"contentSet\":\"" + contentSet + "\",\"target\":\"" + target + "\",\"revision\":\"" + revision + "\",\"manifestSha256\":\"" + digest + "\"}";

        private static string Document(params string[] entries) => "{\"version\":1,\"pins\":[" + string.Join(",", entries) + "]}";

        private ContentPinRead Read(string? json)
        {
            if (json != null) File.WriteAllText(_path, json);
            return ContentPinFile.Read(_path, "spring-full", Target);
        }

        private static void AssertNoPin(ContentPinRead read)
        {
            Assert.That(read.Pin, Is.Null);
            Assert.That(read.Problem, Is.Empty);
        }

        private void AssertUnreadable(ContentPinRead read, string because)
        {
            Assert.That(read.Pin, Is.Null, because);
            Assert.That(read.Problem, Does.Contain(_path).And.Contain("cannot be read"), because);
            var thrown = Assert.Throws<InvalidOperationException>(() => read.RequirePin(), because);
            Assert.That(thrown!.Message, Does.Contain(_path));
        }

        [Test]
        public void MissingFile_IsNoPin_WithoutAReason()
        {
            var read = Read(null);
            AssertNoPin(read);
            Assert.That((read.KeyRevision, read.KeyManifestSha256), Is.EqualTo(("", "")));
            Assert.That(read.RequirePin(), Is.Null);
        }

        [Test]
        public void EmptyPath_IsNotRead()
        {
            File.WriteAllText(_path, "{ not json");
            AssertNoPin(ContentPinFile.Read("", "spring-full", Target));
        }

        [Test]
        public void ValidEntry_IsThePin()
        {
            var read = Read(Document(Entry("spring-whitebox", Target, "rev-9", Digest2), Entry("spring-full", Target, "rev-1", Digest1)));
            Assert.That(read.Problem, Is.Empty);
            Assert.That((read.Pin!.Revision, read.Pin.ManifestSha256), Is.EqualTo(("rev-1", Digest1)));
            Assert.That((read.KeyRevision, read.KeyManifestSha256), Is.EqualTo(("rev-1", Digest1)));
            Assert.That(read.RequirePin(), Is.SameAs(read.Pin));
            Assert.That(read.Describe(), Does.Contain(_path).And.Contain("rev-1").And.Contain("spring-full"));
        }

        [Test]
        public void OnlyOtherContentSetsOrTargets_IsNoPin()
        {
            AssertNoPin(Read(Document(Entry("spring-whitebox", Target, "rev-9", Digest2), Entry("spring-full", "OtherTarget", "rev-8", Digest2))));
        }

        [Test]
        public void EmptyPins_IsNoPin()
        {
            AssertNoPin(Read("{\"version\":1,\"pins\":[]}"));
        }

        // 明示の空配列だけが pin なし。字面の空白・key の順・他の key は形を変えない。
        [TestCase("{ \"version\" : 1 , \"pins\" : [ ] }", TestName = "EmptyPinsWithSpaces")]
        [TestCase("{\"pins\":[],\"version\":1}", TestName = "EmptyPinsBeforeVersion")]
        [TestCase("{\"version\":1,\"note\":{\"list\":[1,\"]\",{\"pins\":null}]},\"pins\":[]}", TestName = "EmptyPinsAfterANestedValue")]
        public void EmptyPinsArray_IsNoPin(string json) => AssertNoPin(Read(json));

        // 版 1 で最上位に pins の配列が 1 つだけ無い文書は、entry の無い文書と同じではなく、pin なしと読まない
        // （書き違えた pin の file で head へ黙って切り替えない）。
        [TestCase("{\"version\":1}", TestName = "PinsKeyMissing")]
        [TestCase("{\"version\":1,\"pins\":null}", TestName = "PinsNull")]
        [TestCase("{\"version\":1,\"pins\":{}}", TestName = "PinsEmptyObject")]
        [TestCase("{\"version\":1,\"pins\":{\"contentSet\":\"spring-full\",\"target\":\"StandaloneWindows64-Player\",\"revision\":\"rev-1\",\"manifestSha256\":\""
                  + Digest1 + "\"}}", TestName = "PinsObjectOfOneEntry")]
        [TestCase("{\"version\":1,\"pins\":\"rev-1\"}", TestName = "PinsString")]
        [TestCase("{\"version\":1,\"pins\":1}", TestName = "PinsNumber")]
        [TestCase("{\"version\":1,\"pins\":true}", TestName = "PinsBoolean")]
        [TestCase("{\"version\":1,\"Pins\":[]}", TestName = "PinsKeyInOtherCase")]
        [TestCase("{\"version\":1,\"pin\":[]}", TestName = "PinsKeyMisspelled")]
        [TestCase("{\"version\":1,\"note\":{\"pins\":[]}}", TestName = "PinsOnlyInANestedObject")]
        [TestCase("{\"version\":1,\"note\":\"\\\"pins\\\":[]\"}", TestName = "PinsOnlyInsideAString")]
        [TestCase("{\"version\":1,\"pins\":[],\"pins\":[]}", TestName = "PinsTwice")]
        public void VersionOneWithoutOnePinsArray_IsUnreadable(string json) => AssertUnreadable(Read(json), json);

        [Test]
        public void MisspelledPinsKey_WithAnEntryForTheDeclaration_IsUnreadable_NotNoPin()
        {
            // 宣言の entry は正しいが pins の key を書き違えた file。pin なしと読むと、利用者が pin した revision でなく head を取る。
            var read = Read("{\"version\":1,\"Pins\":[" + Entry("spring-full", Target, "rev-1", Digest1) + "]}");
            AssertUnreadable(read, "key の書き違い");
            Assert.That(read.Problem, Does.Contain("\"pins\""));
        }

        [Test]
        public void PinsThatIsNotAnArray_NamesTheReason()
        {
            var read = Read("{\"version\":1,\"pins\":null}");
            AssertUnreadable(read, "null");
            Assert.That(read.Problem, Does.Contain("\"pins\" is not an array"));
        }

        [TestCase("{ not json", TestName = "BrokenJson")]
        [TestCase("", TestName = "EmptyText")]
        [TestCase("{\"pins\":[]}", TestName = "NoVersion")]
        [TestCase("{\"version\":2,\"pins\":[]}", TestName = "Version2")]
        public void UnreadableDocument_IsUnreadable(string json) => AssertUnreadable(Read(json), json);

        // 標準の JSON でない字面は、正しい pin の entry を持っていても壊れた JSON として読めない（1 つの解釈だけで読み、緩い字面を通さない）。
        [TestCase("{\"version\":1,\"pins\":[ENTRY],}", TestName = "TrailingCommaInTheObject")]
        [TestCase("{\"version\":1,\"pins\":[ENTRY,]}", TestName = "TrailingCommaInTheArray")]
        [TestCase("{\"version\":1,\"pins\":[ENTRY}}", TestName = "ArrayClosedByABrace")]
        [TestCase("{\"version\":1,\"pins\":[ENTRY]]", TestName = "ObjectClosedByABracket")]
        [TestCase("{\"version\":1,\"pins\":[ENTRY]} x", TestName = "TextAfterTheRoot")]
        [TestCase("{\"version\":1,\"pins\":[ENTRY]}{}", TestName = "SecondRootValue")]
        [TestCase("{\"version\":1,/* pinned */\"pins\":[ENTRY]}", TestName = "BlockComment")]
        [TestCase("// pinned\n{\"version\":1,\"pins\":[ENTRY]}", TestName = "LineComment")]
        [TestCase("{\"version\":1,\"pins\":[ENTRY]", TestName = "Unclosed")]
        [TestCase("{'version':1,'pins':[]}", TestName = "SingleQuotes")]
        [TestCase("   \r\n", TestName = "OnlyWhitespace")]
        [TestCase("[]", TestName = "RootIsAnArray")]
        [TestCase("null", TestName = "RootIsNull")]
        public void MalformedJson_IsUnreadable(string json)
        {
            var read = Read(json.Replace("ENTRY", Entry("spring-full", Target, "rev-1", Digest1)));
            AssertUnreadable(read, json);
        }

        [TestCase("{\"version\":\"1\",\"pins\":[]}", TestName = "VersionString")]
        [TestCase("{\"version\":1.5,\"pins\":[]}", TestName = "VersionFraction")]
        [TestCase("{\"version\":null,\"pins\":[]}", TestName = "VersionNull")]
        [TestCase("{\"version\":1,\"version\":1,\"pins\":[]}", TestName = "VersionTwice")]
        public void VersionThatIsNotOneInteger_IsUnreadable(string json) => AssertUnreadable(Read(json), json);

        // pins の要素が object でない、entry の値が文字列でない（既定値で埋めて pin なしや別の pin に読まない）。
        [TestCase("[1]", TestName = "ElementNumber")]
        [TestCase("[\"rev-1\"]", TestName = "ElementString")]
        [TestCase("[null]", TestName = "ElementNull")]
        [TestCase("[[]]", TestName = "ElementArray")]
        [TestCase("[ENTRY,1]", TestName = "ElementNumberAfterAValidEntry")]
        [TestCase("[{\"contentSet\":\"spring-full\",\"target\":\"TARGET\",\"revision\":1,\"manifestSha256\":\"DIGEST\"}]", TestName = "RevisionNumber")]
        [TestCase("[{\"contentSet\":null,\"target\":\"TARGET\",\"revision\":\"rev-1\",\"manifestSha256\":\"DIGEST\"}]", TestName = "ContentSetNull")]
        [TestCase("[{\"contentSet\":\"spring-full\",\"target\":true,\"revision\":\"rev-1\",\"manifestSha256\":\"DIGEST\"}]", TestName = "TargetBoolean")]
        [TestCase("[{\"contentSet\":\"spring-full\",\"target\":\"TARGET\",\"revision\":\"rev-1\",\"manifestSha256\":{}}]", TestName = "DigestObject")]
        [TestCase("[{\"contentSet\":\"spring-full\",\"target\":\"TARGET\",\"revision\":\"rev-1\",\"revision\":\"rev-2\",\"manifestSha256\":\"DIGEST\"}]",
            TestName = "EntryKeyTwice")]
        public void PinsElementThatIsNotAnEntry_IsUnreadable(string pins)
        {
            var json = "{\"version\":1,\"pins\":" + pins.Replace("ENTRY", Entry("spring-full", Target, "rev-1", Digest1))
                .Replace("TARGET", Target).Replace("DIGEST", Digest1) + "}";
            AssertUnreadable(Read(json), json);
        }

        [Test]
        public void ElementThatIsNotAnObject_NamesTheReason()
        {
            var read = Read("{\"version\":1,\"pins\":[1]}");
            AssertUnreadable(read, "[1]");
            Assert.That(read.Problem, Does.Contain("pins[0] is not an object"));
        }

        [Test]
        public void FileAsTheScenarioDriverWritesIt_IsThePin()
        {
            // E 系列の driver が ConvertTo-Json で書く形（改行は CRLF、字下げあり）。
            var json = "{\r\n  \"version\": 1,\r\n  \"pins\": [\r\n    {\r\n      \"contentSet\": \"spring-full\",\r\n      \"target\": \"" + Target
                       + "\",\r\n      \"revision\": \"rev-1\",\r\n      \"manifestSha256\": \"" + Digest1 + "\"\r\n    }\r\n  ]\r\n}";
            var read = Read(json);
            Assert.That(read.Problem, Is.Empty);
            Assert.That((read.Pin!.Revision, read.Pin.ManifestSha256), Is.EqualTo(("rev-1", Digest1)));
        }

        [Test]
        public void UnknownKeys_AreIgnored()
        {
            var entry = Entry("spring-full", Target, "rev-1", Digest1).Replace("{", "{\"note\":[1,{\"pins\":null}],");
            var read = Read("{\"comment\":\"x\",\"version\":1,\"pins\":[" + entry + "]}");
            Assert.That(read.Problem, Is.Empty);
            Assert.That(read.Pin!.Revision, Is.EqualTo("rev-1"));
        }

        [Test]
        public void EscapedPinsKey_IsReadAsPins()
        {
            // key の escape は JSON の同じ名前。1 つの解釈で読むので、検査と値の読みが別の名前を見ることは無い。
            var read = Read("{\"version\":1,\"\\u0070ins\":[" + Entry("spring-full", Target, "rev-1", Digest1) + "]}");
            Assert.That(read.Problem, Is.Empty);
            Assert.That(read.Pin!.Revision, Is.EqualTo("rev-1"));
        }

        // 対にならない surrogate の escape は JSON の構文としては通るが、値の文字列にならない。例外を漏らさず、理由と path を持つ
        // 読めない pin にする。他の contentSet の entry の値にあるだけでも file 全体を読めない。
        [TestCase(true, "\\ud800", TestName = "UnpairedHighSurrogateInTheDeclaredEntry")]
        [TestCase(true, "\\udc00", TestName = "UnpairedLowSurrogateInTheDeclaredEntry")]
        [TestCase(false, "\\ud800", TestName = "UnpairedHighSurrogateInAnotherContentSet")]
        [TestCase(false, "\\udc00x", TestName = "UnpairedLowSurrogateInAnotherContentSet")]
        public void UnpairedSurrogateEscapeInAValue_IsUnreadable_WithoutThrowing(bool inTheDeclaredEntry, string revision)
        {
            var json = inTheDeclaredEntry
                ? Document(Entry("spring-full", Target, revision, Digest1))
                : Document(Entry("spring-full", Target, "rev-1", Digest1), Entry("spring-whitebox", Target, revision, Digest2));
            File.WriteAllText(_path, json);
            ContentPinRead? read = null;
            Assert.DoesNotThrow(() => read = ContentPinFile.Read(_path, "spring-full", Target));
            AssertUnreadable(read!, json);
            Assert.That(read!.Problem, Does.Contain(inTheDeclaredEntry ? "pins[0].revision is not a valid string" : "pins[1].revision is not a valid string"));
        }

        // key の名前の比較も escape をその場で戻すので、対にならない surrogate の escape を持つ名前で例外になる。その名前が探す key か
        // 決められないので、未知の key として無視せず、例外を漏らさずに読めない pin にする（最上位でも entry の中でも）。
        [TestCase("{\"\\ud800\":1,\"version\":1,\"pins\":[ENTRY]}", "it has a property name that is not a valid string", TestName = "UnpairedSurrogateInATopLevelKey")]
        [TestCase("{\"version\":1,\"pins\":[ENTRY_WITH_KEY]}", "pins[0] has a property name that is not a valid string", TestName = "UnpairedSurrogateInAnEntryKey")]
        public void UnpairedSurrogateEscapeInAKey_IsUnreadable_WithoutThrowing(string template, string reason)
        {
            var entry = Entry("spring-full", Target, "rev-1", Digest1);
            var json = template.Replace("ENTRY_WITH_KEY", entry.Replace("{", "{\"\\udc00\":\"x\",")).Replace("ENTRY", entry);
            File.WriteAllText(_path, json);
            ContentPinRead? read = null;
            Assert.DoesNotThrow(() => read = ContentPinFile.Read(_path, "spring-full", Target));
            AssertUnreadable(read!, json);
            Assert.That(read!.Problem, Does.Contain(reason));
        }

        [Test]
        public void TwoEntriesForTheSameKey_AreUnreadable() =>
            AssertUnreadable(Read(Document(Entry("spring-full", Target, "rev-1", Digest1), Entry("spring-full", Target, "rev-2", Digest2))), "重複");

        [TestCase("ABCDEF", TestName = "DigestTooShort")]
        [TestCase("1111111111111111111111111111111111111111111111111111111111111ABC", TestName = "DigestUppercase")]
        public void InvalidDigest_IsUnreadable(string digest) =>
            AssertUnreadable(Read(Document(Entry("spring-full", Target, "rev-1", digest))), digest);

        [TestCase("", TestName = "RevisionEmpty")]
        [TestCase("../rev", TestName = "RevisionWithSeparator")]
        public void InvalidRevision_IsUnreadable(string revision) =>
            AssertUnreadable(Read(Document(Entry("spring-full", Target, revision, Digest1))), revision);

        [Test]
        public void EntryWithoutContentSet_IsUnreadable() =>
            AssertUnreadable(Read(Document(Entry("", Target, "rev-1", Digest1))), "contentSet なし");

        [Test]
        public void BrokenEntryOfAnotherContentSet_MakesTheWholeFileUnreadable() =>
            AssertUnreadable(Read(Document(Entry("spring-full", Target, "rev-1", Digest1), Entry("spring-whitebox", Target, "rev-9", "not-a-digest"))),
                "他の contentSet の entry だけが壊れていても、その entry だけを無視しない");

        [Test]
        public void InvalidUtf8_IsUnreadable_WithoutThrowing()
        {
            File.WriteAllBytes(_path, new byte[] { 0x7B, 0xFF, 0xFE, 0x7D });
            ContentPinRead? read = null;
            Assert.DoesNotThrow(() => read = ContentPinFile.Read(_path, "spring-full", Target));
            AssertUnreadable(read!, "UTF-8 でない");
        }

        [Test]
        public void LockedFile_IsUnreadable_WithoutThrowing()
        {
            File.WriteAllText(_path, Document(Entry("spring-full", Target, "rev-1", Digest1)), new UTF8Encoding(false));
            using (new FileStream(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                ContentPinRead? read = null;
                Assert.DoesNotThrow(() => read = ContentPinFile.Read(_path, "spring-full", Target));
                AssertUnreadable(read!, "他の process が排他で開いている");
            }
        }

        [Test]
        public void PathThatIsADirectory_IsUnreadable_NotNoPin()
        {
            // 存在を確かめられないが不存在ではない path の、環境に依らず作れる例（File.Exists は偽を返す）。
            // 「pin なし」と読むと head へ黙って切り替わる。
            Directory.CreateDirectory(_path);
            ContentPinRead? read = null;
            Assert.DoesNotThrow(() => read = ContentPinFile.Read(_path, "spring-full", Target));
            AssertUnreadable(read!, "pin の path が directory");
        }

        [Test]
        public void MissingParentDirectory_IsNoPin_WithoutAReason()
        {
            var read = ContentPinFile.Read(Path.Combine(_root, "missing", "OSMContentPin.json"), "spring-full", Target);
            AssertNoPin(read);
            Assert.That(read.RequirePin(), Is.Null);
        }

        private const string UnresolvedReason = "no content is recorded for commit abc. Check CI, then sync again.";

        private static string UnresolvedDocument(params string[] entries) =>
            "{\"version\":2,\"unresolved\":\"" + UnresolvedReason + "\",\"pins\":[" + string.Join(",", entries) + "]}";

        private static void AssertUnresolved(ContentPinRead read, string path)
        {
            Assert.That(read.Pin, Is.Null);
            Assert.That(read.Problem, Does.Contain(path).And.Contain(UnresolvedReason).And.Contain("Do not delete"));
            Assert.That(read.Problem, Does.Not.Contain("Fix or remove"), "消すと head へ進むので、消す案内を出さない");
            Assert.That(Assert.Throws<InvalidOperationException>(() => read.RequirePin())!.Message, Is.EqualTo(read.Problem));
        }

        [Test]
        public void Unresolved_WithoutEntry_IsUnreadableWithReason()
        {
            AssertUnresolved(Read(UnresolvedDocument()), _path);
            AssertUnresolved(Read(UnresolvedDocument(Entry("spring-whitebox", Target, "rev-9", Digest2))), _path);
        }

        [Test]
        public void Unresolved_WithEntry_UsesEntry()
        {
            var read = Read(UnresolvedDocument(Entry("spring-full", Target, "rev-1", Digest1)));
            Assert.That(read.Problem, Is.Empty);
            Assert.That((read.RequirePin()!.Revision, read.Pin!.ManifestSha256), Is.EqualTo(("rev-1", Digest1)));
        }

        [TestCase("", TestName = "Unresolved_Malformed_IsUnreadable(missing)")]
        [TestCase("\"unresolved\":\"\",", TestName = "Unresolved_Malformed_IsUnreadable(empty)")]
        [TestCase("\"unresolved\":\" \",", TestName = "Unresolved_Malformed_IsUnreadable(blank)")]
        [TestCase("\"unresolved\":null,", TestName = "Unresolved_Malformed_IsUnreadable(null)")]
        [TestCase("\"unresolved\":1,", TestName = "Unresolved_Malformed_IsUnreadable(number)")]
        [TestCase("\"unresolved\":\"a\",\"unresolved\":\"b\",", TestName = "Unresolved_Malformed_IsUnreadable(duplicate)")]
        public void Unresolved_Malformed_IsUnreadable(string unresolved)
        {
            // 聞かれた宣言の entry が在っても、file 全体を読めない。
            AssertUnreadable(Read("{\"version\":2," + unresolved + "\"pins\":[" + Entry("spring-full", Target, "rev-1", Digest1) + "]}"), unresolved);
        }

        [Test]
        public async Task Unresolved_StartIsRefusedWithoutHead()
        {
            var acquires = 0;
            var origin = Path.Combine(_root, "origin");
            var cache = Path.Combine(_root, "cache");
            var record = Path.Combine(_root, "selection.json");
            var ports = new ContentAcquirePorts(() => null,
                () => new ContentAcquireSettings(cache, 1024 * 1024, "spring-full", origin, "", ContentOriginSettings.Origins(origin),
                    record, Array.Empty<string>(), _path),
                () => DateTime.UtcNow,
                _ => { },
                ContentAcquireLauncherTests.Unheld((_, _, _, _, _) =>
                {
                    Interlocked.Increment(ref acquires);
                    return Task.FromResult(new ContentAcquisitionResult(ContentAcquisitionState.NotFound, "fixture", null, null, null, null, null, null,
                        Array.Empty<ContentAcquisitionAttempt>(), Array.Empty<string>(), Array.Empty<string>()));
                }));

            File.WriteAllText(_path, Document());
            Assert.That(ContentAcquireLauncher.Start(ports, ContentAcquireTriggers.Request).Kind, Is.EqualTo(ContentAcquireStartKind.Started));
            await ContentAcquireLauncher.Running;
            Assert.That(acquires, Is.EqualTo(1), "対照: pin なしなら head の取得が始まる");

            File.WriteAllText(_path, UnresolvedDocument());
            var start = ContentAcquireLauncher.Start(ports, ContentAcquireTriggers.Request);
            Assert.That((start.Kind, start.OperationId), Is.EqualTo((ContentAcquireStartKind.Refused, "")));
            Assert.That(start.Refusal?.Code, Is.EqualTo(PlayRefusalCode.PinUnreadable));
            Assert.That(start.Reason, Does.Contain(UnresolvedReason));
            Assert.That(ContentAcquireLauncher.IsRunning, Is.False);
            Assert.That(acquires, Is.EqualTo(1), "取得の口を呼ばない");
        }

        // tools/ContentPin/tests/ContentPin.Tests.ps1 が、書き手の出力と同じ事を確かめる見本。
        private static string WriterSample(string name) =>
            File.ReadAllText(Path.Combine(Application.dataPath, "..", "..", "tools", "ContentPin", "tests", name));

        // 書き手は、この一覧の file を変えずに止まる（ContentPin.Tests.ps1）。読み手が 1 つでも通すと、残った旧い pin で Play に入る。
        [Test]
        public void FileThatTheWriterRefuses_IsUnreadable()
        {
            using var list = System.Text.Json.JsonDocument.Parse(WriterSample("broken-pins.json"));
            var count = 0;
            foreach (var item in list.RootElement.EnumerateArray())
            {
                var json = item.GetString()!;
                AssertUnreadable(Read(json), json);
                count++;
            }
            Assert.That(count, Is.GreaterThanOrEqualTo(20));
        }

        [Test]
        public void BytesThatTheWriterRefuses_AreUnreadable()
        {
            using var list = System.Text.Json.JsonDocument.Parse(WriterSample("broken-pin-bytes.json"));
            var count = 0;
            foreach (var item in list.RootElement.EnumerateObject())
            {
                File.WriteAllBytes(_path, Convert.FromBase64String(item.Value.GetString()!));
                AssertUnreadable(ContentPinFile.Read(_path, "spring-full", Target), item.Name);
                count++;
            }
            Assert.That(count, Is.GreaterThanOrEqualTo(8));
        }

        // 書き手も BOM に従って読み、置き換える（ContentPin.Tests.ps1）。
        [TestCase("utf-8")]
        [TestCase("utf-16")]
        [TestCase("utf-16BE")]
        [TestCase("utf-32")]
        public void FileWithByteOrderMark_IsThePin(string encoding)
        {
            File.WriteAllText(_path, "{\"version\":1,\"pins\":[" + Entry("spring-full", Target, "rev-1", Digest1) + "]}", System.Text.Encoding.GetEncoding(encoding));
            var read = ContentPinFile.Read(_path, "spring-full", Target);
            Assert.That(read.Problem, Is.Empty);
            Assert.That(read.Pin!.Revision, Is.EqualTo("rev-1"));
        }

        [Test]
        public void WriterSample_IsReadAsPin()
        {
            var read = Read(WriterSample("writer-sample.json"));
            Assert.That(read.Problem, Is.Empty);
            Assert.That((read.ContentSet, read.Target), Is.EqualTo(("spring-full", "StandaloneWindows64-Player")));
            Assert.That((read.Pin!.Revision, read.Pin.ManifestSha256), Is.EqualTo(("20260101T000000Z-sample",
                "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef")));

            var unresolved = Read(WriterSample("writer-sample-unresolved.json"));
            Assert.That(unresolved.Pin, Is.Null);
            Assert.That(unresolved.Problem, Does.Contain("no content is recorded for this commit"));
        }
    }
}
