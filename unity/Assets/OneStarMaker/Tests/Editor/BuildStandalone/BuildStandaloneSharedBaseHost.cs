#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.BuildStandalone
{
    /// <summary>
    /// 公開 API だけを使う host の小さな見本: 1 つの folder の material A・B・C を root にして、共有版の build・公開・取得と、検査つきの計画を通す。
    /// 使ってよい OSM の namespace は上の using の物だけ。
    /// </summary>
    internal sealed class BuildStandaloneSharedBaseHost
    {
        private const string SharedSet = "shared";
        private const string LocalSet = "local";
        private static readonly string[] Roots = { "A", "B", "C" };
        private readonly string _assets;

        /// <param name="assets">A.mat・B.mat・C.mat の在る folder（<c>Assets/...</c>）。</param>
        internal BuildStandaloneSharedBaseHost(string assets) => _assets = assets;

        internal static void RequireTarget()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 ||
                EditorUserBuildSettings.standaloneBuildSubtarget != StandaloneBuildSubtarget.Player)
                Assert.Ignore("The content build requires the active StandaloneWindows64 Player target.");
        }

        internal BuildContentResult BuildShared(string output)
        {
            var (plan, snapshot) = Select();
            return new BuildContentCoordinator().Build(new BuildContentRequest(plan, snapshot, SharedSet, output, null, null, BuildContentMode.Full));
        }

        /// <summary>publish して head を書き、manifest を読んで返す。</summary>
        internal static ContentTransportManifest Publish(BuildContentResult shared, string origin)
        {
            var published = ContentTransportPublisher.Publish(shared, Path.Combine(origin, shared.Identity));
            ContentOriginHeadWriter.Write(published);
            return JsonUtility.FromJson<ContentTransportManifest>(File.ReadAllText(Path.Combine(published, "transport.json")));
        }

        internal static Task<ContentAcquisitionResult> AcquireAsync(string origin, string cache) => ContentAcquisition.AcquireAsync(
            new ContentAcquisitionRequest(SharedSet, BuildContentCoordinator.TargetName, BuildContentRoot.CurrentSchemaVersion, long.MaxValue / 4),
            new[] { new ContentAcquisitionOrigin(ContentOrigins.Directory("shared", origin), ContentOriginTrust.AcceptDeclared) },
            new ContentCacheStore(cache), CancellationToken.None);

        internal ContentOverlayCheckedPlan Check(ContentInstallResult install, string output, IEnumerable<ContentOverlayDifference>? accepted = null)
        {
            var (plan, snapshot) = Select();
            return ContentOverlayPlanner.PlanChecked(install, plan, snapshot, LocalSet, output, null, accepted);
        }

        /// <summary>この出力先で始めた build の数。</summary>
        internal static int Builds(string output)
        {
            var reports = Path.Combine(output, "reports");
            return Directory.Exists(reports) ? Directory.GetDirectories(reports).Length : 0;
        }

        private (BuildPlan Plan, BuildMaterializationSnapshot Snapshot) Select()
        {
            var materialized = new BuildCandidateMaterializer().Materialize(Roots.Select(Candidate).ToArray());
            Assert.That(materialized.Issues.Select(x => x.Code + " " + x.SubjectKey + " " + x.Path + " " + x.Message), Is.Empty);
            var snapshot = materialized.Snapshot!;
            var schema = new BuildTagSchema(new[] { new KeyValuePair<string, IEnumerable<string>>("Scope", new[] { "All" }) });
            var selection = new BuildTagSelector().Select(new BuildRequest(new[] { new BuildTag("Scope", "All") }),
                snapshot.Candidates, snapshot.TagProviders, new BuildSelectionPolicy(schema));
            Assert.That(selection.Issues, Is.Empty);
            return (selection.Plan!, snapshot);
        }

        private BuildContentCandidate Candidate(string name)
        {
            var path = _assets + "/" + name + ".mat";
            return new BuildContentCandidate(name, name, AssetDatabase.AssetPathToGUID(path), new BuildProvenance("asset", path));
        }
    }
}
