#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using UnityEditor;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// SampleGame を単位に分けた revision として取得元へ出す batch 入口（build・publish・版 2 の head を 1 回で行う）。
    /// <code>
    /// Unity.exe -batchmode -nographics -projectPath unity
    ///   -executeMethod SampleGame.DependOnAll.Editor.Build.SampleGameUnitReleaseBatch.Run
    ///   -osmPurpose spring-full -logFile &lt;log&gt;
    /// </code>
    /// 利用者が選ぶのは宣言の名前だけ。単位の分け方は <see cref="SampleGameUnitLayout"/> が宣言の plan と scene graph から決め、
    /// 取得元の root は Play の入口と同じ設定（<c>UserSettings/OSMContentOrigin.json</c> の <c>originRoot</c>、無ければ既定）から読む。
    /// 成否の正は process の終了コード（値は版 1 の <see cref="SampleGameContentBatch"/> の定数）。結果 file
    /// （<c>artifacts/bs2b/batch/last-unit-result.json</c>）は版 1 の <c>last-result.json</c> と形が違うので別の名前にする。
    /// <para>
    /// 同じ workspace の直列化の仕組みは持たない。Unity は同じ project を 2 つの process で開かず、artifacts root は checkout ごとで、
    /// この入口は main thread で同期に走る（遅延の呼び出しを使わない）。この 3 つが崩れる変更を入れる時に lock を決める。
    /// </para>
    /// </summary>
    public static class SampleGameUnitReleaseBatch
    {
        internal const string ResultFileName = "last-unit-result.json";
        private const string LogPrefix = "[SampleGameUnitReleaseBatch] ";

        public static void Run()
        {
            int code;
            try
            {
                // 宣言と root は Play 入口の登録と同じ供給元から読む。
                var artifactsRoot = PlayHostAccess.RequireDefault().ContentArtifactsRoot;
                var outcome = Run(Environment.GetCommandLineArgs(), Stages.Default, ContentOriginSettings.SettingsPath, artifactsRoot,
                    Path.Combine(artifactsRoot, "batch"));
                code = outcome.ExitCode;
                // core は error の log を出さない（Unity Test Framework は期待していない error の log を test の失敗にし、
                // SampleGame の test の asmdef は LogAssert を参照しない）。失敗の理由はここで 1 行の error にする。
                if (code != SampleGameContentBatch.ExitSuccess) Debug.LogError(LogPrefix + "exitCode=" + code + " " + outcome.Reason);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                code = SampleGameContentBatch.ExitUnexpected;
            }
            // -quit に頼らず、全ての分岐で終了コードを返す。
            EditorApplication.Exit(code);
        }

        /// <summary>1 回の batch の終了コードと理由（人が読む文）。</summary>
        internal readonly struct Outcome
        {
            internal Outcome(int exitCode, string reason) { ExitCode = exitCode; Reason = reason; }
            internal int ExitCode { get; }
            internal string Reason { get; }
        }

        /// <summary>
        /// 1 回の batch の core。宣言の解決・単位の分け方・request の組み立て・取得元の root の解決・終了コード・結果 file はここにあり、
        /// 差し替えるのは <see cref="Stages"/> の 2 つ（AssetDatabase の要る準備と、Unity の build を含む release）だけ。
        /// </summary>
        /// <param name="settingsPath">取得元の設定 file の path（製品は <see cref="ContentOriginSettings.SettingsPath"/>）。</param>
        /// <param name="artifactsRoot">build の出力の root（製品は <see cref="SampleGameContentBuild.ArtifactsRoot"/>）。既定の取得元の root もこの下。</param>
        /// <param name="resultDirectory">結果 file を書く directory（製品は <c>artifacts/bs2b/batch</c>）。</param>
        internal static Outcome Run(IReadOnlyList<string> args, Stages stages, string settingsPath, string artifactsRoot, string resultDirectory)
        {
            if (stages == null) throw new ArgumentNullException(nameof(stages));
            var resultPath = Path.Combine(resultDirectory, ResultFileName);
            // 前回の結果を今回の結果と読める状態を残さない。ここで消せなければ例外のまま終了コード 1 になる。
            Directory.CreateDirectory(resultDirectory);
            if (File.Exists(resultPath)) File.Delete(resultPath);
            var file = new ResultFile();

            Outcome Finish(int code, string reason)
            {
                file.exitCode = code;
                file.reason = reason;
                // 結果 file が書けなくても終了コードが正なので、失敗の上塗りはしない。
                try { SampleGameContentBatch.CommitResult(resultPath, JsonUtility.ToJson(file, true)); }
                catch (Exception ex) { reason += " (the result file was not written: " + ex.Message + ")"; }
                return new Outcome(code, reason);
            }

            try
            {
                var name = ReadPurpose(args);
                if (name == null) return Finish(SampleGameContentBatch.ExitInvalidArguments, "Missing " + SampleGameContentBatch.PurposeArgument + " <declaration name>.");
                BuildPurposeDeclaration declaration;
                try { declaration = PlayHostAccess.RequireDefault().Find(name); }
                catch (ArgumentException ex) { return Finish(SampleGameContentBatch.ExitInvalidArguments, ex.Message); }
                file.declaration = declaration.Name;

                Prepared prepared;
                try { prepared = stages.Prepare(declaration); }
                catch (PurposeSelectionException ex) { return Finish(SampleGameContentBatch.ExitSelectionFailed, ex.Message); }

                var layout = SampleGameUnitLayout.Create(prepared.Plan, prepared.Snapshot);
                file.layoutIssues = layout.Issues.Select(x => x.ToString()).ToArray();
                if (layout.Layout == null)
                    return Finish(SampleGameContentBatch.ExitSelectionFailed, "The unit layout has issues: " + string.Join("; ", file.layoutIssues));
                file.unitOwners = OwnerCounts(layout.Layout);
                file.commonDefinitionAssets = CommonDefinitionAssets(prepared.Snapshot, layout.Layout);

                var request = new BuildContentRequest(prepared.Plan, prepared.Snapshot, declaration.Name, artifactsRoot, declaration,
                    prepared.Requirements, BuildContentMode.Full, layout.Layout);
                var defaultRoot = Path.GetFullPath(Path.Combine(artifactsRoot, "transport"));
                var (originRoot, note) = ContentOriginSettings.ResolveRoot(settingsPath, defaultRoot);
                if (note.Length != 0) Debug.LogWarning(LogPrefix + note);
                file.originRoot = originRoot;
                Debug.Log(LogPrefix + "declaration=" + declaration.Name + " units=" + string.Join(",", layout.Layout.Units.Select(x => x.Name)) +
                    " bootstrap=" + layout.Layout.BootstrapUnit + " originRoot=" + originRoot);

                var released = stages.Release(request, originRoot);
                file.state = released.State.ToString();
                if (released.Published != null)
                {
                    file.revision = released.Published.Revision;
                    file.indexSha256 = released.Published.IndexSha256;
                    file.units = released.Published.Units.Select(x => new UnitEntry { name = x.Name, identity = x.Identity, manifestSha256 = x.ManifestSha256 })
                        .ToArray();
                }
                if (released.Head != null) file.headPath = released.Head.HeadPath;
                var code = ExitCodeOf(released.State);
                if (code == SampleGameContentBatch.ExitSuccess)
                    Debug.Log(LogPrefix + "released revision=" + file.revision + " indexSha256=" + file.indexSha256 + " head=" + file.headPath);
                return Finish(code, released.Reason);
            }
            catch (Exception ex)
            {
                return Finish(SampleGameContentBatch.ExitUnexpected, ex.ToString());
            }
        }

        /// <summary>release の止まった段 → 終了コード。値は版 1 の batch の定数（値を写さない）。</summary>
        internal static int ExitCodeOf(ContentUnitReleaseState state) => state switch
        {
            ContentUnitReleaseState.Released => SampleGameContentBatch.ExitSuccess,
            ContentUnitReleaseState.Rejected => SampleGameContentBatch.ExitInvalidArguments,
            ContentUnitReleaseState.BuildFailed => SampleGameContentBatch.ExitBuildFailed,
            ContentUnitReleaseState.PublishFailed => SampleGameContentBatch.ExitPublishFailed,
            ContentUnitReleaseState.HeadFailed => SampleGameContentBatch.ExitOriginHeadFailed,
            _ => SampleGameContentBatch.ExitUnexpected,
        };

        private static string? ReadPurpose(IReadOnlyList<string> args)
        {
            for (var i = 0; i < args.Count - 1; i++)
                if (string.Equals(args[i], SampleGameContentBatch.PurposeArgument, StringComparison.Ordinal))
                    return string.IsNullOrWhiteSpace(args[i + 1]) || args[i + 1].StartsWith("-", StringComparison.Ordinal)
                        ? null : args[i + 1];
            return null;
        }

        // 論理の持ち主の要約（単位ごとの持ち主の件数）。物理の複製は出した revision の units.json が持つ。
        private static OwnerCount[] OwnerCounts(BuildUnitLayout layout)
            => layout.AssetOwners.GroupBy(x => x.Value, StringComparer.Ordinal).OrderBy(x => x.Key, StringComparer.Ordinal)
                .Select(x => new OwnerCount { unit = x.Key, count = x.Count() }).ToArray();

        // 定義の asset（graph の node の DefinitionAssetGuid）のうち、持ち主が common の物の件数。
        private static int CommonDefinitionAssets(BuildMaterializationSnapshot snapshot, BuildUnitLayout layout)
            => snapshot.Graph.Select(x => x.DefinitionAssetGuid).OfType<string>().Distinct(StringComparer.Ordinal)
                .Count(x => layout.AssetOwners.TryGetValue(x, out var owner) && owner == BuildUnitLayout.CommonUnit);

        /// <summary>準備の段の結果: bootstrap を合成した plan と snapshot、宣言の requirements。</summary>
        internal sealed class Prepared
        {
            internal Prepared(BuildPlan plan, BuildMaterializationSnapshot snapshot, IReadOnlyList<BuildPurposeRequirement> requirements)
            {
                Plan = plan ?? throw new ArgumentNullException(nameof(plan));
                Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
                Requirements = requirements ?? throw new ArgumentNullException(nameof(requirements));
            }

            internal BuildPlan Plan { get; }
            internal BuildMaterializationSnapshot Snapshot { get; }
            internal IReadOnlyList<BuildPurposeRequirement> Requirements { get; }
        }

        /// <summary>
        /// 差し替える段は AssetDatabase の要る準備と Unity の build を含む release の 2 つだけ。test は準備で合成の graph と plan を返し、
        /// release で止まった段を返す。
        /// </summary>
        internal sealed class Stages
        {
            internal Stages(Func<BuildPurposeDeclaration, Prepared> prepare, Func<BuildContentRequest, string, ContentUnitReleaseResult> release)
            {
                Prepare = prepare ?? throw new ArgumentNullException(nameof(prepare));
                Release = release ?? throw new ArgumentNullException(nameof(release));
            }

            internal static Stages Default { get; } = new(PrepareFromAssets, ContentUnitRelease.Run);

            internal Func<BuildPurposeDeclaration, Prepared> Prepare { get; }
            internal Func<BuildContentRequest, string, ContentUnitReleaseResult> Release { get; }

            // 版 1 の BuildUnchecked の前半と同じ 3 つの関数（materialize・宣言の解決・bootstrap の合成）。版 1 の file を変えないために
            // 選択の失敗の例外の組み立ては重複させている。版 1 の bs4-spring-full が重ねる fixture の合成はしない。
            private static Prepared PrepareFromAssets(BuildPurposeDeclaration declaration)
            {
                var snapshot = SampleGameContentBuild.Materialize().Snapshot!;
                var resolution = SampleGameContentBuild.Resolve(declaration, snapshot);
                if (resolution.Selection.Plan == null)
                    throw new PurposeSelectionException("Selection failed: " +
                        string.Join("; ", resolution.Selection.Issues.Select(x => x.Code + ":" + x.Subject + ":" + x.SubjectKey)));
                var composed = SampleGameContentBuild.ComposeBootstrap(snapshot, resolution.Selection.Plan);
                return new Prepared(composed.Plan, composed.Snapshot, resolution.Requirements);
            }
        }

        [Serializable]
        internal sealed class ResultFile
        {
            public int exitCode;
            public string reason = "";
            public string declaration = "";
            // ContentUnitReleaseState の名前。release に届かなかった時は空。
            public string state = "";
            public string revision = "";
            public string indexSha256 = "";
            public string headPath = "";
            public string originRoot = "";
            public UnitEntry[] units = Array.Empty<UnitEntry>();
            public string[] layoutIssues = Array.Empty<string>();
            public OwnerCount[] unitOwners = Array.Empty<OwnerCount>();
            public int commonDefinitionAssets;
        }

        [Serializable]
        internal sealed class UnitEntry
        {
            public string name = "";
            public string identity = "";
            public string manifestSha256 = "";
        }

        [Serializable]
        internal sealed class OwnerCount
        {
            public string unit = "";
            public int count;
        }
    }
}
