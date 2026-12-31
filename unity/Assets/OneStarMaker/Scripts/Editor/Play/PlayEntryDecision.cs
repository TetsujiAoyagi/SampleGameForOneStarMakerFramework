#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Editor.ContentOverlay;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Editor.Play
{
    /// <summary>
    /// 経路。<see cref="BuiltWithOpenScenes"/> は build 済み content の Play に、開いている Scene の Play 前の複製を載せる（混成）。
    /// <see cref="Built"/> は「directory だけ」のまま（Scene が開いていれば従来どおり拒否する）。保存値は名前なので末尾に足す。
    /// <see cref="BuiltWithLocalEdits"/> は混成の経路に、手元の編集の上書きの段（計画 → 認める → 再利用か build）を足したもの。
    /// 拒否の条件と複製は混成の経路と同じで、今ある 3 経路の動きは変えない。
    /// </summary>
    public enum PlayEntryRoute
    {
        Source, Built, [InspectorName("Built + open scenes")] BuiltWithOpenScenes, [InspectorName("Built + local edits")] BuiltWithLocalEdits,
    }

    internal enum PlayEntryAction { PassThrough, Intervene, Reject }

    /// <summary>判定表のどの行で決まったか。record に出す名前で、並びは判定の順序と同じ。</summary>
    internal enum PlayEntryRule
    {
        BatchMode, TestRunnerScene, SnapshotReentry, DirectoryWithReusableScenes, OnePlayLedger, ExplicitSetting, ConflictingState,
        SourceRoute, SnapshotUnsupportedSetting, NoVerifiedCandidate, UnitRevisionCannotCarryScenes, BuiltWithReusableScenes, BuiltRoute,
        SnapshotNothingToCarry, SnapshotUnsupportedScenes, SnapshotRoute, LocalEditsRoute, EntryFailed, SharedBuildDivided,
    }

    [Flags]
    internal enum PlayEntryRecovery { None = 0, EmptyScene = 1, VerifyPlayBuild = 2, SwitchToSource = 4, SwitchToBuilt = 8 }

    /// <summary>
    /// JSON・環境変数・コマンドラインの 1 層のうち、明示設定と数える key（<see cref="PlayEntryDecision.ExplicitSettingKeys"/>: mode を決める
    /// 3 key、単位の起動の 6 key、上書きの 2 key）だけの値（無い key は入らない）。実効 mode は mode の 3 key だけから決める。
    /// </summary>
    internal sealed class PlayEntryConfigLayer
    {
        internal static readonly PlayEntryConfigLayer Empty = new(new Dictionary<string, string>());
        private readonly IReadOnlyDictionary<string, string> _values;

        internal PlayEntryConfigLayer(IReadOnlyDictionary<string, string> values) => _values = values;

        internal bool HasAny => _values.Count != 0;

        internal bool TryGet(string key, out string value)
        {
            if (_values.TryGetValue(key, out var found)) { value = found; return true; }
            value = string.Empty;
            return false;
        }

        /// <summary>
        /// Runtime の provider が作った 1 層の store から、明示設定と数える key（<see cref="PlayEntryDecision.ExplicitSettingKeys"/>）を抜き出す。環境変数の provider は名前の大文字のまま store へ入れるので、
        /// 大文字小文字を区別せずに探す（Runtime の AppConfig も区別しない）。空文字の値も「ある」として残す。
        /// </summary>
        internal static PlayEntryConfigLayer From(IEnumerable<KeyValuePair<string, string>> store)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in store)
                if (PlayEntryDecision.ExplicitSettingKeys.Contains(pair.Key, StringComparer.OrdinalIgnoreCase))
                    values[pair.Key] = pair.Value;
            return new PlayEntryConfigLayer(values);
        }
    }

    /// <summary>検証を通った installed revision と、それで directory Play する時に置く環境変数。</summary>
    internal sealed class PlayEntryCandidate
    {
        internal PlayEntryCandidate(string revision, IReadOnlyList<KeyValuePair<string, string>> placedEnvironment, bool hasMultiple,
            ContentInstallResult? install = null, string source = "")
        { Revision = revision; PlacedEnvironment = placedEnvironment; HasMultiple = hasMultiple; Install = install; Source = source; }

        /// <summary>単位に分けた revision の候補（<see cref="Install"/> は無い。起動は単位の key で bootstrap の組を登録する）。</summary>
        internal static PlayEntryCandidate Units(string revision, IReadOnlyList<KeyValuePair<string, string>> placedEnvironment, bool hasMultiple,
            string indexSha256, string source, IReadOnlyList<string> bootstrapUnits)
            => new(revision, placedEnvironment, hasMultiple)
            {
                Form = ContentRevisionForm.Units, IndexSha256 = indexSha256, Source = source, BootstrapUnits = bootstrapUnits,
            };

        /// <summary>revision の形。単位の候補も重ねる経路（Built + open scenes・Built + local edits）に載る（上書きの段は単位の base で計画する）。</summary>
        internal ContentRevisionForm Form { get; private set; } = ContentRevisionForm.Whole;
        /// <summary>単位の候補の索引の digest（目的 build では空）。</summary>
        internal string IndexSha256 { get; private set; } = "";
        /// <summary>候補を選んだ出所（pin、取得の記録、install 順）。</summary>
        internal string Source { get; private set; } = "";
        /// <summary>単位の候補の bootstrap の組（登録の順）。目的 build では空。</summary>
        internal IReadOnlyList<string> BootstrapUnits { get; private set; } = Array.Empty<string>();

        internal string Revision { get; }
        /// <summary>検証した install の結果。上書きの計画の base になる（経路 Built + local edits だけが使う）。</summary>
        internal ContentInstallResult? Install { get; }
        internal IReadOnlyList<KeyValuePair<string, string>> PlacedEnvironment { get; }
        /// <summary>宣言に一致する installed revision が他にもある（最新を選んだことを Warning で知らせる）。</summary>
        internal bool HasMultiple { get; }
    }

    /// <summary>判定の入力。値だけの snapshot で、Unity Editor の状態はここへ写してから渡す。</summary>
    internal sealed class PlayEntryFacts
    {
        internal bool IsBatchMode { get; set; }
        internal bool IsTestRunnerScene { get; set; }
        internal bool HasOnePlayLedger { get; set; }
        internal bool HasManualLedger { get; set; }
        internal PlayEntryConfigLayer JsonLayer { get; set; } = PlayEntryConfigLayer.Empty;
        internal PlayEntryConfigLayer EnvironmentLayer { get; set; } = PlayEntryConfigLayer.Empty;
        internal PlayEntryConfigLayer CommandLineLayer { get; set; } = PlayEntryConfigLayer.Empty;
        /// <summary>入口がこれから置く値と外の状態の衝突の理由。Variant profile もここへ入る。無ければ null。</summary>
        internal PlayRefusal? ConflictReason { get; set; }
        internal IReadOnlyList<string> ReusableScenes { get; set; } = Array.Empty<string>();
        /// <summary>結果に効く事実として record に出す。拒否の判定は <see cref="ConflictReason"/> が持つ。</summary>
        internal bool HasVariantProfile { get; set; }
        internal bool IsFastMode { get; set; }
        internal string RunPurpose { get; set; } = string.Empty;
        /// <summary>base にする共有ビルドの宣言の名前。空は <see cref="RunPurpose"/> と同じ（Source の経路と手組みの facts）。</summary>
        internal string Supply { get; set; } = string.Empty;
        /// <summary>利用目的と違う名前の共有ビルドを base にする Play か。</summary>
        internal bool IsAliasedSupply => Supply.Length != 0 && !string.Equals(Supply, RunPurpose, StringComparison.Ordinal);
        /// <summary>供給の宣言の名前（空の欄を利用目的の名前で補った値）。</summary>
        internal string SupplyName => Supply.Length == 0 ? RunPurpose : Supply;
        internal PlayEntryRoute Route { get; set; }
        internal IReadOnlyList<KeyValuePair<string, string>> SourceEnvironment { get; set; } = Array.Empty<KeyValuePair<string, string>>();
        internal PlayEntryCandidate? Candidate { get; set; }
        /// <summary>候補が無い理由（宣言違い・検証失敗など）。理由が無いだけの「0 件」は空。</summary>
        internal string CandidateFailure { get; set; } = string.Empty;
        internal bool CandidateAcquisitionRunning { get; set; }
        /// <summary>選択に関わる注意（検証に失敗した新しい revision を飛ばした等）。Play は止めない。</summary>
        internal IReadOnlyList<string> CandidateWarnings { get; set; } = Array.Empty<string>();
        /// <summary>loaded で開いている Scene の名前と path（開いている順）。新規未保存の Scene の path は空。</summary>
        internal IReadOnlyList<(string Name, string Path)> OpenScenes { get; set; } = Array.Empty<(string, string)>();
        /// <summary>Enter Play Mode の設定で Scene reload が無効（Unity が開いている Scene をそのまま Play に使う）。</summary>
        internal bool IsSceneReloadDisabled { get; set; }
        /// <summary><c>EditorSceneManager.playModeStartScene</c> が非 null。</summary>
        internal bool HasPlayModeStartScene { get; set; }
        /// <summary>
        /// 入口が準備した Play snapshot の session が今開いている Scene と一致し、入口の置く <c>editor:playSnapshotExpected</c> が環境にある。
        /// 再入の行（<see cref="PlayEntryRule.SnapshotReentry"/>）だけが見る。
        /// </summary>
        internal bool SnapshotMatchesOpenScenes { get; set; }
        /// <summary>この押下の登録（判定が読むゲームの値: UICommon の path、環境変数の接頭辞）。null は製品の登録。</summary>
        internal PlayEntryHost? Host { get; set; }
        /// <summary>
        /// ゲームが Play 入口を採用していない（明示の未採用）。入口は何もしない（取り消し・record・窓・ledger のどれにも触れない）。
        /// </summary>
        internal bool HostUnadopted { get; set; }
        internal PlayRefusal? PendingHost { get; set; }
        /// <summary>この facts を作った宣言と経路の選択（押下の固定と照合に使う）。test の手組みの facts では null。</summary>
        internal PlayEntrySelection? Selection { get; set; }
        internal string PressId { get; set; } = "";
        internal long PressedUtcTicks { get; set; }
        internal string RetentionStatus { get; set; } = "";
    }

    /// <summary>判定の出力。<see cref="Environment"/> は介入の時だけ値を持つ。</summary>
    internal sealed class PlayEntryPlan
    {
        internal PlayEntryPlan(PlayEntryAction action, PlayEntryRule rule, string reason, string effectiveMode,
            IReadOnlyList<KeyValuePair<string, string>>? environment = null, bool alignFastMode = false,
            PlayEntryRecovery recovery = PlayEntryRecovery.None, IReadOnlyList<string>? warnings = null, string revision = "",
            PlayEntryOverlayResult? overlay = null)
            : this(action, rule, null, reason, effectiveMode, environment, alignFastMode, recovery, warnings, revision, overlay)
        {
            if (action == PlayEntryAction.Reject)
                throw new ArgumentException("A rejection requires a typed refusal.", nameof(action));
        }

        internal PlayEntryPlan(PlayEntryAction action, PlayEntryRule rule, PlayRefusal refusal, string effectiveMode,
            IReadOnlyList<KeyValuePair<string, string>>? environment = null, bool alignFastMode = false,
            PlayEntryRecovery recovery = PlayEntryRecovery.None, IReadOnlyList<string>? warnings = null, string revision = "",
            PlayEntryOverlayResult? overlay = null)
            : this(action, rule, refusal, refusal.Reason, effectiveMode, environment, alignFastMode, recovery, warnings, revision, overlay) { }

        internal PlayEntryPlan(PlayEntryAction action, PlayEntryRule rule, PlayRefusal? refusal, string reason, string effectiveMode,
            IReadOnlyList<KeyValuePair<string, string>>? environment, bool alignFastMode,
            PlayEntryRecovery recovery, IReadOnlyList<string>? warnings, string revision, PlayEntryOverlayResult? overlay)
        {
            Action = action; Rule = rule; Reason = reason; EffectiveMode = effectiveMode;
            Refusal = refusal;
            Environment = environment ?? Array.Empty<KeyValuePair<string, string>>();
            AlignFastMode = alignFastMode; Recovery = recovery; Warnings = warnings ?? Array.Empty<string>(); Revision = revision;
            Overlay = overlay;
        }

        /// <summary>
        /// 上書きの段の結果を足した計画。置く値は判定の値に上書きの key（登録する時だけ）を足したもので、Warning に作り直せない root と
        /// 記録の失敗を足す。判定は上書きの中身を知らず、合わせるのは入口の順序（<see cref="PlayEntryTransaction"/>）だけである。
        /// </summary>
        internal PlayEntryPlan WithOverlay(PlayEntryOverlayResult overlay, PlayEntryHost? host = null)
        {
            if (overlay == null) throw new ArgumentNullException(nameof(overlay));
            return new PlayEntryPlan(Action, Rule, Refusal, Reason, EffectiveMode, Environment.Concat(overlay.EnvironmentFor(host)).ToArray(), AlignFastMode,
                Recovery, Warnings.Concat(PlayEntryOverlay.Warnings(overlay)).ToArray(), Revision, overlay) { Acquisition = Acquisition };
        }

        /// <summary>
        /// Play を待たせた取得の欄を足した計画。<paramref name="reasonLine"/> は理由の後に 1 文として足し、<paramref name="warning"/> は
        /// Warning に足す。rule・回復の値・置く値は変えない。
        /// </summary>
        internal PlayEntryPlan WithAcquisition(PlayEntryRecord.Acquisition acquisition, string? reasonLine = null, string? warning = null)
        {
            var reason = reasonLine == null ? Reason : Reason + " " + reasonLine;
            return new PlayEntryPlan(Action, Rule, Refusal?.WithReason(reason, reasonLine ?? ""), reason, EffectiveMode, Environment,
                AlignFastMode, Recovery, warning == null ? Warnings : Warnings.Append(warning).ToArray(), Revision, Overlay)
                { Acquisition = acquisition };
        }

        /// <summary>Play を待たせた取得の欄（取得を伴わない計画は null）。record の取得の欄になる。</summary>
        internal PlayEntryRecord.Acquisition? Acquisition { get; private set; }

        internal PlayEntryAction Action { get; }
        internal PlayEntryRule Rule { get; }
        internal string Reason { get; }
        internal PlayRefusal? Refusal { get; }
        /// <summary>この Play の実効 mode（addressables / directory / 値そのまま / 空）。</summary>
        internal string EffectiveMode { get; }
        internal IReadOnlyList<KeyValuePair<string, string>> Environment { get; }
        internal bool AlignFastMode { get; }
        internal PlayEntryRecovery Recovery { get; }
        internal IReadOnlyList<string> Warnings { get; }
        internal string Revision { get; }
        /// <summary>上書きの段の結果（経路 Built + local edits で段を通った時だけ）。</summary>
        internal PlayEntryOverlayResult? Overlay { get; }
    }

    /// <summary>
    /// Play ボタンの Play を素通りさせるか、介入するか、止めるかの判定表。上から最初に当たった行で決まる。
    /// <para>
    /// directory と再利用しうる Scene の検査（行 2）を一回の ledger の素通り（行 3）より先に見るのは、検査の保証を各経路の実装に頼らないため。
    /// 明示設定（行 4）に競合の検査（行 5）を掛けないのは、行 5 が「入口がこれから置く値との衝突」を見るもので、行 4 は何も置かないから。
    /// 拒否すると利用者の明示操作で Play できなくなる。
    /// </para>
    /// </summary>
    internal static class PlayEntryDecision
    {
        internal const string RuntimeModeKey = PurposeLaunchSettings.RuntimeModeKey;
        internal const string InstalledRevisionPathKey = LaunchKeys.InstalledRevisionPath;
        internal const string ManifestSha256Key = LaunchKeys.ManifestSha256;
        internal const string Addressables = "addressables";
        internal const string Directory = "directory";
        internal const string TestRunnerScenePrefix = "InitTestScene";
        /// <summary>
        /// 実効 mode を決める 3 key と、単位に分けた revision の起動の 6 key。単位の key は利用者がどこかの層に置けば明示設定で、入口は介入しない
        /// （起動が単位の設定として読むか、起動の失敗にする）。実効 mode は今のまま 3 key だけから決める。
        /// </summary>
        internal static readonly IReadOnlyList<string> ModeKeys =
            new[] { RuntimeModeKey, InstalledRevisionPathKey, ManifestSha256Key }.Concat(ContentDeliveryPlayBridge.UnitConfigKeys).ToArray();
        /// <summary>
        /// 明示設定と数える key。上書きの key は利用者の層にあれば明示設定として扱い、入口は介入しない（起動が照合つきで登録するか
        /// 起動の失敗にする）。数えないと、入口が自分の値を置き、利用者の意図しない上書きが起動で重なる。
        /// </summary>
        internal static readonly IReadOnlyList<string> ExplicitSettingKeys =
            ModeKeys.Concat(new[] { ContentOverlayPlayConfig.OverlayPathKey, ContentOverlayPlayConfig.OverlayIdentityKey }).ToArray();

        internal const string ExistingBuildWarning =
            "The Addressables Play Mode Script is not 'Use Asset Database', so this Play may read an existing build.";

        internal static PlayEntryPlan Decide(PlayEntryFacts facts)
        {
            if (facts == null) throw new ArgumentNullException(nameof(facts));
            var mode = EffectiveMode(facts);

            if (facts.IsBatchMode)
                return new PlayEntryPlan(PlayEntryAction.PassThrough, PlayEntryRule.BatchMode, "Batch mode.", mode);
            if (facts.IsTestRunnerScene)
                return new PlayEntryPlan(PlayEntryAction.PassThrough, PlayEntryRule.TestRunnerScene,
                    "The open '" + TestRunnerScenePrefix + "' scene has the Unity PlayMode Test Runner controller.", mode);

            // 混成の経路の再 Play は、入口が ledger を置いた後、元の Scene を開いたまま 2 回目の ExitingEditMode に入る。入口が準備した
            // session と 1 回の ledger が揃った再入だけを通し、明示の directory・手動の ledger・他の launcher の ledger は次の行で従来どおり拒否する。
            // 通すのは入口自身の EnterPlaymode の中だけで、それ以外で当たった時は PlayEntryTransaction が取り消す。
            if (mode == Directory && facts.ReusableScenes.Count != 0 && facts.HasOnePlayLedger && !facts.HasManualLedger
                && facts.SnapshotMatchesOpenScenes)
                return new PlayEntryPlan(PlayEntryAction.PassThrough, PlayEntryRule.SnapshotReentry,
                    "The play snapshot prepared by this entry matches the open scenes.", mode);

            if (mode == Directory && facts.ReusableScenes.Count != 0)
                return new PlayEntryPlan(PlayEntryAction.Reject, PlayEntryRule.DirectoryWithReusableScenes,
                    PlayRefusal.Create(PlayRefusalCode.ScenesWouldBeReused, OpenScenesMessage(facts)), mode, recovery: PlayEntryRecovery.EmptyScene);

            if (facts.HasOnePlayLedger)
                return new PlayEntryPlan(PlayEntryAction.PassThrough, PlayEntryRule.OnePlayLedger,
                    "Settings for one Play are already in place.", mode);

            if (HasExplicitSetting(facts))
            {
                var warnings = mode == Addressables && !facts.IsFastMode ? new[] { ExistingBuildWarning } : null;
                return new PlayEntryPlan(PlayEntryAction.PassThrough, PlayEntryRule.ExplicitSetting,
                    "An explicit content setting is present, so nothing is written.", mode, warnings: warnings);
            }

            if (facts.ConflictReason != null)
                return new PlayEntryPlan(PlayEntryAction.Reject, PlayEntryRule.ConflictingState, facts.ConflictReason, mode);

            if (facts.Route == PlayEntryRoute.Source)
                return new PlayEntryPlan(PlayEntryAction.Intervene, PlayEntryRule.SourceRoute,
                    "No explicit setting; source Play with the selected purpose.", Addressables,
                    facts.SourceEnvironment, alignFastMode: !facts.IsFastMode);

            if (IsSnapshotRoute(facts.Route))
            {
                var unsupported = SnapshotUnsupportedSetting(facts);
                if (unsupported != null)
                    return new PlayEntryPlan(PlayEntryAction.Reject, PlayEntryRule.SnapshotUnsupportedSetting, unsupported, Directory);
            }

            // 経路 Built と混成。候補が無くても Source へ黙って切り替えない（利用者の選んだ経路を入口が変えない）。
            // 別名の共有ビルドを使う時は検証 Play の build を案内しない。作るのは利用目的の名前の revision で、次の押下も同じ共有ビルドを探すので使われない。
            if (facts.Candidate == null)
                return new PlayEntryPlan(PlayEntryAction.Reject, PlayEntryRule.NoVerifiedCandidate,
                    PlayRefusal.Create(facts.CandidateAcquisitionRunning ? PlayRefusalCode.AcquisitionRunning
                            : facts.IsAliasedSupply ? PlayRefusalCode.SharedBuildNotInstalled : PlayRefusalCode.NoCompatibleCandidate,
                        "No verified installed content for '" + facts.RunPurpose + "'" +
                        (facts.IsAliasedSupply ? " (shared build '" + facts.Supply + "')." : ".") +
                        (facts.CandidateFailure.Length == 0 ? "" : " " + facts.CandidateFailure) + SharedBuildsHint(facts), facts.CandidateFailure),
                    Directory, recovery: facts.IsAliasedSupply ? PlayEntryRecovery.SwitchToSource : PlayEntryRecovery.VerifyPlayBuild | PlayEntryRecovery.SwitchToSource);

            // 別名の供給が単位に分けた revision の時は base に使わない。候補なしにすると、入口が無駄な取得を始め、直らない回復を案内する。
            if (facts.IsAliasedSupply && facts.Candidate.Form == ContentRevisionForm.Units)
                return new PlayEntryPlan(PlayEntryAction.Reject, PlayEntryRule.SharedBuildDivided,
                    PlayRefusal.DividedSharedBuild(facts.RunPurpose, facts.Supply, facts.Candidate.Revision), Directory,
                    recovery: PlayEntryRecovery.SwitchToSource, revision: facts.Candidate.Revision);

            // 単位の候補も重ねる経路に載せる（rule UnitRevisionCannotCarryScenes は record に残った古い値を読むために enum に残し、出さない）。
            // 置く値は単位の候補の値に複製の key を足した物で、経路 Built + local edits の上書きの key は上書きの段の結果が足す。

            if (IsSnapshotRoute(facts.Route))
                return DecideSnapshot(facts);

            if (facts.ReusableScenes.Count != 0)
                return new PlayEntryPlan(PlayEntryAction.Reject, PlayEntryRule.BuiltWithReusableScenes,
                    PlayRefusal.Create(PlayRefusalCode.ScenesWouldBeReused, OpenScenesMessage(facts)), Directory,
                    recovery: PlayEntryRecovery.EmptyScene, revision: facts.Candidate.Revision);

            var builtWarnings = new List<string>(facts.CandidateWarnings);
            if (facts.Candidate.HasMultiple)
                builtWarnings.Add("Several verified revisions exist for '" + facts.RunPurpose + "'; using the latest: " + facts.Candidate.Revision);
            return new PlayEntryPlan(PlayEntryAction.Intervene, PlayEntryRule.BuiltRoute,
                "Built route with a verified installed revision.", Directory,
                facts.Candidate.PlacedEnvironment, warnings: builtWarnings, revision: facts.Candidate.Revision);
        }

        // 別名の共有ビルドは Built + local edits だけが使う。他の経路で同名の共有ビルドが無い利用者に、その経路を知らせる。
        private static string SharedBuildsHint(PlayEntryFacts facts) =>
            facts.Route != PlayEntryRoute.BuiltWithLocalEdits && facts.Host is { SharedBuilds: { Count: > 0 } shared }
            && !shared.Contains(facts.RunPurpose, StringComparer.Ordinal)
                ? " Built + local edits can use a shared build that covers it (" + string.Join(", ", shared) + ")." : "";

        /// <summary>
        /// 混成の経路で候補がある時の残りの行。開いている Scene を複製して載せ、初回 Scene を置かない directory の値で Play する
        /// （置くと開いている Scene と初回 Scene の両方が load される）。
        /// </summary>
        private static PlayEntryPlan DecideSnapshot(PlayEntryFacts facts)
        {
            var candidate = facts.Candidate!;
            var open = facts.OpenScenes;
            if (open.Count == 0 || open.Count == 1 && open[0].Path.Length == 0)
                return new PlayEntryPlan(PlayEntryAction.Reject, PlayEntryRule.SnapshotNothingToCarry,
                    PlayRefusal.NothingToCarry(), Directory,
                    recovery: PlayEntryRecovery.SwitchToBuilt, revision: candidate.Revision);
            var problems = OpenSceneProblems(open, (facts.Host ?? PlayHostAccess.Default.Read().Require()).UiCommonPath);
            if (problems != null)
                return new PlayEntryPlan(PlayEntryAction.Reject, PlayEntryRule.SnapshotUnsupportedScenes, problems, Directory,
                    revision: candidate.Revision);

            var warnings = new List<string>(facts.CandidateWarnings);
            if (candidate.HasMultiple)
                warnings.Add("Several verified revisions exist for '" + facts.SupplyName + "'; using the latest: " + candidate.Revision);
            // 新しい経路は、通った時だけ rule が変わる。置く値は混成の経路と同じで、上書きの key は入口の上書きの段の結果が足す。
            var localEdits = facts.Route == PlayEntryRoute.BuiltWithLocalEdits;
            return new PlayEntryPlan(PlayEntryAction.Intervene, localEdits ? PlayEntryRule.LocalEditsRoute : PlayEntryRule.SnapshotRoute,
                (localEdits ? "Built route with a verified installed revision, an overlay of your local edits, and copies of the open scenes: "
                    : "Built route with a verified installed revision and copies of the open scenes: ") +
                string.Join(", ", open.Select(x => x.Name)) + ".", Directory,
                PurposeLaunchSettings.SnapshotPlay(candidate.PlacedEnvironment, facts.Host), warnings: warnings, revision: candidate.Revision);
        }

        /// <summary>開いている Scene を複製して載せる経路（混成と Built + local edits）。拒否の条件と順は同じ。</summary>
        internal static bool IsSnapshotRoute(PlayEntryRoute route) =>
            route == PlayEntryRoute.BuiltWithOpenScenes || route == PlayEntryRoute.BuiltWithLocalEdits;

        /// <summary>開いている Scene の複製を準備する rule。</summary>
        internal static bool IsSnapshotRule(PlayEntryRule rule) => rule == PlayEntryRule.SnapshotRoute || rule == PlayEntryRule.LocalEditsRoute;

        /// <summary>混成の経路が扱えない Editor の設定。複製を作る前に分かるものだけ。</summary>
        private static PlayRefusal? SnapshotUnsupportedSetting(PlayEntryFacts facts)
        {
            if (facts.IsSceneReloadDisabled)
                return PlayRefusal.SceneReloadRequired();
            if (facts.HasPlayModeStartScene)
                return PlayRefusal.ExistingStartScene();
            return null;
        }

        /// <summary>
        /// 複製できない開いている Scene（新規未保存、UICommon、同名 2 つ）。無ければ null。UICommon は名前（規約）と、登録の UICommon の
        /// Scene の path（<paramref name="uiCommonPath"/>）で見る。
        /// </summary>
        internal static PlayRefusal? OpenSceneProblems(IReadOnlyList<(string Name, string Path)> openScenes, string uiCommonPath)
        {
            var unsaved = openScenes.Where(x => x.Path.Length == 0).Select(x => x.Name.Length == 0 ? "(untitled)" : x.Name).ToArray();
            if (unsaved.Length != 0)
                return PlayRefusal.UnsavedScenes(string.Join(", ", unsaved));
            var uiCommon = openScenes.Where(x => string.Equals(x.Name, "UICommon", StringComparison.Ordinal)
                                                 || string.Equals(x.Path, uiCommonPath, StringComparison.Ordinal)).ToArray();
            if (uiCommon.Length != 0)
                return PlayRefusal.UiCommonOpen(string.Join(", ", uiCommon.Select(x => x.Path)));
            var duplicate = openScenes.GroupBy(x => x.Name, StringComparer.Ordinal).FirstOrDefault(x => x.Count() > 1);
            if (duplicate != null)
                return PlayRefusal.DuplicateScenes(duplicate.Key, string.Join(", ", duplicate.Select(x => x.Path)));
            return null;
        }

        /// <summary>
        /// 再入の行に、入口自身の EnterPlaymode の外で当たった（前の Play の session の残り）。別の Play の許可にしないため取り消す計画。
        /// </summary>
        internal static PlayEntryPlan StaleSnapshot(PlayEntryPlan reentry) =>
            new(PlayEntryAction.Reject, PlayEntryRule.SnapshotReentry,
                PlayRefusal.StaleSnapshot(), reentry.EffectiveMode);

        // ─── 取得の待ちの計画（PlayEntryTransaction が取得の待ちの段で使う。rule と回復の値はここで決め、判定表の行は変えない） ───

        /// <summary>待ちの始まりの 1 行に入れる、待ちをやめる 2 つの場所（test が照合する）。</summary>
        internal const string AcquisitionStopNotice =
            "To stop, use Cancel in the Play Entry window's acquisition section (if another installed base exists, Play starts with it) " +
            "or 'Stop waiting for Play' (stops this Play; the acquisition continues).";

        /// <summary>取得の欄の 1 文（きっかけ、番号、始まり方、終わっていれば状態・理由・revision）。</summary>
        internal static string DescribeAcquisition(PlayEntryRecord.Acquisition acquisition) =>
            "Content acquisition #" + acquisition.operation + " (" + acquisition.trigger + ", " + acquisition.startKind + ")" +
            (acquisition.state.Length == 0 ? " is running." :
                " ended " + acquisition.state + (acquisition.reason.Length == 0 ? "" : ": " + acquisition.reason) +
                (acquisition.revision.Length == 0 ? "" : " (revision " + acquisition.revision + ")") + ".");

        /// <summary>
        /// 候補が無い Play を待たせて、取得の終わりを待つ計画（record は <see cref="PlayEntryRecordState.Acquiring"/>）。rule と回復の値は候補なしの
        /// まま、理由は待ちの文だけにする: 候補の段の拒否の文（取得が走っている間の「終わってからもう一度 Play を押す」など）は、入口が
        /// 待つ時には当たらず、利用者に押し直しを促す誤った案内になるので継がない。
        /// </summary>
        internal static PlayEntryPlan WaitingForAcquisition(PlayEntryPlan noCandidate, PlayEntryRecord.Acquisition acquisition) =>
            new PlayEntryPlan(PlayEntryAction.Reject, noCandidate.Rule, null,
                "No verified installed content yet; Play waits for content acquisition #" + acquisition.operation + " (" + acquisition.trigger + ", " +
                acquisition.startKind + "). " + AcquisitionStopNotice, noCandidate.EffectiveMode, null, false, noCandidate.Recovery,
                noCandidate.Warnings, "", null).WithAcquisition(acquisition);

        /// <summary>取得の開始が恒久に拒まれた（設定が読めない等）。rule と回復の値は候補なしのまま。理由が空なら候補なしの計画そのもの。
        /// 検証 Play の build で直らない候補なし（別名の共有ビルド）では、次の操作の文もその build を挙げない物にする。</summary>
        internal static PlayEntryPlan AcquisitionRefused(PlayEntryPlan noCandidate, PlayRefusal refusal) =>
            new PlayEntryPlan(noCandidate.Action, noCandidate.Rule, PlayRefusal.Create(
                noCandidate.Recovery.HasFlag(PlayEntryRecovery.VerifyPlayBuild) ? PlayRefusalCode.AcquisitionRefused : PlayRefusalCode.SharedBuildNotInstalled,
                noCandidate.Reason + " Content acquisition could not start: " + refusal.Reason, refusal.Reason),
                noCandidate.EffectiveMode, recovery: noCandidate.Recovery, warnings: noCandidate.Warnings)
                .WithAcquisition(new PlayEntryRecord.Acquisition
                {
                    trigger = ContentAcquireTriggers.PlayEntry, startKind = nameof(ContentAcquireStartKind.Refused), reason = refusal.Reason,
                    refusalCode = refusal.Code.ToString(), nextAction = refusal.NextAction,
                });

        /// <summary>
        /// 待ちの間に Play・移行に入った、compile・import 中、または再判定が候補なしより前の行に当たった（D-3 の ①②）。入口は判定の外で
        /// Play を許さない。<paramref name="redecided"/> があれば、その rule と理由を 1 文足す。
        /// </summary>
        internal static PlayEntryPlan AcquisitionStateChanged(PlayEntryRecord.Acquisition acquisition, PlayEntryPlan? redecided = null) =>
            new PlayEntryPlan(PlayEntryAction.Reject, PlayEntryRule.NoVerifiedCandidate,
                PlayRefusal.Create(PlayRefusalCode.EditorStateChangedWhileWaiting,
                    "The Editor state changed while Play waited for content acquisition; press Play again. " + DescribeAcquisition(acquisition) +
                    (redecided == null ? "" : " Re-check: " + redecided.Rule + ": " + redecided.Reason)), Directory).WithAcquisition(acquisition);

        /// <summary>待っていた取得の入力と今の設定が合流にならない（待ちの間に設定を変えた。D-3 の ⑤）。</summary>
        internal static PlayEntryPlan AcquisitionSettingsChanged(PlayEntryRecord.Acquisition acquisition, string detail) =>
            new PlayEntryPlan(PlayEntryAction.Reject, PlayEntryRule.NoVerifiedCandidate,
                PlayRefusal.Create(PlayRefusalCode.ContentSettingsChangedWhileWaiting,
                    "The content settings changed while Play waited for content acquisition; press Play again. " + DescribeAcquisition(acquisition) +
                    (detail.Length == 0 ? "" : " " + detail), detail), Directory).WithAcquisition(acquisition);

        /// <summary>取得の後も止まる再判定の計画に、取得の結果を 1 文足す（D-3 の ⑥⑦。rule・理由・回復の値はそのまま）。</summary>
        internal static PlayEntryPlan WithAcquisitionResult(PlayEntryPlan redecided, PlayEntryRecord.Acquisition acquisition) =>
            redecided.WithAcquisition(acquisition, DescribeAcquisition(acquisition));

        /// <summary>待っている id が走っていないのに結果が見えない（押し出された、process をまたいだ）。Play に進まない。</summary>
        internal static PlayEntryPlan AcquisitionOutcomeUnavailable(PlayEntryRecord.Acquisition acquisition) =>
            new PlayEntryPlan(PlayEntryAction.Reject, PlayEntryRule.NoVerifiedCandidate,
                PlayRefusal.Create(PlayRefusalCode.AcquisitionOutcomeUnavailable,
                    "The result of content acquisition #" + acquisition.operation + " (" + acquisition.operationId + ") is not available; press Play again."),
                Directory).WithAcquisition(acquisition);

        /// <summary>利用者が「Stop waiting for Play」を押した。取得は取り消していない。</summary>
        internal static PlayEntryPlan AcquisitionWaitAbandoned(PlayEntryRecord.Acquisition acquisition) =>
            new PlayEntryPlan(PlayEntryAction.Reject, PlayEntryRule.NoVerifiedCandidate,
                PlayRefusal.Create(PlayRefusalCode.WaitAbandoned,
                    "You stopped waiting for Play; content acquisition #" + acquisition.operation + " was not canceled and continues."), Directory)
                .WithAcquisition(acquisition);

        /// <summary>取り消された取得の後に、別の install 済みの base で Play する時の Warning。</summary>
        internal static string AcquisitionCanceledWarning(PlayEntryRecord.Acquisition acquisition, string revision) =>
            "Content acquisition #" + acquisition.operation + " was canceled; playing the installed " + revision + ".";

        /// <summary>
        /// Editor の起動と domain reload の後に、取得の待ちのまま残った record を閉じる計画（閉じなければ null）。待っていた id の結果が
        /// 残っていれば、結果を取得の欄に写してから閉じる（取得が成功したのに record から結果が消える読みを防ぐ）。
        /// </summary>
        internal static PlayEntryPlan? CloseInterruptedWait(string recordState, PlayEntryRecord.Acquisition? acquisition, ContentAcquireOutcome? outcome)
        {
            if (!string.Equals(recordState, nameof(PlayEntryRecordState.Acquiring), StringComparison.Ordinal)) return null;
            var waited = acquisition ?? new PlayEntryRecord.Acquisition();
            if (outcome != null && waited.operationId.Length != 0 && string.Equals(outcome.operationId, waited.operationId, StringComparison.Ordinal))
                waited = waited.WithOutcome(outcome);
            return new PlayEntryPlan(PlayEntryAction.Reject, PlayEntryRule.NoVerifiedCandidate,
                PlayRefusal.Create(PlayRefusalCode.ReloadInterruptedWait,
                    "A script reload interrupted Play's wait for content acquisition; press Play again. " + DescribeAcquisition(waited)), Directory)
                .WithAcquisition(waited);
        }

        /// <summary>facts の採取や適用に失敗した時の計画。何が起きるか分からない Play を始めない。</summary>
        internal static PlayEntryPlan EntryFailed(PlayRefusal refusal) =>
            new(PlayEntryAction.Reject, PlayEntryRule.EntryFailed, refusal, string.Empty);

        /// <summary>押下が入口の判定の前に script の reload で途切れた時の理由（record と実機の照合の照合先）。</summary>
        internal const string PressInterruptedByReloadReason =
            "A script reload interrupted this Play before the Play entry decided it; press Play again.";

        /// <summary>
        /// script の reload の直前に、取り消した押下の判定を待っていた（相 WaitingForTick）時だけ計画を返す。この押下はまだ判定表を
        /// 通っていない（取り消すかの仮の判定だけ）ので、判定表の行（NoVerifiedCandidate など）を書かず、既存の「入口が読み・適用を
        /// 終えられなかった」の行で止める。回復は reload の後にもう一度押すことで、既存の回復の値のどれも当たらないので無し。
        /// 他の相は null: 取得の待ち（Acquiring）は reload の後の初期化（<see cref="CloseInterruptedWait"/>）が閉じ、Idle は押下が無く、
        /// Entering は同期の呼び出しの中だけの相で reload の callback と重ならない。
        /// </summary>
        internal static PlayEntryPlan? PressInterruptedByReload(bool waitingForTick) =>
            waitingForTick ? EntryFailed(PlayRefusal.Create(PlayRefusalCode.ReloadInterruptedPlay, PressInterruptedByReloadReason)) : null;

        /// <summary>
        /// 3 層を Runtime の優先順位（コマンドライン → 環境変数 → JSON）で重ねた実効 mode。mode が無く pair が揃っていれば
        /// Runtime と同じく暗黙の directory。pair が片方だけなら Runtime が起動で拒否するので directory とは数えない。
        /// </summary>
        internal static string EffectiveMode(PlayEntryFacts facts)
        {
            if (TryEffective(facts, RuntimeModeKey, out var mode)) return mode;
            TryEffective(facts, InstalledRevisionPathKey, out var path);
            TryEffective(facts, ManifestSha256Key, out var digest);
            return path.Length != 0 && digest.Length != 0 ? Directory : string.Empty;
        }

        // 空文字の値も「ある」（Runtime の ContainsKey が真）。手動の ledger は値が環境変数の層に見えるが、値の有無に依らず利用者の明示操作として扱う。
        private static bool HasExplicitSetting(PlayEntryFacts facts) =>
            facts.HasManualLedger || facts.JsonLayer.HasAny || facts.EnvironmentLayer.HasAny || facts.CommandLineLayer.HasAny;

        private static bool TryEffective(PlayEntryFacts facts, string key, out string value) =>
            facts.CommandLineLayer.TryGet(key, out value)
            || facts.EnvironmentLayer.TryGet(key, out value)
            || facts.JsonLayer.TryGet(key, out value);

        private static string OpenScenesMessage(PlayEntryFacts facts) =>
            "Open scenes that startup would reuse instead of the content directory: " + string.Join(", ", facts.ReusableScenes);
    }
}
