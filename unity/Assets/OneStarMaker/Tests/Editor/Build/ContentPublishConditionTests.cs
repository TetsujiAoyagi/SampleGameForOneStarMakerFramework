#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Tests.Editor.Build.Units;
using UnityEngine;
using UnitAdapter = OneStarMaker.Tests.Editor.Build.Units.BuildContentUnitsTests.UnitAdapter;

namespace OneStarMaker.Tests.Editor.Build
{
    /// <summary>
    /// build を公開してよい条件を、2 つの公開の入口（1 directory の <see cref="ContentTransportPublisher.Publish"/> と、単位別の
    /// <see cref="ContentTransportPublisher.PublishUnits"/>）に同じ表で当てる。拒否の例外の型・文・順序と、拒否の後に何も作らないことを見る。
    /// </summary>
    /// <remarks>
    /// 結果は実の coordinator と偽の adapter で作り、build の後に報告の file だけを変える。Unity の Content Directory build は起動しない。
    /// 文は利用者が見る診断なので、部分一致ではなく完全一致で照合する。
    /// </remarks>
    public sealed class ContentPublishConditionTests
    {
        private const string Single = "single";
        private const string Units = "units";
        private const string MalformedJson = "{ malformed";

        private const string PreflightMismatch = "Build result and preflight identity do not match.";
        private const string OutcomeMismatch = "Build result and outcome identity do not match.";
        private const string NotFullIncremental = "Only a Full build can be published (buildMode='Incremental').";
        private const string IsOverlay = "An overlay build cannot be published.";
        private const string IsSubset = "A build of a selected subset cannot be published.";

