#nullable enable

using System;
using System.Linq;
using System.Threading.Tasks;
using OneStarMaker.Build.Selection;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// Play 入口の観測 UI。Toolbar の要素と、RunPurpose・経路の選択、policy / record、回復操作を持つ詳細窓。
    /// <para>
    /// Toolbar の要素は既定で見えるとは限らないので、詳細窓を Editor セッションごとに 1 回、focus を奪わずに開く。Game view の裏に隠れないよう
    /// utility window にする。拒否の時は前面に出すが、dialog にはしない（毎回の popup で Play を止めない）。
    /// </para>
    /// <para>
    /// 宣言の一覧・選択・新しい操作（取得、Verify、回復）は登録（<see cref="PlayHostAccess"/>）が Ready の時だけ出す。登録が使えなくても、
    /// 走っている取得の Cancel と Play の待ちの取消は出す（受理済みの操作の後始末を止めない）。窓全体は無効にしない。
    /// </para>
    /// </summary>
    internal sealed class PlayEntryWindow : EditorWindow
    {
        private const string Title = "OSM Play Entry";
        private const string ToolbarPath = "OSM/Play Entry";
        private const string OpenedThisSessionKey = "OSM.PlayEntry.WindowOpened";
        private Vector2 _scroll;
        private int _shownOperation;

        [MenuItem("Tools/OSM/Play Entry")]
        private static void OpenFromMenu() => Open(focus: true);

        /// <summary>Editor セッションの最初の Play で 1 回だけ、focus を奪わずに開く。</summary>
        internal static void OpenOncePerSession()
        {
            if (SessionState.GetBool(OpenedThisSessionKey, false)) return;
            SessionState.SetBool(OpenedThisSessionKey, true);
            Open(focus: false);
        }

        internal static void ShowBlocked()
        {
            SessionState.SetBool(OpenedThisSessionKey, true);
            Open(focus: true);
        }

        private static void Open(bool focus)
        {
            // 既に開いていれば GetWindow はその窓を返す。focus が偽なら前面に出さない。
            var window = GetWindow<PlayEntryWindow>(utility: true, Title, focus);
            window.minSize = new Vector2(360, 220);
            window.Repaint();
        }

        [MainToolbarElement(ToolbarPath, defaultDockPosition = MainToolbarDockPosition.Middle)]
        public static MainToolbarElement CreateToolbarElement()
        {
            var read = PlayHostAccess.Default.Read();
            var record = PlayEntryRecord.Load()?.record;
            var state = record == null ? "" : " · " + record.state;
            // 登録が Ready でなければ選択を読まず、状態だけを出す（読取の失敗で Toolbar の描画を止めない）。
            var label = read.IsReady ? PlayEntrySettings.RunPurposeOf(read.Host!) + " / " + PlayEntrySettings.Route + state : "Play Entry: " + read.State;
            return new MainToolbarButton(new MainToolbarContent(label, null, "OneStarMaker Play Entry"), () => Open(focus: true));
        }

        internal static void RefreshToolbar() => MainToolbar.Refresh(ToolbarPath);

        private void OnEnable() => PlayEntryRecord.Changed += Repaint;

        private void OnDisable() => PlayEntryRecord.Changed -= Repaint;

        // 取得は非同期で、終わりを知らせる event を持たない。走っている間と、結果が変わった時だけ描き直す。
        private void OnInspectorUpdate()
        {
            if (ContentAcquireLauncher.IsRunning || !PlayEntryInterceptor.IsEntryIdle || _shownOperation != ContentAcquireLauncher.LastOperation) Repaint();
        }

        private void OnGUI()
        {
            var read = PlayHostAccess.Default.Read();
            if (!read.IsReady) EditorGUILayout.HelpBox("The Play entry is not available: " + read.Reason, read.IsUnadopted ? MessageType.Info : MessageType.Error);
            // 走っている操作の取消は登録の状態と経路に依らず先に出す。
            DrawRunningOperations();
            if (read.IsReady) DrawSelection(read.Host!);
            _shownOperation = ContentAcquireLauncher.LastOperation;
            if (read.IsReady) DrawAcquisition(read.Host!);
            EditorGUILayout.Space();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            var document = PlayEntryRecord.Load();
            if (document == null) EditorGUILayout.HelpBox("No Play has been recorded in this Editor session yet.", MessageType.Info);
            else DrawDocument(document);
            EditorGUILayout.EndScrollView();
        }

        private static void DrawSelection(PlayEntryHost host)
        {
            // 入口が取得を待っている間も RunPurpose と経路を変えさせない（待ちの後の判定が別の宣言で走らないように。変えた時は入口が照合で止める）。
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || PlayEntryInterceptor.IsWaitingForAcquisition))
            {
                var purposes = host.Names.ToArray();
                var current = Array.IndexOf(purposes, PlayEntrySettings.RunPurposeOf(host));
                var selected = EditorGUILayout.Popup("Run Purpose", current, purposes);
                if (selected != current) SelectRunPurpose(purposes[selected]);

                var route = (PlayEntryRoute)EditorGUILayout.EnumPopup("Route", PlayEntrySettings.Route);
                if (route != PlayEntrySettings.Route) SelectRoute(route);
            }
            // 選んだ宣言の検証 Play（build → publish → install → Play）。押下の宣言を予約し、OnGUI の後に状態と選択を確かめてから引き受ける。
            using (new EditorGUI.DisabledScope(PlayEntryVerifyReservation.Shared.IsReserved || VerifyPlaySequence.Shared.IsRunning
                                               || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                var name = PlayEntrySettings.RunPurposeOf(host);
                if (GUILayout.Button("Verify Play: " + name))
                {
                    RequestVerify(name, PlayEntryVerifyReservation.ProductPorts());
                    GUIUtility.ExitGUI();
                }
            }
        }

        /// <summary>窓の Run Purpose の選択（窓の popup と、実 Editor の検証の eval が同じ口を使う）。未登録の名前は拒否する。</summary>
        internal static void SelectRunPurpose(string name)
        {
            PlayEntrySettings.SetRunPurpose(PlayHostAccess.RequireDefault(), name);
            RefreshToolbar();
        }

        /// <summary>窓の経路の選択（窓の popup と、実 Editor の検証の eval が同じ口を使う）。</summary>
        internal static void SelectRoute(PlayEntryRoute route)
        {
            PlayEntrySettings.Route = route;
            RefreshToolbar();
        }

        /// <summary>
        /// 窓の Verify と回復の「Verify Play で build」が呼ぶ口。<paramref name="shownDeclaration"/> は押した時に表示していた宣言で、今の選択と
        /// 違えば予約せずに選び直しを案内する。予約できなければ理由を返す（窓は Console に出す）。
        /// </summary>
        internal static string? RequestVerify(string shownDeclaration, PlayEntryVerifyPorts ports)
        {
            var reason = PlayEntryVerifyReservation.Shared.Reserve(shownDeclaration, ports);
            if (reason != null) ports.Report(reason);
            return reason;
        }

        // 受理済みの操作の取消（登録・経路・宣言の一覧に依らず出す）。
        private static void DrawRunningOperations()
        {
            if (ContentAcquireLauncher.IsRunning)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("Content acquisition is running.", EditorStyles.miniLabel);
                    if (GUILayout.Button(new GUIContent("Cancel", CancelTooltip), GUILayout.Width(80))) ContentAcquireLauncher.Cancel();
                }
            }
            if (PlayEntryInterceptor.IsWaitingForAcquisition)
            {
                EditorGUILayout.HelpBox("Play is waiting for this acquisition. Cancel: " + CancelTooltip + " Stop waiting for Play: " + StopWaitingTooltip,
                    MessageType.Info);
                if (GUILayout.Button(new GUIContent("Stop waiting for Play", StopWaitingTooltip))) PlayEntryInterceptor.AbandonWait();
            }
        }

        // 取得の Cancel と Play の待ちの取消を取り違えないための説明（ボタンの tooltip と待ちの間の 1 行）。
        private const string CancelTooltip = "Cancels the acquisition. If another installed base exists, Play starts with it.";
        private const string StopWaitingTooltip = "Stops this Play. The acquisition continues.";

        // 経路が Built の系統の時だけ、取得元から Play の base を取得する操作を出す（入力はボタンの押下だけ）。取消は DrawRunningOperations が出す。
        private static void DrawAcquisition(PlayEntryHost host)
        {
            if (PlayEntrySettings.Route == PlayEntryRoute.Source) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Content Origin", EditorStyles.boldLabel);
            var waiting = PlayEntryInterceptor.IsWaitingForAcquisition;
            // 入口が取得を待っている間は新しい取得を始めさせない（待ちの対象と別の操作の結果で Play が決まらないように）。
            using (new EditorGUI.DisabledScope(ContentAcquireLauncher.IsRunning || EditorApplication.isPlayingOrWillChangePlaymode || waiting))
                if (GUILayout.Button("Acquire content: " + PlayEntrySettings.RunPurposeOf(host))) ContentAcquireLauncher.Start();
            if (ContentAcquireLauncher.IsRunning)
            {
                EditorGUILayout.HelpBox(ContentAcquireLauncher.DescribeProgress(ContentAcquireLauncher.Progress), MessageType.Info);
                // 5 秒は取り消した取得が止まるのを待つ上限で、reload が始まるまでの上限ではない（止まらなければ reload が待つ）。
                EditorGUILayout.LabelField("A script reload cancels this acquisition (waiting up to 5 s for it to stop; if it does not stop, "
                                           + "the reload waits for it). Acquire again after the reload.", EditorStyles.miniLabel);
            }
            var last = ContentAcquireLauncher.LastResult;
            if (last == null) return;
            var succeeded = last.state is nameof(ContentAcquisitionState.Acquired) or nameof(ContentAcquisitionState.AlreadyInstalled);
            EditorGUILayout.HelpBox(ContentAcquireLauncher.Describe(last), succeeded && last.warnings.Length == 0 ? MessageType.Info : MessageType.Warning);
        }

        private static void DrawDocument(PlayEntryRecord.Document document)
        {
            var policy = document.policy;
            var record = document.record;

            if (record.state == nameof(PlayEntryState.Blocked)) EditorGUILayout.HelpBox(policy.reason, MessageType.Warning);
            foreach (var warning in policy.warnings) EditorGUILayout.HelpBox(warning, MessageType.Warning);
            DrawRecoveries(policy);

            EditorGUILayout.LabelField("Policy", EditorStyles.boldLabel);
            Row("Run Purpose", policy.runPurpose);
            Row("Route", policy.route);
            Row("Action", policy.action);
            Row("Rule", policy.rule);
            Row("Reason", policy.reason);
            Row("Written Keys", policy.placedKeys.Length == 0 ? "(none)" : string.Join("\n", policy.placedKeys));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Record", EditorStyles.boldLabel);
            Row("State", record.state);
            Row("Effective Mode", record.effectiveMode);
            Row("Revision", record.revision.Length == 0 ? "-" : record.revision);
            Row("Initializer", record.initializer);
            Row("Errors / Exceptions", record.errorCount + " / " + record.exceptionCount);
            if (record.firstFailure.Length != 0) Row("First Failure", record.firstFailure);
            Row("Directory Sealed", record.sealedLog.Length == 0 ? "not observed" : "observed");
            Row("Variant Profile", record.variantProfileActive ? "active" : "none");
            DrawSnapshot(document);
            DrawOverlay(document);
            DrawRecordAcquisition(document);
        }

        // Play を待たせた取得の欄（取得を伴わない Play は出さない）。
        private static void DrawRecordAcquisition(PlayEntryRecord.Document document)
        {
            var acquisition = document.record.acquisition;
            if (acquisition == null || acquisition.IsEmpty) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Content Acquisition", EditorStyles.boldLabel);
            Row("Trigger", acquisition.trigger.Length == 0 ? "-" : acquisition.trigger);
            Row("Operation", "#" + acquisition.operation + " (" + acquisition.operationId + ")");
            Row("Start", acquisition.startKind);
            Row("State", acquisition.state.Length == 0 ? "running" : acquisition.state + (acquisition.reason.Length == 0 ? "" : ": " + acquisition.reason));
            if (acquisition.revision.Length != 0)
                Row("Target", acquisition.revision + " (" + acquisition.digestAuthority + " digest; target " + acquisition.targetOrigin + ", bytes " +
                              (acquisition.bytesOrigin.Length == 0 ? "none" : acquisition.bytesOrigin) + ")");
            if (acquisition.playRevision.Length != 0) Row("Play Uses", acquisition.playRevision);
        }

        // 上書きの段の欄。作り直せない root は組ごとに全件を出す（Console の 1 行は上限で切る）。
        private static void DrawOverlay(PlayEntryRecord.Document document)
        {
            var overlay = document.policy.overlay;
            var record = document.record;
            if (overlay.state.Length == 0 && record.overlayRegistered.Length == 0) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Local Edits Overlay", EditorStyles.boldLabel);
            Row("State", overlay.state.Length == 0 ? "-" : overlay.state);
            Row("Overlay Roots", overlay.overlayRoots.ToString());
            foreach (var group in new[] { PlayEntryUnbuildableGroup.LoadsFromBase, PlayEntryUnbuildableGroup.FailsOnRequest, PlayEntryUnbuildableGroup.Undetermined })
            {
                var roots = overlay.unbuildable.Where(x => x.group == group.ToString()).ToArray();
                if (roots.Length == 0) continue;
                Row(group.ToString() + " (" + roots.Length + ")", PlayEntryOverlay.GroupMessage(group) + ":\n" + string.Join("\n",
                    roots.Select(x => x.logicalKey + " (" + x.kind + ", " + x.representation + ", " + x.reason + ")")));
            }
            Row("Seconds", "prepare " + overlay.prepareSeconds + " / plan " + overlay.planSeconds + " / reuse check " + overlay.reuseCheckSeconds +
                           " / build " + overlay.buildSeconds);
            if (overlay.identity.Length != 0) Row("Overlay", overlay.identity + "\n" + overlay.contentPath);
            if (overlay.reuseRecordFailure.Length != 0) Row("Reuse Record", overlay.reuseRecordFailure);
            Row("Registered At Startup", record.overlayRegistered.Length == 0 ? "not observed" : record.overlayRegistered);
            if (record.overlayCheck.Length != 0) Row("Plan vs Startup", record.overlayCheck);
        }

        private static void DrawSnapshot(PlayEntryRecord.Document document)
        {
            if (document.policy.snapshot.Length == 0) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Play Snapshot", EditorStyles.boldLabel);
            Row("Declared", string.Join("\n", document.policy.snapshot.Select(x =>
                x.identity + (x.active ? " (active)" : "") + "\n  from " + x.sourcePath + (x.dirty ? " (dirty)" : "") + "\n  sha256 " + x.sha256)));
            Row("Intake", document.record.intake.Length == 0 ? "not observed" : string.Join(", ", document.record.intake));
            Row("Origins", document.record.origins.Length == 0 ? "-" : string.Join("\n",
                document.record.origins.Select(x => x.identity + ": " + x.origin + " (" + x.path + ")")));
            Row("Copies Removed", document.record.copiesRemoved.Length == 0 ? "pending (Play has not ended)" : document.record.copiesRemoved);
            Row("Released By", PlayEntryRecord.ReleaseOwners);
        }

        private static void DrawRecoveries(PlayEntryRecord.Policy policy)
        {
            var recovery = PlayEntryRecord.ParseRecoveries(policy);
            if (recovery == PlayEntryRecovery.None) return;
            // 回復は新しい操作なので、登録が Ready の時だけ出す。
            var read = PlayHostAccess.Default.Read();
            if (!read.IsReady) return;
            using (new EditorGUI.DisabledScope(PlayAsLauncher.CheckEditorState() != null))
            {
                if (recovery.HasFlag(PlayEntryRecovery.EmptyScene) && GUILayout.Button("Play in an empty scene"))
                {
                    // 空 Scene への置き換えと Play の開始で GUI の layout が壊れるので、この OnGUI の後に行う。
                    EditorApplication.delayCall += () => PlayEntryInterceptor.RecoverInEmptyScene();
                    GUIUtility.ExitGUI();
                }
                if (recovery.HasFlag(PlayEntryRecovery.VerifyPlayBuild))
                {
                    // 表示した policy の宣言と今の選択が違えば、別の宣言を build しない（選び直しを案内する）。
                    if (!string.Equals(policy.runPurpose, PlayEntrySettings.RunPurposeOf(read.Host!), StringComparison.Ordinal))
                        EditorGUILayout.HelpBox("This record is for " + policy.runPurpose + ". Select " + policy.runPurpose +
                                                " as the Run Purpose to build it with Verify Play.", MessageType.Info);
                    else if (GUILayout.Button("Build with Verify Play: " + policy.runPurpose))
                    {
                        RequestVerify(policy.runPurpose, PlayEntryVerifyReservation.ProductPorts());
                        GUIUtility.ExitGUI();
                    }
                }
                if (recovery.HasFlag(PlayEntryRecovery.SwitchToSource) && GUILayout.Button("Use the Source route")) SelectRoute(PlayEntryRoute.Source);
                if (recovery.HasFlag(PlayEntryRecovery.SwitchToBuilt) && GUILayout.Button("Use the Built route")) SelectRoute(PlayEntryRoute.Built);
            }
        }

        private static void Row(string label, string value)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel(label);
                var style = EditorStyles.wordWrappedLabel;
                var height = style.CalcHeight(new GUIContent(value), Mathf.Max(120, EditorGUIUtility.currentViewWidth - EditorGUIUtility.labelWidth - 12));
                EditorGUILayout.SelectableLabel(value, style, GUILayout.Height(height));
            }
        }
    }
    /// <summary>窓の Verify の予約の口。test と実 Editor の検証は必要な口（Verify の末端など）だけを差し替える。</summary>
    internal sealed class PlayEntryVerifyPorts
    {
        /// <summary>押下の OnGUI の後に呼ぶ（製品は <c>EditorApplication.delayCall</c>）。</summary>
        internal Action<Action> Schedule { get; set; } = action => action();
        /// <summary>新しい操作の入口の判定（製品は <see cref="PlayHostAccess.ForNewOperation"/>）。未採用は null、未準備・不正は例外。</summary>
        internal Func<PlayEntryHost?> Host { get; set; } = () => null;
        /// <summary>今保存している Run Purpose。</summary>
        internal Func<PlayEntryHost, string> CurrentRunPurpose { get; set; } = PlayEntrySettings.RunPurposeOf;
        /// <summary>引き受けを止める Editor の状態（Play・compile・検証 Play の実行中・入口の待ち）。無ければ null。</summary>
        internal Func<string?> BusyReason { get; set; } = () => null;
        /// <summary>検証 Play の本体（製品は <see cref="VerifyPlayLauncher.VerifyAsync"/> の対話あり）。</summary>
        internal Func<BuildPurposeDeclaration, Task<VerifyPlayOutcome>> Verify { get; set; } =
            _ => throw new InvalidOperationException("Verify is not set.");
        internal Action<string> Report { get; set; } = _ => { };
    }

    /// <summary>
    /// 窓の Verify（常設のボタンと回復のボタン）の予約。押した時の宣言を予約し、OnGUI の後に登録・Editor の状態・選択を確かめ直してから
    /// 検証 Play に渡す。選択が変わった・忙しい時は理由を出して渡さない。予約は 1 つだけで、終わり（例外を含む）に解く。main thread だけで使う。
    /// </summary>
    internal sealed class PlayEntryVerifyReservation
    {
        internal static PlayEntryVerifyReservation Shared { get; } = new();

        private bool _reserved;

        internal bool IsReserved => _reserved;

        /// <summary>予約する。予約しなかった時は理由（予約済み、登録が使えない、表示した宣言が今の選択でない）。</summary>
        internal string? Reserve(string shownDeclaration, PlayEntryVerifyPorts ports)
        {
            if (ports == null) throw new ArgumentNullException(nameof(ports));
            if (_reserved) return "A Verify Play is already reserved.";
            PlayEntryHost? host;
            try { host = ports.Host(); }
            catch (Exception ex) { return "Verify Play is not available: " + ex.Message; }
            if (host == null) return "This project does not use the OSM Play entry.";
            var current = ports.CurrentRunPurpose(host);
            if (!string.Equals(current, shownDeclaration, StringComparison.Ordinal))
                return "The Run Purpose is now " + current + ", not " + shownDeclaration + ". Select " + shownDeclaration + " again to verify it.";
            _reserved = true;
            try { ports.Schedule(() => _ = RunAsync(shownDeclaration, ports)); }
            catch
            {
                _reserved = false;
                throw;
            }
            return null;
        }

        private async Task RunAsync(string declarationName, PlayEntryVerifyPorts ports)
        {
            try
            {
                var host = ports.Host();
                if (host == null)
                {
                    ports.Report("Verify Play for " + declarationName + " was not started: this project does not use the OSM Play entry.");
                    return;
                }
                var busy = ports.BusyReason();
                if (busy != null)
                {
                    ports.Report("Verify Play for " + declarationName + " was not started: " + busy);
                    return;
                }
                var current = ports.CurrentRunPurpose(host);
                if (!string.Equals(current, declarationName, StringComparison.Ordinal))
                {
                    ports.Report("Verify Play for " + declarationName + " was not started: the Run Purpose changed to " + current + ".");
                    return;
                }
                if (!host.TryFind(declarationName, out var declaration))
                {
                    ports.Report("Verify Play for " + declarationName + " was not started: the declaration is not registered.");
                    return;
                }
                var outcome = await ports.Verify(declaration!);
                if (outcome.Kind != VerifyPlayOutcomeKind.PlayRequested) ports.Report("Verify Play " + declarationName + ": " + outcome);
            }
            catch (Exception ex)
            {
                ports.Report("Verify Play for " + declarationName + " failed: " + ex.Message);
            }
            finally
            {
                _reserved = false;
            }
        }

        /// <summary>製品の口。検証の eval は <see cref="PlayEntryVerifyPorts.Verify"/> だけを build しない spy に替えて同じ予約を通す。</summary>
        internal static PlayEntryVerifyPorts ProductPorts() => new()
        {
            Schedule = action => EditorApplication.delayCall += () => action(),
            Host = () => PlayHostAccess.Default.ForNewOperation(),
            CurrentRunPurpose = PlayEntrySettings.RunPurposeOf,
            BusyReason = () => PlayAsLauncher.CheckEditorState()
                               ?? (VerifyPlaySequence.Shared.IsRunning ? "Another Verify Play or From published directory operation is in progress." : null)
                               ?? (PlayEntryInterceptor.IsEntryIdle ? null : "The Play entry is handling a Play; try again after it finishes."),
            Verify = declaration => VerifyPlayLauncher.VerifyAsync(declaration, interactive: true),
            Report = message =>
            {
                Debug.LogWarning(PlayEntryRecord.LogPrefix + message);
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Verify Play", message, "OK");
            },
        };
    }
}
