#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Editor.ContentOverlay;
using UnityEditor;
using UnityEngine;

namespace OneStarMaker.Editor.Play
{
    /// <summary>
    /// 保存値は名前なので末尾に足す。<see cref="Acquiring"/> は Play を待たせて取得の終わりを待っている間。<see cref="NotEntered"/> は
    /// Play に入る計画を書いたが、Play に入った観測（EnteredPlayMode か起動の行）が無いまま観測を閉じた押下。
    /// </summary>
    internal enum PlayEntryRecordState { Planned, EnteredPlay, Blocked, StartupFailed, Acquiring, NotEntered }

    /// <summary>
    /// 直近の Play の policy（Play の前に決めた規則と計画）と record（その Play で起きた事実）。別の型にして混ぜない。
    /// record には観測した事実だけを書き、Runtime を変えずに観測できない項目は <c>unknown</c> と出す（推測で埋めない）。
    /// <para>
    /// SessionState に置くので Play と domain reload を跨いで残り、Editor process と共に消える。Console の 1 行と観測 UI はどちらもこの値から作る。
    /// </para>
    /// </summary>
    internal static class PlayEntryRecord
    {
        internal const string SessionKey = "OSM.PlayEntry.Record.v1";
        internal const string ActiveAdmissionKey = "OSM.PlayEntry.ActiveAdmission.v1";

        internal static string ActiveAdmissionId => SessionState.GetString(ActiveAdmissionKey, "");

        internal static void ClearActiveAdmission() => SessionState.EraseString(ActiveAdmissionKey);
        internal const string Unknown = "unknown";
        internal const string SealedLogMarker = OneStarMaker.Runtime.AbstractApplicationInitializer.SealedLogMarker;
        /// <summary>EnteredPlayMode からこの秒数の間の Error / Exception を起動の失敗として数える。後のゲーム中の Error と区別する境界。</summary>
        internal const double StartupObservationSeconds = 15;
        internal const string LogPrefix = "[PlayEntry] ";
        /// <summary>起動の取り込みの段の成功の log（正本は Runtime の EditorPlaySnapshotIntake.LogPrefix。Editor の一時の転送を通して読む）。</summary>
        internal const string IntakeLogMarker = OneStarMaker.Runtime.EditorPlaySnapshotIntake.LogPrefix;
        /// <summary>起動が上書きつきの登録に成功した 1 行の先頭（Framework の Editor の公開定数）。</summary>
        internal const string OverlayRegisteredLogMarker = ContentOverlayPlayConfig.RegisteredLogMarker;
        /// <summary>
        /// 起動が content の登録を終えた後に出す要求時解決の 1 行の先頭（正本は Runtime の initializer の定数。Editor の一時の転送を通して読む）。
        /// 上書きつきの登録の行は登録の直後に出るので、この行までに来なければ「登録の行が無い」と読む。
        /// </summary>
        internal const string ContentResolutionLogMarker = OneStarMaker.Runtime.AbstractApplicationInitializer.ContentResolutionLogPrefix;
        internal const string OriginSnapshot = "snapshot";
        /// <summary>
        /// 起動の後に、宣言の Scene と同名の Scene が複製以外の path から読まれた。どの供給元からかは言わない（由来の正本は Runtime の
        /// 要求時解決の record）。
        /// </summary>
        internal const string OriginSnapshotThenOther = "snapshot->other";
        /// <summary>解放の担当。Scene の unload は SceneDirector（map に無い Scene は Play の終了）、複製の file は Play 入口。</summary>
        internal const string ReleaseOwners = "scenes: SceneDirector (unmapped scenes: end of Play); copy files: Play entry";

        internal static event Action? Changed;

        [Serializable]
        internal sealed class Policy
        {
            public string runPurpose = "";
            /// <summary>base にした共有ビルドの宣言の名前。空は、供給の無い経路か、この欄の無い古い形の record（<see cref="runPurpose"/> と読む）。</summary>
            public string supply = "";
            public string route = "";
            public string action = "";
            public string rule = "";
            public string reason = "";
            public string[] placedKeys = Array.Empty<string>();
            public string[] warnings = Array.Empty<string>();
            public string[] recoveries = Array.Empty<string>();
            public bool alignFastMode;
            /// <summary>Play の前に固定した snapshot の宣言（混成の経路だけ）。</summary>
            public SnapshotScene[] snapshot = Array.Empty<SnapshotScene>();
            /// <summary>上書きの段の結果（経路 Built + local edits で段を通った Play だけ。それ以外は <see cref="OverlayPolicy.state"/> が空）。</summary>
            public OverlayPolicy overlay = new();
        }

        /// <summary>
        /// 上書きの段の計画と所要。所要は秒の文字列で、行わなかった段は <c>not-run</c>（0 と区別する）。作り直せない root は今回の計画の集合。
        /// </summary>
        [Serializable]
        internal sealed class OverlayPolicy
        {
            public string state = "";
            public int overlayRoots;
            public UnbuildableRoot[] unbuildable = Array.Empty<UnbuildableRoot>();
            public string prepareSeconds = "";
            public string planSeconds = "";
            public string reuseCheckSeconds = "";
            public string buildSeconds = "";
            /// <summary>登録する上書きの identity と path（Reused・Built の時だけ）。</summary>
            public string identity = "";
            public string contentPath = "";
            /// <summary>build は成功したが再利用の記録を書けなかった理由。</summary>
            public string reuseRecordFailure = "";
        }

        [Serializable]
        internal sealed class UnbuildableRoot
        {
            public string logicalKey = "";
            public string kind = "";
            public string representation = "";
            public string reason = "";
            /// <summary>Play で何が起きるかの組（LoadsFromBase / FailsOnRequest / Undetermined）。</summary>
            public string group = "";
        }

