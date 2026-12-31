#nullable enable

using System;
using OneStarMaker.Editor.Build.Content;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OneStarMaker.Editor.ContentOverlay;

namespace OneStarMaker.Editor.Play
{
    /// <summary>上書きの段の結果の状態。record と Console に名前で出す。</summary>
    internal enum PlayEntryOverlayState
    {
        /// <summary>上書きに入れる root も作り直せない root も無い。build せず、上書きを登録しない。</summary>
        NotRequired,
        /// <summary>同じ鍵の前回の上書きを登録する（build 0 回）。</summary>
        Reused,
        /// <summary>上書きを build して登録する。</summary>
        Built,
        /// <summary>作り直せない root だけがある。build せず、上書きを登録しないが、作り直せない root を示す。</summary>
        UnbuildableOnly,
    }

    /// <summary>計画の状態の写し（Framework の計画の型を Play 入口の段に持ち込まないため）。</summary>
    internal enum PlayEntryOverlayPlanState { NotRequired, BuildRequired, UnbuildableOnly }

    /// <summary>作り直せない root の、Play で何が起きるかの違う 3 つの組。</summary>
    internal enum PlayEntryUnbuildableGroup
    {
        /// <summary>base の entry から base の版で載る（理由 SourceAbsent・NotInLocalSelection）。</summary>
        LoadsFromBase,
        /// <summary>base にも上書きにも無く、要求すると解決の失敗になる（理由 NotInBase）。</summary>
        FailsOnRequest,
        /// <summary>
        /// base に閉包の記録が無く、編集が効くかを見分けられない（理由 RecordMissing・RecordUnsupported・RecordInvalid）。要求は base の版で載るか、
        /// 上書きの版で載るか（上書きの Full への fallback を含む）、要求で失敗するかのどれかで、計画はどれかを断定しない。base の root の一覧がある
        /// base では、一覧の完全一致か Full への fallback で base から解決できる root か、今回の上書きの root に同じ規則で当たる root だが、実行時は
        /// 上書きの Full を base の Full より先に引く（ContentDirectoryLayers）ので、base にある root でも上書きの版で載りうる。
        /// </summary>
        Undetermined,
    }

    /// <summary>作り直せない root 1 つの要約。</summary>
    internal sealed class PlayEntryUnbuildableRoot
    {
        internal PlayEntryUnbuildableRoot(string logicalKey, string kind, string representation, string reason)
        { LogicalKey = logicalKey; Kind = kind; Representation = representation; Reason = reason; Group = PlayEntryOverlay.GroupOf(reason); }

        internal string LogicalKey { get; }
        internal string Kind { get; }
        internal string Representation { get; }
        /// <summary>計画の理由の名前（<c>ContentOverlayUnbuildableReason</c> の値の名前）。</summary>
        internal string Reason { get; }
        internal PlayEntryUnbuildableGroup Group { get; }
        internal string Label => LogicalKey + " (" + Kind + ", " + Representation + ", " + Reason + ")";
    }

    /// <summary>計画の port が返す要約。分類と理由の正本は計画で、ここはその写しだけを持つ。</summary>
    internal sealed class PlayEntryOverlayPlanSummary
    {
        internal PlayEntryOverlayPlanSummary(PlayEntryOverlayPlanState state, int overlayRootCount, IReadOnlyList<PlayEntryUnbuildableRoot> unbuildable,
            IReadOnlyList<string>? overlayRootKeys = null, string? unitOverlayBaseUnits = null, ContentOverlayPlan? plannerResult = null,
            IReadOnlyList<string>? aliasedBaseProblems = null)
        {
            AliasedBaseProblems = aliasedBaseProblems ?? Array.Empty<string>();
            State = state; OverlayRootCount = overlayRootCount; Unbuildable = unbuildable; OverlayRootKeys = overlayRootKeys ?? Array.Empty<string>();
            UnitOverlayBaseUnits = unitOverlayBaseUnits;
            PlannerResult = plannerResult;
        }

