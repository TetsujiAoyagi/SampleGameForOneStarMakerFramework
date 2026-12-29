#nullable enable

using System;
using System.Linq;
using OneStarMaker.Build.Selection;
using UnityEditor;
using Object = UnityEngine.Object;

namespace OneStarMaker.Editor.Build.Materialization
{
    /// <summary>宣言から content を選び、同じ plan と snapshot へ起動資源を追加する Editor の入口。</summary>
    public static class SceneResourceBuildPreparation
    {
        /// <summary>
        /// 欠けのない source から準備する。検証用の prefab は最大一件で、content の依存は自身だけに限る。
        /// 検証への用途限定は host が行う。
        /// </summary>
        /// <exception cref="InvalidOperationException">source の具体化、追加資源の検査、または合成に失敗した。</exception>
        public static PreparedSceneContent Prepare(BuildPurposeDeclaration declaration, IBuildNodeTagProvider nodeTags,
            BootstrapAssets bootstrap, BuildProbePrefab? probe = null) =>
            Prepare(declaration, nodeTags, bootstrap, probe, false, new UnityAssetDatabaseGateway(), AssetDatabase.LoadAssetAtPath);

        /// <summary>
        /// 手元編集用に、選択対象の source が欠けていた記録を保持して準備する。
        /// 追加する起動資源は両方とも実体と完全な依存を必要とする。
        /// </summary>
        /// <exception cref="InvalidOperationException">source の具体化、追加資源の検査、または合成に失敗した。</exception>
        public static PreparedSceneContent PrepareAllowingAbsentSources(BuildPurposeDeclaration declaration,
            IBuildNodeTagProvider nodeTags, BootstrapAssets bootstrap) =>
            Prepare(declaration, nodeTags, bootstrap, null, true, new UnityAssetDatabaseGateway(), AssetDatabase.LoadAssetAtPath);

        internal static PreparedSceneContent Prepare(BuildPurposeDeclaration declaration, IBuildNodeTagProvider nodeTags,
            BootstrapAssets bootstrap, BuildProbePrefab? probe, bool allowAbsentSources, IAssetDatabaseGateway gateway,
            Func<string, Type, Object?> loadAsset)
        {
            if (declaration == null) throw new ArgumentNullException(nameof(declaration));
            if (nodeTags == null) throw new ArgumentNullException(nameof(nodeTags));
            if (bootstrap == null) throw new ArgumentNullException(nameof(bootstrap));
            var reader = new BootstrapAssetReader(gateway, loadAsset);
            var map = reader.ReadMap(bootstrap.SceneResourceMapPath);
            var materializer = new SceneResourceContentMaterializer(gateway);
            var materialized = allowAbsentSources ? materializer.MaterializeAllowingAbsentSources(map) : materializer.Materialize(map);
            var snapshot = materialized.Snapshot ?? throw new InvalidOperationException("Materialization failed: " +
                string.Join("; ", materialized.Issues.Select(x => x.Code + ":" + x.SubjectKey + ":" + x.Path + ":" + x.Message)));
            var resolution = new BuildPurposeResolver().Resolve(declaration, snapshot.Graph, snapshot.Candidates,
                snapshot.TagProviders, nodeTags);
            if (resolution.Selection.Plan == null)
                return new PreparedSceneContent(resolution, null);

            var ui = reader.ReadUi(bootstrap);
            var mapRoot = reader.ReadMapRoot(bootstrap, map);
            var probeRoot = probe == null ? null : reader.ReadProbe(probe, declaration.Representation.Primary);
            return new PreparedSceneContent(resolution,
                BootstrapComposer.Compose(resolution.Selection.Plan, snapshot, new[] { ui, mapRoot }, probeRoot));
        }
    }
}
