#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 単位に分けた revision の候補（AC-C1）、重ねる経路の拒否の判定（AC-C2 の判定の行）、bridge の key（AC-C5）。時刻は固定値、単位の fixture は
    /// temp の取得元に手で作り公開の取得で install する（<see cref="UnitRevisionWorld"/>）。
    /// </summary>
    public sealed class PlayEntryUnitCandidatesTests
    {
        private UnitRevisionWorld _world = null!;

        [SetUp] public void SetUp() => _world = new UnitRevisionWorld();
        [TearDown] public void TearDown() => _world.Dispose();

        private PlayEntryCandidateSelection Select(ContentBaseSelectionRead? record = null, ContentPinRead? pin = null, UnitRevisionWorld? world = null)
        {
            var w = world ?? _world;
            return PlayEntryCandidates.Select(w.Cache, SampleGameBuildPurposes.SpringFull, VerifyPlayLauncher.Target, SampleGameBuildPurposes.FirstSceneOf,
                record, pin, w.Settings());
        }

        // ─── AC-C1 (i): pin ───

        [Test]
        public async Task UnitPin_WithTheSetInstalled_IsTheUnitCandidate()
        {
            await _world.InstallBootstrapAsync();
            var selection = Select(pin: _world.Pin(UnitRevisionWorld.Revision, _world.IndexSha));
            Assert.That(selection.Candidate, Is.Not.Null, selection.Failure);
            Assert.That(selection.Candidate!.Form, Is.EqualTo(ContentRevisionForm.Units));
            Assert.That(selection.Candidate.Revision, Is.EqualTo(UnitRevisionWorld.Revision));
            Assert.That(selection.Candidate.IndexSha256, Is.EqualTo(_world.IndexSha));
            Assert.That(selection.Candidate.Source, Is.EqualTo("pin"));
            Assert.That(selection.Candidate.BootstrapUnits, Is.EqualTo(new[] { "common", "boot" }));
            Assert.That(selection.Candidate.Install, Is.Null);
        }

        [Test]
        public async Task UnitPin_WithTheSetIncomplete_HasNoCandidateEvenWithAWholeBuildInstalled()
        {
            await _world.InstallWholeAsync("r-whole", UnitRevisionWorld.At(5));
            await _world.InstallBootstrapAsync();
            _world.RemoveInstalledUnit("boot");
            var selection = Select(pin: _world.Pin(UnitRevisionWorld.Revision, _world.IndexSha));
            Assert.That(selection.Candidate, Is.Null, "目的 build へ移らない");
            StringAssert.Contains(_world.PinPath, selection.Failure);
            StringAssert.Contains("units", selection.Failure);
        }

        [Test]
        public async Task PinDigestMatchingNeither_HasNoCandidateAndTheFailureNamesThePin()
        {
            await _world.InstallWholeAsync("r-whole", UnitRevisionWorld.At(5));
            await _world.InstallBootstrapAsync();
            var selection = Select(pin: _world.Pin(UnitRevisionWorld.Revision, new string('9', 64)));
            Assert.That(selection.Candidate, Is.Null);
            StringAssert.Contains(_world.PinPath, selection.Failure);
        }

        // ─── AC-C1 (ii): 記録の単位の entry と目的 build の install の時刻 ───

        [TestCase("0-whole", 10, 5, "units")]
        [TestCase("0-whole", 10, 15, "whole")]
        [TestCase("0-whole", 10, 10, "whole")]
        [TestCase("z-whole", 10, 5, "units")]
        [TestCase("z-whole", 10, 15, "whole")]
        [TestCase("z-whole", 10, 10, "whole")]
        public async Task RecordedUnitEntryAgainstAWholeInstall_TheNewerWinsAndATieIsTheWholeBuild(string whole, int selected, int installed, string expected)
        {
            await _world.InstallBootstrapAsync();
            await _world.InstallWholeAsync(whole, UnitRevisionWorld.At(installed));
            var selection = Select(record: _world.Record(UnitRevisionWorld.At(selected)));
            Assert.That(selection.Candidate, Is.Not.Null, selection.Failure);
            Assert.That(selection.Candidate!.Revision, Is.EqualTo(expected == "units" ? UnitRevisionWorld.Revision : whole));
            Assert.That(selection.Candidate.Form, Is.EqualTo(expected == "units" ? ContentRevisionForm.Units : ContentRevisionForm.Whole));
            if (expected == "units") Assert.That(selection.Candidate.Source, Is.EqualTo("record"));
        }

        // ─── AC-C1 (iii): 記録の単位の組が欠ける ───

        [Test]
        public async Task RecordedUnitSetMissing_IsSkippedWithAWarningInThePlanAndThePlayRecord()
        {
            await _world.InstallBootstrapAsync();
            _world.RemoveInstalledUnit("common");
            await _world.InstallWholeAsync("r-whole", UnitRevisionWorld.At(5));
            var selection = Select(record: _world.Record(UnitRevisionWorld.At(10)));
            Assert.That(selection.Candidate!.Revision, Is.EqualTo("r-whole"));
            var skipped = selection.Warnings.Where(x => x.StartsWith("Skipped while selecting content:", StringComparison.Ordinal)).ToArray();
            Assert.That(skipped.Length, Is.EqualTo(1));
            StringAssert.Contains(UnitRevisionWorld.Revision, skipped[0]);

            var facts = new PlayEntryFacts { RunPurpose = "spring-full", Route = PlayEntryRoute.Built, Candidate = selection.Candidate,
                CandidateWarnings = selection.Warnings };
            var plan = PlayEntryDecision.Decide(facts);
            Assert.That(plan.Rule, Is.EqualTo(PlayEntryRule.BuiltRoute));
            Assert.That(plan.Warnings, Does.Contain(skipped[0]));
            PlayEntryRecord.BeginPlanned(facts, plan);
            try { Assert.That(PlayEntryRecord.Load()!.policy.warnings, Does.Contain(skipped[0])); }
            finally { PlayEntryRecord.Clear(); }
        }

        // ─── AC-C1 (iv): 単位の install は目的 build の候補にならない ───

        [Test]
        public async Task NewerUnitInstallAlone_IsNotAWholeBuildCandidate()
        {
            await _world.InstallWholeAsync("r-whole", UnitRevisionWorld.At(5));
            await _world.InstallUnitsAsync("u2");
            var receipt = Path.Combine(_world.Cache, "installed", UnitRevisionWorld.Set, UnitRevisionWorld.Identity("u2"), "receipt.json");
            File.WriteAllText(receipt, System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(receipt), "\"installedUtc\"\\s*:\\s*\"[^\"]*\"",
                "\"installedUtc\":\"" + UnitRevisionWorld.At(20).ToString("o") + "\""));
            var selection = Select();
            Assert.That(selection.Candidate!.Revision, Is.EqualTo("r-whole"));
            Assert.That(selection.Candidate.HasMultiple, Is.False, "単位の install を目的 build として数えない");
            Assert.That(selection.Warnings.Any(x => x.Contains(".u.")), Is.False);

            using var empty = new UnitRevisionWorld();
            await empty.InstallUnitsAsync("u2");
            var none = Select(world: empty);
            Assert.That(none.Candidate, Is.Null);
            Assert.That(none.Failure, Does.Not.Contain(".u."));
        }

        // ─── AC-C1 (vi): 宣言の照合 ───

        [Test]
        public async Task UnitCandidateWithAnotherDeclaration_IsNotACandidate()
        {
            using var other = new UnitRevisionWorld("summer-full");
            await other.InstallBootstrapAsync();
            var selection = Select(pin: other.Pin(UnitRevisionWorld.Revision, other.IndexSha), world: other);
            Assert.That(selection.Candidate, Is.Null);
            StringAssert.Contains("summer-full", selection.Failure);
        }

        // ─── AC-C1 (vii): Play の record の単位の欄 ───

        [Test]
        public async Task UnitCandidatePlay_RecordsTheFormDigestSourceAndBootstrapSet()
        {
            await _world.InstallBootstrapAsync();
            var selection = Select(record: _world.Record(UnitRevisionWorld.At(10)));
            var facts = new PlayEntryFacts { RunPurpose = "spring-full", Route = PlayEntryRoute.Built, Candidate = selection.Candidate };
            var plan = PlayEntryDecision.Decide(facts);
            Assert.That(plan.Rule, Is.EqualTo(PlayEntryRule.BuiltRoute));
            PlayEntryRecord.BeginPlanned(facts, plan);
            try
            {
                var record = PlayEntryRecord.Load()!.record;
                Assert.That(record.contentForm, Is.EqualTo("Units"));
                Assert.That(record.indexSha256, Is.EqualTo(_world.IndexSha));
                Assert.That(record.candidateSource, Is.EqualTo("record"));
                Assert.That(record.bootstrapUnits, Is.EqualTo(new[] { "common", "boot" }));
            }
            finally { PlayEntryRecord.Clear(); }
        }

        // ─── AC-E1: 単位の候補も重ねる経路に載る（判定の行） ───

        [TestCase(PlayEntryRoute.BuiltWithOpenScenes, PlayEntryRule.SnapshotRoute)]
        [TestCase(PlayEntryRoute.BuiltWithLocalEdits, PlayEntryRule.LocalEditsRoute)]
        public async Task UnitCandidateOnAnOverlayRoute_IsNotRejected_AndIntervenesWithTheUnitValues(object routeValue, object ruleValue)
        {
            var route = (PlayEntryRoute)routeValue;
            await _world.InstallBootstrapAsync();
            var candidate = Select(record: _world.Record(UnitRevisionWorld.At(10))).Candidate!;
            var plan = PlayEntryDecision.Decide(new PlayEntryFacts
            {
                RunPurpose = "spring-full", Route = route, Candidate = candidate,
                OpenScenes = new[] { ("Title", "Assets/SampleGame/Scenes/Title.unity") },
            });
            Assert.That(plan.Action, Is.EqualTo(PlayEntryAction.Intervene), plan.Reason);
            Assert.That(plan.Rule, Is.EqualTo((PlayEntryRule)ruleValue));
            Assert.That(plan.Revision, Is.EqualTo(candidate.Revision));
            // 置く値は単位の候補の値に複製の key を足した物（初回 Scene は置かない）。上書きの key は上書きの段の結果が足す。
            Assert.That(plan.Environment.Select(x => x.Key).ToArray(),
                Is.EquivalentTo(PurposeLaunchSettings.SnapshotPlay(candidate.PlacedEnvironment).Select(x => x.Key).ToArray()));
        }

        [Test]
        public void TheRetiredRuleKeepsItsValueAndPosition()
            // record に残った古い値を読むために enum に残す（順は動かさない）。
            => Assert.That(PlayEntryRule.UnitRevisionCannotCarryScenes, Is.GreaterThan(PlayEntryRule.NoVerifiedCandidate)
                .And.LessThan(PlayEntryRule.BuiltWithReusableScenes));

        // ─── AC-C5: bridge の key ───

        private static Dictionary<string, string> Expected(UnitRevisionWorld world, bool lan = true)
        {
            var values = new Dictionary<string, string>
            {
                ["SAMPLEGAME_CONTENT__RUNTIMEMODE"] = "directory",
                ["SAMPLEGAME_CONTENT__BUILDIDENTITY"] = UnitRevisionWorld.Revision,
                ["SAMPLEGAME_CONTENT__REPRESENTATION"] = "Full",
                ["SAMPLEGAME_CONTENT__FIRSTSCENE"] = "Title",
                ["SAMPLEGAME_WORLD__CELLCOMPANIONSET"] = "Full",
                ["SAMPLEGAME_CONTENT__UNITCACHEROOT"] = Path.GetFullPath(world.Cache),
                ["SAMPLEGAME_CONTENT__UNITCONTENTSET"] = UnitRevisionWorld.Set,
                ["SAMPLEGAME_CONTENT__UNITREVISIONINDEXSHA256"] = world.IndexSha,
                ["SAMPLEGAME_CONTENT__UNITDISKBUDGETBYTES"] = UnitRevisionWorld.Budget.ToString(),
                ["SAMPLEGAME_CONTENT__UNITORIGINDIRECTORY"] = Path.GetFullPath(world.Origin),
            };
            if (lan) values["SAMPLEGAME_CONTENT__UNITORIGINHTTP"] = UnitRevisionWorld.Lan;
            return values;
        }

        [Test]
        public async Task UnitCandidateValues_AreTheSettingsAndTheCache_WithoutThePairOrDirectoryKeys()
        {
            await _world.InstallBootstrapAsync();
            var placed = Select(pin: _world.Pin(UnitRevisionWorld.Revision, _world.IndexSha)).Candidate!.PlacedEnvironment
                .ToDictionary(x => x.Key, x => x.Value);
            Assert.That(placed, Is.EquivalentTo(Expected(_world)));
            Assert.That(placed.Keys, Has.None.EqualTo("SAMPLEGAME_CONTENT__INSTALLEDREVISIONPATH"));
            Assert.That(placed.Keys, Has.None.EqualTo("SAMPLEGAME_CONTENT__MANIFESTSHA256"));
            Assert.That(placed.Keys, Has.None.EqualTo("SAMPLEGAME_CONTENT__DIRECTORYPATH"));

            var withoutLan = PlayEntryCandidates.Select(_world.Cache, SampleGameBuildPurposes.SpringFull, VerifyPlayLauncher.Target,
                SampleGameBuildPurposes.FirstSceneOf, null, _world.Pin(UnitRevisionWorld.Revision, _world.IndexSha), _world.Settings(lan: ""));
            Assert.That(withoutLan.Candidate!.PlacedEnvironment.ToDictionary(x => x.Key, x => x.Value), Is.EquivalentTo(Expected(_world, lan: false)));
        }

        [TestCase("content:unitCacheRoot", "C:/cache")]
        [TestCase("content:unitContentSet", "spring-full")]
        [TestCase("content:unitRevisionIndexSha256", "")]
        [TestCase("content:unitDiskBudgetBytes", "")]
        [TestCase("content:unitOriginDirectory", "C:/origin")]
        [TestCase("content:unitOriginHttp", "")]
        public async Task ExplicitUnitKey_TheEntryDoesNotIntervene(string key, string value)
        {
            await _world.InstallBootstrapAsync();
            var candidate = Select(record: _world.Record(UnitRevisionWorld.At(10))).Candidate;
            var layer = PlayEntryConfigLayer.From(new[] { new KeyValuePair<string, string>(key, value) });
            Assert.That(layer.HasAny, Is.True, key + " は明示設定と数える（空文字を含む）");
            var plan = PlayEntryDecision.Decide(new PlayEntryFacts
                { RunPurpose = "spring-full", Route = PlayEntryRoute.Built, Candidate = candidate, JsonLayer = layer });
            Assert.That(plan.Action, Is.EqualTo(PlayEntryAction.PassThrough), key);
            Assert.That(plan.Rule, Is.EqualTo(PlayEntryRule.ExplicitSetting), key);
            Assert.That(plan.Environment, Is.Empty, "入口は値を書かない");
            var environment = PlayEntryConfigLayer.From(new[] { new KeyValuePair<string, string>(PurposeLaunchSettings.EnvironmentName(key).Replace("SAMPLEGAME_", "").Replace("__", ":"), value) });
            Assert.That(environment.HasAny, Is.True, "環境変数の層の名前（大文字）でも数える");
        }
    }
}