        internal PlayEntryOverlayPlanState State { get; }
        internal int OverlayRootCount { get; }
        /// <summary>計画が上書きに入れた root の logical key（ordinal 順）。入口の記録が使い、上書きの段の判断には使わない。</summary>
        internal IReadOnlyList<string> OverlayRootKeys { get; }
        /// <summary>今回の計画の作り直せない root（前回の build の preflight ではない）。</summary>
        internal IReadOnlyList<PlayEntryUnbuildableRoot> Unbuildable { get; }
        /// <summary>
        /// 単位の base の計画の <c>ContentOverlayPlan.UnitOverlayBaseUnitsValue</c> の写し（上書きの層より前に登録する単位の key の値）。
        /// 目的 build の base と上書きを作らない計画では null。値は計画が作り、ここは写すだけ。
        /// </summary>
        internal string? UnitOverlayBaseUnits { get; }
        internal ContentOverlayPlan? PlannerResult { get; }
        /// <summary>計画の <c>ContentOverlayPlan.AliasedBaseProblems</c> の写し。別名の共有ビルドを base にする時だけ見る。</summary>
        internal IReadOnlyList<string> AliasedBaseProblems { get; }
    }

    /// <summary>再利用か build の port が返す成果物。失敗は <see cref="IsSuccess"/> が偽で、理由は issue の code と対象を含む。</summary>
    internal sealed class PlayEntryOverlayArtifact
    {
        internal PlayEntryOverlayArtifact(bool isSuccess, string identity, string contentPath, string failure, string? reuseRecordFailure)
        { IsSuccess = isSuccess; Identity = identity; ContentPath = contentPath; Failure = failure; ReuseRecordFailure = reuseRecordFailure; }

        internal bool IsSuccess { get; }
        internal string Identity { get; }
        internal string ContentPath { get; }
        internal string Failure { get; }
        /// <summary>build は成功したが再利用の記録を書けなかった理由。無ければ null。</summary>
        internal string? ReuseRecordFailure { get; }
    }

    /// <summary>上書きの段の port。実物は登録したゲームの関数（<see cref="PlayEntryHost.OverlayPorts"/>）が作り、test は fake にする。</summary>
    internal sealed class PlayEntryOverlayPorts
    {
        /// <summary>選択の準備（欠けを許す materialize・宣言の選択・合成）。失敗は例外。</summary>
        internal Action Prepare { get; set; } = () => throw new InvalidOperationException("Prepare is not set.");
        /// <summary>計画（編集の検出・分類・鍵）。準備の後に 1 回呼ぶ。失敗は例外。</summary>
        internal Func<PlayEntryOverlayPlanSummary> Plan { get; set; } = () => throw new InvalidOperationException("Plan is not set.");
        /// <summary>今回の作り直せない root の集合を認め、同じ鍵の前回の上書きを返す。無ければ null。</summary>
        internal Func<PlayEntryOverlayArtifact?> AcknowledgeAndReuse { get; set; } = () => throw new InvalidOperationException("AcknowledgeAndReuse is not set.");
        /// <summary>今回の作り直せない root の集合を認め、上書きを build する。</summary>
        internal Func<PlayEntryOverlayArtifact> AcknowledgeAndBuild { get; set; } = () => throw new InvalidOperationException("AcknowledgeAndBuild is not set.");
        /// <summary>
        /// 利用目的と違う名前の共有ビルドを base にする時の、利用目的と共有ビルドの宣言の名前。null は同名（今までの経路で、検査も文言も足さない）。
        /// 入口が供給の選択から入れる（計画の base の記録から写さない）。
        /// </summary>
        internal (string RunPurpose, string Supply)? AliasedSupply { get; set; }
        /// <summary>秒の時計（所要を測るだけ）。</summary>
        internal Func<double> Now { get; set; } = () => 0;
    }

    /// <summary>上書きの段の結果。所要は秒で、行わなかった段は null（0 と区別する）。</summary>
    internal sealed class PlayEntryOverlayResult
    {
        internal PlayEntryOverlayResult(PlayEntryOverlayState state, int overlayRootCount, IReadOnlyList<PlayEntryUnbuildableRoot> unbuildable,
            double prepareSeconds, double planSeconds, double? reuseCheckSeconds, double? buildSeconds,
            PlayEntryOverlayArtifact? artifact, IReadOnlyList<string>? overlayRootKeys = null, string? unitOverlayBaseUnits = null)
        {
            State = state; OverlayRootCount = overlayRootCount; Unbuildable = unbuildable;
            OverlayRootKeys = overlayRootKeys ?? Array.Empty<string>();
            UnitOverlayBaseUnits = unitOverlayBaseUnits;
            PrepareSeconds = prepareSeconds; PlanSeconds = planSeconds; ReuseCheckSeconds = reuseCheckSeconds; BuildSeconds = buildSeconds;
            Artifact = artifact;
        }

