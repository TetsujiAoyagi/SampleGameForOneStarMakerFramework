#nullable enable

using OneStarMaker.Editor.Play;
using OneStarMaker.Editor.Play.Player;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 構造検査（AC3）: Editor/Build の全 .cs を機構と host に列挙し（新しい file は分類しないと落ちる）、機構の file に host の型名・
    /// 宣言名・固定 path・接頭辞・取得元・実行 file・旧 menu の呼出し・型の反射を残さない（コメントを含む。namespace と using は許す）。
    /// </summary>
    public sealed class PlayHostBoundaryTests
    {
        private static readonly string GameFolder = Path.Combine(Application.dataPath, "SampleGame", "DependOnAll", "Editor", "Build");

        private static readonly string FrameworkFolder = Path.Combine(Application.dataPath, "OneStarMaker", "Scripts", "Editor", "Play");
        private static readonly string RuntimeDrawer = Path.Combine(Application.dataPath, "OneStarMaker", "Scripts", "Runtime", "Bootstrap", "PlayStateGameViewGui.cs");
        /// <summary>host（ゲームの値と結線）。ここに無い file は全て機構として検査する。</summary>
        private static readonly string[] Host =
        {
            "Bs4FixtureComposer.cs", "SampleGameBootstrapContentComposer.cs", "SampleGameBuildPurposes.cs", "SampleGameContentBatch.cs",
            "SampleGameContentBuild.cs", "SampleGamePlayHost.cs", "SampleGamePlayerBuildCoordinator.cs", "SampleGameUnitLayout.cs",
            "SampleGameUnitReleaseBatch.cs", "SeasonSceneTagPolicy.cs", "SmokeProbeScope.cs",
            "PlayerBuildInputValidator.cs", "PlayerBuildProjectMutation.cs", "PlayerBuildPublisher.cs", "PlayerBuildReportVerifier.cs", "UnityPlayerBuildAdapter.cs",
        };

        /// <summary>機構: base の 36 本と S5-b の追加 8 本。</summary>
        private static readonly string[] Mechanism =
        {
            "ContentAcquireContract.cs", "ContentAcquireLauncher.cs", "ContentAcquireOutcomes.cs", "ContentAcquireRequests.cs",
            "CacheWindowController.cs", "CacheWindowPanel.cs", "ContentBaseSelection.cs", "ContentDeliveryPlayBridge.cs", "ContentDeliveryWindow.cs", "ContentOriginSettings.cs", "ContentPinFile.cs",
            "ContentRetentionHost.cs", "ContentUnitAcquireStep.cs", "MainThreadInstallTracker.cs", "PlayAsLauncher.cs", "PlayEntryCandidates.cs",
            "PlayEntryDecision.cs", "PlayEntryInterceptor.cs", "PlayEntryOverlay.cs", "PlayEntryOverlayCheck.cs", "PlayEntryRecord.cs",
            "PlayEntrySettings.cs", "PlayEntryTransaction.cs", "PlayEntryWindow.cs", "PlayablePlayerLocator.cs", "PlayerBaseInstall.cs",
            "PlayerCompatibility.cs", "PlayerInputFiles.cs", "PlayerLaunchRefusalNotice.cs", "PlayerOverlayAttemptRecord.cs", "PlayerOverlayLaunch.cs",
            "PlayerOverlayStartupObserver.cs", "PurposeLaunchSettings.cs", "VerifyPlayLauncher.cs",
            // 取得の batch の入口（S5-e）
            "ContentAcquireBatch.cs",
            // 共有ビルドの供給の選択
            "SharedBuildChoice.cs",
            // S5-b の追加
            "ContentBatchResult.cs", "LaunchKeys.cs", "PlayEntryHost.cs", "PlayEntrySelection.cs", "PlayHostAccess.cs",
            "PlayerObservationLocation.cs", "PlayEntryVerifyReservation.cs",
            "ContentDeliverySettings.cs", "PlayRefusal.cs", "PlayStateGameView.cs", "PlayStateReader.cs", "PlayStateRows.cs", "PlayStateView.cs",
            "PlayEntry.cs", "PlayEntryState.cs", "PlayEntryBatchResult.cs", "PlayEntryCacheSession.cs", "PlayEntryHostAttribute.cs",
            "PlayEntryHostDefinition.cs", "PlayEntryPlayerDefinition.cs", "PlayEntryPlayerCompatibility.cs", "PlayOverlayPreparation.cs", "PlayTestRunner.cs",
        };

        private static readonly string[] HostTypes =
        {
            "SampleGameBuildPurposes", "SampleGameContentBuild", "SampleGameBootstrapContentComposer", "SampleGameContentBatch",
            "SampleGamePlayerBuildCoordinator", "SampleGameUnitLayout", "SampleGameUnitReleaseBatch", "SampleGamePlayHost", "SeasonSceneTagPolicy",
            "Bs4FixtureComposer", "SmokeProbeScope", "PlayerBuildProjectMutationLayout", "LaunchDefaults", "AppInitializer",
        };

        private static readonly string[] OtherForbidden =
        {
            "SAMPLEGAME_", "samplegame-", "SampleGame.exe", "app-config.json", "artifacts/bs2b", "Resources/BS4", "bs4-runtime", ".bs4-owner",
            "Tools/OSM/Play As/", "Tools/OSM/Content/Verify Play/", "OneStarMaker/Play As/", "OneStarMaker/Content/Verify Play/", "ExecuteMenuItem", "Type.GetType", "GetTypes()", "Assembly.Load", "Activator.",
        };

        [Test]
        public void EveryFileIsClassified_AndTheMechanismHasNoHostValues()
        {
            var framework = Directory.GetFiles(FrameworkFolder, "*.cs", SearchOption.AllDirectories);
            var game = Directory.GetFiles(GameFolder, "*.cs", SearchOption.AllDirectories);
            Assert.That(framework.Select(Path.GetFileName), Is.EquivalentTo(Mechanism));
            Assert.That(game.Select(Path.GetFileName), Is.EquivalentTo(Host));
            Assert.That(File.Exists(RuntimeDrawer), Is.True);

            var product = PlayHostAccess.Default.Read().Require();
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).Replace('\\', '/') + "/";
            string Relative(string path) => path.Replace('\\', '/').Replace(projectRoot, "");
            var values = product.Names
                .Concat(new[]
                {
                    product.AppConfigPath, product.SceneResourceMapPath, product.UiCommonPath, product.EnvironmentPrefix,
                    product.LocalPublishOriginId, product.LanOriginId, product.DeliveryContentSet, Relative(product.ContentArtifactsRoot),
                    product.Player!.Executable, product.Player!.StartScene, product.Player!.MutationAssetRoot, product.Player!.MutationRuntimeConfig,
                    product.Player!.MutationMarker, Relative(product.Player!.ArtifactsRoot),
                })
                .Where(x => x.Length != 0);
            var patterns = HostTypes.Concat(OtherForbidden).Concat(values).Distinct().ToArray();

            var hits = new List<string>();
            var composer = Path.Combine(Application.dataPath, "OneStarMaker", "Scripts", "Editor", "Build", "Materialization", "BootstrapComposer.cs");
            foreach (var path in framework.Append(RuntimeDrawer).Append(composer))
            {
                var lines = File.ReadAllLines(path);
                for (var i = 0; i < lines.Length; i++)
                {
                    var line = lines[i].TrimStart();
                    if (line.StartsWith("namespace SampleGame", StringComparison.Ordinal) || line.StartsWith("using SampleGame", StringComparison.Ordinal))
                        continue;
                    foreach (var pattern in patterns)
                    {
                        if (path.EndsWith("PlayTestRunner.cs", StringComparison.Ordinal) && pattern == "Type.GetType") continue;
                        if (path.EndsWith("PlayHostAccess.cs", StringComparison.Ordinal) && pattern == "Activator.") continue;
                        if (lines[i].IndexOf(pattern, StringComparison.OrdinalIgnoreCase) >= 0)
                            hits.Add(Path.GetFileName(path) + ":" + (i + 1) + " " + pattern);
                    }
                }
            }
            Assert.That(hits, Is.Empty);
            foreach (var path in framework.Concat(game))
            {
                var code = System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(path),
                    @"//[^\r\n]*|/\*[\s\S]*?\*/|@?""(?:""""|\\.|[^""])*""", "");
                Assert.That(code, Does.Not.Match(@"\bRequireDefault\b"), path);
            }
        }

        [Test]
        public void TemporaryFriendAndRuntimeLogForwarderAreAbsent()
        {
            var markers = Path.Combine(Application.dataPath, "OneStarMaker", "Scripts", "Editor", "RuntimeLogMarkers.cs");
            Assert.That(File.Exists(markers), Is.False);
            var editor = typeof(PlayEntry).Assembly;
            Assert.That(editor.GetType("OneStarMaker.Editor.RuntimeLogMarkers"), Is.Null);
            var friends = editor.GetCustomAttributesData()
                .Where(attribute => attribute.AttributeType == typeof(System.Runtime.CompilerServices.InternalsVisibleToAttribute))
                .Select(attribute => (string)attribute.ConstructorArguments[0].Value!);
            Assert.That(friends, Is.EquivalentTo(new[] { "OneStarMaker.Tests.Editor", "SampleGame.Tests.Editor" }));
            Assert.That(editor.GetReferencedAssemblies().Select(assembly => assembly.Name),
                Has.None.StartsWith("SampleGame."));
        }
    }
}