        private readonly List<string> _cleanup = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var directory in _cleanup.Where(Directory.Exists)) Directory.Delete(directory, true);
            _cleanup.Clear();
        }

        // ───── 道具 ─────

        private BuildContentResult Build(string entry)
        {
            var topology = UnitTopology.Create();
            var root = UnitTopology.NewArtifactsRoot(_cleanup);
            var request = entry == Units
                ? UnitTopology.Request(topology, root, "condition", topology.Layout())
                : new BuildContentRequest(topology.Plan, topology.Snapshot, "condition", root, null, null, BuildContentMode.Full);
            var result = new BuildContentCoordinator(new UnitAdapter()).Build(request);
            Assert.That(result.IsSuccess, Is.True, "前提の build: " + result.Summary);
            return result;
        }

        /// <summary>まだ無い公開先。親の directory も無いので、拒否が staging を含めて何も作らなければ親は無いまま。</summary>
        private string NewDestination()
        {
            var outside = Path.Combine(Path.GetTempPath(), "osm-condition-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(outside);
            _cleanup.Add(outside);
            return Path.Combine(outside, "origin", "published");
        }

        private static void Publish(string entry, BuildContentResult result, string destination)
        {
            if (entry == Units) ContentTransportPublisher.PublishUnits(result, destination);
            else ContentTransportPublisher.Publish(result, destination);
        }

        private static void AssertRejected(string entry, BuildContentResult result, string destination, Type type, string? message)
        {
            var error = Assert.Catch(() => Publish(entry, result, destination));
            Assert.That(error, Is.Not.Null);
            Assert.That(error!.GetType(), Is.EqualTo(type), error.ToString());
            if (message != null) Assert.That(error.Message, Is.EqualTo(message));
        }

        private static void AssertNothingCreated(string destination)
            => Assert.That(Directory.Exists(Path.GetDirectoryName(destination)!), Is.False, "公開先も staging も作らない");

        /// <summary>報告の file（preflight か outcome）の欄を変えて書き直す。他の欄は変えない。</summary>
        internal static void Rewrite(string path, Action<ContentReportFile> change)
        {
            var file = JsonUtility.FromJson<ContentReportFile>(File.ReadAllText(path));
            change(file);
            File.WriteAllText(path, JsonUtility.ToJson(file, true));
        }

        private static void RewriteUnits(BuildContentResult result, Action<ContentUnitReportFile> change)
        {
            var file = JsonUtility.FromJson<ContentUnitReportFile>(File.ReadAllText(result.UnitReportPath!));
            change(file);
            File.WriteAllText(result.UnitReportPath!, JsonUtility.ToJson(file, true));
        }

        private static void Preflight(BuildContentResult result, Action<ContentReportFile> change) => Rewrite(result.PreflightPath, change);
        private static void Outcome(BuildContentResult result, Action<ContentReportFile> change) => Rewrite(result.OutcomePath, change);

        private static void OtherPreflightIdentity(BuildContentResult result) => Preflight(result, x => x.identity = "other");
        private static void OtherOutcomeIdentity(BuildContentResult result) => Outcome(result, x => x.identity = "other");
        private static void Incremental(BuildContentResult result) => Outcome(result, x => x.buildMode = "Incremental");
        private static void Overlay(BuildContentResult result) => Outcome(result, x => x.overlay = true);
        private static void Subset(BuildContentResult result) => Exclude(result, "a|NotInSubset|StableKey|a");
        private static void Exclude(BuildContentResult result, string line) => Preflight(result, x => x.excluded = new[] { line });

        /// <summary>欄を省いた outcome（identity と、渡した欄だけの JSON）。</summary>
        private static void OutcomeWithOnly(BuildContentResult result, string fields)
            => File.WriteAllText(result.OutcomePath, "{\"identity\":\"" + result.Identity + "\"" + fields + "}");

        private static ContentTransportManifest ReadManifest(string directory)
            => JsonUtility.FromJson<ContentTransportManifest>(File.ReadAllText(Path.Combine(directory, "transport.json")));

        // ───── 成功の例（拒否が道具の誤りで起きていないことを示す） ─────

        [Test]
        public void Publish_RewrittenButUnchangedReports_Publishes([Values(Single, Units)] string entry)
        {
            var result = Build(entry);
            var destination = NewDestination();
            Preflight(result, _ => { });
            Outcome(result, _ => { });
            if (entry == Units) RewriteUnits(result, _ => { });

            Publish(entry, result, destination);

            Assert.That(File.Exists(entry == Units
                ? Path.Combine(destination, result.Identity, "revision.json")
                : Path.Combine(destination, "transport.json")), Is.True);
        }

        // ───── 共通の条件 ─────

        private sealed class Condition
        {
            internal Condition(string name, Action<BuildContentResult> change, string? message, Type? type = null)
            { Name = name; Change = change; Message = message; Type = type ?? typeof(InvalidOperationException); }

            internal string Name { get; }
            internal Action<BuildContentResult> Change { get; }
            /// <summary>null なら文を見ない。</summary>
            internal string? Message { get; }
            internal Type Type { get; }
        }

        /// <summary>構文の壊れた JSON の期待は、同じ文字列を JsonUtility に直接渡した時の例外（包み直さないことを見る）。</summary>
        private static Condition Malformed(string name, Func<BuildContentResult, string> path)
        {
            var expected = Assert.Catch(() => JsonUtility.FromJson<ContentReportFile>(MalformedJson))!;
            TestContext.WriteLine("JsonUtility.FromJson: " + expected.GetType().FullName + ": " + expected.Message);
            return new Condition(name, x => File.WriteAllText(path(x), MalformedJson), expected.Message, expected.GetType());
        }

        private static Condition Find(string name) => name switch
        {
            "preflight missing" => new Condition(name, x => File.Delete(x.PreflightPath), null, typeof(FileNotFoundException)),
            "preflight empty" => new Condition(name, x => File.WriteAllText(x.PreflightPath, ""), "Preflight report is invalid."),
            "preflight malformed" => Malformed(name, x => x.PreflightPath),
            "preflight identity" => new Condition(name, OtherPreflightIdentity, PreflightMismatch),
            "preflight target" => new Condition(name, x => Preflight(x, file => file.target = "other"), PreflightMismatch),
            "outcome missing" => new Condition(name, x => File.Delete(x.OutcomePath), "Outcome report is missing; only a Full build can be published."),
            "outcome empty" => new Condition(name, x => File.WriteAllText(x.OutcomePath, ""), "Outcome report is invalid."),
            "outcome malformed" => Malformed(name, x => x.OutcomePath),
            "outcome identity" => new Condition(name, OtherOutcomeIdentity, OutcomeMismatch),
            "mode absent" => new Condition(name, x => OutcomeWithOnly(x, ""), "Only a Full build can be published (buildMode='')."),
            "mode Incremental" => new Condition(name, Incremental, NotFullIncremental),
            // enum へ解釈して比べる実装は、次の 2 つを Full と読んで通す。
            "mode full" => new Condition(name, x => Outcome(x, file => file.buildMode = "full"), "Only a Full build can be published (buildMode='full')."),
            "mode 1" => new Condition(name, x => Outcome(x, file => file.buildMode = "1"), "Only a Full build can be published (buildMode='1')."),
            "overlay" => new Condition(name, Overlay, IsOverlay),
            "subset" => new Condition(name, Subset, IsSubset),
            // key に区切りの文字が入るので、区切りの位置で理由を読む実装は見落とす。
            "subset with a separator in the key" => new Condition(name, x => Exclude(x, "a|b|NotInSubset|StableKey|a|b"), IsSubset),
            _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
        };

        [Test]
        public void Publish_RejectsCommonCondition_WithoutOutput(
            [Values("preflight missing", "preflight empty", "preflight malformed", "preflight identity", "preflight target",
                "outcome missing", "outcome empty", "outcome malformed", "outcome identity",
                "mode absent", "mode Incremental", "mode full", "mode 1",
                "overlay", "subset", "subset with a separator in the key")] string condition,
            [Values(Single, Units)] string entry)
        {
            var expected = Find(condition);
            var result = Build(entry);
            var destination = NewDestination();
            expected.Change(result);

            AssertRejected(entry, result, destination, expected.Type, expected.Message);
            AssertNothingCreated(destination);
        }

        // ───── 理由が重なった時の順序 ─────

        [Test]
        public void Publish_ReportsTheFirstFailure(
            [Values("preflight identity + outcome missing", "preflight identity + outcome empty", "preflight identity + outcome malformed",
                "outcome identity + Incremental", "Incremental + overlay", "overlay + subset")] string pair,
            [Values(Single, Units)] string entry)
        {
            var result = Build(entry);
            var destination = NewDestination();
            string expected;
            switch (pair)
            {
                case "preflight identity + outcome missing":
                    OtherPreflightIdentity(result); File.Delete(result.OutcomePath); expected = PreflightMismatch; break;
                case "preflight identity + outcome empty":
                    OtherPreflightIdentity(result); File.WriteAllText(result.OutcomePath, ""); expected = PreflightMismatch; break;
                // 空の outcome は読むだけでは失敗しない。outcome を先に読む実装は、構文の壊れた outcome の例外で preflight の不一致を隠す。
                case "preflight identity + outcome malformed":
                    OtherPreflightIdentity(result); File.WriteAllText(result.OutcomePath, MalformedJson); expected = PreflightMismatch; break;
                case "outcome identity + Incremental":
                    OtherOutcomeIdentity(result); Incremental(result); expected = OutcomeMismatch; break;
                case "Incremental + overlay":
                    Incremental(result); Overlay(result); expected = NotFullIncremental; break;
                case "overlay + subset":
                    Overlay(result); Subset(result); expected = IsOverlay; break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(pair), pair, null);
            }

            AssertRejected(entry, result, destination, typeof(InvalidOperationException), expected);
            AssertNothingCreated(destination);
        }

        [Test]
        public void Publish_SubsetWinsOverTheEntrySpecificFailure([Values(Single, Units)] string entry)
        {
            var result = Build(entry);
            var destination = NewDestination();
            Subset(result);
            if (entry == Units)
            {
                RewriteUnits(result, x => x.state = "Failed");
                AssertRejected(entry, result, destination, typeof(InvalidOperationException), IsSubset);
                AssertNothingCreated(destination);
                return;
            }
            var existing = PlaceExistingPublication(destination);
            AssertRejected(entry, result, destination, typeof(InvalidOperationException), IsSubset);
            AssertOnlyTheExistingPublication(destination, existing);
        }

        [Test]
        public void Publish_WrongResultKindIsReportedBeforeReadingReports([Values(Single, Units)] string entry)
        {
            var result = Build(entry == Units ? Single : Units);
            var destination = NewDestination();
            File.Delete(result.PreflightPath);

            AssertRejected(entry, result, destination, typeof(InvalidOperationException), entry == Units
                ? "Only a successful build divided into units can be published with PublishUnits."
                : "A build divided into units is published with PublishUnits.");
            AssertNothingCreated(destination);
        }

        // ───── 許す物と、入口ごとの差 ─────

        [Test]
        public void Publish_AcceptsExclusionsOtherThanSubset([Values(Single, Units)] string entry)
        {
            var result = Build(entry);
            var destination = NewDestination();
            Exclude(result, "NotInSubsetX|Unreachable|LogicalKey|NotInSubsetX");

            Publish(entry, result, destination);

            Assert.That(Directory.Exists(destination), Is.True, "理由の名前を部分に含むだけの行では拒まない");
        }

        [Test]
        public void Publish_IndexRecord([Values("absent", "0", "1", "2")] string record, [Values(Single, Units)] string entry)
        {
            var result = Build(entry);
            var destination = NewDestination();
            if (record == "absent") OutcomeWithOnly(result, ",\"buildMode\":\"Full\"");
            else Outcome(result, x => x.indexRecord = int.Parse(record));

            if (entry == Single && record == "2")
            {
                AssertRejected(entry, result, destination, typeof(InvalidOperationException), "Outcome index record is unknown: 2");
                AssertNothingCreated(destination);
                return;
            }

            if (entry == Single)
            {
                ContentTransportPublisher.Publish(result, destination);
                Assert.That(ReadManifest(destination).index.version, Is.EqualTo(record == "1" ? 1 : 0));
                return;
            }

            // 単位別の索引は units.json の root から作り、outcome の記録を見ない。
            var published = ContentTransportPublisher.PublishUnits(result, destination);
            Assert.That(published.Units, Is.Not.Empty);
            foreach (var unit in published.Units)
                Assert.That(ReadManifest(unit.Path).index.version, Is.EqualTo(1), unit.Name);
        }

        [TestCase("state", "The unit report does not record a successful build of this revision.")]
        [TestCase("revision", "The unit report does not record a successful build of this revision.")]
        [TestCase("name", "The unit report and the build result name different units.")]
        public void Publish_Units_RejectsAMismatchedUnitReport(string field, string message)
        {
            var result = Build(Units);
            var destination = NewDestination();
            RewriteUnits(result, x =>
            {
                switch (field)
                {
                    case "state": x.state = "Failed"; break;
                    case "revision": x.revision = "other"; break;
                    case "name": x.units[0].name = "other"; break;
                    default: throw new ArgumentOutOfRangeException(nameof(field), field, null);
                }
            });

            AssertRejected(Units, result, destination, typeof(InvalidOperationException), message);
            AssertNothingCreated(destination);
        }

        [Test]
        public void Publish_ExistingDestinationWinsOverUnknownIndexRecord()
        {
            var result = Build(Single);
            var destination = NewDestination();
            Outcome(result, x => x.indexRecord = 2);
            var existing = PlaceExistingPublication(destination);

            AssertRejected(Single, result, destination, typeof(IOException), "Publish destination already exists.");
            AssertOnlyTheExistingPublication(destination, existing);
        }

        private static string PlaceExistingPublication(string destination)
        {
            Directory.CreateDirectory(destination);
            var file = Path.Combine(destination, "existing.txt");
            File.WriteAllText(file, "existing");
            return file;
        }

        private static void AssertOnlyTheExistingPublication(string destination, string existing)
        {
            Assert.That(Directory.GetFileSystemEntries(Path.GetDirectoryName(destination)!), Is.EqualTo(new[] { destination }), "staging を作らない");
            Assert.That(Directory.GetFileSystemEntries(destination), Is.EqualTo(new[] { existing }));
            Assert.That(File.ReadAllText(existing), Is.EqualTo("existing"));
        }
    }
}