        [Serializable]
        internal sealed class SnapshotScene
        {
            public string identity = "";
            public string sourcePath = "";
            public bool dirty;
            public string sha256 = "";
            public bool active;
        }

        [Serializable]
        internal sealed class SceneOrigin
        {
            public string identity = "";
            public string origin = "";
            /// <summary>最後に load された path（由来が変わった時は directory の Scene の path）。</summary>
            public string path = "";
        }

        /// <summary>
        /// Play を待たせた取得の欄（取得を伴わない Play は空）。待った操作のきっかけ・番号・id・始まり方と、終わっていればその結果
        /// （状態、理由、対象、取得元、digest の出所、Play が使う revision）。
        /// </summary>
        [Serializable]
        internal sealed class Acquisition
        {
            public string trigger = "";
            public int operation;
            public string operationId = "";
            /// <summary>入口の開始の結果（<see cref="ContentAcquireStartKind"/> の名前）。</summary>
            public string startKind = "";
            public string refusalCode = "";
            public string nextAction = "";
            /// <summary>取得の結果の状態（まだ終わっていなければ空）。</summary>
            public string state = "";
            public string reason = "";
            public string revision = "";
            public string manifestSha256 = "";
            public string targetOrigin = "";
            public string bytesOrigin = "";
            public string digestAuthority = "";
            public string playRevision = "";
            public ContentAcquireOutcome.Attempt[] attempts = Array.Empty<ContentAcquireOutcome.Attempt>();

            internal bool IsEmpty => operationId.Length == 0 && trigger.Length == 0;

            /// <summary>終わった操作の結果を写した複製。</summary>
            internal Acquisition WithOutcome(ContentAcquireOutcome outcome) => new()
            {
                trigger = outcome.trigger.Length != 0 ? outcome.trigger : trigger, operation = outcome.operation, operationId = outcome.operationId,
                startKind = startKind, state = outcome.state, reason = outcome.reason, revision = outcome.revision,
                refusalCode = outcome.refusalCode, nextAction = outcome.nextAction,
                manifestSha256 = outcome.manifestSha256, targetOrigin = outcome.targetOrigin, bytesOrigin = outcome.bytesOrigin,
                digestAuthority = outcome.digestAuthority, playRevision = outcome.playRevision, attempts = outcome.attempts,
            };
        }

        [Serializable]
        internal sealed class Wired
        {
            public string state = "";
            public string reason = "";
            public string provider = "";
            public string contentSet = "";
            public string revision = "";
            public string manifestSha256 = "";
            public string overlayProvider = "";
        }

        [Serializable]
        internal sealed class Record
        {
            public string pressId = "";
            public long pressedUtcTicks;
            public string selectionOrigin = "";
            public string admissionId = "";
            public string refusalCode = "";
            public string nextAction = "";
            public string refusalTier = "";
            public bool recoveryTaken;
            public string retentionStatus = "";
            public Wired wired = new();
            public string state = "";
            public string effectiveMode = "";
            public string revision = "";
            /// <summary>選んだ候補の形（<c>Whole</c> か <c>Units</c>。候補が無ければ空）。</summary>
            public string contentForm = "";
            /// <summary>単位の候補の索引の digest・出所（<c>pin</c> か <c>record</c>）・bootstrap の組。目的 build では空。</summary>
            public string indexSha256 = "";
            public string candidateSource = "";
            public string[] bootstrapUnits = Array.Empty<string>();
            /// <summary>
            /// 選んだ候補の digest（単位なら索引の digest、目的 build なら install の manifest の digest）。起動の根の照合に使う。
            /// 候補が無い・この欄の無い古い形の record では空で、起動の根を書かない。
            /// </summary>
            public string candidateDigest = "";
            /// <summary>
            /// 単位の base に上書きを重ねた Play で置いた、上書きの層より前に登録する単位の key（<c>content:unitOverlayBaseUnits</c>）の値。
            /// 目的 build と上書きの無い Play では空。
            /// </summary>
            public string overlayBaseUnits = "";
            public bool variantProfileActive;
            // Runtime の log だけでは initializer の成功を判定できない。
            public string initializer = Unknown;
            public int errorCount;
            public int exceptionCount;
            public string firstFailure = "";
            public string sealedLog = "";
            public double enteredPlayTime;
            public bool observing;
            /// <summary>
            /// EnteredPlayMode の前に起動の行（取り込み・登録・要求時解決・sealed）を観測した。起動の行は Play mode の Runtime だけが出すので、
            /// Play に入った観測として数える（登録の行は EnteredPlayMode より前に出うる）。
            /// </summary>
            public bool sawStartupLine;
            /// <summary>起動の取り込みの段が log に出した Scene 名（宣言とは別の欄）。</summary>
            public string[] intake = Array.Empty<string>();
            /// <summary>Scene ごとの由来。取り込みで snapshot、起動の後に同名が複製以外の path から読まれたら snapshot->other。</summary>
            public SceneOrigin[] origins = Array.Empty<SceneOrigin>();
            /// <summary>Play の後に複製の file が残っていないか（yes / no）。snapshot の無い Play と、まだ Play 中の時は空。</summary>
            public string copiesRemoved = "";
            /// <summary>起動の log で観測した、上書きつきの登録の identity。観測していなければ空。</summary>
            public string overlayRegistered = "";
            /// <summary>起動の log で観測した、上書きつきの登録の base の revision と path（登録の行のまま）。観測していなければ空。</summary>
            public string overlayRegisteredBaseRevision = "";
            public string overlayRegisteredPath = "";
            /// <summary>
            /// 入口の計画と起動の登録の突き合わせ（入口が新しい経路で介入した Play だけ）: <c>matched</c>（3 つが一致し、起動が install の後の
            /// 要求時解決の行まで届いた）・<c>unconfirmed</c>（一致する登録を見たが、要求時解決の行が来ずに観測を閉じた）・<c>mismatch</c>・
            /// 空（未確定か対象外）。<c>mismatch</c> は同じ Play の中で他の値に戻さない。
            /// </summary>
            public string overlayCheck = "";
            /// <summary>Play を待たせた取得（取得を伴わない Play は空の欄）。</summary>
            public Acquisition acquisition = new();
        }

