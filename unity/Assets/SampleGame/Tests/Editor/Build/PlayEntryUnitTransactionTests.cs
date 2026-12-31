#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 単位に分けた revision の入口の transaction（AC-C2 の transaction の行、AC-C3）と、入口が置いた値から起動の登録までの接続（AC-C6）。
    /// port の形は <see cref="PlayEntryAcquisitionTransactionTests"/> と同じ。ただし <c>CollectFacts</c> は temp の cache に対する製品の候補の判定と
    /// bridge の関数を呼び、取得の port は終わる時に temp の取得元から bootstrap の組を公開の取得で install する（World が候補と値を自作しない）。
    /// </summary>
    public sealed class PlayEntryUnitTransactionTests
    {
        private readonly List<string> _calls = new();
        private readonly List<IReadOnlyList<KeyValuePair<string, string>>> _applied = new();
        private UnitRevisionWorld _world = null!;
        private PlayEntryRoute _route = PlayEntryRoute.Built;
        // 単位に分けた共有ビルド（spring-full）を base にする利用目的。既定は同名。
        private string _runPurpose = "spring-full";
        private bool _applied1;
        private string _running = "";
        private readonly Dictionary<string, ContentAcquireOutcome> _outcomes = new();
        private int _starts;
        private PlayEntryPlan? _blocked;
        private PlayEntryPlan? _planned;
        private PlayEntryTransaction _transaction = null!;
        // 上書きの段の port（経路 Built + local edits だけが呼ぶ）。null は「呼ばれてはいけない」。
        private Func<PlayEntryOverlayResult>? _overlay;

        private static readonly string[] Effects = { "Apply", "Enter", "Prepare", "Enumerate", "Confirm", "Save", "Imports", "Overlay" };

        [SetUp]
        public void SetUp()
        {
            _world = new UnitRevisionWorld();
            _calls.Clear();
            _applied.Clear();
            _outcomes.Clear();
            _route = PlayEntryRoute.Built;
            _runPurpose = "spring-full";
            _applied1 = false;
            _running = "";
            _starts = 0;
            _blocked = _planned = null;
            _overlay = null;
            PlayEntryTransaction? transaction = null;
            transaction = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = _ => { _calls.Add("Collect"); return Facts(); },
                CancelPlay = () => _calls.Add("Cancel"),
                IsIdle = () => true,
                ApplyForOnePlay = environment => { _calls.Add("Apply"); _applied.Add(environment); _applied1 = true; },
                EnterPlaymode = () => { _calls.Add("Enter"); transaction!.OnExitingEditMode(); },
                PublishPlanned = (_, plan) => { _calls.Add("Planned:" + plan.Rule); _planned = plan; },
                PublishBlocked = (_, plan) => { _calls.Add("Blocked:" + plan.Rule); _blocked = plan; },
                PrepareSnapshot = () => _calls.Add("Prepare"),
                ReleaseSnapshot = () => _calls.Add("Release"),
                EnumerateUnsavedAssets = () => { _calls.Add("Enumerate"); return Array.Empty<string>(); },
                ConfirmSaveAssets = (_, _) => { _calls.Add("Confirm"); return true; },
                SaveAssets = () => _calls.Add("Save"),
                ApplyImports = () => _calls.Add("Imports"),
                RunOverlay = _ =>
                {
                    _calls.Add("Overlay");
                    return (_overlay ?? throw new InvalidOperationException("the overlay stage must not run"))();
                },
                StartAcquisition = () =>
                {
                    _calls.Add("Start");
                    _starts++;
                    _running = "op-units";
                    return new ContentAcquireStart(ContentAcquireStartKind.Started, 3, "op-units", "", "");
                },
                RunningAcquisitionId = () => _running,
                FindAcquisitionOutcome = id => _outcomes.TryGetValue(id, out var outcome) ? outcome : null,
                SameAcquisitionInputs = _ => (true, ""),
            });
            _transaction = transaction;
        }

        [TearDown] public void TearDown() => _world.Dispose();

        // 製品の候補の判定（launcher と同じ設定）と記録の読み。
        private PlayEntryFacts Facts()
        {
            var selection = PlayEntryCandidates.Select(_world.Cache, SampleGameBuildPurposes.SpringFull, VerifyPlayLauncher.Target,
                SampleGameBuildPurposes.FirstSceneOf,
                ContentBaseSelection.Read(_world.SelectionPath, _world.Cache, UnitRevisionWorld.Set, VerifyPlayLauncher.Target), null, _world.Settings());
            var snapshot = PlayEntryDecision.IsSnapshotRoute(_route);
            var facts = new PlayEntryFacts
            {
                RunPurpose = _runPurpose, Supply = "spring-full", Route = _route, Candidate = selection.Candidate, CandidateFailure = selection.Failure,
                CandidateWarnings = selection.Warnings, HasOnePlayLedger = _applied1,
                OpenScenes = snapshot ? new[] { ("Title", "Assets/SampleGame/Scenes/Title.unity") } : Array.Empty<(string, string)>(),
            };
            if (_applied1)
                facts.EnvironmentLayer = new PlayEntryConfigLayer(new Dictionary<string, string> { [PlayEntryDecision.RuntimeModeKey] = "directory" });
            return facts;
        }

        private void Press() { _transaction.OnExitingEditMode(); _transaction.OnTick(); }
        private int Count(string call) => _calls.Count(x => x == call);

        // 取得の port の終わり: bootstrap の組を公開の取得で install し、launcher と同じく記録の単位の entry を書く。
        private async Task FinishAcquisitionAsync(string state = "Acquired", bool install = true)
        {
            if (install)
            {
                await _world.InstallBootstrapAsync();
                ContentBaseSelection.Write(_world.SelectionPath, _world.Record(UnitRevisionWorld.At(100)).Entry!);
            }
            _outcomes["op-units"] = new ContentAcquireOutcome { operation = 3, operationId = "op-units", trigger = ContentAcquireTriggers.PlayEntry,
                state = state, reason = state, revision = UnitRevisionWorld.Revision, form = "units" };
            _running = "";
        }

        private Dictionary<string, string> AppliedValues() => _applied.Single().ToDictionary(x => x.Key, x => x.Value);

        private void AssertUnitValues(Dictionary<string, string> values)
        {
            Assert.That(values["SAMPLEGAME_CONTENT__RUNTIMEMODE"], Is.EqualTo("directory"));
            Assert.That(values["SAMPLEGAME_CONTENT__BUILDIDENTITY"], Is.EqualTo(UnitRevisionWorld.Revision));
            Assert.That(values["SAMPLEGAME_CONTENT__UNITCACHEROOT"], Is.EqualTo(Path.GetFullPath(_world.Cache)));
            Assert.That(values["SAMPLEGAME_CONTENT__UNITCONTENTSET"], Is.EqualTo(UnitRevisionWorld.Set));
            Assert.That(values["SAMPLEGAME_CONTENT__UNITREVISIONINDEXSHA256"], Is.EqualTo(_world.IndexSha));
            Assert.That(values["SAMPLEGAME_CONTENT__UNITDISKBUDGETBYTES"], Is.EqualTo(UnitRevisionWorld.Budget.ToString()));
            Assert.That(values["SAMPLEGAME_CONTENT__UNITORIGINDIRECTORY"], Is.EqualTo(Path.GetFullPath(_world.Origin)));
            Assert.That(values["SAMPLEGAME_CONTENT__UNITORIGINHTTP"], Is.EqualTo(UnitRevisionWorld.Lan));
            Assert.That(values.Keys, Has.None.EqualTo("SAMPLEGAME_CONTENT__INSTALLEDREVISIONPATH"));
        }

        // ─── AC-C3 ───

        [Test]
        public async Task Cold_AcquiresOnceThenEntersWithTheUnitValues()
        {
            Press();
            Assert.That(_starts, Is.EqualTo(1));
            Assert.That(_calls.Intersect(Effects), Is.Empty);
            await FinishAcquisitionAsync();
            _transaction.OnTick();
            Assert.That(Count("Enter"), Is.EqualTo(1));
            Assert.That(_starts, Is.EqualTo(1));
            AssertUnitValues(AppliedValues());
        }

        [Test]
        public async Task Warm_EntersWithoutAcquiringWithTheSameValues()
        {
            await FinishAcquisitionAsync();
            Press();
            Assert.That(_starts, Is.Zero);
            Assert.That(Count("Enter"), Is.EqualTo(1));
            AssertUnitValues(AppliedValues());
        }

        [TestCase("UnitFailed")]
        [TestCase("Canceled")]
        public async Task FailedOrCanceledWithoutAnyCandidate_DoesNotEnter(string state)
        {
            Press();
            await FinishAcquisitionAsync(state, install: false);
            _transaction.OnTick();
            Assert.That(Count("Enter"), Is.Zero);
            Assert.That(_blocked!.Rule, Is.EqualTo(PlayEntryRule.NoVerifiedCandidate));
        }

        [Test]
        public async Task CanceledWithAnInstalledWholeBuild_EntersWithTheWarningAsBefore()
        {
            Press();
            await _world.InstallWholeAsync("r-whole", UnitRevisionWorld.At(5));
            await FinishAcquisitionAsync("Canceled", install: false);
            _transaction.OnTick();
            Assert.That(Count("Enter"), Is.EqualTo(1));
            Assert.That(_planned!.Revision, Is.EqualTo("r-whole"));
            Assert.That(_planned.Warnings.Any(x => x.Contains("cancel", StringComparison.OrdinalIgnoreCase)), Is.True, string.Join(" | ", _planned.Warnings));
        }

        // ─── AC-E1・AC-E4: 単位の候補も重ねる経路に載る ───

        [Test]
        public async Task OpenScenesRouteWithAUnitCandidate_EntersWithTheUnitValuesAndTheSnapshotKey()
        {
            _route = PlayEntryRoute.BuiltWithOpenScenes;
            await FinishAcquisitionAsync();
            Press();
            Assert.That(_blocked, Is.Null, _blocked?.Reason);
            Assert.That(_planned!.Rule, Is.EqualTo(PlayEntryRule.SnapshotRoute));
            Assert.That(Count("Enter"), Is.EqualTo(1));
            Assert.That(Count("Overlay"), Is.Zero, "経路 Built + open scenes は上書きの段を持たない");
            var values = AppliedValues();
            AssertUnitValues(values);
            Assert.That(values[PurposeLaunchSettings.EnvironmentName(PurposeLaunchSettings.SnapshotExpectedKey)], Is.EqualTo("true"));
            Assert.That(values.Keys, Has.None.EqualTo(PurposeLaunchSettings.EnvironmentName(PurposeLaunchSettings.FirstSceneKey)));
            Assert.That(values.Keys, Has.None.EqualTo(PurposeLaunchSettings.EnvironmentName(PurposeLaunchSettings.UnitOverlayBaseUnitsKey)));
        }

        // ─── AC-E2: 経路 Built + local edits（上書きの段の要約から置く値まで） ───

        private static readonly string OverlayPathName = PurposeLaunchSettings.EnvironmentName(PurposeLaunchSettings.OverlayPathKey);
        private static readonly string OverlayIdentityName = PurposeLaunchSettings.EnvironmentName(PurposeLaunchSettings.OverlayIdentityKey);
        private static readonly string BaseUnitsName = PurposeLaunchSettings.EnvironmentName(PurposeLaunchSettings.UnitOverlayBaseUnitsKey);

        // 製品の上書きの段の規則（PlayEntryOverlay.Run）に、計画の要約を返す fake の port を通す。要約の値は計画の欄の写しの形。
        private static PlayEntryOverlayResult RunOverlayWith(PlayEntryOverlayPlanState state, string? unitOverlayBaseUnits) =>
            PlayEntryOverlay.Run(new PlayEntryOverlayPorts
            {
                Prepare = () => { },
                Plan = () => new PlayEntryOverlayPlanSummary(state, state == PlayEntryOverlayPlanState.BuildRequired ? 1 : 0,
                    Array.Empty<PlayEntryUnbuildableRoot>(), state == PlayEntryOverlayPlanState.BuildRequired ? new[] { "TexU1" } : null,
                    unitOverlayBaseUnits),
                AcknowledgeAndReuse = () => null,
                AcknowledgeAndBuild = () => new PlayEntryOverlayArtifact(true, "overlay-identity", "C:/overlay/content", "", null),
            });

        [TestCase("common,boot")]
        [TestCase("common,boot,group,u1")]
        public async Task LocalEditsRouteWithAUnitCandidate_PlacesTheOverlayKeysAndTheBaseUnitsKey_WithTheUnitValuesInOneLedger(string value)
        {
            _route = PlayEntryRoute.BuiltWithLocalEdits;
            _overlay = () => RunOverlayWith(PlayEntryOverlayPlanState.BuildRequired, value);
            await FinishAcquisitionAsync();
            Press();
            Assert.That(_blocked, Is.Null, _blocked?.Reason);
            Assert.That(_planned!.Rule, Is.EqualTo(PlayEntryRule.LocalEditsRoute));
            Assert.That(Count("Overlay"), Is.EqualTo(1));
            Assert.That(Count("Apply"), Is.EqualTo(1), "1 回の ledger");
            var values = AppliedValues();
            AssertUnitValues(values);
            Assert.That(values[OverlayPathName], Is.EqualTo("C:/overlay/content"));
            Assert.That(values[OverlayIdentityName], Is.EqualTo("overlay-identity"));
            // key が無い時も indexer の例外でなく assert の失敗として赤にする（誤った実装の検出の根拠を assert に置く）。
            Assert.That(values.TryGetValue(BaseUnitsName, out var baseUnits), Is.True, "bootstrap の組だけの値でも key を置く");
            Assert.That(baseUnits, Is.EqualTo(value));
            Assert.That(values.Where(x => x.Value.Length == 0).Select(x => x.Key), Is.Empty, "環境変数は空文字を運べない");

            PlayEntryRecord.BeginPlanned(Facts(), _planned);
            try { Assert.That(PlayEntryRecord.Load()!.record.overlayBaseUnits, Is.EqualTo(value)); }
            finally { PlayEntryRecord.Clear(); }
        }

        [TestCase(PlayEntryOverlayPlanState.NotRequired)]
        [TestCase(PlayEntryOverlayPlanState.UnbuildableOnly)]
        public async Task LocalEditsRouteWithAUnitCandidate_WithoutAnOverlay_PlacesOnlyTheUnitValues(object stateValue)
        {
            var state = (PlayEntryOverlayPlanState)stateValue;
            _route = PlayEntryRoute.BuiltWithLocalEdits;
            _overlay = () => RunOverlayWith(state, null);
            await FinishAcquisitionAsync();
            Press();
            Assert.That(Count("Enter"), Is.EqualTo(1));
            var values = AppliedValues();
            AssertUnitValues(values);
            Assert.That(values.Keys, Has.None.EqualTo(OverlayPathName));
            Assert.That(values.Keys, Has.None.EqualTo(OverlayIdentityName));
            Assert.That(values.Keys, Has.None.EqualTo(BaseUnitsName));

            PlayEntryRecord.BeginPlanned(Facts(), _planned!);
            try { Assert.That(PlayEntryRecord.Load()!.record.overlayBaseUnits, Is.Empty); }
            finally { PlayEntryRecord.Clear(); }
        }

        [Test]
        public async Task LocalEditsRouteWithAUnitCandidate_WhosePlanThrows_IsBlockedWithoutPlacingAnyKey()
        {
            // 記録の写しの欠けた単位がある時、計画は例外で止まる（版 0 や「編集なし」と読まない）。
            _route = PlayEntryRoute.BuiltWithLocalEdits;
            _overlay = () => throw new InvalidOperationException("The unit record of u2 is missing; run the content acquisition again.");
            await FinishAcquisitionAsync();
            Press();
            Assert.That(_blocked, Is.Not.Null);
            Assert.That(_blocked!.Reason, Does.Contain("u2"));
            Assert.That(Count("Apply"), Is.Zero);
            Assert.That(Count("Enter"), Is.Zero);
        }

        [Test]
        public async Task AliasedUnitRevision_IsRejectedWithItsOwnReason_AndStartsNoAcquisition()
        {
            _runPurpose = "bs4-spring-full";
            _route = PlayEntryRoute.BuiltWithLocalEdits;
            await FinishAcquisitionAsync();
            Press();
            Assert.That(_starts, Is.Zero, "取り直しても単位に分けた revision のままなので、取得を始めない");
            Assert.That(_calls.Intersect(Effects), Is.Empty);
            Assert.That(_blocked!.Rule, Is.EqualTo(PlayEntryRule.SharedBuildDivided));
            Assert.That(_blocked.Refusal?.Code, Is.EqualTo(PlayRefusalCode.SharedBuildDivided));
            Assert.That(_blocked.Recovery, Is.EqualTo(PlayEntryRecovery.SwitchToSource), "検証 Play の build は直らないので案内しない");
            Assert.That(_blocked.Reason, Does.Contain("spring-full").And.Contain("divided into units"));
        }

        [Test]
        public void TheLocalEditsConflictKeys_IncludeTheBaseUnitsKey()
            => Assert.That(PurposeLaunchSettings.LocalEditsPlayConfigKeys(Array.Empty<KeyValuePair<string, string>>()),
                Has.Member(PurposeLaunchSettings.UnitOverlayBaseUnitsKey));

        // ─── AC-C6: 入口が置いた値から起動の登録まで ───

        private sealed class Values : IConfigProvider
        {
            private readonly Dictionary<string, string> _values;
            internal Values(Dictionary<string, string> values) => _values = values;
            public void Load(Dictionary<string, string> store) { foreach (var pair in _values) store[pair.Key] = pair.Value; }
        }

        [Test]
        public async Task ColdEntryValues_StartTheBootstrapSetWithTheSettingsOrigins()
        {
            Press();
            await FinishAcquisitionAsync();
            _transaction.OnTick();
            var environment = AppliedValues();
            // 環境変数の名前を config の key へ戻す（EnvironmentVariableConfigProvider と同じ規則: 接頭辞を除き、__ を : にする）。
            var keys = environment.ToDictionary(x => x.Key.Substring("SAMPLEGAME_".Length).Replace("__", ":").ToLowerInvariant(), x => x.Value);
            var expectedKeys = new[] { "content:runtimemode", "content:buildidentity", "content:representation", "content:firstscene",
                    "world:cellcompanionset" }.Concat(ContentUnitStartup.UnitKeys.Select(x => x.ToLowerInvariant())).OrderBy(x => x).ToArray();
            Assert.That(keys.Keys.OrderBy(x => x), Is.EqualTo(expectedKeys), "D-10 の単位の Play の key の集合");
            foreach (var forbidden in new[] { "content:installedrevisionpath", "content:manifestsha256", "content:directorypath",
                         "editor:contentoverlaypath", "editor:contentoverlayidentity", "editor:contentoverlaydigest" })
                Assert.That(keys.ContainsKey(forbidden), Is.False, forbidden);

            var decision = ContentUnitStartup.Decide(new AppConfig(new IConfigProvider[] { new Values(keys) }), true, false, PlayerContentKind.Smoke);
            Assert.That(decision.Kind, Is.EqualTo(ContentUnitStartupKind.Units), decision.Reason);
            var assets = new AssetManagement();
            IReadOnlyList<ContentAcquisitionOrigin>? origins = null;
            ContentCacheStore? store = null;
            long budget = 0;
            var session = await ContentUnitStartup.Install(decision.Settings!, VerifyPlayLauncher.Target, assets, _world.Native,
                (s, o, st, digest, b) => { origins = o; store = st; budget = b; return new ContentUnitSupply(s, o, st, digest, b, action => action()); });
            try
            {
                Assert.That(_world.NativeLog.Where(x => x.EndsWith(" register")), Is.EqualTo(new[] { "common register", "boot register" }));
                Assert.That(budget, Is.EqualTo(UnitRevisionWorld.Budget));
                Assert.That(Path.GetFullPath(store!.RootPath).TrimEnd('\\'), Is.EqualTo(Path.GetFullPath(_world.Cache).TrimEnd('\\')));
                Assert.That(origins!.Select(x => x.Origin.Id), Is.EqualTo(new[] { ContentUnitStartup.DirectoryOriginId, ContentUnitStartup.HttpOriginId }));
                Assert.That(origins.Select(x => x.Trust), Is.All.EqualTo(ContentOriginTrust.AcceptDeclared));
                var unit = UnitRevisionWorld.Identity("u2");
                var found = await origins[0].Origin.FindAsync(new ContentOriginQuery(UnitRevisionWorld.Set, VerifyPlayLauncher.Target, unit),
                    System.Threading.CancellationToken.None);
                Assert.That(found.Kind, Is.EqualTo(ContentOriginAnswerKind.Found), "手元の取得元の root が設定の root: " + found.Reason);
                using var http = (HttpContentArtifactSource)origins[1].Origin.OpenArtifacts(
                    new ContentOriginEntry(UnitRevisionWorld.Set, VerifyPlayLauncher.Target, unit, null, unit));
                Assert.That(http.BaseUri.AbsoluteUri, Is.EqualTo(UnitRevisionWorld.Lan + unit + "/"));
            }
            finally { await assets.CloseContentDirectoryAsync(); }
            Assert.That(session.IsClosed, Is.True);
        }
    }
}
