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
        private static (string Root, string Utc, long Version)? _cacheStamp;

        internal static int Attempts { get; private set; }
        internal static int Completed { get; private set; }
        internal static int Failures => _failures;
        internal static double FirstAttemptTime { get; private set; }
        internal static double FirstCompletedTime { get; private set; }
        internal static IReadOnlyList<PlayStateRow> LastDrawn { get; private set; } = Array.Empty<PlayStateRow>();
        internal static int Count => Drawers().Length;
        internal static (string Root, string Utc, long Version)? LastDrawnCacheStamp { get; private set; }

        internal sealed class Inputs
        {
            internal Func<bool> Playing { get; set; } = () => EditorApplication.isPlaying;
            internal Func<bool> Batch { get; set; } = () => Application.isBatchMode;
            internal Func<bool> TestRunner { get; set; } = () => PlayEntryDecision.IsTestRunnerScene(
                Enumerable.Range(0, SceneManager.sceneCount).Select(i => SceneManager.GetSceneAt(i).name));
            internal Func<PlayHostState> Host { get; set; } = () => PlayHostAccess.Default.Read().State;
            internal Func<PlayStateView> Read { get; set; } = PlayStateReader.Read;
            internal Func<double> Now { get; set; } = () => EditorApplication.timeSinceStartup;
            internal Action<bool> UpdateSubscription { get; set; } = SetUpdateSubscription;
            internal Action<EventType, IReadOnlyList<PlayStateRow>> Draw { get; set; } = DrawGui;
        }

        private static readonly Inputs EditorInputs = new();

        static PlayStateGameView()
        {
            EditorApplication.playModeStateChanged += change => OnPlayModeStateChanged(change, EditorInputs);
            // Script reload during Play does not deliver another EnteredPlayMode event.
            EditorApplication.delayCall += () => ConnectAfterReload(EditorInputs);
        }

        private static void SetUpdateSubscription(bool subscribe)
        {
            EditorApplication.update -= OnEditorUpdate;
            if (subscribe) EditorApplication.update += OnEditorUpdate;
        }

        private static void OnEditorUpdate() => UpdateRows(EditorInputs);

        internal static void OnPlayModeStateChanged(PlayModeStateChange change, Inputs inputs)
        {
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                _exiting = false;
                ConnectAfterReload(inputs);
            }
            else if (change is PlayModeStateChange.ExitingPlayMode or PlayModeStateChange.EnteredEditMode)
            {
                _exiting = true;
                Disconnect(inputs);
            }
        }

        internal static bool ShouldCreate(bool playing, bool exiting, bool batch, bool testRunner, Func<PlayHostState> host) =>
            playing && !exiting && !batch && !testRunner && host() == PlayHostState.Ready;

        internal static void ConnectAfterReload(Inputs inputs)
        {
            try
            {
                if (!ShouldCreate(inputs.Playing(), _exiting, inputs.Batch(), inputs.TestRunner(), inputs.Host)) return;
                var view = inputs.Read();
                if (view.Record.Membership.Text == "現 Play" && view.Record.PlanRule.Text == nameof(PlayEntryRule.TestRunnerScene)) return;
                Attach(type => inputs.Draw(type, _rows), persistent: EditorApplication.isPlaying);
                SetRows(view);
                _nextRead = inputs.Now() + 0.5;
                inputs.UpdateSubscription(true);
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

        internal static (GameObject? Root, Action<EventType>? Draw) DrawerForTest()
        {
            var drawer = Drawers().FirstOrDefault();
            return drawer == null ? (null, null) : (drawer.gameObject, drawer.Draw);
        }

        internal static void LoseDomainCallbacksForTest()
        {
            foreach (var drawer in Drawers())
                if (drawer != null) drawer.Draw = null;
            _rows = Array.Empty<PlayStateRow>();
        }

        internal static void UpdateRows(Inputs inputs)
        {
            if (_exiting || !inputs.Playing() || inputs.Now() < _nextRead) return;
            try
            {
                SetRows(inputs.Read());
                _nextRead = inputs.Now() + 0.5;
            }
            catch (Exception) { _failures++; }
        }

        private static void SetRows(PlayStateView view)
        {
            _rows = PlayStateRows.GameView(view);
            _cacheStamp = CacheWindowController.StampFor(view);
        }

        private static void Disconnect(Inputs inputs)
        {
            inputs.UpdateSubscription(false);
            foreach (var drawer in Drawers())
                if (drawer != null) UnityEngine.Object.DestroyImmediate(drawer.gameObject);
            if (_failures > 0) Debug.LogWarning("[PlayEntry] GameView display failures: " + _failures);
            _failures = 0;
            Attempts = Completed = 0;
            FirstAttemptTime = FirstCompletedTime = 0;
            LastDrawn = _rows = Array.Empty<PlayStateRow>();
            LastDrawnCacheStamp = _cacheStamp = null;
        }

        private static void DrawGui(EventType type, IReadOnlyList<PlayStateRow> rows)
        {
            const float x = 12, y = 12, lineHeight = 19;
            var width = Mathf.Min(Screen.width - 2 * x, 720);
            var position = y + 5;
            var before = Completed;
            DrawRows(type, rows, () => GUI.Box(new Rect(x, y, width, rows.Count * lineHeight + 10), GUIContent.none), row =>
            {
                GUI.Label(new Rect(x + 8, position, width - 16, lineHeight), row.Label + ": " + row.Text);
                position += lineHeight;
            });
            if (Completed != before) LastDrawnCacheStamp = _cacheStamp;
        }

        internal static void DrawRows(EventType type, IReadOnlyList<PlayStateRow> rows, Action? drawBackground, Action<PlayStateRow> draw)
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