        [Serializable]
        internal sealed class Document
        {
            public Policy policy = new();
            public Record record = new();
        }

        internal static Document? Load()
        {
            return Parse(LoadJson());
        }

        internal static Document? Parse(string json) => json.Length == 0 ? null : JsonUtility.FromJson<Document>(json);

        internal static string LoadJson() => SessionState.GetString(SessionKey, string.Empty);

        internal static void Clear()
        {
            SessionState.EraseString(SessionKey);
            Changed?.Invoke();
        }

        /// <summary>Play に入る計画を書き、log の観測を始める。起動の失敗は EnteredPlayMode より前の BeforeSceneLoad で起きる。</summary>
        internal static void BeginPlanned(PlayEntryFacts? facts, PlayEntryPlan plan, IReadOnlyList<SnapshotScene>? snapshot = null)
        {
            var document = Create(facts, plan, PlayEntryRecordState.Planned, observing: true);
            document.policy.snapshot = snapshot?.ToArray() ?? Array.Empty<SnapshotScene>();
            if (plan.Overlay != null) document.policy.overlay = ToPolicy(plan.Overlay);
            Save(document);
        }

        internal static OverlayPolicy ToPolicy(PlayEntryOverlayResult result) => new()
        {
            state = result.State.ToString(),
            overlayRoots = result.OverlayRootCount,
            unbuildable = result.Unbuildable.Select(x => new UnbuildableRoot
                { logicalKey = x.LogicalKey, kind = x.Kind, representation = x.Representation, reason = x.Reason, group = x.Group.ToString() }).ToArray(),
            prepareSeconds = PlayEntryOverlay.FormatSeconds(result.PrepareSeconds),
            planSeconds = PlayEntryOverlay.FormatSeconds(result.PlanSeconds),
            reuseCheckSeconds = PlayEntryOverlay.FormatSeconds(result.ReuseCheckSeconds),
            buildSeconds = PlayEntryOverlay.FormatSeconds(result.BuildSeconds),
            identity = result.Artifact?.Identity ?? "",
            contentPath = result.Artifact?.ContentPath ?? "",
            reuseRecordFailure = result.ReuseRecordFailure ?? "",
        };

        // 入口が新しい経路で介入した Play か（突き合わせの対象）。素通りの Play は観測した行を出すだけにする。
        private static bool ChecksOverlay(Document document) =>
            document.policy.rule == nameof(PlayEntryRule.LocalEditsRoute) && document.policy.action == nameof(PlayEntryAction.Intervene)
            && document.policy.overlay.state.Length != 0;

        /// <summary>Play を待たせて取得の終わりを待つ（観測はまだ始めない）。Console の 1 行に、待ちをやめる 2 つの場所を書く。</summary>
        internal static void BeginAcquiring(PlayEntryFacts? facts, PlayEntryPlan plan)
        {
            var document = Create(facts, plan, PlayEntryRecordState.Acquiring, observing: false);
            Save(document);
            Debug.Log(FormatConsoleLine(document));
        }

        /// <summary>
        /// Editor の起動か domain reload の後に、取得の待ちのまま残った record を閉じる。閉じるかと閉じる計画は呼び手が
        /// （<see cref="PlayEntryDecision.CloseInterruptedWait"/> で）決め、ここは保存だけを行う。経路と RunPurpose は前の record のまま残す。
        /// </summary>
        internal static void CloseInterrupted(PlayEntryPlan plan)
        {
            var previous = Load();
            var document = Create(null, plan, PlayEntryRecordState.Blocked, observing: false);
            if (previous != null)
            {
                document.policy.runPurpose = previous.policy.runPurpose;
                document.policy.supply = previous.policy.supply;
                document.policy.route = previous.policy.route;
                document.record.variantProfileActive = previous.record.variantProfileActive;
                document.record.pressId = previous.record.pressId;
                document.record.pressedUtcTicks = previous.record.pressedUtcTicks;
                document.record.selectionOrigin = previous.record.selectionOrigin;
                document.record.retentionStatus = previous.record.retentionStatus;
            }
            Save(document);
            Debug.LogWarning(FormatConsoleLine(document));
        }

        internal static void MarkBlocked(PlayEntryFacts? facts, PlayEntryPlan plan, PlayRefusal refusal)
        {
            var document = Create(facts, plan, PlayEntryRecordState.Blocked, observing: false);
            document.policy.reason = refusal.Reason;
            document.record.refusalCode = refusal.Code.ToString();
            document.record.nextAction = refusal.NextAction;
            document.record.refusalTier = refusal.Tier.ToString();
            Save(document);
            Debug.LogWarning(FormatConsoleLine(document));
        }

