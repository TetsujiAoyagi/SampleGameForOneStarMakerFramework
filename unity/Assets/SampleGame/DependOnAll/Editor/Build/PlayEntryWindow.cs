#nullable enable

using System;
using System.Linq;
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
            var record = PlayEntryRecord.Load()?.record;
            var state = record == null ? "" : " · " + record.state;
            return new MainToolbarButton(
                new MainToolbarContent(PlayEntrySettings.RunPurpose + " / " + PlayEntrySettings.Route + state, null, "OneStarMaker Play Entry"),
                () => Open(focus: true));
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
            DrawSelection();
            _shownOperation = ContentAcquireLauncher.LastOperation;
            DrawAcquisition();
            EditorGUILayout.Space();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            var document = PlayEntryRecord.Load();
            if (document == null) EditorGUILayout.HelpBox("No Play has been recorded in this Editor session yet.", MessageType.Info);
            else DrawDocument(document);
            EditorGUILayout.EndScrollView();
        }

        private static void DrawSelection()
        {
            // 入口が取得を待っている間も RunPurpose と経路を変えさせない（待ちの後の判定が別の宣言で走らないように）。
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || PlayEntryInterceptor.IsWaitingForAcquisition))
            {
                var purposes = SampleGameBuildPurposes.All.Select(x => x.Name).ToArray();
                var current = Array.IndexOf(purposes, PlayEntrySettings.RunPurpose);
                var selected = EditorGUILayout.Popup("Run Purpose", current, purposes);
                if (selected != current)
                {
                    PlayEntrySettings.RunPurpose = purposes[selected];
                    RefreshToolbar();
                }

                var route = (PlayEntryRoute)EditorGUILayout.EnumPopup("Route", PlayEntrySettings.Route);
                if (route != PlayEntrySettings.Route)
                {
                    PlayEntrySettings.Route = route;
                    RefreshToolbar();
                }
            }
        }

        // 取得の Cancel と Play の待ちの取消を取り違えないための説明（ボタンの tooltip と待ちの間の 1 行）。
        private const string CancelTooltip = "Cancels the acquisition. If another installed base exists, Play starts with it.";
        private const string StopWaitingTooltip = "Stops this Play. The acquisition continues.";

        // 経路が Built の系統の時だけ、取得元から Play の base を取得する操作を出す（入力はボタンの押下だけ）。
        private static void DrawAcquisition()
        {
            if (PlayEntrySettings.Route == PlayEntryRoute.Source) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Content Origin", EditorStyles.boldLabel);
            var waiting = PlayEntryInterceptor.IsWaitingForAcquisition;
            using (new EditorGUILayout.HorizontalScope())
            {
                // 入口が取得を待っている間は新しい取得を始めさせない（待ちの対象と別の操作の結果で Play が決まらないように）。
                using (new EditorGUI.DisabledScope(ContentAcquireLauncher.IsRunning || EditorApplication.isPlayingOrWillChangePlaymode || waiting))
                    if (GUILayout.Button("Acquire content: " + PlayEntrySettings.RunPurpose)) ContentAcquireLauncher.Start();
                using (new EditorGUI.DisabledScope(!ContentAcquireLauncher.IsRunning))
                    if (GUILayout.Button(new GUIContent("Cancel", CancelTooltip), GUILayout.Width(80))) ContentAcquireLauncher.Cancel();
            }
            if (waiting)
            {
                EditorGUILayout.HelpBox("Play is waiting for this acquisition. Cancel: " + CancelTooltip + " Stop waiting for Play: " + StopWaitingTooltip,
                    MessageType.Info);
                if (GUILayout.Button(new GUIContent("Stop waiting for Play", StopWaitingTooltip))) PlayEntryInterceptor.AbandonWait();
            }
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
            using (new EditorGUI.DisabledScope(PlayAsLauncher.CheckEditorState() != null))
            {
                if (recovery.HasFlag(PlayEntryRecovery.EmptyScene) && GUILayout.Button("Play in an empty scene"))
                {
                    // 空 Scene への置き換えと Play の開始で GUI の layout が壊れるので、この OnGUI の後に行う。
                    EditorApplication.delayCall += () => PlayEntryInterceptor.RecoverInEmptyScene();
                    GUIUtility.ExitGUI();
                }
                if (recovery.HasFlag(PlayEntryRecovery.VerifyPlayBuild) && GUILayout.Button("Build with Verify Play: " + policy.runPurpose))
                {
                    EditorApplication.delayCall += () => EditorApplication.ExecuteMenuItem(VerifyPlayLauncher.MenuRoot + policy.runPurpose);
                    GUIUtility.ExitGUI();
                }
                if (recovery.HasFlag(PlayEntryRecovery.SwitchToSource) && GUILayout.Button("Use the Source route"))
                {
                    PlayEntrySettings.Route = PlayEntryRoute.Source;
                    RefreshToolbar();
                }
                if (recovery.HasFlag(PlayEntryRecovery.SwitchToBuilt) && GUILayout.Button("Use the Built route"))
                {
                    PlayEntrySettings.Route = PlayEntryRoute.Built;
                    RefreshToolbar();
                }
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
}
