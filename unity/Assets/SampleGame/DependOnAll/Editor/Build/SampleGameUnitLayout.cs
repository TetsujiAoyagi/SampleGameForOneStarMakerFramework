#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Materialization;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// SampleGame の単位の分け方。asset ごとの宣言は持たず、node の段の 3 つの規則だけを持ち、境界・bootstrap・folder を
    /// 宣言の plan と scene graph から導いて、置き場（27 章の軸 B）を読む Framework の adapter（<see cref="SceneResourceUnitLayout"/>）へ渡す。
    /// <list type="number">
    /// <item><description><c>OutGameScene</c> が bootstrap の単位（folder は Full の Scene の payload の folder）。起動の組は common とこの単位。</description></item>
    /// <item><description><c>InGameScene</c> は payload を持たないので folder を明示する。</description></item>
    /// <item><description>季節の node <c>Season_&lt;季節&gt;</c> は、plan が選んだ root のうち、その node の季節が同じ root を 1 つ以上持つ季節だけを境界にする
    /// （選ばない季節を境界にすると root の無い単位になる）。季節は版 1 の選択と同じ規則（<see cref="SeasonSceneTagPolicy.FindSeason"/>）で決める。</description></item>
    /// </list>
    /// UICommon と SceneResourceMap は host の root の外の合成の root なので common に入り、SceneResource の定義の asset は adapter の規則で common に入る。
    /// </summary>
    internal static class SampleGameUnitLayout
    {
        internal const string BootstrapNode = "OutGameScene";
        internal const string InGameNode = "InGameScene";
        internal const string HostRoot = "Assets/SampleGame";
        internal const string CommonFolder = "Assets/SampleGame/Common";
        internal const string InGameFolder = "Assets/SampleGame/InGame";
        internal const string SeasonsFolder = "Assets/SampleGame/InGame/InGameSession/Seasons";

        internal static string SeasonNode(string season) => "Season_" + season;

        /// <summary>宣言の plan（bootstrap を合成した後の物）と snapshot から単位の宣言を読む。issue があれば layout は null。</summary>
        internal static SceneResourceUnitLayoutResult Create(BuildPlan plan, BuildMaterializationSnapshot snapshot)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            var graph = snapshot.Graph.ToDictionary(x => x.Identity, StringComparer.Ordinal);
            var selectedSeasons = new HashSet<string>(StringComparer.Ordinal);
            foreach (var candidate in plan.SelectedContent)
            {
                // 付随 asset の root は所有する node の季節。graph に無い合成の root（UICommon・map）は季節を持たない。
                if (graph.TryGetValue(candidate.Owner ?? candidate.LogicalKey, out var node)
                    && SeasonSceneTagPolicy.FindSeason(node, graph) is { } season)
                    selectedSeasons.Add(season);
            }
            var seasons = SeasonSceneTagPolicy.Seasons.Where(selectedSeasons.Contains).ToArray();
            var folders = new Dictionary<string, string>(StringComparer.Ordinal) { [InGameNode] = InGameFolder };
            foreach (var season in seasons) folders[SeasonNode(season)] = SeasonsFolder + "/" + season;
            var input = new SceneResourceUnitLayoutInput(
                new[] { BootstrapNode, InGameNode }.Concat(seasons.Select(SeasonNode)), BootstrapNode, new[] { HostRoot }, CommonFolder, folders);
            return SceneResourceUnitLayout.Create(plan, snapshot, input);
        }
    }
}
