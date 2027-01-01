#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Build.Selection;

namespace OneStarMaker.Editor.Build.Materialization
{
    /// <summary>
    /// 利用者が指定した root の一覧から、依存閉包つきの snapshot を作る入口。<c>SceneResourceMap</c> を持たないプロジェクトが、
    /// <see cref="BuildTagSelector"/> と編集からの逆引きへ渡す入力を作るために使う。Editor の main thread で呼ぶ。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 閉包に入るのは <c>Assets/</c> 配下の asset だけで、script・DLL・asmdef・asmref と folder は入らない。root に指定できるのも同じ範囲に限る。
    /// Unity が <c>Packages/</c> の file を依存として返しても、issue を出さずに閉包から外す。その file を編集しても、逆引きはどの root も選ばない。
    /// </para>
    /// <para>
    /// 欠損を見つけられるのは、root と、Unity が依存として返した上の範囲の file だけである（GUID の食い違いと衝突も issue にする）。手元で参照先を消すと
    /// <c>AssetDatabase.GetDependencies</c> がその path を返さないことがあり、その時は閉包が小さく見えるだけで issue は出ない。
    /// この結果だけで「上書きは要らない」と判断しない。消えた依存は、共有ビルドが持つ依存の記録と照合して見つける。
    /// </para>
    /// </remarks>
    public sealed class BuildCandidateMaterializer
    {
        internal const string TagProviderKey = "buildsystem.candidate-tags.v1";

        private readonly IAssetDatabaseGateway _gateway;

        public BuildCandidateMaterializer() : this(new UnityAssetDatabaseGateway()) { }
        internal BuildCandidateMaterializer(IAssetDatabaseGateway gateway) =>
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));

        /// <param name="candidates">
        /// ビルドの起点。physical key は asset の GUID（小文字 16 進 32 桁）。logical key と stable key はそれぞれ一覧の中で一意にする。
        /// 同じ GUID を別の名前で 2 度指定した入力はここでは拒まず、選択（<see cref="BuildTagSelector"/>）が衝突として止める。
        /// </param>
        /// <returns>1 件でも issue があれば snapshot を持たない結果。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="candidates"/> が null。</exception>
        /// <exception cref="ArgumentException">一覧が空、null の要素、GUID の形の違い、名前の重複、または owner の指定がある。</exception>
        public BuildMaterializationResult Materialize(IEnumerable<BuildContentCandidate> candidates)
        {
            // 入力の誤りは呼び手の欠陥なので例外のまま返す。下の catch に入れると AssetDatabase の失敗と区別できなくなる。
            var roots = Validate(candidates);
            var issues = new List<BuildMaterializationIssue>();
            try
            {
                return MaterializeCore(roots, issues);
            }
            catch (Exception exception)
            {
                issues.Add(new BuildMaterializationIssue(BuildMaterializationIssueCode.GatewayFailure,
                    BuildMaterializationSubject.Gateway, "AssetDatabase", detailKey: exception.GetType().FullName,
                    message: exception.Message));
                return new BuildMaterializationResult(null, issues);
            }
        }

        private BuildMaterializationResult MaterializeCore(IReadOnlyList<BuildContentCandidate> roots, List<BuildMaterializationIssue> issues)
        {
            var builder = new AssetDependencySnapshotBuilder(_gateway);
            var dependencies = new List<BuildDependencySnapshot>();
            // 逆引きは root の GUID ごとに閉包がちょうど 1 つあることを求めるので、同じ GUID の候補が複数あっても 1 度だけ作る。
            // roots は stable key の順なので、issue の対象は最小の stable key に決まる。
            foreach (var group in roots.GroupBy(x => x.PhysicalKey, StringComparer.Ordinal))
            {
                var closure = builder.Build(group.Key, group.First().StableKey, issues);
                if (closure != null) dependencies.Add(closure);
            }
            AssetDependencySnapshotBuilder.AddCrossRootCollisions(dependencies, issues);

            var snapshot = issues.Count == 0
                ? new BuildMaterializationSnapshot(roots, new Dictionary<string, IReadOnlyList<BuildTag>>(),
                    Array.Empty<BuildContentRequirement>(), dependencies, Array.Empty<BuildGraphNode>(),
                    Array.Empty<BuildMaterializationAbsence>(), TagProviderKey)
                : null;
            return new BuildMaterializationResult(snapshot, issues);
        }

        private static IReadOnlyList<BuildContentCandidate> Validate(IEnumerable<BuildContentCandidate> candidates)
        {
            if (candidates == null) throw new ArgumentNullException(nameof(candidates));
            var roots = candidates.ToArray();
            if (roots.Length == 0) throw new ArgumentException("At least one candidate is required.", nameof(candidates));

            var logicalKeys = new HashSet<string>(StringComparer.Ordinal);
            var stableKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var root in roots)
            {
                if (root == null) throw new ArgumentException("Candidates cannot contain null.", nameof(candidates));
                // 閉包は小文字の GUID と ordinal で突き合わせる。大文字を黙って直すと、候補の physical key と閉包の GUID が食い違う。
                if (!string.Equals(AssetDependencySnapshotBuilder.NormalizeGuid(root.PhysicalKey), root.PhysicalKey, StringComparison.Ordinal))
                    throw new ArgumentException("The physical key of '" + root.StableKey + "' must be an asset GUID (32 lowercase hex digits).", nameof(candidates));
                if (root.Owner != null)
                    throw new ArgumentException("Candidate '" + root.StableKey + "' must not have an owner.", nameof(candidates));
                if (!logicalKeys.Add(root.LogicalKey))
                    throw new ArgumentException("Logical key '" + root.LogicalKey + "' is duplicated.", nameof(candidates));
                if (!stableKeys.Add(root.StableKey))
                    throw new ArgumentException("Stable key '" + root.StableKey + "' is duplicated.", nameof(candidates));
            }
            return roots.OrderBy(x => x.StableKey, StringComparer.Ordinal).ToArray();
        }
    }
}