        internal PlayEntryOverlayState State { get; }
        /// <summary>利用目的と違う名前の共有ビルドを base にした結果か（範囲外の root の文言だけが変わる）。</summary>
        internal bool HasAliasedBase { get; set; }
        internal int OverlayRootCount { get; }
        /// <summary>計画が上書きに入れた root の logical key（計画の要約の写し）。</summary>
        internal IReadOnlyList<string> OverlayRootKeys { get; }
        /// <summary>単位の base の上書きの起動の組の key の値（計画の要約の写し。目的 build の base では null）。</summary>
        internal string? UnitOverlayBaseUnits { get; }
        internal IReadOnlyList<PlayEntryUnbuildableRoot> Unbuildable { get; }
        internal double PrepareSeconds { get; }
        internal double PlanSeconds { get; }
        internal double? ReuseCheckSeconds { get; }
        internal double? BuildSeconds { get; }
        /// <summary>登録する上書き（<see cref="PlayEntryOverlayState.Reused"/> と <see cref="PlayEntryOverlayState.Built"/> の時だけ）。</summary>
        internal PlayEntryOverlayArtifact? Artifact { get; }
        internal bool RegistersOverlay => Artifact != null;
        internal string? ReuseRecordFailure => Artifact?.ReuseRecordFailure;

        /// <summary>
        /// 上書きを登録する Play が、Built + open scenes の値に足して置く環境変数。登録しない Play では空。単位の base の計画なら、上書きの
        /// 2 key に起動の組の key を足す（値は計画の値で空にならない。環境変数は空文字を運べない）。
        /// </summary>
        internal IReadOnlyList<KeyValuePair<string, string>> Environment => EnvironmentFor(null);

        /// <summary><see cref="Environment"/> を登録 <paramref name="host"/> の接頭辞で作る（null なら製品の登録）。入口は押下の facts の登録を渡す。</summary>
        internal IReadOnlyList<KeyValuePair<string, string>> EnvironmentFor(PlayEntryHost? host)
        {
            if (Artifact == null) return Array.Empty<KeyValuePair<string, string>>();
            var values = new List<KeyValuePair<string, string>>
            {
                new(PurposeLaunchSettings.EnvironmentName(ContentOverlayPlayConfig.OverlayPathKey, host), Artifact.ContentPath),
                new(PurposeLaunchSettings.EnvironmentName(ContentOverlayPlayConfig.OverlayIdentityKey, host), Artifact.Identity),
            };
            if (UnitOverlayBaseUnits != null)
                values.Add(new(PurposeLaunchSettings.EnvironmentName(ContentOverlayPlayConfig.UnitOverlayBaseUnitsKey, host), UnitOverlayBaseUnits));
            return values;
        }
    }

    /// <summary>上書きの段の失敗（build の失敗）。入口は Play に入らず Blocked にする。</summary>
    internal sealed class PlayEntryOverlayException : Exception
    {
        internal PlayEntryOverlayException(string message) : base(message) { }
    }

    /// <summary>
    /// 入口の上書きの段の規則。計画の状態から、build しない・前回を使う・build するを決めて port を呼び、結果の要約を返す。状態を持たない。
    /// <para>
    /// 検査（準備・計画・再利用の確かめ）は省かない。計画の例外、再利用の確かめの例外、build の失敗は、どれも確かめていない結果
    /// （NotRequired・Reused）にせず例外で返す。入口はそれを Blocked にし、他の経路の値で Play に入らない。
    /// 作り直せない root がある時は止めず、今回の計画の集合をそのまま認める（owner の裁定。示すのは呼び手）。閾値は持たない。
    /// </para>
    /// </summary>
    internal static class PlayEntryOverlay
    {
        /// <summary>Console の 1 行に並べる root の上限。超えた分は件数だけを出し、詳細窓は全件を出す。</summary>
        internal const int ConsoleRootLimit = 8;

