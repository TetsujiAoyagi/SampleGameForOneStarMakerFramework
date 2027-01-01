#nullable enable

using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Build.Selection;

namespace OneStarMaker.Editor.Build.Content
{
    /// <summary>
    /// build を公開してよい条件と、拒む時の文。条件を変える時はここだけを直す。
    /// </summary>
    /// <remarks>
    /// 公開の 2 つの入口は build の後に報告の file の値で（<see cref="ContentPublishReports"/>）、<see cref="ContentUnitRelease"/> は build の前に
    /// request の値で、同じ判定を使う。値だけを受け取り、file も Unity の API も使わない。拒否の文を返し、通れば null を返す。
    /// 索引の記録や units.json のように入口ごとに違う検査は、ここに入れず各入口に置く。
    /// </remarks>
    internal static class ContentPublishPolicy
    {
        internal static string? RejectPreflight(string resultIdentity, string identity, string target)
            => identity != resultIdentity || target != BuildContentCoordinator.TargetName
                ? "Build result and preflight identity do not match."
                : null;

        /// <summary>outcome を読んだ後の条件。理由が重なった時は、先の条件の文だけを返す。</summary>
        /// <param name="exclusionReasons"><see cref="RejectSubset"/> と同じ。</param>
        internal static string? RejectOutcome(string resultIdentity, string identity, string mode, bool overlay, IEnumerable<string> exclusionReasons)
            => identity != resultIdentity
                ? "Build result and outcome identity do not match."
                : RejectMode(mode) ?? RejectOverlay(overlay) ?? RejectSubset(exclusionReasons);

        /// <summary>
        /// Full の build だけを許す。Incremental の workspace には前回の選択の file が残りうるので、配布物に混ぜない。
        /// </summary>
        /// <param name="mode">
        /// mode の名前。enum へ解釈せず名前のまま比べる（解釈すると `full` や `1` も Full になる）。欄の無い旧い報告は空で、拒む。
        /// </param>
        internal static string? RejectMode(string mode)
            => mode != nameof(BuildContentMode.Full) ? "Only a Full build can be published (buildMode='" + mode + "')." : null;

        /// <summary>
        /// 選択を絞っただけの build を拒む。上書きと同じく宣言の選択の一部しか持たないが、上書きの印は付かない
        /// （<see cref="BuildPlan.WithSelectedSubset"/> で作った plan）ので、除外の理由で見分ける。
        /// </summary>
        /// <param name="exclusionReasons">除外の理由の名前（<see cref="BuildExclusionReasonCode"/>）。等しい物だけを理由と読み、部分一致は見ない。</param>
        internal static string? RejectSubset(IEnumerable<string> exclusionReasons)
            => exclusionReasons.Contains(nameof(BuildExclusionReasonCode.NotInSubset)) ? "A build of a selected subset cannot be published." : null;

        // 上書きは request からは見ない: 上書きの request は単位の宣言を持てず、release の受け付けでは Units の検査に必ず当たる。
        private static string? RejectOverlay(bool overlay)
            => overlay ? "An overlay build cannot be published." : null;
    }
}
