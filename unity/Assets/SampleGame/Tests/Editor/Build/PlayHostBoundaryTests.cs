#nullable enable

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
        private static readonly string Folder = Path.Combine(Application.dataPath, "SampleGame", "DependOnAll", "Editor", "Build");

        /// <summary>host（ゲームの値と結線）。ここに無い file は全て機構として検査する。</summary>
        private static readonly string[] Host =
        {
            "Bs4FixtureComposer.cs", "SampleGameBootstrapContentComposer.cs", "SampleGameBuildPurposes.cs", "SampleGameContentBatch.cs",
            "SampleGameContentBuild.cs", "SampleGamePlayHost.cs", "SampleGamePlayerBuildCoordinator.cs", "SampleGameUnitLayout.cs",
            "SampleGameUnitReleaseBatch.cs", "SeasonSceneTagPolicy.cs", "SmokeProbeScope.cs",
        };

        /// <summary>機構: base の 36 本と S5-b の追加 8 本。</summary>
        private static readonly string[] Mechanism =
        {
            "ContentAcquireContract.cs", "ContentAcquireLauncher.cs", "ContentAcquireOutcomes.cs", "ContentAcquireRequests.cs",
            "CacheWindowController.cs", "CacheWindowPanel.cs", "ContentBaseSelection.cs", "ContentDeliveryPlayBridge.cs", "ContentDeliveryWindow.cs", "ContentOriginSettings.cs", "ContentPinFile.cs",
            "ContentRetentionHost.cs", "ContentUnitAcquireStep.cs", "MainThreadInstallTracker.cs", "PlayAsLauncher.cs", "PlayEntryCandidates.cs",
            "PlayEntryDecision.cs", "PlayEntryInterceptor.cs", "PlayEntryOverlay.cs", "PlayEntryOverlayCheck.cs", "PlayEntryRecord.cs",
            "PlayEntrySettings.cs", "PlayEntryTransaction.cs", "PlayEntryWindow.cs", "PlayablePlayerLocator.cs", "PlayerBaseInstall.cs",
            "PlayerBuildInputValidator.cs", "PlayerBuildProjectMutation.cs", "PlayerBuildPublisher.cs", "PlayerBuildReportVerifier.cs",
            "PlayerCompatibility.cs", "PlayerInputFiles.cs", "PlayerLaunchRefusalNotice.cs", "PlayerOverlayAttemptRecord.cs", "PlayerOverlayLaunch.cs",
            "PlayerOverlayStartupObserver.cs", "PurposeLaunchSettings.cs", "UnityPlayerBuildAdapter.cs", "VerifyPlayLauncher.cs",
            // S5-b の追加
            "ContentBatchResult.cs", "LaunchKeys.cs", "PlayEntryHost.cs", "PlayEntrySelection.cs", "PlayHostAccess.cs",
            "PlayerObservationLocation.cs", "PlayEntryVerifyReservation.cs",
            "ContentDeliverySettings.cs", "PlayRefusal.cs", "PlayStateGameView.cs", "PlayStateReader.cs", "PlayStateRows.cs", "PlayStateView.cs",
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
            var files = Directory.GetFiles(Folder, "*.cs").Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            Assert.That(Mechanism, Has.Length.EqualTo(52));
            Assert.That(files, Is.EquivalentTo(Mechanism.Concat(Host)), "新しい file は機構か host に分類する");

            var product = PlayHostAccess.RequireDefault();
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).Replace('\\', '/') + "/";
            string Relative(string path) => path.Replace('\\', '/').Replace(projectRoot, "");
            var values = product.Names
                .Concat(new[]
                {
                    product.AppConfigPath, product.SceneResourceMapPath, product.UiCommonPath, product.EnvironmentPrefix,
                    product.LocalPublishOriginId, product.LanOriginId, product.DeliveryContentSet, Relative(product.ContentArtifactsRoot),
                    product.Player.Executable, product.Player.StartScene, product.Player.MutationAssetRoot, product.Player.MutationRuntimeConfig,
                    product.Player.MutationMarker, Relative(product.Player.ArtifactsRoot),
                })
                .Where(x => x.Length != 0);
            var patterns = HostTypes.Concat(OtherForbidden).Concat(values).Distinct().ToArray();

            var hits = new List<string>();
            var composer = Path.Combine(Application.dataPath, "OneStarMaker", "Scripts", "Editor", "Build", "Materialization", "BootstrapComposer.cs");
            foreach (var path in Mechanism.Select(file => Path.Combine(Folder, file)).Append(composer))
            {
                var lines = File.ReadAllLines(path);
                for (var i = 0; i < lines.Length; i++)
                {
                    var line = lines[i].TrimStart();
                    if (line.StartsWith("namespace SampleGame", StringComparison.Ordinal) || line.StartsWith("using SampleGame", StringComparison.Ordinal))
                        continue;
                    foreach (var pattern in patterns)
                        if (lines[i].IndexOf(pattern, StringComparison.OrdinalIgnoreCase) >= 0)
                            hits.Add(Path.GetFileName(path) + ":" + (i + 1) + " " + pattern);
                }
            }
            Assert.That(hits, Is.Empty);
        }

        [Test]
        public void TheTemporaryFriend_IsUsedOnlyForTheTwoLogMarkers()
        {
            // OneStarMaker.Editor の一時の friend（S5-d で撤去）は RuntimeLogMarkers の二定数だけに使う。
            var users = Directory.GetFiles(Folder, "*.cs")
                .Where(path => File.ReadAllText(path).Contains("RuntimeLogMarkers"))
                .Select(Path.GetFileName)
                .ToArray();
            Assert.That(users, Is.EqualTo(new[] { "PlayEntryRecord.cs" }));
            var markers = Path.Combine(Application.dataPath, "OneStarMaker", "Scripts", "Editor", "RuntimeLogMarkers.cs");
            Assert.That(File.ReadAllLines(markers).Count(l => l.Contains("internal const string")), Is.EqualTo(2));
        }
    }
}