        internal static PlayEntryOverlayResult Run(PlayEntryOverlayPorts ports)
        {
            if (ports == null) throw new ArgumentNullException(nameof(ports));
            var result = RunStages(ports);
            result.HasAliasedBase = ports.AliasedSupply != null;
            return result;
        }

        /// <summary>
        /// 別名の共有ビルドを base に使えない理由（同名では呼ばない）。計画が返した理由を読むだけで、分類をやり直さない: 計画の一覧
        /// （<see cref="PlayEntryOverlayPlanSummary.AliasedBaseProblems"/>）と、範囲の中なのに base にも手元にも無い root（NotInBase）。後者は、
        /// 共有ビルドが同じ key の別の表現を持つと要求が失敗せずに違う内容で載るので、知らせて続けることができない。
        /// </summary>
        private static IReadOnlyList<string> AliasedBaseProblems(PlayEntryOverlayPlanSummary plan) =>
            plan.AliasedBaseProblems.Concat(plan.Unbuildable.Where(x => x.Reason == NotInBase)
                .Select(x => "'" + x.LogicalKey + "' (" + x.Kind + ", " + x.Representation + ") is in neither the shared build nor your checkout.")).ToArray();

        private static PlayEntryOverlayResult RunStages(PlayEntryOverlayPorts ports)
        {
            var start = ports.Now();
            ports.Prepare();
            var prepared = ports.Now();
            var plan = ports.Plan();
            var planned = ports.Now();
            if (plan == null) throw new InvalidOperationException("The overlay plan port returned nothing.");
            // 状態で分かれて早く返る前に見る（編集も欠けも無い NotRequired でも、使えない base では Play に入らない）。
            if (ports.AliasedSupply is { } alias && AliasedBaseProblems(plan) is { Count: > 0 } problems)
                throw PlayRefusal.UnusableSharedBuild(alias.RunPurpose, alias.Supply, problems).ToException();

            switch (plan.State)
            {
                case PlayEntryOverlayPlanState.NotRequired:
                    return new PlayEntryOverlayResult(PlayEntryOverlayState.NotRequired, plan.OverlayRootCount, plan.Unbuildable,
                        prepared - start, planned - prepared, null, null, null, plan.OverlayRootKeys, plan.UnitOverlayBaseUnits);
                case PlayEntryOverlayPlanState.UnbuildableOnly:
                    return new PlayEntryOverlayResult(PlayEntryOverlayState.UnbuildableOnly, plan.OverlayRootCount, plan.Unbuildable,
                        prepared - start, planned - prepared, null, null, null, plan.OverlayRootKeys, plan.UnitOverlayBaseUnits);
            }

            var reused = ports.AcknowledgeAndReuse();
            var checkedAt = ports.Now();
            if (reused != null && reused.IsSuccess)
                return new PlayEntryOverlayResult(PlayEntryOverlayState.Reused, plan.OverlayRootCount, plan.Unbuildable,
                    prepared - start, planned - prepared, checkedAt - planned, null, reused, plan.OverlayRootKeys, plan.UnitOverlayBaseUnits);

            var built = ports.AcknowledgeAndBuild();
            var builtAt = ports.Now();
            if (built == null || !built.IsSuccess)
                throw new PlayEntryOverlayException("The overlay build failed: " + (built?.Failure ?? "no result"));
            return new PlayEntryOverlayResult(PlayEntryOverlayState.Built, plan.OverlayRootCount, plan.Unbuildable,
                prepared - start, planned - prepared, checkedAt - planned, builtAt - checkedAt, built, plan.OverlayRootKeys, plan.UnitOverlayBaseUnits);
        }

        // 計画の理由の名前（ContentOverlayUnbuildableReason の値の名前）。
        private const string NotInBase = "NotInBase";
        private const string NotInLocalSelection = "NotInLocalSelection";

        /// <summary>選んだ範囲の外で、編集が反映されない root か。</summary>
        internal static bool IsOutOfScope(string reason) => reason == NotInLocalSelection;

        internal static PlayEntryUnbuildableGroup GroupOf(string reason) => reason switch
        {
            "SourceAbsent" or NotInLocalSelection => PlayEntryUnbuildableGroup.LoadsFromBase,
            NotInBase => PlayEntryUnbuildableGroup.FailsOnRequest,
            _ => PlayEntryUnbuildableGroup.Undetermined,
        };