        /// <summary>
        /// EnteredPlayMode。保留した Error・Exception と照合の食い違いがあれば StartupFailed、無ければ EnteredPlay。Console の 1 行は
        /// EnteredPlay なら Log、StartupFailed なら Warning で 1 回出す（Error で出すと入口自身の 1 行が観測中の Error 件数に混ざる）。
        /// </summary>
        internal static void MarkEnteredPlay(double now, bool owned = false)
        {
            var document = Load();
            if (document == null || !document.record.observing) return;
            document.record.enteredPlayTime = now;
            var failed = HasStartupFailure(document.record);
            document.record.state = (failed ? PlayEntryRecordState.StartupFailed : PlayEntryRecordState.EnteredPlay).ToString();
            if (owned)
            {
                document.record.admissionId = Guid.NewGuid().ToString("N");
                SessionState.SetString(ActiveAdmissionKey, document.record.admissionId);
            }
            Save(document);
            if (failed) Debug.LogWarning(FormatConsoleLine(document));
            else Debug.Log(FormatConsoleLine(document));
        }

        /// <summary>
        /// Play に入った観測があるか（EnteredPlayMode か起動の行）。無い間の Error は Play の前の Editor の Error でありうるので、起動の失敗に
        /// せず数えて保留する（入らなかった押下を起動の失敗と言わない）。
        /// </summary>
        internal static bool HasEntered(Record record) => record.enteredPlayTime > 0 || record.sawStartupLine;

        private static bool HasStartupFailure(Record record) =>
            record.errorCount + record.exceptionCount != 0 || record.overlayCheck == OverlayMismatch;

        /// <summary>Application.logMessageReceived の 1 件。観測窓の外と観測していない時は無視する。</summary>
        internal static void ObserveLog(string message, LogType type, double now)
        {
            if (type == LogType.Log && !message.Contains(SealedLogMarker) && !message.StartsWith(IntakeLogMarker, StringComparison.Ordinal)
                && !message.StartsWith(OverlayRegisteredLogMarker, StringComparison.Ordinal)
                && !message.StartsWith(ContentResolutionLogMarker, StringComparison.Ordinal)) return;
            if (type == LogType.Warning) return;
            var document = Load();
            if (document == null || !document.record.observing) return;

            if (type == LogType.Log)
            {
                // ここから下の Log は全て起動の行で、Play に入った観測でもある。保留した Error はこの時点で起動の失敗にする。
                MarkStartupLineSeen(document);
                ObserveStartupLine(document, message);
                Save(document);
                return;
            }

            var entered = document.record.enteredPlayTime;
            if (entered > 0 && now - entered > StartupObservationSeconds) return;
            if (type == LogType.Exception) document.record.exceptionCount++;
            else document.record.errorCount++;
            if (document.record.firstFailure.Length == 0) document.record.firstFailure = message;
            if (!HasEntered(document.record))
            {
                Save(document);
                return;
            }
            var firstFailure = document.record.state != nameof(PlayEntryRecordState.StartupFailed);
            document.record.state = nameof(PlayEntryRecordState.StartupFailed);
            Save(document);
            // Warning にする。Error で出すと入口自身の 1 行が観測中の Error 件数に混ざる。
            if (firstFailure) Debug.LogWarning(FormatConsoleLine(document));
        }

        // EnteredPlayMode の前の最初の起動の行: 入場の印を立て、保留した Error があれば起動の失敗にする（Warning の 1 行）。
        private static void MarkStartupLineSeen(Document document)
        {
            var record = document.record;
            if (record.enteredPlayTime > 0 || record.sawStartupLine) return;
            record.sawStartupLine = true;
            if (record.errorCount + record.exceptionCount == 0 || record.state == nameof(PlayEntryRecordState.StartupFailed)) return;
            record.state = nameof(PlayEntryRecordState.StartupFailed);
            Debug.LogWarning(FormatConsoleLine(document));
        }

        private static void ObserveStartupLine(Document document, string message)
        {
            if (message.StartsWith(OverlayRegisteredLogMarker, StringComparison.Ordinal))
            {
                ObserveRegistration(document, PlayEntryOverlayCheck.Parse(message));
                return;
            }

            if (message.StartsWith(ContentResolutionLogMarker, StringComparison.Ordinal))
            {
                var payload = message.Substring(ContentResolutionLogMarker.Length).TrimStart();
                if (!payload.StartsWith("snapshot ", StringComparison.Ordinal))
                    document.record.wired = ReadWired(payload);
                // 要求時解決の行は install の後の配線の段で出る。一致する登録の行を見ていればここで初めて一致と言い、計画した上書きの
                // 登録の行がここまでに無ければ、起動は上書きを重ねていない。
                if (!ChecksOverlay(document) || document.record.overlayCheck.Length != 0 || document.policy.overlay.identity.Length == 0) return;
                if (SawMatchingRegistration(document)) document.record.overlayCheck = OverlayMatched;
                else MarkOverlayMismatch(document, NotRegisteredMessage(document));
                return;
            }

            if (message.StartsWith(IntakeLogMarker, StringComparison.Ordinal))
            {
                var scene = ParseToken(message, "scene=");
                if (scene.Length != 0 && !document.record.intake.Contains(scene, StringComparer.Ordinal))
                {
                    document.record.intake = document.record.intake.Append(scene).ToArray();
                    SetOrigin(document, scene, OriginSnapshot, ParseToken(message, "copy="));
                }
                return;
            }

            document.record.sealedLog = message;
        }

