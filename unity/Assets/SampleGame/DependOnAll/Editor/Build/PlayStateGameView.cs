#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SampleGame.DependOnAll.Editor.Build
{
    [InitializeOnLoad]
    internal static class PlayStateGameView
    {
        private static IReadOnlyList<PlayStateRow> _rows = Array.Empty<PlayStateRow>();
        private static double _nextRead;
        private static bool _exiting;
        private static readonly string DomainId = Guid.NewGuid().ToString("N");
        private static int _failures;

        internal static int Attempts { get; private set; }
        internal static int Completed { get; private set; }
        internal static int Failures => _failures;
        internal static double FirstAttemptTime { get; private set; }
        internal static double FirstCompletedTime { get; private set; }
        internal static IReadOnlyList<PlayStateRow> LastDrawn { get; private set; } = Array.Empty<PlayStateRow>();
        internal static int Count => Drawers().Length;

        static PlayStateGameView()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            // Script reload during Play does not deliver another EnteredPlayMode event.
            EditorApplication.delayCall += Connect;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                _exiting = false;
                Connect();
            }
            else if (change is PlayModeStateChange.ExitingPlayMode or PlayModeStateChange.EnteredEditMode)
            {
                _exiting = true;
                Disconnect();
            }
        }

        internal static bool ShouldCreate(bool playing, bool exiting, bool batch, bool testRunner, Func<PlayHostState> host) =>
            playing && !exiting && !batch && !testRunner && host() == PlayHostState.Ready;

        private static void Connect()
        {
            try
            {
                var testRunner = PlayEntryDecision.IsTestRunnerScene(
                    Enumerable.Range(0, SceneManager.sceneCount).Select(i => SceneManager.GetSceneAt(i).name));
                if (!ShouldCreate(EditorApplication.isPlaying, _exiting, Application.isBatchMode, testRunner,
                        () => PlayHostAccess.Default.Read().State)) return;
                var view = PlayStateReader.Read();
                if (view.Record.Membership.Text == "現 Play" && view.Record.PlanRule.Text == nameof(PlayEntryRule.TestRunnerScene)) return;
                Attach(Draw, persistent: true);
                _rows = PlayStateRows.GameView(view);
                _nextRead = EditorApplication.timeSinceStartup + 0.5;
                EditorApplication.update -= UpdateRows;
                EditorApplication.update += UpdateRows;
            }
            catch (Exception)
            {
                // Rendering and its setup must not contribute to the startup record's Error/Exception counts.
                _failures++;
            }
        }

        [Serializable]
        private sealed class DrawnRow
        {
            public string key = "";
            public string kind = "";
            public string text = "";
        }

        [Serializable]
        private sealed class Observation
        {
            public string domainId = "";
            public int count;
            public int attempts;
            public int completed;
            public int failures;
            public double firstAttemptTime;
            public double firstCompletedTime;
            public DrawnRow[] drawn = Array.Empty<DrawnRow>();
            public DrawnRow[] expected = Array.Empty<DrawnRow>();
            public bool playing;
        }

        internal static string ReadObservationJson()
        {
            DrawnRow[] Snapshot(IReadOnlyList<PlayStateRow> rows) =>
                rows.Select(row => new DrawnRow { key = row.Key, kind = row.Kind.ToString(), text = row.Text }).ToArray();
            return JsonUtility.ToJson(new Observation
            {
                domainId = DomainId, count = Count, attempts = Attempts, completed = Completed, failures = Failures,
                firstAttemptTime = FirstAttemptTime, firstCompletedTime = FirstCompletedTime,
                drawn = Snapshot(LastDrawn), expected = Snapshot(PlayStateRows.GameView(PlayStateReader.Read())),
                playing = EditorApplication.isPlaying,
            });
        }

        private static PlayStateGameViewGui[] Drawers() => Resources.FindObjectsOfTypeAll<PlayStateGameViewGui>();

        private static PlayStateGameViewGui Attach(Action<EventType> draw, bool persistent)
        {
            var drawers = Drawers();
            PlayStateGameViewGui drawer;
            if (drawers.Length == 0)
            {
                var root = new GameObject("OneStarMaker Play Entry") { hideFlags = HideFlags.HideAndDontSave };
                if (persistent) UnityEngine.Object.DontDestroyOnLoad(root);
                drawer = root.AddComponent<PlayStateGameViewGui>();
            }
            else drawer = drawers[0];
            drawer.Draw = draw;
            return drawer;
        }

        internal static GameObject AttachForTest(Action<EventType> draw) => Attach(draw, persistent: false).gameObject;
        internal static Action<EventType>? CallbackForTest()
        {
            var drawer = Drawers().FirstOrDefault();
            return drawer == null ? null : drawer.Draw;
        }
        internal static void DrawForTest(EventType type, IReadOnlyList<PlayStateRow> rows, Action<PlayStateRow> draw) =>
            DrawRows(type, rows, null, draw);

        private static void UpdateRows()
        {
            if (_exiting || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup < _nextRead) return;
            try { RefreshRows(); }
            catch (Exception) { _failures++; }
        }

        private static void RefreshRows()
        {
            _rows = PlayStateRows.GameView(PlayStateReader.Read());
            _nextRead = EditorApplication.timeSinceStartup + 0.5;
        }

        internal static void Disconnect()
        {
            EditorApplication.update -= UpdateRows;
            foreach (var drawer in Drawers())
                if (drawer != null) UnityEngine.Object.DestroyImmediate(drawer.gameObject);
            if (_failures > 0) Debug.LogWarning("[PlayEntry] GameView display failures: " + _failures);
            _failures = 0;
            Attempts = Completed = 0;
            FirstAttemptTime = FirstCompletedTime = 0;
            LastDrawn = _rows = Array.Empty<PlayStateRow>();
        }

        private static void Draw(EventType type)
        {
            const float x = 12, y = 12, lineHeight = 19;
            var width = Mathf.Min(Screen.width - 2 * x, 720);
            var position = y + 5;
            var rows = _rows;
            DrawRows(type, rows, () => GUI.Box(new Rect(x, y, width, rows.Count * lineHeight + 10), GUIContent.none), row =>
            {
                GUI.Label(new Rect(x + 8, position, width - 16, lineHeight), row.Label + ": " + row.Text);
                position += lineHeight;
            });
        }

        private static void DrawRows(EventType type, IReadOnlyList<PlayStateRow> rows, Action? drawBackground, Action<PlayStateRow> draw)
        {
            if (type != EventType.Repaint) return;
            if (Attempts++ == 0) FirstAttemptTime = EditorApplication.timeSinceStartup;
            if (rows.Count == 0) return;
            try
            {
                drawBackground?.Invoke();
                var drawn = new List<PlayStateRow>(rows.Count);
                foreach (var row in rows)
                {
                    draw(row);
                    drawn.Add(row);
                }
                LastDrawn = drawn;
                if (Completed++ == 0) FirstCompletedTime = EditorApplication.timeSinceStartup;
            }
            catch (Exception) { _failures++; }
        }
    }
}