        /// <summary>
        /// 他の供給元が届ける Scene の logical key。複製にして載せる Scene（宣言の identity）のうち SceneResourceMap にあるものだけ。
        /// map に無い Scene は計画の root ではないので渡さない。
        /// </summary>
        internal static IReadOnlyList<string> SuppliedSceneKeys(IEnumerable<string> snapshotIdentities, ISet<string> sceneResourceMapNames) =>
            snapshotIdentities.Where(sceneResourceMapNames.Contains).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        /// <summary>
        /// Play のたびに Console に出す Warning。作り直せない root は組ごとに 1 行（黙らせる設定は無い）、記録の失敗は 1 行。
        /// root の一覧は <see cref="ConsoleRootLimit"/> で切り、残りの件数を出す。
        /// </summary>
        internal static IReadOnlyList<string> Warnings(PlayEntryOverlayResult result)
        {
            var lines = new List<string>();
            // 別名の共有ビルドでは、範囲外の root を先に、総数を頭にして分ける。組の文言は file の欠けや base の新しさを原因に挙げるので、
            // 範囲の外という本当の原因を偽る。同名の base の出力は変えない。
            var outOfScope = result.HasAliasedBase ? result.Unbuildable.Where(x => IsOutOfScope(x.Reason)).ToArray() : Array.Empty<PlayEntryUnbuildableRoot>();
            if (outOfScope.Length != 0)
                lines.Add(outOfScope.Length + " root(s) affected by your edits are outside the selected scope and load the shared build's content. " +
                          "Choose a wider purpose to reflect your edits there: " + List(outOfScope));
            foreach (var group in new[] { PlayEntryUnbuildableGroup.LoadsFromBase, PlayEntryUnbuildableGroup.FailsOnRequest, PlayEntryUnbuildableGroup.Undetermined })
            {
                var roots = result.Unbuildable.Where(x => x.Group == group).Except(outOfScope).ToArray();
                if (roots.Length == 0) continue;
                lines.Add(GroupMessage(group) + " (" + roots.Length + "): " + List(roots));
            }
            if (result.ReuseRecordFailure != null)
                lines.Add("The overlay was built, but it will be built again next time: " + result.ReuseRecordFailure);
            return lines;
        }

        private static string List(IReadOnlyCollection<PlayEntryUnbuildableRoot> roots) =>
            string.Join(", ", roots.Take(ConsoleRootLimit).Select(x => x.Label)) +
            (roots.Count > ConsoleRootLimit ? " (+" + (roots.Count - ConsoleRootLimit) + " more; see the Play entry window)" : "");

        internal static string GroupMessage(PlayEntryUnbuildableGroup group) => group switch
        {
            // 手元に無い file の原因を部分 checkout だけに読ませない。手元の情報だけでは未 checkout と「pin した base が checkout より新しい」を
            // 区別できない（VCS が要る）ので、両方を例として挙げ、どちらとも断定しない。NotInLocalSelection の root にも嘘にならない言い方にする。
            PlayEntryUnbuildableGroup.LoadsFromBase =>
                "Your edits affect these roots, but they cannot be rebuilt from your checkout (for example, files they need are not checked out, " +
                "or the pinned base is newer than your checkout); they load the base version",
            PlayEntryUnbuildableGroup.FailsOnRequest =>
                "These roots are in neither the base nor the overlay; requesting them fails",
            // 断定しない可能性の文にする。base にある root でも、上書きに同じ key の Full があり要求の表現が base に無ければ、実行時は上書きの
            // Full を base の Full より先に引く（ContentDirectoryLayers）ので「base の版で載る」とは言い切れない。一覧が無い base では失敗もありうる。
            _ => "The base has no closure record, so it cannot tell whether your edits apply to these roots; " +
                 "requests may load the base version or the overlay version (including Full fallback), or fail when requested",
        };

        /// <summary>record の所要の欄の値。行わなかった段は <c>not-run</c>（0 秒と区別する）。</summary>
        internal static string FormatSeconds(double? seconds) =>
            seconds == null ? NotRun : seconds.Value.ToString("0.000", CultureInfo.InvariantCulture);

        internal const string NotRun = "not-run";
    }
}