        /// <summary>
        /// 登録の行。食い違いを一度書いた Play では、観測の欄（食い違いを示した値）も照合の欄も変えない。それ以外は観測した 3 つを書き、
        /// 照合の対象の Play で計画と違えば食い違い。一致しても欄は変えない（一致は要求時解決の行が来るまで言わず、既に一致なら一致のまま）。
        /// 照合の途中（一致する登録を見た事）は record の欄だけに置き、要求時解決の行と閉じる時に record から計算し直す。
        /// </summary>
        private static void ObserveRegistration(Document document, PlayEntryOverlayCheck.Registration registered)
        {
            var record = document.record;
            if (record.overlayCheck == OverlayMismatch) return;
            record.overlayRegistered = registered.Identity;
            record.overlayRegisteredBaseRevision = registered.BaseRevision;
            record.overlayRegisteredPath = registered.Path;
            if (!ChecksOverlay(document) || SawMatchingRegistration(document)) return;
            var overlay = document.policy.overlay;
            MarkOverlayMismatch(document, overlay.identity.Length == 0
                ? "The overlay was not planned, but startup registered overlay " + registered.Identity + "."
                : "Startup registered overlay " + registered.Identity + " (base revision " + registered.BaseRevision + ", path " + registered.Path +
                  "), not the planned overlay " + overlay.identity + " (base revision " + record.revision + ", path " + overlay.contentPath + ").");
        }

        // 観測した登録が計画の上書きと 3 つとも一致するか（record の欄から読む）。
        private static bool SawMatchingRegistration(Document document) =>
            document.record.overlayRegistered.Length != 0
            && PlayEntryOverlayCheck.Matches(document.policy.overlay.identity, document.record.revision, document.policy.overlay.contentPath,
                new PlayEntryOverlayCheck.Registration(document.record.overlayRegistered, document.record.overlayRegisteredBaseRevision,
                    document.record.overlayRegisteredPath));

        private static string NotRegisteredMessage(Document document) =>
            "The overlay " + document.policy.overlay.identity + " was planned, but startup did not report registering it.";

        internal const string OverlayMatched = "matched";
        internal const string OverlayMismatch = "mismatch";
        internal const string OverlayUnconfirmed = "unconfirmed";

        /// <summary>
        /// reload の後の domain が引き取る Play の待ちか: 観測中で、EnteredPlayMode を観測していない record（状態は問わない。Play の前の
        /// 照合の食い違いの StartupFailed も含む）。Acquiring・Blocked と閉じた record は観測していないので偽。
        /// </summary>
        internal static bool IsAwaitingPlay(Document? document) =>
            document != null && document.record.observing && document.record.enteredPlayTime <= 0;

        /// <summary>
        /// 宣言の Scene が、起動の後に複製以外の path で load された。由来を snapshot->other にし、Warning を 1 回の Play で identity ごとに
        /// 1 回だけ出す（黙って切り替わらない。2 回目以降は path だけを更新する）。宣言に無い identity と、観測していない時は無視する。
        /// </summary>
        internal static void MarkSourceChanged(string identity, string path)
        {
            var document = Load();
            if (document == null || !document.record.observing) return;
            if (!document.policy.snapshot.Any(x => string.Equals(x.identity, identity, StringComparison.Ordinal))) return;
            var first = !document.record.origins.Any(x => string.Equals(x.identity, identity, StringComparison.Ordinal)
                                                          && x.origin == OriginSnapshotThenOther);
            SetOrigin(document, identity, OriginSnapshotThenOther, path);
            Save(document);
            if (first)
                Debug.LogWarning(LogPrefix + "Scene '" + identity + "' was loaded again from " + path +
                                 ", not from the play snapshot; it no longer runs the scene you were editing.");
        }

        /// <summary>
        /// snapshot のある Play の後、複製の file が残っていないかを書く。snapshot の無い Play と、観測を閉じた（終わった）record では
        /// 何もしない（前の Play の終わった record を、今の Play の終わりで書き換えない）。
        /// </summary>
        internal static void MarkCopiesRemoved(bool removed)
        {
            var document = Load();
            if (document == null || !document.record.observing || document.policy.snapshot.Length == 0) return;
            document.record.copiesRemoved = removed ? "yes" : "no";
            Save(document);
        }

        /// <summary>content の候補で入った Play の起動（起動の根の値）。</summary>
        internal sealed class Launch
        {
            internal Launch(string contentSet, string revision, string digest, IReadOnlyList<string> bootstrapUnits)
            { ContentSet = contentSet; Revision = revision; Digest = digest; BootstrapUnits = bootstrapUnits; }
            internal string ContentSet { get; }
            internal string Revision { get; }
            internal string Digest { get; }
            internal IReadOnlyList<string> BootstrapUnits { get; }
        }

        /// <summary>
        /// 観測が終わった Play の起動の値: content の候補を選んだ Play の観測が <c>EnteredPlay</c> のまま閉じた時だけ返す（観測の窓の中の失敗は
        /// 閉じるまで分からないので、観測中は返さない）。<c>EnteredPlay</c> は EnteredPlayMode を観測し、観測の窓の間に失敗が無かった事を言う:
        /// 起動の行だけで入場済みにして閉じた record（EnteredPlayMode を観測していない）は返さない。照合の欄（<c>matched</c>・<c>unconfirmed</c>）は
        /// 見ない（根が守るのは base の revision で、上書きの directory は cache の entry ではない）。経路 Source・素通り・候補の digest の無い record は null。
        /// record は値を返すだけで cache を書かない。
        /// </summary>
        internal static Launch? LaunchOf(Document? document)
        {
            if (document == null || document.record.observing || document.record.state != nameof(PlayEntryRecordState.EnteredPlay)
                || document.record.enteredPlayTime <= 0) return null;
            var record = document.record;
            if (record.revision.Length == 0 || record.revision == Unknown || record.candidateDigest.Length == 0 || document.policy.runPurpose.Length == 0)
                return null;
            // 根は base の entry（供給の contentSet）を守る。供給の欄の無い古い record は、供給が利用目的と同名だった。
            return new Launch(SupplyOf(document.policy), record.revision, record.candidateDigest, record.bootstrapUnits.ToArray());
        }

