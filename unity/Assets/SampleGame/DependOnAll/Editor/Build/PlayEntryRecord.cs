#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Editor.ContentOverlay;
using UnityEditor;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>保存値は名前なので末尾に足す。<see cref="Acquiring"/> は Play を待たせて取得の終わりを待っている間。</summary>
    internal enum PlayEntryState { Planned, EnteredPlay, Blocked, StartupFailed, Acquiring }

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
        internal const string Unknown = "unknown";
        internal const string SealedLogMarker = "Addressables backend sealed";
        /// <summary>EnteredPlayMode からこの秒数の間の Error / Exception を起動の失敗として数える。後のゲーム中の Error と区別する境界。</summary>
        internal const double StartupObservationSeconds = 15;
        internal const string LogPrefix = "[PlayEntry] ";
        /// <summary>起動の取り込みの段の成功の log（Runtime の EditorPlaySnapshotIntake.LogPrefix と同じ文字列）。</summary>
        internal const string IntakeLogMarker = "[AppInit] Editor play snapshot intake: ";
        /// <summary>起動が上書きつきの登録に成功した 1 行の先頭（Framework の Editor の公開定数）。</summary>
        internal const string OverlayRegisteredLogMarker = ContentOverlayPlayConfig.RegisteredLogMarker;
        /// <summary>
        /// 起動が content の登録を終えた後に出す要求時解決の 1 行の先頭（Runtime の initializer と同じ文字列）。上書きつきの登録の行は
        /// 登録の直後に出るので、この行までに来なければ「登録の行が無い」と読む。
        /// </summary>
        internal const string ContentResolutionLogMarker = "[AppInit] Content resolution: ";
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
            /// <summary>取得の結果の状態（まだ終わっていなければ空）。</summary>
            public string state = "";
            public string reason = "";
            public string revision = "";
            public string manifestSha256 = "";
            public string targetOrigin = "";
            public string bytesOrigin = "";
            public string digestAuthority = "";
            public string playRevision = "";

            internal bool IsEmpty => operationId.Length == 0 && trigger.Length == 0;

            /// <summary>終わった操作の結果を写した複製。</summary>
            internal Acquisition WithOutcome(ContentAcquireOutcome outcome) => new()
            {
                trigger = outcome.trigger.Length != 0 ? outcome.trigger : trigger, operation = outcome.operation, operationId = outcome.operationId,
                startKind = startKind, state = outcome.state, reason = outcome.reason, revision = outcome.revision,
                manifestSha256 = outcome.manifestSha256, targetOrigin = outcome.targetOrigin, bytesOrigin = outcome.bytesOrigin,
                digestAuthority = outcome.digestAuthority, playRevision = outcome.playRevision,
            };
        }

        [Serializable]
        internal sealed class Record
        {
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
            /// <summary>起動の取り込みの段が log に出した Scene 名（宣言とは別の欄）。</summary>
            public string[] intake = Array.Empty<string>();
            /// <summary>Scene ごとの由来。取り込みで snapshot、起動の後に同名が複製以外の path から読まれたら snapshot->other。</summary>
            public SceneOrigin[] origins = Array.Empty<SceneOrigin>();
            /// <summary>Play の後に複製の file が残っていないか（yes / no）。snapshot の無い Play と、まだ Play 中の時は空。</summary>
            public string copiesRemoved = "";
            /// <summary>起動の log で観測した、上書きつきの登録の identity。観測していなければ空。</summary>
            public string overlayRegistered = "";
            /// <summary>
            /// 入口の計画と起動の登録の突き合わせ（入口が新しい経路で介入した Play だけ）: <c>matched</c>・<c>mismatch</c>・空（未確定か対象外）。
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
            var json = SessionState.GetString(SessionKey, string.Empty);
            return json.Length == 0 ? null : JsonUtility.FromJson<Document>(json);
        }

        internal static void Clear()
        {
            SessionState.EraseString(SessionKey);
            Changed?.Invoke();
        }

        /// <summary>Play に入る計画を書き、log の観測を始める。起動の失敗は EnteredPlayMode より前の BeforeSceneLoad で起きる。</summary>
        internal static void BeginPlanned(PlayEntryFacts? facts, PlayEntryPlan plan, IReadOnlyList<SnapshotScene>? snapshot = null)
        {
            var document = Create(facts, plan, PlayEntryState.Planned, observing: true);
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
            var document = Create(facts, plan, PlayEntryState.Acquiring, observing: false);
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
            var document = Create(null, plan, PlayEntryState.Blocked, observing: false);
            if (previous != null)
            {
                document.policy.runPurpose = previous.policy.runPurpose;
                document.policy.route = previous.policy.route;
                document.record.variantProfileActive = previous.record.variantProfileActive;
            }
            Save(document);
            Debug.LogWarning(FormatConsoleLine(document));
        }

        internal static void MarkBlocked(PlayEntryFacts? facts, PlayEntryPlan plan)
        {
            var document = Create(facts, plan, PlayEntryState.Blocked, observing: false);
            Save(document);
            Debug.LogWarning(FormatConsoleLine(document));
        }

        /// <summary>EnteredPlayMode。既に失敗を観測していれば StartupFailed を保つ。</summary>
        internal static void MarkEnteredPlay(double now)
        {
            var document = Load();
            if (document == null || !document.record.observing) return;
            document.record.enteredPlayTime = now;
            if (document.record.errorCount + document.record.exceptionCount == 0 && document.record.overlayCheck != "mismatch")
                document.record.state = nameof(PlayEntryState.EnteredPlay);
            Save(document);
            Debug.Log(FormatConsoleLine(document));
        }

        /// <summary>Application.logMessageReceived の 1 件。観測窓の外と観測していない時は無視する。</summary>
        internal static void ObserveLog(string message, LogType type, double now)
        {
            if (type == LogType.Log && !message.Contains(SealedLogMarker) && !message.StartsWith(IntakeLogMarker, StringComparison.Ordinal)
                && !message.StartsWith(OverlayRegisteredLogMarker, StringComparison.Ordinal)
                && !message.StartsWith(ContentResolutionLogMarker, StringComparison.Ordinal)) return;
            if (type == LogType.Warning) return;
            var document = Load();
            if (document == null || !document.record.observing) return;

            if (type == LogType.Log && message.StartsWith(OverlayRegisteredLogMarker, StringComparison.Ordinal))
            {
                document.record.overlayRegistered = ParseToken(message, "identity=");
                if (ChecksOverlay(document))
                {
                    // 計画の上書きと違う identity、または上書きを計画しなかった Play の登録は、どちらも計画と起動が食い違う。
                    var planned = document.policy.overlay.identity;
                    if (planned.Length != 0 && string.Equals(planned, document.record.overlayRegistered, StringComparison.Ordinal))
                        document.record.overlayCheck = "matched";
                    else
                        MarkOverlayMismatch(document, planned.Length == 0
                            ? "The overlay was not planned, but startup registered overlay " + document.record.overlayRegistered + "."
                            : "Startup registered overlay " + document.record.overlayRegistered + ", not the planned " + planned + ".");
                }
                Save(document);
                return;
            }

            if (type == LogType.Log && message.StartsWith(ContentResolutionLogMarker, StringComparison.Ordinal))
            {
                // 登録の後の行。計画した上書きの登録の行がここまでに無ければ、起動は上書きを重ねていない。
                if (ChecksOverlay(document) && document.record.overlayCheck.Length == 0 && document.policy.overlay.identity.Length != 0)
                {
                    MarkOverlayMismatch(document, "The overlay " + document.policy.overlay.identity + " was planned, but startup did not report registering it.");
                    Save(document);
                }
                return;
            }

            if (type == LogType.Log && message.StartsWith(IntakeLogMarker, StringComparison.Ordinal))
            {
                var scene = ParseToken(message, "scene=");
                if (scene.Length != 0 && !document.record.intake.Contains(scene, StringComparer.Ordinal))
                {
                    document.record.intake = document.record.intake.Append(scene).ToArray();
                    SetOrigin(document, scene, OriginSnapshot, ParseToken(message, "copy="));
                    Save(document);
                }
                return;
            }

            if (type == LogType.Log)
            {
                document.record.sealedLog = message;
                Save(document);
                return;
            }

            var entered = document.record.enteredPlayTime;
            if (entered > 0 && now - entered > StartupObservationSeconds) return;
            if (type == LogType.Exception) document.record.exceptionCount++;
            else document.record.errorCount++;
            if (document.record.firstFailure.Length == 0) document.record.firstFailure = message;
            var firstFailure = document.record.state != nameof(PlayEntryState.StartupFailed);
            document.record.state = nameof(PlayEntryState.StartupFailed);
            Save(document);
            // Warning にする。Error で出すと入口自身の 1 行が観測中の Error 件数に混ざる。
            if (firstFailure) Debug.LogWarning(FormatConsoleLine(document));
        }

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

        /// <summary>snapshot のある Play の後、複製の file が残っていないかを書く。snapshot の無い Play では何もしない。</summary>
        internal static void MarkCopiesRemoved(bool removed)
        {
            var document = Load();
            if (document == null || document.policy.snapshot.Length == 0) return;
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
        /// 閉じるまで分からないので、観測中は返さない）。経路 Source・素通り・候補の digest の無い record は null。record は値を返すだけで cache を書かない。
        /// </summary>
        internal static Launch? LaunchOf(Document? document)
        {
            if (document == null || document.record.observing || document.record.state != nameof(PlayEntryState.EnteredPlay)) return null;
            var record = document.record;
            if (record.revision.Length == 0 || record.revision == Unknown || record.candidateDigest.Length == 0 || document.policy.runPurpose.Length == 0)
                return null;
            return new Launch(document.policy.runPurpose, record.revision, record.candidateDigest, record.bootstrapUnits.ToArray());
        }

        /// <summary>Edit mode に戻った。観測を閉じ、record は読めるまま残す。この呼び出しが観測を閉じた時は、起動の値（<see cref="LaunchOf"/>）を返す。</summary>
        internal static Launch? StopObserving()
        {
            var document = Load();
            if (document == null || !document.record.observing) return null;
            // 起動が要求時解決の行に届かずに終わった Play でも、計画した上書きの登録の行が無ければ食い違いとして残す。
            if (ChecksOverlay(document) && document.record.overlayCheck.Length == 0 && document.policy.overlay.identity.Length != 0
                && document.record.enteredPlayTime > 0)
                MarkOverlayMismatch(document, "The overlay " + document.policy.overlay.identity + " was planned, but startup did not report registering it.");
            document.record.observing = false;
            Save(document);
            return LaunchOf(document);
        }

        // 食い違いは起動の失敗として数える（最初の失敗が無ければこれを最初の失敗にする）。Warning で 1 回出す。
        private static void MarkOverlayMismatch(Document document, string message)
        {
            document.record.overlayCheck = "mismatch";
            if (document.record.firstFailure.Length == 0) document.record.firstFailure = message;
            var first = document.record.state != nameof(PlayEntryState.StartupFailed);
            document.record.state = nameof(PlayEntryState.StartupFailed);
            if (first) Debug.LogWarning(LogPrefix + message);
        }

        internal static string FormatConsoleLine(Document document)
        {
            var policy = document.policy;
            var record = document.record;
            var warnings = policy.warnings.Length == 0 ? "" : " warnings=[" + string.Join(" | ", policy.warnings) + "]";
            return LogPrefix + "policy: purpose=" + policy.runPurpose + " route=" + policy.route + " action=" + policy.action +
                   " rule=" + policy.rule + " keys=" + policy.placedKeys.Length + " reason=\"" + policy.reason + "\"" + warnings +
                   (policy.recoveries.Length == 0 ? "" : " recovery=[" + string.Join(", ", policy.recoveries) + "]") +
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
                   (overlay.reuseRecordFailure.Length == 0 ? "" : " reuseRecordFailure=\"" + overlay.reuseRecordFailure + "\"") +
                   " registered=" + (record.overlayRegistered.Length == 0 ? "none" : record.overlayRegistered) +
                   (record.overlayCheck.Length == 0 ? "" : " check=" + record.overlayCheck);
        }

        private static string Dash(string value) => value.Length == 0 ? "-" : value;

        /// <summary>Console の 1 行の snapshot の部分。宣言（identity、元の path、Dirty、SHA-256）、取り込み、由来、複製の残り、解放の担当。</summary>
        internal static string FormatSnapshot(Document document)
        {
            var policy = document.policy;
            var record = document.record;
            if (policy.snapshot.Length == 0) return "";
            return " | snapshot: declared=[" + string.Join("; ", policy.snapshot.Select(x =>
                       x.identity + (x.active ? "*" : "") + " from " + x.sourcePath + (x.dirty ? " dirty" : "") +
                       " sha256=" + (x.sha256.Length >= 12 ? x.sha256.Substring(0, 12) : x.sha256))) + "]" +
                   " intake=[" + string.Join(", ", record.intake) + "]" +
                   " origins=[" + string.Join(", ", record.origins.Select(x => x.identity + "=" + x.origin)) + "]" +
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

        internal static PlayEntryRecovery ParseRecoveries(Policy policy) =>
            policy.recoveries.Aggregate(PlayEntryRecovery.None,
                (all, name) => Enum.TryParse<PlayEntryRecovery>(name, out var one) ? all | one : all);

        private static Document Create(PlayEntryFacts? facts, PlayEntryPlan plan, PlayEntryState state, bool observing)
        {
            return new Document
            {
                policy = new Policy
                {
                    runPurpose = facts?.RunPurpose ?? "",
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
