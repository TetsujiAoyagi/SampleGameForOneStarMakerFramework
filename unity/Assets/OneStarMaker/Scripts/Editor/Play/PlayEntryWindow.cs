#nullable enable

using OneStarMaker.Editor.Play.Player;
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

namespace OneStarMaker.Editor.Play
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
        private static IReadOnlyList<PlayStateRow>? _toolbarRows;
        private static double _toolbarExpires;
        private PlayStateView? _shownView;
        private IReadOnlyList<PlayStateRow> _shownRows = Array.Empty<PlayStateRow>();
        private double _viewExpires;
        private bool _viewInvalidated = true;
        private (string Root, string Utc, long Version)? _shownCacheStamp;
        internal (string Root, string Utc, long Version)? LastDrawnCacheStamp { get; private set; }
        internal string[] LastDrawnCacheRows { get; private set; } = Array.Empty<string>();

        [MenuItem("OneStarMaker/Play Entry")]
        private static void OpenFromMenu() => Open(focus: true);

        /// <summary>Editor セッションの最初の Play で 1 回だけ、focus を奪わずに開く。</summary>
        internal static void OpenOncePerSession()
        {
            if (SessionState.GetBool(OpenedThisSessionKey, false)) return;
            if (!PlayHostAccess.Default.ReadForOperation().IsReady) return;
            SessionState.SetBool(OpenedThisSessionKey, true);
            OpenWindow(focus: false);
        }

        internal static void ShowBlocked()
        {
            if (!PlayHostAccess.Default.ReadForOperation().IsReady) return;
            SessionState.SetBool(OpenedThisSessionKey, true);
            OpenWindow(focus: true);
        }

        private static void Open(bool focus)
        {
            var host = PlayHostAccess.Default.ReadForOperation();
            if (!host.IsReady) { Debug.LogWarning(host.Reason); return; }
            OpenWindow(focus);
        }

        private static void OpenWindow(bool focus)
        {
            // 既に開いていれば GetWindow はその窓を返す。focus が偽なら前面に出さない。
            var window = GetWindow<PlayEntryWindow>(utility: true, Title, focus);
            window.minSize = new Vector2(360, 220);
            window.Repaint();
        }

        [MainToolbarElement(ToolbarPath, defaultDockPosition = MainToolbarDockPosition.Middle)]
        public static MainToolbarElement CreateToolbarElement()
        {
            var label = ToolbarLabel();
            return new MainToolbarButton(new MainToolbarContent(label, null, "OneStarMaker Play Entry"), () => Open(focus: true));
        }

        internal static string ToolbarLabel()
        {
            if (_toolbarRows == null || EditorApplication.timeSinceStartup >= _toolbarExpires)
            {
                _toolbarRows = PlayStateRows.Build(PlayStateReader.Read());
                _toolbarExpires = EditorApplication.timeSinceStartup + 0.5;
            }
            return ToolbarLabel(_toolbarRows, EditorApplication.isPlaying);
        }

        internal static string ToolbarLabel(IReadOnlyList<PlayStateRow> rows, bool playing)
        {
            var shown = PlayStateRows.Toolbar(rows, playing);
            if (shown.Count == 1 && shown[0].Key == "Policy.Host")
                return "Play Entry: " + (shown[0].Kind == PlayStateKind.Known ? shown[0].ValueText : shown[0].Kind.ToString());
            return string.Join(" / ", shown.Select(row =>
                playing ? row.Label + ": " + row.Text : row.Text));
        }

        internal static void RefreshToolbar()
        {
            _toolbarRows = null;
            MainToolbar.Refresh(ToolbarPath);
        }

        private void OnEnable() => PlayEntryRecord.Changed += InvalidateView;

        private void OnDisable() => PlayEntryRecord.Changed -= InvalidateView;

        private void InvalidateView()
        {
            _viewInvalidated = true;
            Repaint();
        }

        // 取得は非同期で、終わりを知らせる event を持たない。走っている間と、結果が変わった時だけ描き直す。
        private void OnInspectorUpdate()
        {
            if (_viewInvalidated || EditorApplication.timeSinceStartup >= _viewExpires
                || ContentAcquireLauncher.IsRunning || !PlayEntryInterceptor.IsEntryIdle || _shownOperation != ContentAcquireLauncher.LastOperation) Repaint();
        }

        private void OnGUI()
        {
            var read = PlayHostAccess.Default.Read();
            // Keep the same rows and controls from Layout through the corresponding event and Repaint.
            if (_shownView == null || Event.current.type == EventType.Layout &&
                (_viewInvalidated || EditorApplication.timeSinceStartup >= _viewExpires))
            {
                _shownView = PlayStateReader.Read();
                _shownRows = PlayStateRows.Build(_shownView);
                _shownCacheStamp = CacheWindowController.StampFor(_shownView);
                _viewExpires = EditorApplication.timeSinceStartup + 0.5;
                _viewInvalidated = false;
            }
            var view = _shownView;

            DrawRunningOperations();
            if (read.IsReady)
            {
                DrawSelection(read.Host!);
                DrawAcquisition(read.Host!);
                DrawRecoveries(view, read.Host!);
            }
            _shownOperation = ContentAcquireLauncher.LastOperation;
            if (view.Player.Observation.Kind == PlayStateKind.Unreadable
                && GUILayout.Button("Discard unreadable Player observation location"))
                DiscardObservation(PlayerObservationLocation.Session, () => EditorUtility.DisplayDialog(
                    "Discard Player observation location?", "The unreadable observation location will be removed.", "Discard", "Cancel"),
                    PlayerObservationLocation.Session.EraseUnreadable);

            if (read.IsReady && GUILayout.Button("Open Content Delivery")) ContentDeliveryWindow.Open();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var section in _shownRows.GroupBy(row => row.Section))
            {
                EditorGUILayout.LabelField(section.Key, EditorStyles.boldLabel);
                foreach (var row in section)
                {
                    if (row.Key == "Policy.Host" && !read.IsReady)
                        EditorGUILayout.HelpBox(row.Text, read.IsUnadopted ? MessageType.Info : MessageType.Error);
                    else Row(row.Label, row.Text);
                }
                EditorGUILayout.Space();
            }
            EditorGUILayout.EndScrollView();
            if (Event.current.type == EventType.Repaint)
            {
                LastDrawnCacheStamp = _shownCacheStamp;
                LastDrawnCacheRows = _shownRows.Where(row => row.Key == "Policy.CacheObservation").Select(row => row.Text).ToArray();
            }
        }

        internal static void DiscardObservation(PlayerObservationLocation location, Func<bool> confirm, Action eraseUnreadable)
        {
            location.Read(out var problem);
            if (problem.Length != 0 && confirm()) eraseUnreadable();
        }

        private static void DrawSelection(PlayEntryHost host)
        {
            // 入口が取得を待っている間も RunPurpose と経路を変えさせない（待ちの後の判定が別の宣言で走らないように。変えた時は入口が照合で止める）。
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || PlayEntryInterceptor.IsWaitingForAcquisition))
            {
                var purposes = host.Names.ToArray();
                var current = Array.IndexOf(purposes, PlayEntrySettings.RunPurposeOf(host));
                var selected = EditorGUILayout.Popup("Run Purpose", current, purposes);
                if (selected != current && selected >= 0 && selected < purposes.Length) SelectRunPurpose(purposes[selected]);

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
            var read = PlayHostAccess.Default.ReadForOperation();
            if (!read.IsReady) { Debug.LogWarning(read.Reason); return; }
            PlayEntrySettings.SetRunPurpose(read.Host!, name);
            RefreshSelection();
        }

        /// <summary>窓の経路の選択（窓の popup と、実 Editor の検証の eval が同じ口を使う）。</summary>
        internal static void SelectRoute(PlayEntryRoute route)
        {
            var read = PlayHostAccess.Default.ReadForOperation();
            if (!read.IsReady) { Debug.LogWarning(read.Reason); return; }
            PlayEntrySettings.Route = route;
            RefreshSelection();
        }

        private static void RefreshSelection()
        {
            RefreshToolbar();
            foreach (var window in Resources.FindObjectsOfTypeAll<PlayEntryWindow>())
                if (window != null) window.InvalidateView();
        }

        /// <summary>
        /// 窓の Verify と回復の「Verify Play で build」が呼ぶ口。<paramref name="shownDeclaration"/> は押した時に表示していた宣言で、今の選択と
        /// 違えば予約せずに選び直しを案内する。予約できなければ理由を返す（窓は Console に出す）。
        /// </summary>
        internal static string? RequestVerify(string shownDeclaration, PlayEntryVerifyPorts ports)
        {
            var refusal = PlayEntryVerifyReservation.Shared.Reserve(shownDeclaration, ports);
            if (refusal != null) PlayEntryVerifyReservation.Report(ports, shownDeclaration, refusal);
            return refusal?.Reason;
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
        }

        private static void DrawRecoveries(PlayStateView view, PlayEntryHost host)
        {
            var recovery = view.AvailableRecoveries;
            if (recovery == PlayEntryRecovery.None) return;
            using (new EditorGUI.DisabledScope(PlayAsLauncher.CheckEditorState() != null))
            {
                if (recovery.HasFlag(PlayEntryRecovery.EmptyScene) && GUILayout.Button("Play in an empty scene"))
                {
                    EditorApplication.delayCall += () => PlayEntryInterceptor.RecoverInEmptyScene();
                    GUIUtility.ExitGUI();
                }
                if (recovery.HasFlag(PlayEntryRecovery.VerifyPlayBuild))
                {
                    var declaration = view.RecoveryDeclaration;
                    if (!string.Equals(declaration, PlayEntrySettings.RunPurposeOf(host), StringComparison.Ordinal))
                        EditorGUILayout.HelpBox("This record is for " + declaration + ". Select " + declaration +
                                                " as the Run Purpose to build it with Verify Play.", MessageType.Info);
                    else if (GUILayout.Button("Build with Verify Play: " + declaration))
                    {
                        var ports = PlayEntryVerifyReservation.ProductPorts();
                        var refusal = PlayEntryVerifyReservation.Shared.Reserve(declaration, ports, view.PressId, view.LegacyRecord);
                        if (refusal != null) PlayEntryVerifyReservation.Report(ports, declaration, refusal);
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
}