        /// <summary>
        /// 観測を閉じ、record は読めるまま残す。この呼び出しが観測を閉じた時は、起動の値（<see cref="LaunchOf"/>）を返す。閉じる口は 2 つ
        /// （Edit mode に戻った時と、Play に至らずに Editor が idle に戻った時）で、どちらもここを通る。
        /// <para>
        /// Play に入った観測（EnteredPlayMode か起動の行）が無ければ <see cref="PlayEntryRecordState.NotEntered"/> で閉じ、Console に Log の 1 行を出す
        /// （照合の欄は書かない。保留した Error は件数と最初の文だけを残し、起動の失敗にしない）。入った Play で EnteredPlayMode を見ていない
        /// （起動の行だけ）なら、入った Play の規則（失敗が無ければ EnteredPlay、あれば StartupFailed）で閉じる。照合の欄が空なら、一致する登録を
        /// 見ていれば <c>unconfirmed</c>、計画した上書きの登録を見ていなければ食い違い。
        /// </para>
        /// </summary>
        internal static Launch? StopObserving()
        {
            var document = Load();
            if (document == null || !document.record.observing) return null;
            var record = document.record;
            if (!HasEntered(record))
            {
                record.state = nameof(PlayEntryRecordState.NotEntered);
                record.observing = false;
                Save(document);
                Debug.Log(FormatConsoleLine(document));
                return null;
            }
            if (ChecksOverlay(document) && record.overlayCheck.Length == 0 && document.policy.overlay.identity.Length != 0)
            {
                // 起動が要求時解決の行に届かずに終わった Play。一致する登録は見たが install の先を観測していない、または登録の行が無い。
                if (SawMatchingRegistration(document)) record.overlayCheck = OverlayUnconfirmed;
                else MarkOverlayMismatch(document, NotRegisteredMessage(document));
            }
            if (record.enteredPlayTime <= 0)
                record.state = (HasStartupFailure(record) ? PlayEntryRecordState.StartupFailed : PlayEntryRecordState.EnteredPlay).ToString();
            record.observing = false;
            Save(document);
            return LaunchOf(document);
        }

        // 食い違いは起動の失敗として数える（最初の失敗が無ければこれを最初の失敗にする）。Warning で 1 回出す。
        private static void MarkOverlayMismatch(Document document, string message)
        {
            document.record.overlayCheck = OverlayMismatch;
            if (document.record.firstFailure.Length == 0) document.record.firstFailure = message;
            var first = document.record.state != nameof(PlayEntryRecordState.StartupFailed);
            document.record.state = nameof(PlayEntryRecordState.StartupFailed);
            if (first) Debug.LogWarning(LogPrefix + message);
        }

        /// <summary>record の供給の名前（空の欄は利用目的と同名）。</summary>
        internal static string SupplyOf(Policy policy) => string.IsNullOrEmpty(policy.supply) ? policy.runPurpose : policy.supply;

        internal static string FormatConsoleLine(Document document)
        {
            var policy = document.policy;
            var record = document.record;
            var warnings = policy.warnings.Length == 0 ? "" : " warnings=" + ConsoleToken("[" + string.Join(" | ", policy.warnings) + "]");
            return LogPrefix + "policy: purpose=" + policy.runPurpose +
                   (SupplyOf(policy) == policy.runPurpose ? "" : " supply=" + policy.supply) + " route=" + policy.route + " action=" + policy.action +
                   " rule=" + policy.rule + " keys=" + policy.placedKeys.Length + " reason=" + ConsoleToken(policy.reason, true) + warnings +
                   (policy.recoveries.Length == 0 ? "" : " recovery=[" + string.Join(", ", policy.recoveries) + "]") +
                   (record.refusalCode.Length == 0 ? "" : " refusalCode=" + record.refusalCode + " next=" + ConsoleToken(record.nextAction)) +
                   " | record: state=" + record.state + " mode=" + record.effectiveMode + " revision=" + record.revision +
                   " variantProfile=" + record.variantProfileActive + " initializer=" + record.initializer +
                   " errors=" + record.errorCount + " exceptions=" + record.exceptionCount +
                   " sealed=" + (record.sealedLog.Length != 0) + FormatSnapshot(document) + FormatOverlay(document) + FormatAcquisition(document);
        }

        /// <summary>Console の 1 行の取得の部分（取得を伴わない Play は空）。</summary>
        internal static string FormatAcquisition(Document document)
        {
            var acquisition = document.record.acquisition;
            if (acquisition == null || acquisition.IsEmpty) return "";
            return " | acquisition: trigger=" + acquisition.trigger + " #" + acquisition.operation + " start=" + acquisition.startKind +
                   " state=" + (acquisition.state.Length == 0 ? "running" : acquisition.state) +
                   (acquisition.revision.Length == 0 ? "" : " revision=" + acquisition.revision + " digest=" + acquisition.digestAuthority +
                       " target=" + Dash(acquisition.targetOrigin) + " bytes=" + Dash(acquisition.bytesOrigin)) +
                   (acquisition.playRevision.Length == 0 ? "" : " play=" + acquisition.playRevision);
        }

