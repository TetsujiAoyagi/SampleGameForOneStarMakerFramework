#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.SceneSystem;
using UnityEditor;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>シーン定義の読み取りから、宣言による選択、Content Directory の生成までをつなぐ Editor 入口。</summary>
    public static class SampleGameContentBuild
    {
        // map の場所は bootstrap の合成と同じ値（再定義しない）。
        private const string MapPath = SampleGameBootstrapContentComposer.SceneResourceMapPath;
        private const string LogPrefix = "[SampleGameContentBuild] ";

        // menu は宣言ごとの Build。contentSet（名前）は旧 menu と同じで、bs4-spring-full は BS4 の Player build だけが使う。
        [MenuItem("OneStarMaker/Content/Build all-full")]
        public static void BuildAllFull() => Build(SampleGameBuildPurposes.AllFull);

        [MenuItem("OneStarMaker/Content/Build spring-full")]
        public static void BuildSpringFull() => Build(SampleGameBuildPurposes.SpringFull);

        [MenuItem("OneStarMaker/Content/Build spring-whitebox")]
        public static void BuildSpringWhitebox() => Build(SampleGameBuildPurposes.SpringWhitebox);

        [MenuItem("OneStarMaker/Content/Build spring-full-whitebox")]
        public static void BuildSpringBoth() => Build(SampleGameBuildPurposes.SpringFullWhitebox);

        [MenuItem("OneStarMaker/Content/Build spring-planner-whitebox")]
        public static void BuildSpringPlannerWhitebox() => Build(SampleGameBuildPurposes.SpringPlannerWhitebox);

        // menu の build は Incremental（workspace を再利用して速い、publish しない）。publish する経路は Full を渡す。
        internal const BuildContentMode MenuBuildMode = BuildContentMode.Incremental;

        public static void Build(BuildPurposeDeclaration declaration) => BuildResult(declaration, MenuBuildMode);

        /// <summary>
        /// 実 SceneResourceMap を materialize し、宣言で選択する。build は行わない（判定の照合や test が選択だけを見る入口）。
        /// bootstrap の合成は含まない。
        /// </summary>
        public static BuildPurposeResolution Resolve(BuildPurposeDeclaration declaration)
        {
            var materialized = Materialize();
            return Resolve(declaration, materialized.Snapshot!);
        }

        internal static BuildPurposeResolution Resolve(BuildPurposeDeclaration declaration, BuildMaterializationSnapshot snapshot) =>
            new BuildPurposeResolver().Resolve(declaration, snapshot.Graph, snapshot.Candidates, snapshot.TagProviders, new SeasonSceneTagPolicy());

        /// <summary>宣言から build する。選択・build のどちらの失敗も例外にする（menu と BS4 Player build の入口）。</summary>
        internal static BuildContentResult BuildResult(BuildPurposeDeclaration declaration, BuildContentMode mode) =>
            BuildResult(declaration, mode, null, new BuildContentCoordinator().Build);

        internal static BuildContentResult BuildResult(BuildPurposeDeclaration declaration, BuildContentMode mode,
            BuildProbePrefab? probe, Func<BuildContentRequest, BuildContentResult> build)
        {
            var result = BuildUnchecked(declaration, mode, probe, build);
            if (!result.IsSuccess)
                throw new InvalidOperationException("Content Directory build failed: " + result.OutcomePath + " / " + result.Summary);
            return result;
        }

        /// <summary>
        /// 宣言から build し、coordinator の失敗（preflight の issue、Unity build の失敗）は result のまま返す。
        /// 宣言による選択の失敗は <see cref="PurposeSelectionException"/>。batch が終了コードを分けるための入口。
        /// </summary>
        internal static BuildContentResult BuildUnchecked(BuildPurposeDeclaration declaration, BuildContentMode mode) =>
            BuildUnchecked(declaration, mode, null, new BuildContentCoordinator().Build);

        internal static BuildContentResult BuildUnchecked(BuildPurposeDeclaration declaration, BuildContentMode mode,
            BuildProbePrefab? probe, Func<BuildContentRequest, BuildContentResult> build)
        {
            var prepared = Prepare(declaration, SampleGameBootstrapContentComposer.Assets, probe);
            var plan = prepared.Plan!;
            var resolution = prepared.Resolution;
            // 必須群と除外理由を残し、ビルドログから選択根拠を追えるようにする。到達経路は preflight の requirements[] に残る。
            Debug.Log(LogPrefix + "declaration=" + declaration.Name +
                " request=" + string.Join(",", plan.Request.Selections.Select(x => x.Dimension + "=" + x.Value)) +
                " required=" + resolution.Requirements.Count + " selected=" + plan.SelectedContent.Count +
                " excluded=" + plan.ExcludedContent.Count);
            foreach (var exclusion in plan.ExcludedContent)
                Debug.Log(LogPrefix + "excluded " + exclusion.Candidate.LogicalKey + " / " +
                    exclusion.Dimension + "=" + exclusion.Value + " / " + exclusion.ReasonCode);

            var result = build(new BuildContentRequest(plan, prepared.Snapshot!, declaration.Name, ArtifactsRoot,
                declaration, resolution.Requirements, mode));
            if (result.IsSuccess)
                Debug.Log(LogPrefix + "Content Directory (" + mode + "): " + result.ContentPath + " / outcome: " + result.OutcomePath);
            return result;
        }

        /// <summary>上書きの contentSet。base と別の名前を宣言の名前から機械で作る（coordinator は base と同じ contentSet を拒む）。</summary>
        internal static string OverlayContentSetOf(BuildPurposeDeclaration declaration) => declaration.Name + "-local-edits";

        /// <summary>
        /// 遊べる Player に重ねる上書きの contentSet。Editor の Play の入口と contentSet だけで分け、置き場（<see cref="ArtifactsRoot"/>）は同じにする
        /// （Framework の build が許す出力の root は 1 つ）。再利用の記録は contentSet ごとなので、2 つの入口が同じ記録を取り合わない。
        /// </summary>
        internal static string PlayerOverlayContentSetOf(BuildPurposeDeclaration declaration) => declaration.Name + "-player-local-edits";

        internal static string ArtifactsRoot =>
            Path.GetFullPath(Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "..", "artifacts", "bs2b"));

        internal static BuildMaterializationResult Materialize()
        {
            var map = AssetDatabase.LoadAssetAtPath<SceneResourceMap>(MapPath);
            if (map == null) throw new InvalidOperationException("SceneResourceMap is missing: " + MapPath);
            var materialized = new SceneResourceContentMaterializer().Materialize(map);
            if (materialized.Snapshot == null)
                throw new InvalidOperationException("Materialization failed: " +
                    string.Join("; ", materialized.Issues.Select(x => x.Code + ":" + x.SubjectKey)));
            return materialized;
        }

        internal static PreparedSceneContent Prepare(BuildPurposeDeclaration declaration, BootstrapAssets bootstrap,
            BuildProbePrefab? probe = null) =>
            RequireSelection(SceneResourceBuildPreparation.Prepare(declaration, new SeasonSceneTagPolicy(), bootstrap, probe));

        private static PreparedSceneContent RequireSelection(PreparedSceneContent prepared)
        {
            if (prepared.Plan == null)
                throw new PurposeSelectionException("Selection failed: " +
                    string.Join("; ", prepared.Resolution.Selection.Issues.Select(x => x.Code + ":" + x.Subject + ":" + x.SubjectKey)));
            return prepared;
        }
    }

    /// <summary>宣言による選択が plan を作れなかった失敗。従来どおり <see cref="InvalidOperationException"/> として扱える。</summary>
    internal sealed class PurposeSelectionException : InvalidOperationException
    {
        public PurposeSelectionException(string message) : base(message) { }
    }
}
