#nullable enable

using OneStarMaker.Editor.Play;
using OneStarMaker.Editor.Play.Player;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 製品と全ての値が違う別の登録（宣言の名前・既定・並び、初回 Scene、map、表現、接頭辞、config、取得元、root、実行 file、上書きの関数）。
    /// 機構が登録だけから値を読み、SampleGame の値を持ち込まないことを、この登録で入口を通して確かめる。
    /// </summary>
    internal static class PlayHostFixture
    {
        internal sealed class VerifyRefusalScope : IDisposable
        {
            private readonly string _saved = SessionState.GetString(PlayEntryVerifyReservation.RefusalKey, "");

            public void Dispose()
            {
                if (_saved.Length == 0) SessionState.EraseString(PlayEntryVerifyReservation.RefusalKey);
                else SessionState.SetString(PlayEntryVerifyReservation.RefusalKey, _saved);
            }
        }

        internal static void ExpectVerifyHostRefusal(string operation, PlayRefusal refusal) =>
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Error,
                "[VerifyPlay] " + operation + ": Rejected at Start: " + refusal.ForDisplay());

        internal static PlayerLaunchRefusalNotice IsolatedPlayerNotice()
        {
            var json = string.Empty;
            return new PlayerLaunchRefusalNotice(() => json, value => json = value, () => json = string.Empty, () => System.DateTimeOffset.UtcNow);
        }

        internal const string Prefix = "ALTGAME_";
        internal const string Extra = "alt-extra";
        internal const string Other = "alt-other";

        internal static BuildPurposeDeclaration Declare(string name, string primary = "Whitebox", string defaultValue = "on") =>
            new(name, new[] { "AltRoot" }, new BuildRequest(Array.Empty<BuildTag>()),
                new BuildRepresentationSelection(primary == "Full" ? new[] { "Full" } : new[] { primary, "Full" }, BuildRepresentationMode.First),
                new[] { new KeyValuePair<string, string>("alt:flag", defaultValue) });

        /// <summary>別の登録の定義。<paramref name="overlayCalls"/> と <paramref name="builds"/> は上書きの関数と build 関数の呼び出しを記録する。</summary>
        internal static PlayEntryHostDefinition Definition(string root, List<string>? overlayCalls = null, List<string>? builds = null,
            IReadOnlyList<BuildPurposeDeclaration>? declarations = null)
        {
            var calls = overlayCalls ?? new List<string>();
            return new PlayEntryHostDefinition
            {
                // 並びは逆順で渡す（機構は ordinal に並べ直す）。
                Declarations = declarations ?? new[] { Declare(Other, "Full"), Declare(Extra) },
                DefaultDeclaration = Other,
                FirstSceneOf = name => name == Extra || name == Other ? "AltFirst-" + name : throw new ArgumentException("No first scene: " + name),
                SceneVariantOf = primary => primary == "Full" ? string.Empty : primary == "Whitebox" ? "AltBox" : throw new ArgumentException(primary),
                EnvironmentPrefix = Prefix,
                AppConfigPath = "Assets/Alt/alt-config.json",
                SceneResourceMapPath = "Assets/Alt/AltMap.asset",
                UiCommonPath = "Assets/Alt/AltUi.unity",
                ContentArtifactsRoot = Path.Combine(root, "alt-content"),
                BuildForVerify = declaration =>
                {
                    builds?.Add(declaration.Name);
                    throw new InvalidOperationException("alt build spy: " + declaration.Name);
                },
                OverlayContentSetOf = declaration => declaration.Name + "-alt-edits",
                PlayerOverlayContentSetOf = declaration => declaration.Name + "-alt-player-edits",
                OverlayPorts = (declaration, install, supplied, contentSet, now) =>
                {
                    calls.Add("install:" + declaration.Name + ":" + contentSet);
                    return new PlayEntryOverlayPorts();
                },
                UnitOverlayPorts = (declaration, unitBase, supplied, contentSet, now) =>
                {
                    calls.Add("unit:" + declaration.Name + ":" + contentSet);
                    return new PlayEntryOverlayPorts();
                },
                LocalPublishOriginId = "alt-local",
                LanOriginId = "alt-lan",
                DefaultOriginRoot = Path.Combine(root, "alt-origin"),
                DeliveryContentSet = Extra,
                DeliveryRepresentation = "Whitebox",
                Player = new PlayEntryPlayerDefinition
                {
                    Declaration = Extra,
                    ArtifactsRoot = Path.Combine(root, "alt-player"),
                    Executable = "Alt.exe",
                    StartScene = "Assets/Alt/AltStart.unity",
                    BuildGuidance = "Build the alt Player.",
                    MutationAssetRoot = "Assets/Resources/Alt",
                    MutationRuntimeConfig = "Assets/StreamingAssets/alt-runtime.json",
                    MutationMarker = ".alt-owner",
                },
            };
        }

        internal static PlayHostAccess Access(PlayEntryHostDefinition definition) => new(() => PlayHostRegistration.Adopt(definition));

        internal static PlayEntryHost Host(PlayEntryHostDefinition definition) => Access(definition).Read().Require();
    }

    /// <summary>AC3・AC4: 別の登録への差し替えと、保存形式・log の互換。Play・build・Player の起動はしない。</summary>
    public sealed class PlayHostBindingTests
    {
        private const string LedgerKey = "OSM.ContentDelivery.PlayBridge.v1";
        private string _root = "";
        private string _savedLedger = "";
        private readonly Dictionary<string, string?> _savedEnvironment = new();

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "osm-host", Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(_root);
            _savedLedger = SessionState.GetString(LedgerKey, string.Empty);
            SessionState.EraseString(LedgerKey);
            _savedEnvironment.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            // 置いた値を ledger で戻し、残りは直接戻す（他の test の環境に残さない）。
            SessionState.EraseString(LedgerKey);
            if (_savedLedger.Length != 0) SessionState.SetString(LedgerKey, _savedLedger);
            foreach (var pair in _savedEnvironment) Environment.SetEnvironmentVariable(pair.Key, pair.Value);
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private void Remember(params string[] names)
        {
            foreach (var name in names)
                if (!_savedEnvironment.ContainsKey(name)) _savedEnvironment[name] = Environment.GetEnvironmentVariable(name);
        }

        // ═══ AC3: 一覧・既定・検索 ═══

        [Test]
        public void AlternateHost_ListsOrdinal_DefaultsToItsOwn_AndRejectsUnknownNames()
        {
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            Assert.That(host.Names, Is.EqualTo(new[] { PlayHostFixture.Extra, PlayHostFixture.Other }));
            Assert.That(host.Default.Name, Is.EqualTo(PlayHostFixture.Other));
            Assert.Throws<ArgumentException>(() => host.Find("spring-full"), "製品の宣言を別の登録で受けない");
            Assert.Throws<ArgumentException>(() => PlayEntrySettings.SetRunPurpose(host, "spring-full"), "明示の指定の未登録の名前は拒否");
            // 保存値（製品の宣言名かもしれない）が別の登録に無ければ、別の登録の既定へ戻す（保存値は書き換えない）。
            var stored = EditorUserSettings.GetConfigValue(PlayEntrySettings.RunPurposeKey);
            var expected = host.TryFind(stored, out _) ? stored : PlayHostFixture.Other;
            Assert.That(PlayEntrySettings.RunPurposeOf(host), Is.EqualTo(expected));
            Assert.That(EditorUserSettings.GetConfigValue(PlayEntrySettings.RunPurposeKey), Is.EqualTo(stored));
        }

        // ═══ AC3: Source・Built の環境変数（接頭辞・表現・初回 Scene） ═══

        [Test]
        public void AlternateHost_SourceAndDirectoryValues_UseOnlyItsPrefixVariantAndFirstScene()
        {
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            var extra = host.Find(PlayHostFixture.Extra);
            var source = PurposeLaunchSettings.PlayAs(extra, host);
            Assert.That(source.PlacedEnvironment.Select(x => x.Key), Is.EquivalentTo(new[]
                { "ALTGAME_CONTENT__RUNTIMEMODE", "ALTGAME_ASSETS__SCENEVARIANT", "ALTGAME_ALT__FLAG" }));
            Assert.That(source.PlacedEnvironment.Single(x => x.Key == "ALTGAME_ASSETS__SCENEVARIANT").Value, Is.EqualTo("AltBox"));

            var directory = PurposeLaunchSettings.DirectoryPlay("C:/cache/installed/alt-extra/rev", "abc", "rev", "Whitebox", extra.RuntimeDefaults,
                host.FirstSceneOf(extra.Name), host);
            Assert.That(directory.All(x => x.Key.StartsWith(PlayHostFixture.Prefix, StringComparison.Ordinal)), Is.True, "旧い接頭辞の値を残さない");
            Assert.That(directory.Single(x => x.Key == "ALTGAME_CONTENT__FIRSTSCENE").Value, Is.EqualTo("AltFirst-alt-extra"));
            var snapshot = PurposeLaunchSettings.SnapshotPlay(directory, host);
            Assert.That(snapshot.Any(x => x.Key == "ALTGAME_CONTENT__FIRSTSCENE"), Is.False);
            Assert.That(snapshot.Single(x => x.Key == LaunchKeys.EnvironmentName(PlayHostFixture.Prefix, LaunchKeys.SnapshotExpected)).Value, Is.EqualTo("true"));
            var units = PurposeLaunchSettings.UnitPlay("C:/cache", "alt-extra", "rev", "idx", 10, "", "", "Whitebox", extra.RuntimeDefaults,
                host.FirstSceneOf(extra.Name), host);
            Assert.That(units.All(x => x.Key.StartsWith(PlayHostFixture.Prefix, StringComparison.Ordinal)), Is.True);
        }

        [Test]
        public void AlternateHost_DecisionAndScenes_UseItsUiCommonPathAndPrefix()
        {
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            Assert.That(PlayEntryDecision.OpenSceneProblems(new[] { ("AltUi", host.UiCommonPath) }, host.UiCommonPath)?.Reason, Does.Contain("UICommon"));
            Assert.That(PlayEntryDecision.OpenSceneProblems(new[] { ("AltUi", SampleGameBootstrapContentComposer.UiCommonPath) }, host.UiCommonPath),
                Is.Null, "製品の UICommon の path を別の登録で拒まない");
            Assert.That(VerifyPlayLauncher.FindReusableScenes(new[] { ("AltUi", host.UiCommonPath) }, new HashSet<string>(), host.UiCommonPath),
                Has.Count.EqualTo(1));
            Remember("ALTGAME_CONTENT__RUNTIMEMODE");
            Environment.SetEnvironmentVariable("ALTGAME_CONTENT__RUNTIMEMODE", "directory");
            Assert.That(PlayEntryInterceptor.ReadEnvironmentLayer(host).TryGet("content:runtimeMode", out var mode) && mode == "directory", Is.True);
        }

        // ═══ AC3: 取得・Verify・受領 ═══

        [Test]
        public void AlternateHost_Acquisition_UsesItsOriginsAndThePinnedDeclaration()
        {
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            var settings = ContentAcquireLauncher.LoadSettings(host, PlayHostFixture.Extra);
            Assert.That(settings.RunPurpose, Is.EqualTo(PlayHostFixture.Extra));
            Assert.That(settings.Host, Is.SameAs(host));
            Assert.That(settings.Origins[0].Origin.Id, Is.EqualTo("alt-local"));
            Assert.That(ContentOriginSettings.Origins("C:/o", "http://127.0.0.1:1/", host).Select(x => x.Origin.Id),
                Is.EqualTo(new[] { "alt-local", "alt-lan" }));
        }

        [Test]
        public void AlternateHost_Verify_BuildsTheAddedDeclarationWithItsFunction()
        {
            var builds = new List<string>();
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root, builds: builds));
            var stages = new VerifyPlayLauncher.PurposeStages(host.Find(PlayHostFixture.Extra), false, host.FirstSceneOf, new ContentDeliveryWindow.Settings(), host);
            var ex = Assert.Throws<InvalidOperationException>(() => stages.Produce());
            Assert.That(ex!.Message, Does.Contain("alt build spy"));
            Assert.That(PlayRefusal.FromException(ex)?.Code, Is.EqualTo(PlayRefusalCode.VerifyBuildFailed));
            Assert.That(builds, Is.EqualTo(new[] { PlayHostFixture.Extra }), "build の引数は登録の関数に渡した宣言");
            var published = new PublishedContent("C:/p", "abc", "rev", PlayHostFixture.Extra, PlayHostFixture.Extra, "Whitebox",
                new[] { new KeyValuePair<string, string>("alt:flag", "on") });
            var values = stages.BridgeValues(published, new InstalledContent("C:/cache/installed/alt-extra/rev", "abc", "rev"));
            Assert.That(values.Single(x => x.Key == "ALTGAME_CONTENT__FIRSTSCENE").Value, Is.EqualTo("AltFirst-alt-extra"));
        }

        [Test]
        public void AlternateHost_Receive_ValidatesTheManifestAgainstItsDeclarations()
        {
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            var published = Path.Combine(_root, "published");
            Directory.CreateDirectory(published);
            var manifest = new ContentTransportManifest
            {
                revision = "rev-1",
                declaration = new ContentManifestDeclaration
                {
                    name = PlayHostFixture.Extra, representation = "Whitebox",
                    runtimeDefaults = new[] { new ContentManifestDeclarationValue { key = "alt:flag", value = "on" } },
                },
            };
            File.WriteAllText(Path.Combine(published, "transport.json"), JsonUtility.ToJson(manifest));
            var result = new ContentBatchResult.Success
            {
                identity = "rev-1", publishPath = published, declaration = PlayHostFixture.Extra, exitCode = ContentBatchResult.ExitSuccess,
                manifestSha256 = VerifyPlayLauncher.Sha256(Path.Combine(published, "transport.json")),
            };
            Assert.That(VerifyPlayLauncher.ValidatePublished(result, published, host, out _, out var declaration), Is.Null);
            Assert.That(declaration!.Name, Is.EqualTo(PlayHostFixture.Extra));
            // 製品の登録は同じ manifest を知らない宣言として拒む（未知名の成功を拒む）。
            var refusal = VerifyPlayLauncher.ValidatePublished(result, published, out _, out _);
            Assert.That(refusal?.Reason, Does.Contain("Unknown build purpose"));
            Assert.That(refusal?.Code, Is.EqualTo(PlayRefusalCode.DeclarationUnregistered));
            Assert.That(refusal?.NextAction, Is.Not.Empty);
        }

        // ═══ AC3: 遊べる Player ═══

        [Test]
        public void AlternateHost_Player_UsesItsRootExecutablePrefixDeclarationAndOverlayFunction()
        {
            var calls = new List<string>();
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root, calls));
            var ports = PlayerOverlayLaunch.ProductPorts(host);
            Assert.That(ports.ExecutableName(), Is.EqualTo("Alt.exe"));
            Assert.That(ports.EnvironmentPrefix(), Is.EqualTo(PlayHostFixture.Prefix));
            Assert.That(ports.RecordPath(), Is.EqualTo(PlayerObservationLocation.Normalize(
                Path.Combine(_root, "alt-player", "overlays", PlayerOverlayRecords.LastAttemptFileName))));
            ports.OverlayPorts(new ContentInstallResult("C:/r", "C:/r/content",
                new ValidatedContentManifest("sha", new ContentTransportManifest { contentSet = PlayHostFixture.Extra, revision = "rev", target = "t" },
                    Array.Empty<ContentTransportFile>(), 0), true));
            Assert.That(calls, Is.EqualTo(new[] { "install:alt-extra:alt-extra-alt-player-edits" }));

            var inherited = new Dictionary<string, string> { ["ALTGAME_OLD"] = "x", ["SAMPLEGAME_KEEP"] = "y", ["PATH"] = "p" };
            var environment = PlayerOverlayLaunch.BuildEnvironment(inherited, "C:/r", "sha", null, host.EnvironmentPrefix);
            Assert.That(environment.Keys, Is.EquivalentTo(new[] { "SAMPLEGAME_KEEP", "PATH", "ALTGAME_CONTENT__INSTALLEDREVISIONPATH", "ALTGAME_CONTENT__MANIFESTSHA256" }));
            Assert.That(PlayerCompatibility.Select(new[] { "Assets/Resources/Alt/x/a.asset", "Assets/Resources/Alt.meta",
                "Assets/StreamingAssets/alt-runtime.json", "Assets/Resources/BS4/x/a.asset" }, host.Player),
                Is.EqualTo(new[] { "Assets/Resources/BS4/x/a.asset" }), "登録の一時の場所だけを指紋から外す");
        }

        // ═══ AC3: 製品の入口を別の登録で通す（判定の入力・子 process の要求・複製の map・上書きの環境） ═══

        [Test]
        public void BuiltConflictsUseCapturedHostPrefix()
        {
            var definition = PlayHostFixture.Definition(_root);
            definition.SceneResourceMapPath = SampleGameBootstrapContentComposer.SceneResourceMapPath;
            definition.EnvironmentPrefix = "HARBOR_";
            var access = PlayHostFixture.Access(definition);
            var host = access.Read().Require();
            const string harbor = "HARBOR_ALT__FLAG";
            const string sample = "SAMPLEGAME_ALT__FLAG";
            var savedHarbor = Environment.GetEnvironmentVariable(harbor);
            var savedSample = Environment.GetEnvironmentVariable(sample);
            var savedPurpose = PlayEntrySettings.StoredRunPurpose;
            var savedRoute = PlayEntrySettings.StoredRoute;
            try
            {
                PlayEntrySettings.SetRunPurpose(host, PlayHostFixture.Extra);
                foreach (var route in new[] { PlayEntryRoute.Built, PlayEntryRoute.BuiltWithOpenScenes, PlayEntryRoute.BuiltWithLocalEdits })
                {
                    PlayEntrySettings.Route = route;
                    Environment.SetEnvironmentVariable(sample, null);
                    Environment.SetEnvironmentVariable(harbor, "blocked");
                    PlayEntryFacts Read() => PlayEntryInterceptor.CollectFacts(access, false, null, Array.Empty<string>(),
                        Array.Empty<(string, string)>());
                    Assert.That(Read().ConflictReason?.Reason, Does.Contain(harbor), route.ToString());
                    Environment.SetEnvironmentVariable(harbor, null);
                    Environment.SetEnvironmentVariable(sample, "unrelated");
                    Assert.That(Read().ConflictReason?.Reason ?? "", Does.Not.Contain(sample), route.ToString());
                }
            }
            finally
            {
                Environment.SetEnvironmentVariable(harbor, savedHarbor);
                Environment.SetEnvironmentVariable(sample, savedSample);
                EditorUserSettings.SetConfigValue(PlayEntrySettings.RunPurposeKey, savedPurpose);
                EditorUserSettings.SetConfigValue(PlayEntrySettings.RouteKey, savedRoute);
            }
        }

        [Test]
        public void AlternateHost_PressFacts_AreCollectedWithItsRegistration()
        {
            // 開いている Scene の再利用の判定は map の asset を読むので、この test だけ実在の map を指す（接頭辞と表現は別の登録のまま）。
            var definition = PlayHostFixture.Definition(_root);
            definition.SceneResourceMapPath = SampleGameBootstrapContentComposer.SceneResourceMapPath;
            var host = PlayHostFixture.Host(definition);
            var access = PlayHostFixture.Access(definition);
            var savedPurpose = EditorUserSettings.GetConfigValue(PlayEntrySettings.RunPurposeKey);
            var savedRoute = EditorUserSettings.GetConfigValue(PlayEntrySettings.RouteKey);
            try
            {
                EditorUserSettings.SetConfigValue(PlayEntrySettings.RunPurposeKey, PlayHostFixture.Extra);
                EditorUserSettings.SetConfigValue(PlayEntrySettings.RouteKey, nameof(PlayEntryRoute.Source));
                // batch の除外の後の製品の本体（Scene は空で渡す。Test Runner の Scene の除外も通らない）。
                var facts = PlayEntryInterceptor.CollectFacts(access, false, null, Array.Empty<string>(), Array.Empty<(string, string)>());
                Assert.That(facts.HostUnadopted, Is.False);
                Assert.That(facts.Host!.Names, Is.EqualTo(host.Names));
                Assert.That((facts.RunPurpose, facts.Route), Is.EqualTo((PlayHostFixture.Extra, PlayEntryRoute.Source)));
                var names = facts.SourceEnvironment!.Select(x => x.Key).ToArray();
                Assert.That(names, Is.EquivalentTo(new[] { "ALTGAME_CONTENT__RUNTIMEMODE", "ALTGAME_ASSETS__SCENEVARIANT", "ALTGAME_ALT__FLAG" }),
                    "Source の判定の入力は押下の登録の接頭辞と表現で作る");
                Assert.That(facts.SourceEnvironment!.Single(x => x.Key == "ALTGAME_ASSETS__SCENEVARIANT").Value, Is.EqualTo("AltBox"));
            }
            finally
            {
                EditorUserSettings.SetConfigValue(PlayEntrySettings.RunPurposeKey, savedPurpose);
                EditorUserSettings.SetConfigValue(PlayEntrySettings.RouteKey, savedRoute);
            }
        }

        [Test]
        public void AlternateHost_PlayerLaunch_RequestsItsExecutableAndPrefixOnly()
        {
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            const string playerId = "20261217T010000000Z-alt";
            var playerDirectory = Path.Combine(_root, "alt-player", "players", playerId);
            var install = new ContentInstallResult("C:/cache/alt", "C:/cache/alt/content",
                new ValidatedContentManifest("alt-sha", new ContentTransportManifest { contentSet = PlayHostFixture.Extra, revision = playerId, target = "t" },
                    Array.Empty<ContentTransportFile>(), 0), true);
            var inputs = new[] { new PlayerInputFileEntry("ProjectSettings/TagManager.asset", "aa") };
            PlayerLaunchRequest? launched = null;
            // 製品の port（別の登録）を元に、上流の段だけを fake にする。実行 file・接頭辞・記録先は登録の port のまま。
            var ports = PlayerOverlayLaunch.ProductPorts(host);
            ports.LocatePlayer = () => PlayablePlayerLocator.Choose(new[] { new PlayablePlayerCandidate(playerId, playerDirectory, playerId, "transport-sha", true, null) });
            ports.ResolveBase = _ => PlayerBaseResolution.Resolved(install);
            ports.InstallBase = _ => throw new InvalidOperationException("must not install");
            ports.MainThreadInstallRunning = () => false;
            ports.ConfirmSaveScenes = () => true;
            ports.EnumerateUnsavedAssets = () => Array.Empty<string>();
            ports.ReadPlayerCompatibility = _ => PlayerCompatibility.CreateRecord(playerId, inputs);
            ports.CollectPlayerInputs = () => inputs;
            ports.OverlayPorts = _ => new PlayEntryOverlayPorts
            {
                Prepare = () => { },
                Plan = () => new PlayEntryOverlayPlanSummary(PlayEntryOverlayPlanState.BuildRequired, 1, Array.Empty<PlayEntryUnbuildableRoot>(), new[] { "Title" }),
                AcknowledgeAndReuse = () => null,
                AcknowledgeAndBuild = () => new PlayEntryOverlayArtifact(true, "alt-overlay", Path.Combine(_root, "alt-overlay"), "", null),
            };
            ports.ComputeDigest = _ => "digest-1";
            ports.ReadBuildRecord = id => new PlayerOverlayBuildRecord { identity = id, digest = "digest-1" };
            ports.WriteBuildRecord = _ => { };
            ports.BeforeProcessStart = _ => { };
            ports.InheritedEnvironment = () => new Dictionary<string, string> { ["PATH"] = "C:/bin", ["ALTGAME_OLD__VALUE"] = "old" };
            ports.NewPlayerLogPath = () => Path.Combine(_root, "p.log");
            ports.StartProcess = request => { launched = request; return System.Diagnostics.Process.GetCurrentProcess(); };
            ports.WriteAttempt = _ => { };
            ports.RecordPending = (_, _, _) => { };
            ports.ObservedLocation = () => (null, string.Empty);
            ports.RecheckObserved = () => { };
            ports.BeginObserving = () => { };
            ports.Info = _ => { };
            ports.Warn = _ => { };
            ports.Stop = _ => { };

            var result = PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.Launched), result.Attempt.detail);
            Assert.That(Path.GetFileName(launched!.Executable), Is.EqualTo("Alt.exe"));
            var placed = launched.Environment.Keys.Where(x => x != "PATH").OrderBy(x => x, StringComparer.Ordinal).ToArray();
            Assert.That(placed, Is.EqualTo(new[]
            {
                "ALTGAME_CONTENT__INSTALLEDREVISIONPATH", "ALTGAME_CONTENT__MANIFESTSHA256",
                LaunchKeys.EnvironmentName(PlayHostFixture.Prefix, LaunchKeys.OverlayDigest),
                LaunchKeys.EnvironmentName(PlayHostFixture.Prefix, LaunchKeys.OverlayIdentity),
                LaunchKeys.EnvironmentName(PlayHostFixture.Prefix, LaunchKeys.OverlayPath),
            }.OrderBy(x => x, StringComparer.Ordinal)), "子の環境は登録の接頭辞の値だけ（継承した旧い値は消す）");
            Assert.That(result.Attempt.environmentNames, Is.EqualTo(placed));
        }

        [Test]
        public void AlternateHost_SnapshotPreparation_UsesItsMap()
        {
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            var prepared = 0;
            // 別の登録の map（存在しない asset）を読むので、製品の map で準備に進まずに止まる。
            var ex = Assert.Throws<InvalidOperationException>(() =>
                PlayEntryInterceptor.PrepareSnapshot(new PlayEntryFacts { Host = host }, _ => prepared++));
            Assert.That(ex!.Message, Does.Contain(host.SceneResourceMapPath));
            Assert.That(PlayRefusal.FromException(ex)?.Code, Is.EqualTo(PlayRefusalCode.SceneResourceMapMissing));
            Assert.That(PlayRefusal.FromException(ex)?.NextAction, Is.Not.Empty);
            Assert.That(prepared, Is.EqualTo(0));
        }

        [Test]
        public void AlternateHost_LocalEditsPlay_PlacesTheOverlayKeysWithItsPrefix()
        {
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            var extra = host.Find(PlayHostFixture.Extra);
            var prepared = false;
            var applied = false;
            PlayEntryHost? preparedFor = null;
            IReadOnlyList<KeyValuePair<string, string>> placed = Array.Empty<KeyValuePair<string, string>>();
            PlayEntryFacts Facts()
            {
                var facts = new PlayEntryFacts
                {
                    Host = host, RunPurpose = extra.Name, Route = PlayEntryRoute.BuiltWithLocalEdits,
                    Candidate = new PlayEntryCandidate("revision-1", PurposeLaunchSettings.DirectoryPlay("root", "digest", "revision-1", "Whitebox",
                        extra.RuntimeDefaults, host.FirstSceneOf(extra.Name), host), false),
                    OpenScenes = new[] { ("Title", "Assets/Alt/Title.unity") },
                    ReusableScenes = new[] { "Assets/Alt/Title.unity" },
                    HasOnePlayLedger = applied,
                    SnapshotMatchesOpenScenes = prepared,
                };
                if (applied)
                    facts.EnvironmentLayer = new PlayEntryConfigLayer(new Dictionary<string, string> { [PlayEntryDecision.RuntimeModeKey] = "directory" });
                return facts;
            }
            PlayEntryTransaction? transaction = null;
            transaction = new PlayEntryTransaction(new PlayEntryPorts
            {
                CollectFacts = _ => Facts(),
                IsIdle = () => true,
                ApplyForOnePlay = values => { placed = values; applied = true; },
                EnterPlaymode = () => transaction!.OnExitingEditMode(),
                PrepareSnapshotFor = facts => { preparedFor = facts?.Host; prepared = true; },
                ReleaseSnapshot = () => prepared = false,
                EnumerateUnsavedAssets = () => Array.Empty<string>(),
                RunOverlay = _ => new PlayEntryOverlayResult(PlayEntryOverlayState.Built, 1, Array.Empty<PlayEntryUnbuildableRoot>(), 0.5, 1.5, 0.1, 3.0,
                    new PlayEntryOverlayArtifact(true, "alt-overlay", "D:/content/alt-overlay", "", null)),
            });
            transaction.OnExitingEditMode();
            transaction.OnTick();
            Assert.That(preparedFor, Is.SameAs(host), "複製の準備は押下の facts の登録で行う");
            Assert.That(placed, Is.Not.Empty);
            Assert.That(placed.Where(x => !x.Key.StartsWith(PlayHostFixture.Prefix, StringComparison.Ordinal)).Select(x => x.Key), Is.Empty,
                "上書きの key を含む全ての値が押下の登録の接頭辞");
            Assert.That(placed.Select(x => x.Key), Has.Member(LaunchKeys.EnvironmentName(PlayHostFixture.Prefix, LaunchKeys.OverlayIdentity)));
        }

        // ═══ AC3: 受理した宣言と経路の対（bridge → 入口） ═══

        [Test]
        public void Bridge_StoresTheAcceptedPairWithTheGeneration_IssuedBeforeTheFirstWrite()
        {
            Remember("ALTGAME_BRIDGE__A");
            string? valueWhenIssued = "unset";
            var issued = string.Empty;
            ContentDeliveryPlayBridge.ApplyForOnePlay(new[] { new KeyValuePair<string, string>("ALTGAME_BRIDGE__A", "1") }, PlayHostFixture.Extra,
                nameof(PlayEntryRoute.Built), generation =>
                {
                    issued = generation;
                    valueWhenIssued = Environment.GetEnvironmentVariable("ALTGAME_BRIDGE__A");
                });
            Assert.That(issued, Is.Not.Empty);
            Assert.That(valueWhenIssued, Is.Not.EqualTo("1"), "世代は最初の書込の前に渡る");
            var pair = ContentDeliveryPlayBridge.OnePlaySelection!.Value;
            Assert.That((pair.Generation, pair.Declaration, pair.Route), Is.EqualTo((issued, PlayHostFixture.Extra, "Built")));
            Assert.Throws<ArgumentException>(() => ContentDeliveryPlayBridge.ApplyForOnePlay(Array.Empty<KeyValuePair<string, string>>(),
                PlayHostFixture.Extra, null, null), "片方だけの対は置かない");
        }

        [Test]
        public void Selection_TakesTheLedgerPairBeforeTheSavedSelection_AndStopsOnBrokenPairs()
        {
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            Remember("ALTGAME_SEL__A");
            ContentDeliveryPlayBridge.ApplyForOnePlay(new[] { new KeyValuePair<string, string>("ALTGAME_SEL__A", "1") }, PlayHostFixture.Extra,
                nameof(PlayEntryRoute.Built), null);
            var selection = PlayEntryInterceptor.SelectionOf(host, null);
            Assert.That((selection.Declaration, selection.Route, selection.Origin),
                Is.EqualTo((PlayHostFixture.Extra, PlayEntryRoute.Built, PlayEntrySelection.FromOnePlayLedger)));
            Assert.That(selection.FirstScene, Is.EqualTo("AltFirst-alt-extra"));

            var brokenCodes = new[] { PlayRefusalCode.DeliveryLedgerIncomplete, PlayRefusalCode.DeclarationUnregistered, PlayRefusalCode.DeliveryLedgerRouteInvalid };
            var brokenIndex = 0;
            foreach (var broken in new[]
                     {
                         "{\"keys\":[\"X\"],\"previous\":[\"<null>\"],\"installed\":[\"1\"],\"resetAfterOnePlay\":true,\"generation\":\"g\",\"declaration\":\"alt-extra\",\"route\":\"\"}",
                         "{\"keys\":[\"X\"],\"previous\":[\"<null>\"],\"installed\":[\"1\"],\"resetAfterOnePlay\":true,\"generation\":\"g\",\"declaration\":\"spring-full\",\"route\":\"Built\"}",
                         "{\"keys\":[\"X\"],\"previous\":[\"<null>\"],\"installed\":[\"1\"],\"resetAfterOnePlay\":true,\"generation\":\"g\",\"declaration\":\"alt-extra\",\"route\":\"Sideways\"}",
                     })
            {
                SessionState.SetString(LedgerKey, broken);
                var error = Assert.Throws<InvalidOperationException>(() => PlayEntryInterceptor.SelectionOf(host, null), broken);
                var refusal = PlayRefusal.FromException(error!);
                Assert.That(refusal?.Code, Is.EqualTo(brokenCodes[brokenIndex++]), broken);
                Assert.That(refusal?.NextAction, Is.Not.Empty);
            }
            // 旧形式（対の欄なし）は保存した選択を使う。
            SessionState.SetString(LedgerKey, "{\"keys\":[\"X\"],\"previous\":[\"<null>\"],\"installed\":[\"1\"],\"resetAfterOnePlay\":true,\"generation\":\"g\"}");
            Assert.That(PlayEntryInterceptor.SelectionOf(host, null).Origin, Is.EqualTo(PlayEntrySelection.FromSaved));
        }

        [Test]
        public void VerifyStages_ResetOnlyTheGenerationTheyIssued_EvenAfterAFailedWrite()
        {
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            Remember("ALTGAME_CONTENT__RUNTIMEMODE", "ALTGAME_CONTENT__INSTALLEDREVISIONPATH", "ALTGAME_CONTENT__MANIFESTSHA256",
                "ALTGAME_CONTENT__BUILDIDENTITY", "ALTGAME_CONTENT__REPRESENTATION", "ALTGAME_CONTENT__FIRSTSCENE", "ALTGAME_LATER");
            // 書込の途中の例外: 1 つ目の値を置いた後に列挙が投げる（bridge は発行した世代を先に渡し、置いた key を ledger に残す）。
            var issued = string.Empty;
            Assert.Throws<InvalidOperationException>(() => ContentDeliveryPlayBridge.ApplyForOnePlay(new ThrowingAfterFirst(
                new KeyValuePair<string, string>("ALTGAME_CONTENT__RUNTIMEMODE", "directory")), PlayHostFixture.Extra, nameof(PlayEntryRoute.Built),
                generation => issued = generation));
            Assert.That(issued, Is.Not.Empty, "途中の例外でも発行した世代を持つ");
            Assert.That(Environment.GetEnvironmentVariable("ALTGAME_CONTENT__RUNTIMEMODE"), Is.EqualTo("directory"), "途中まで置いた値");
            ContentDeliveryPlayBridge.ReleaseOnePlayLedger(issued);
            Assert.That(ContentDeliveryPlayBridge.HasOnePlayLedger, Is.False);
            Assert.That(Environment.GetEnvironmentVariable("ALTGAME_CONTENT__RUNTIMEMODE"), Is.EqualTo(_savedEnvironment["ALTGAME_CONTENT__RUNTIMEMODE"]));

            // stages は bridge から受け取った世代を持ち、その世代だけを戻す。
            var stages = new VerifyPlayLauncher.PurposeStages(host.Find(PlayHostFixture.Extra), false, host.FirstSceneOf, new ContentDeliveryWindow.Settings(), host);
            Remember("ALTGAME_ALT__FLAG");
            stages.Bridge(new PublishedContent("C:/p", "abc", "rev", PlayHostFixture.Extra, PlayHostFixture.Extra, "Whitebox",
                new[] { new KeyValuePair<string, string>("alt:flag", "on") }), new InstalledContent("C:/cache/installed/alt-extra/rev", "abc", "rev"));
            Assert.That(stages.IssuedLedger, Is.EqualTo(ContentDeliveryPlayBridge.OnePlayLedgerGeneration));
            stages.ResetBridge();
            Assert.That(ContentDeliveryPlayBridge.HasOnePlayLedger, Is.False);
            Assert.That(Environment.GetEnvironmentVariable("ALTGAME_CONTENT__RUNTIMEMODE"), Is.EqualTo(_savedEnvironment["ALTGAME_CONTENT__RUNTIMEMODE"]));

            // 後から別の操作が置いた世代は、古い stages の戻しで消えない。
            var stale = new VerifyPlayLauncher.PurposeStages(host.Find(PlayHostFixture.Extra), false, host.FirstSceneOf, new ContentDeliveryWindow.Settings(), host);
            var valid = new PublishedContent("C:/p", "abc", "rev", PlayHostFixture.Extra, PlayHostFixture.Extra, "Whitebox",
                new[] { new KeyValuePair<string, string>("alt:flag", "on") });
            Remember("ALTGAME_ALT__FLAG");
            stale.Bridge(valid, new InstalledContent("C:/cache/installed/alt-extra/rev", "abc", "rev"));
            ContentDeliveryPlayBridge.ApplyForOnePlay(new[] { new KeyValuePair<string, string>("ALTGAME_LATER", "2") });
            var later = ContentDeliveryPlayBridge.OnePlayLedgerGeneration;
            stale.ResetBridge();
            Assert.That(ContentDeliveryPlayBridge.OnePlayLedgerGeneration, Is.EqualTo(later));
            Assert.That(Environment.GetEnvironmentVariable("ALTGAME_LATER"), Is.EqualTo("2"));
            ContentDeliveryPlayBridge.ReleaseOnePlayLedger(later);
        }

        [Test]
        public void VerifyStages_StopBeforeTheBridge_WhenTheAcceptedDeclarationChanged()
        {
            var host = PlayHostFixture.Host(PlayHostFixture.Definition(_root));
            var stages = new VerifyPlayLauncher.ReceivedStages(Path.Combine(_root, "missing.json"), () => null, false, host.FirstSceneOf,
                new ContentDeliveryWindow.Settings(), host);
            // 受理の後に登録の内容が違う（同じ名前で表現が違う）登録で、bridge の直前の再確認が止める。
            var changed = PlayHostFixture.Host(PlayHostFixture.Definition(_root,
                declarations: new[] { PlayHostFixture.Declare(PlayHostFixture.Other, "Full"), PlayHostFixture.Declare(PlayHostFixture.Extra, "Full") }));
            var accepted = new VerifyPlayLauncher.PurposeStages(changed.Find(PlayHostFixture.Extra), false, changed.FirstSceneOf, new ContentDeliveryWindow.Settings(), host);
            typeof(VerifyPlayLauncher.DirectoryPlayStages).GetField("Accepted", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .SetValue(accepted, new PublishedContent("C:/p", "abc", "rev", PlayHostFixture.Extra, PlayHostFixture.Extra, "Full",
                    new[] { new KeyValuePair<string, string>("alt:flag", "on") }));
            var refusal = accepted.CheckBeforePlay();
            Assert.That(refusal?.Reason, Does.Contain("changed after it was accepted"));
            Assert.That(refusal?.Code, Is.EqualTo(PlayRefusalCode.DeclarationChanged));
            Assert.That(refusal?.NextAction, Is.Not.Empty);
            Assert.That(ContentDeliveryPlayBridge.HasOnePlayLedger, Is.False, "環境を置かない");
            Assert.That(stages.CheckBeforeStart()?.Reason, Does.Contain("does not exist"));
        }

        /// <summary>最初の値を返した後に列挙が投げる一覧（bridge の書込の途中の例外）。</summary>
        private sealed class ThrowingAfterFirst : IReadOnlyList<KeyValuePair<string, string>>
        {
            private readonly KeyValuePair<string, string> _first;
            internal ThrowingAfterFirst(KeyValuePair<string, string> first) => _first = first;
            public int Count => 2;
            public KeyValuePair<string, string> this[int index] => index == 0 ? _first : throw new InvalidOperationException("fixture write failure");
            public IEnumerator<KeyValuePair<string, string>> GetEnumerator()
            {
                yield return _first;
                throw new InvalidOperationException("fixture write failure");
            }
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        // ═══ AC4: 保存形式と log の互換 ═══

        [Test]
        public void WireCompatibility_BaseBatchResultFiles_AreReadWithTheSharedType()
        {
            // base（2d0a6ad）の SampleGameContentBatch.SuccessFile / FailureFile が書いた形を写した JSON（新しい型の往復ではない）。
            const string success = "{\n    \"identity\": \"rev-1\",\n    \"publishPath\": \"C:/p\",\n    \"manifestSha256\": \"abc\",\n" +
                                   "    \"declaration\": \"spring-full\",\n    \"buildMode\": \"Full\",\n    \"exitCode\": 0,\n    \"originHeadFailure\": \"\"\n}";
            const string failure = "{\n    \"exitCode\": 3,\n    \"reason\": \"Selection failed\"\n}";
            var read = JsonUtility.FromJson<ContentBatchResult.Success>(success);
            Assert.That(VerifyPlayLauncher.ValidateResultFile(read), Is.Null);
            Assert.That((read.identity, read.publishPath, read.manifestSha256, read.declaration, read.buildMode), Is.EqualTo(("rev-1", "C:/p", "abc", "spring-full", "Full")));
            Assert.That(VerifyPlayLauncher.ValidateResultFile(JsonUtility.FromJson<ContentBatchResult.Success>(failure))?.Reason, Does.Contain("exitCode=3"));
            Assert.That(VerifyPlayLauncher.ValidateResultFile(JsonUtility.FromJson<ContentBatchResult.Success>("{\"exitCode\":0}"))?.Reason, Does.Contain("missing"));
            // 書き手（host の継承の型）の欄の名前は base の形と同じ。
            var written = JsonUtility.ToJson(new SampleGameContentBatch.SuccessFile { identity = "rev-1", exitCode = 0 }, true);
            foreach (var field in new[] { "identity", "publishPath", "manifestSha256", "declaration", "buildMode", "exitCode", "originHeadFailure" })
                Assert.That(written, Does.Contain("\"" + field + "\""), field);
            Assert.That(JsonUtility.ToJson(new SampleGameContentBatch.FailureFile { exitCode = 3, reason = "r" }), Is.EqualTo("{\"exitCode\":3,\"reason\":\"r\"}"));
            Assert.That(new[] { SampleGameContentBatch.ExitSuccess, SampleGameContentBatch.ExitUnexpected, SampleGameContentBatch.ExitInvalidArguments,
                    SampleGameContentBatch.ExitSelectionFailed, SampleGameContentBatch.ExitBuildFailed, SampleGameContentBatch.ExitPublishFailed,
                    SampleGameContentBatch.ExitOriginHeadFailed },
                Is.EqualTo(new[] { 0, 1, 2, 3, 4, 5, 6 }));
        }

        [Test]
        public void WireCompatibility_WrongDigest_IsRejected()
        {
            var published = Path.Combine(_root, "published");
            Directory.CreateDirectory(published);
            File.WriteAllText(Path.Combine(published, "transport.json"), "{}");
            var result = new ContentBatchResult.Success { identity = "rev-1", manifestSha256 = new string('0', 64), declaration = "spring-full", publishPath = published };
            Assert.That(VerifyPlayLauncher.ValidatePublished(result, published, PlayHostFixture.Host(PlayHostFixture.Definition(_root)), out _, out _)?.Reason,
                Does.Contain("manifestSha256"));
        }

        [Test]
        public void WireCompatibility_DeliverySettings_KeepSavedValues_AndFillOnlyMissingFields()
        {
            var path = Path.Combine(_root, "delivery.json");
            var host = PlayHostAccess.Default.Read().Require();
            // 旧 JSON は印が無い。空の content set は既定で埋め、空でない値は保つ。
            File.WriteAllText(path, "{\"sourceMode\":0,\"contentSet\":\"\",\"representation\":\"Whitebox\",\"cacheRoot\":\"C:/c\",\"budget\":5}");
            var saved = ContentDeliveryWindow.LoadSettings(path);
            Assert.That((saved.contentSet, saved.representation, saved.cacheRoot, saved.budget),
                Is.EqualTo((host.DeliveryContentSet, "Whitebox", "C:/c", 5L)));
            File.WriteAllText(path, "{\"contentSet\":\"\",\"contentSetExplicit\":true,\"representation\":\"Whitebox\"}");
            Assert.That(ContentDeliveryWindow.LoadSettings(path).contentSet, Is.Empty);
            File.WriteAllText(path, "{\"cacheRoot\":\"C:/c\"}");
            var missing = ContentDeliveryWindow.LoadSettings(path);
            Assert.That((missing.contentSet, missing.representation), Is.EqualTo((host.DeliveryContentSet, host.DeliveryRepresentation)));
            var absent = ContentDeliveryWindow.LoadSettings(Path.Combine(_root, "absent.json"));
            Assert.That((absent.contentSet, absent.representation), Is.EqualTo((host.DeliveryContentSet, host.DeliveryRepresentation)));
        }

        [Test]
        public void WireCompatibility_OldLedgerWithoutThePair_IsRestored()
        {
            const string name = "ALTGAME_OLDLEDGER__VALUE";
            Remember(name);
            Environment.SetEnvironmentVariable(name, "placed");
            // base の ledger（宣言と経路の欄なし）。
            SessionState.SetString(LedgerKey, "{\"keys\":[\"" + name + "\"],\"previous\":[\"before\"],\"installed\":[\"placed\"],\"resetAfterOnePlay\":true,\"generation\":\"g-old\"}");
            Assert.That(ContentDeliveryPlayBridge.OnePlaySelection!.Value, Is.EqualTo(("g-old", "", "")));
            ContentDeliveryPlayBridge.ReleaseOnePlayLedger("g-old");
            Assert.That(Environment.GetEnvironmentVariable(name), Is.EqualTo("before"));
            Assert.That(ContentDeliveryPlayBridge.HasOnePlayLedger, Is.False);
        }

        [Test]
        public void WireCompatibility_RecordLogMarkers_AreTheRuntimeConstants()
        {
            Assert.That(PlayEntryRecord.IntakeLogMarker, Is.EqualTo(EditorPlaySnapshotIntake.LogPrefix));
            Assert.That(PlayEntryRecord.ContentResolutionLogMarker, Is.EqualTo(AbstractApplicationInitializer.ContentResolutionLogPrefix));
            Assert.That(PlayEntryRecord.IntakeLogMarker, Is.EqualTo("[AppInit] Editor play snapshot intake: "), "base の字面");
            Assert.That(PlayEntryRecord.ContentResolutionLogMarker, Is.EqualTo("[AppInit] Content resolution: "), "base の字面");
            Assert.That("[AppInit] Editor play snapshot request: scene=A".StartsWith(PlayEntryRecord.IntakeLogMarker, StringComparison.Ordinal), Is.False,
                "要求の行は取り込みの行と読まない");
        }

        [Test]
        public void WireCompatibility_BootstrapComposition_RejectsCollisionsWithTheGivenKeys()
        {
            var keys = new BootstrapAssets("Assets/Alt/AltUi.unity", "alt:ui", "Assets/Alt/AltMap.asset", "alt:map", "Full", "alt-bootstrap");
            var source = new BuildContentCandidate("scene/full", "Title", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", new BuildProvenance("test", "Title"));
            var plan = new BuildPlan(new BuildRequest(Array.Empty<BuildTag>()), new[] { source }, Array.Empty<BuildContentExclusion>());
            var snapshot = new BuildMaterializationSnapshot(new[] { source }, new Dictionary<string, IReadOnlyList<BuildTag>>(),
                Array.Empty<BuildContentRequirement>(), new[] { Dependency(source.PhysicalKey, "Assets/Title.unity") });
            // 別の key でも、物理 key の衝突は拒む（機構の合成は key を受け取るだけで検査は同じ）。
            Assert.Throws<InvalidOperationException>(() => BootstrapTestInputs.Compose(plan, snapshot, source.PhysicalKey,
                Dependency(source.PhysicalKey, "Assets/Alt/AltUi.unity"), "cccccccccccccccccccccccccccccccc",
                Dependency("cccccccccccccccccccccccccccccccc", "Assets/Alt/AltMap.asset"), keys));
            var composed = BootstrapTestInputs.Compose(plan, snapshot, "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                Dependency("bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "Assets/Alt/AltUi.unity"), "cccccccccccccccccccccccccccccccc",
                Dependency("cccccccccccccccccccccccccccccccc", "Assets/Alt/AltMap.asset"), keys);
            Assert.That(composed.Plan.SelectedContent.Select(x => x.LogicalKey), Is.SupersetOf(new[] { "alt:ui", "alt:map" }));
        }

        private static BuildDependencySnapshot Dependency(string guid, string path) =>
            new(guid, path, new[] { new BuildDependencyEntry(guid, path) });
    }
}