        /// <summary>
        /// Console の 1 行の上書きの部分。状態、上書きの root の数、作り直せない root の組ごとの数、4 つの所要、記録の失敗、起動の登録。
        /// root の名前は Warning（組ごとの行）と詳細窓が出す。
        /// </summary>
        internal static string FormatOverlay(Document document)
        {
            var overlay = document.policy.overlay;
            var record = document.record;
            if (overlay.state.Length == 0 && record.overlayRegistered.Length == 0) return "";
            int Count(PlayEntryUnbuildableGroup group) => overlay.unbuildable.Count(x => x.group == group.ToString());
            return " | overlay: state=" + (overlay.state.Length == 0 ? "-" : overlay.state) + " roots=" + overlay.overlayRoots +
                   " unbuildable=[loadsFromBase=" + Count(PlayEntryUnbuildableGroup.LoadsFromBase) +
                   " failsOnRequest=" + Count(PlayEntryUnbuildableGroup.FailsOnRequest) +
                   " undetermined=" + Count(PlayEntryUnbuildableGroup.Undetermined) + "]" +
                   " seconds=[prepare=" + Dash(overlay.prepareSeconds) + " plan=" + Dash(overlay.planSeconds) +
                   " reuseCheck=" + Dash(overlay.reuseCheckSeconds) + " build=" + Dash(overlay.buildSeconds) + "]" +
                   (overlay.identity.Length == 0 ? "" : " identity=" + overlay.identity) +
                   (overlay.reuseRecordFailure.Length == 0 ? "" : " reuseRecordFailure=" + ConsoleToken(overlay.reuseRecordFailure, true)) +
                   " registered=" + (record.overlayRegistered.Length == 0 ? "none" : record.overlayRegistered) +
                   (record.overlayCheck.Length == 0 ? "" : " check=" + record.overlayCheck);
        }

        private static string Dash(string value) => value.Length == 0 ? "-" : value;

        internal static string ConsoleToken(string value, bool quoted = false)
        {
            if (!quoted && !value.Any(c => char.IsWhiteSpace(c) || c is ',' or '"' or '\\')) return value;
            return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n") + "\"";
        }

        /// <summary>Console の 1 行の snapshot の部分。宣言（identity、元の path、Dirty、SHA-256）、取り込み、由来、複製の残り、解放の担当。</summary>
        internal static string FormatSnapshot(Document document)
        {
            var policy = document.policy;
            var record = document.record;
            if (policy.snapshot.Length == 0) return "";
            return " | snapshot: declared=" + ConsoleToken("[" + string.Join("; ", policy.snapshot.Select(x =>
                       x.identity + (x.active ? "*" : "") + " from " + x.sourcePath + (x.dirty ? " dirty" : "") +
                       " sha256=" + (x.sha256.Length >= 12 ? x.sha256.Substring(0, 12) : x.sha256))) + "]") +
                   " intake=" + ConsoleToken("[" + string.Join(", ", record.intake) + "]") +
                   " origins=" + ConsoleToken("[" + string.Join(", ", record.origins.Select(x => x.identity + "=" + x.origin)) + "]") +
                   " copiesRemoved=" + (record.copiesRemoved.Length == 0 ? "pending" : record.copiesRemoved) +
                   " release=(" + ReleaseOwners + ")";
        }

        private static void SetOrigin(Document document, string identity, string origin, string path)
        {
            var origins = document.record.origins.ToList();
            var index = origins.FindIndex(x => string.Equals(x.identity, identity, StringComparison.Ordinal));
            var entry = new SceneOrigin { identity = identity, origin = origin, path = path };
            if (index < 0) origins.Add(entry);
            else origins[index] = entry;
            document.record.origins = origins.ToArray();
        }

        private static string ParseToken(string message, string name)
        {
            var start = message.IndexOf(name, StringComparison.Ordinal);
            if (start < 0) return "";
            start += name.Length;
            var end = message.IndexOf(' ', start);
            return end < 0 ? message.Substring(start) : message.Substring(start, end - start);
        }

        private static Wired ReadWired(string payload)
        {
            const string unavailable = "wired=false reason=";
            if (payload.StartsWith(unavailable, StringComparison.Ordinal) && payload.Length > unavailable.Length)
                return new Wired { state = "unconfirmed", reason = payload.Substring(unavailable.Length) };

            const string prefix = "wired=true provider=";
            if (!payload.StartsWith(prefix, StringComparison.Ordinal))
                return new Wired { state = "unreadable", reason = payload };

            // The runtime writes these fields in order. Use their boundaries so a field can contain spaces.
            var remainder = payload.Substring(prefix.Length);
            var provider = TakeWiredField(ref remainder, " contentSet=");
            var contentSet = TakeWiredField(ref remainder, " revision=");
            var revision = TakeWiredField(ref remainder, " target=");
            var target = TakeWiredField(ref remainder, " manifestSha256=");
            var overlayAt = remainder.IndexOf(" overlayProvider=", StringComparison.Ordinal);
            var manifest = overlayAt < 0 ? remainder : remainder.Substring(0, overlayAt);
            var overlay = overlayAt < 0 ? "" : remainder.Substring(overlayAt + " overlayProvider=".Length);
            if (provider == null || contentSet == null || revision == null || target == null
                || string.IsNullOrWhiteSpace(manifest) || manifest.Any(char.IsWhiteSpace)
                || overlayAt >= 0 && string.IsNullOrWhiteSpace(overlay))
                return new Wired { state = "unreadable", reason = payload };
            return new Wired
            {
                state = "wired", provider = provider, contentSet = contentSet, revision = revision,
                manifestSha256 = manifest, overlayProvider = overlay,
            };
        }

        private static string? TakeWiredField(ref string remaining, string nextKey)
        {
            var end = remaining.IndexOf(nextKey, StringComparison.Ordinal);
            if (end <= 0) return null;
            var value = remaining.Substring(0, end);
            remaining = remaining.Substring(end + nextKey.Length);
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        internal static PlayEntryRecovery ParseRecoveries(Policy policy) =>
            (policy.recoveries ?? Array.Empty<string>()).Aggregate(PlayEntryRecovery.None,
                (all, name) => Enum.TryParse<PlayEntryRecovery>(name, out var one) ? all | one : all);

        internal static PlayEntryRecovery AvailableRecoveries(Document document)
        {
            if (document.record.state != nameof(PlayEntryRecordState.Blocked)) return PlayEntryRecovery.None;
            var recovery = ParseRecoveries(document.policy);
            if (document.policy.route == nameof(PlayEntryRoute.Source) || string.IsNullOrEmpty(document.policy.route)
                || document.policy.rule != nameof(PlayEntryRule.NoVerifiedCandidate) || document.record.recoveryTaken)
                recovery &= ~PlayEntryRecovery.VerifyPlayBuild;
            return recovery;
        }

        internal static string? ReserveRecovery(string pressId, string legacyJson, string declaration)
        {
            var json = LoadJson();
            if (json.Length == 0) return null;
            var document = JsonUtility.FromJson<Document>(json);
            if (!CanRecover(document, declaration)) return null;
            if (pressId.Length != 0) return document.record.pressId == pressId ? pressId : null;
            // Compare the bytes the UI rendered, including fields this Editor does not understand.
            if (!string.IsNullOrEmpty(document.record.pressId) || json != legacyJson) return null;
            document.record.pressId = Guid.NewGuid().ToString("N");
            Save(document);
            return document.record.pressId;
        }

        internal static bool TakeRecovery(string pressId, string declaration)
        {
            var document = Load();
            if (document == null || document.record.pressId != pressId || !CanRecover(document, declaration)) return false;
            document.record.recoveryTaken = true;
            Save(document);
            return true;
        }

        internal static void RestoreRecovery(string pressId)
        {
            var document = Load();
            if (document == null || document.record.pressId != pressId || !document.record.recoveryTaken) return;
            document.record.recoveryTaken = false;
            Save(document);
        }

        private static bool CanRecover(Document document, string declaration) =>
            document.policy.runPurpose == declaration && AvailableRecoveries(document).HasFlag(PlayEntryRecovery.VerifyPlayBuild);

        private static Document Create(PlayEntryFacts? facts, PlayEntryPlan plan, PlayEntryRecordState state, bool observing)
        {
            return new Document
            {
                policy = new Policy
                {
                    runPurpose = facts?.RunPurpose ?? "",
                    supply = facts?.Supply ?? "",
                    route = facts?.Route.ToString() ?? "",
                    action = plan.Action.ToString(),
                    rule = plan.Rule.ToString(),
                    reason = plan.Reason,
                    placedKeys = plan.Environment.Select(x => x.Key).ToArray(),
                    warnings = plan.Warnings.ToArray(),
                    recoveries = Enum.GetValues(typeof(PlayEntryRecovery)).Cast<PlayEntryRecovery>()
                        .Where(x => x != PlayEntryRecovery.None && plan.Recovery.HasFlag(x)).Select(x => x.ToString()).ToArray(),
                    alignFastMode = plan.AlignFastMode,
                },
                record = new Record
                {
                    state = state.ToString(),
                    pressId = facts?.PressId is { Length: > 0 } pressId ? pressId : Guid.NewGuid().ToString("N"),
                    pressedUtcTicks = facts is { PressedUtcTicks: > 0 } ? facts.PressedUtcTicks : DateTime.UtcNow.Ticks,
                    selectionOrigin = facts?.Selection?.Origin ?? "",
                    retentionStatus = facts?.RetentionStatus ?? "",
                    refusalCode = plan.Refusal?.Code.ToString() ?? "",
                    nextAction = plan.Refusal?.NextAction ?? "",
                    refusalTier = plan.Refusal?.Tier.ToString() ?? "",
                    effectiveMode = plan.EffectiveMode,
                    // 素通りの directory は入口が revision を選んでいないので、観測できない。
                    revision = plan.Revision.Length != 0 ? plan.Revision
                        : plan.Action == PlayEntryAction.PassThrough && plan.EffectiveMode == PlayEntryDecision.Directory ? Unknown : "",
                    contentForm = Chosen(facts, plan)?.Form.ToString() ?? "",
                    indexSha256 = Chosen(facts, plan)?.IndexSha256 ?? "",
                    candidateSource = Chosen(facts, plan)?.Source ?? "",
                    bootstrapUnits = Chosen(facts, plan)?.BootstrapUnits.ToArray() ?? Array.Empty<string>(),
                    candidateDigest = Chosen(facts, plan) is { } chosen
                        ? chosen.Form == OneStarMaker.Runtime.BuildContent.Distribution.ContentRevisionForm.Units ? chosen.IndexSha256 : chosen.Install?.ManifestSha256 ?? ""
                        : "",
                    overlayBaseUnits = plan.Overlay is { RegistersOverlay: true } ? plan.Overlay.UnitOverlayBaseUnits ?? "" : "",
                    variantProfileActive = facts?.HasVariantProfile ?? false,
                    observing = observing,
                    acquisition = plan.Acquisition ?? new Acquisition(),
                },
            };
        }

        // 計画が名指した revision の候補（入口が候補を選んだ時だけ）。
        private static PlayEntryCandidate? Chosen(PlayEntryFacts? facts, PlayEntryPlan plan) =>
            facts?.Candidate != null && plan.Revision.Length != 0 && facts.Candidate.Revision == plan.Revision ? facts.Candidate : null;

        private static void Save(Document document)
        {
            SessionState.SetString(SessionKey, JsonUtility.ToJson(document));
            Changed?.Invoke();
        }
    }
}
