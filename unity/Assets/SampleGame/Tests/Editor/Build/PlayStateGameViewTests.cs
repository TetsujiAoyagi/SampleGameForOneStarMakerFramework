#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using SampleGame.DependOnAll.Editor.Build;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SampleGame.Tests.Editor.Build
{
    public sealed class PlayStateGameViewTests
    {
        [Test]
        public void CreatedOnlyWhenReady()
        {
            foreach (PlayHostState host in Enum.GetValues(typeof(PlayHostState)))
            foreach (var batch in new[] { false, true })
            foreach (var test in new[] { false, true })
            {
                var reads = 0;
                var created = PlayStateGameView.ShouldCreate(true, false, batch, test, () => { reads++; return host; });
                Assert.That(created, Is.EqualTo(host == PlayHostState.Ready && !batch && !test));
                Assert.That(reads, Is.EqualTo(batch || test ? 0 : 1));
            }

            Assert.That(PlayStateGameView.ShouldCreate(false, false, false, false, () => throw new AssertionException("Edit Mode")), Is.False);
            Assert.That(PlayStateGameView.ShouldCreate(true, true, false, false, () => throw new AssertionException("Exiting Play Mode")), Is.False);
        }

        [Test]
        public void TestRunnerAdapterDoesNotHideOrdinaryPrefixedScene()
        {
            using (var scenes = new PlayRunnerTestScenes())
            {
                var scene = scenes.Create("InitTestSceneHarbor");
                Assert.That(scene.name, Is.EqualTo("InitTestSceneHarbor"));
                Assert.That(PlayTestRunner.IsRunnerScene(scene), Is.False);
                Assert.That(PlayStateGameView.ShouldCreate(true, false, false, PlayTestRunner.IsRunnerScene(scene),
                    () => PlayHostState.Ready), Is.True);
            }
        }

        [Test]
        public void OneDrawerAndNoStartupFailure()
        {
            var root = Path.Combine(Application.dataPath, "OneStarMaker", "Scripts");
            var source = File.ReadAllText(Path.Combine(root, "Editor", "Play", "PlayStateGameView.cs")) +
                File.ReadAllText(Path.Combine(root, "Runtime", "Bootstrap", "PlayStateGameViewGui.cs"));
            foreach (var begin in new[] { "GUILayout.", "BeginArea(", "BeginVertical(", "BeginHorizontal(", "BeginGroup(", "BeginScrollView(" })
                Assert.That(source, Does.Not.Contain(begin));

            var before = PlayEntryRecord.LoadJson();
            var view = new PlayStateView();
            var reads = 0;
            var playing = true;
            var subscribed = false;
            var failDraw = false;
            var now = 1.0;
            var inputs = new PlayStateGameView.Inputs
            {
                Playing = () => playing, Batch = () => false, TestRunner = () => false, Host = () => PlayHostState.Ready,
                Read = () => { reads++; return view; }, Now = () => now, UpdateSubscription = state => subscribed = state,
                Draw = (type, rows) => PlayStateGameView.DrawRows(type, rows, null, _ =>
                {
                    if (failDraw) throw new InvalidOperationException("draw failed");
                }),
            };
            void Notify(PlayModeStateChange change) => PlayStateGameView.OnPlayModeStateChanged(change, inputs);
            try
            {
                Notify(PlayModeStateChange.EnteredPlayMode);
                var (drawer, draw) = PlayStateGameView.DrawerForTest();
                Assert.That(drawer!.hideFlags, Is.EqualTo(HideFlags.HideAndDontSave));
                Notify(PlayModeStateChange.EnteredPlayMode);
                Assert.That(PlayStateGameView.DrawerForTest().Root, Is.SameAs(drawer));
                Assert.That(PlayStateGameView.Count, Is.EqualTo(1));
                Assert.That(subscribed, Is.True);
                Assert.That(reads, Is.EqualTo(2));
                draw!(EventType.Layout);
                Assert.That(PlayStateGameView.Attempts, Is.Zero);
                draw(EventType.Repaint);
                Assert.That(PlayStateGameView.Completed, Is.EqualTo(1));

                view.Record.RunPurpose = PlayStateValue.Known("after reload");
                PlayStateGameView.LoseDomainCallbacksForTest();
                Assert.That(PlayStateGameView.DrawerForTest().Draw, Is.Null);
                PlayStateGameView.ConnectAfterReload(inputs);
                var (reconnected, drawAfterReload) = PlayStateGameView.DrawerForTest();
                Assert.That(reconnected, Is.SameAs(drawer));
                drawAfterReload!(EventType.Repaint);
                Assert.That(PlayStateGameView.LastDrawn.Single(row => row.Key == "Record.RunPurpose").Text, Is.EqualTo("after reload"));
                Assert.That(reads, Is.EqualTo(3));

                view.Record.RunPurpose = PlayStateValue.Known("updated");
                PlayStateGameView.UpdateRows(inputs);
                Assert.That(reads, Is.EqualTo(3));
                now += 1;
                drawAfterReload(EventType.Repaint);
                Assert.That(reads, Is.EqualTo(3));
                Assert.That(PlayStateGameView.LastDrawn.Single(row => row.Key == "Record.RunPurpose").Text, Is.EqualTo("after reload"));
                PlayStateGameView.UpdateRows(inputs);
                drawAfterReload(EventType.Repaint);
                Assert.That(reads, Is.EqualTo(4));
                Assert.That(PlayStateGameView.LastDrawn.Single(row => row.Key == "Record.RunPurpose").Text, Is.EqualTo("updated"));

                failDraw = true;
                drawAfterReload(EventType.Repaint);
                Assert.That(PlayStateGameView.Attempts, Is.EqualTo(5));
                Assert.That(PlayStateGameView.Completed, Is.EqualTo(4));
                Assert.That(PlayStateGameView.Failures, Is.EqualTo(1));
                Assert.That(PlayEntryRecord.LoadJson(), Is.EqualTo(before));
                var script = drawer.GetComponents<MonoBehaviour>().Single();
                foreach (var message in new[] { "Update", "FixedUpdate", "LateUpdate" })
                    Assert.That(script.GetType().GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), Is.Null);
                LogAssert.NoUnexpectedReceived();
                UnityEngine.Object.DestroyImmediate(drawer);
                PlayStateGameView.ConnectAfterReload(inputs);
                Assert.That(PlayStateGameView.Count, Is.EqualTo(1));
                Notify(PlayModeStateChange.ExitingPlayMode);
                Assert.That(subscribed, Is.False);
                PlayStateGameView.ConnectAfterReload(inputs);
                Assert.That(PlayStateGameView.Count, Is.Zero);
                playing = false;
                Notify(PlayModeStateChange.EnteredEditMode);
                PlayStateGameView.ConnectAfterReload(inputs);
                Assert.That(PlayStateGameView.Count, Is.Zero);
            }
            finally { Notify(PlayModeStateChange.EnteredEditMode); }
        }
    }

    internal sealed class PlayRunnerTestScenes : IDisposable
    {
        private readonly SceneSetup[] _previous = EditorSceneManager.GetSceneManagerSetup();
        private readonly NewSceneSetup _untitledSetup;
        private readonly string _folder;

        internal PlayRunnerTestScenes()
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
                Assert.That(SceneManager.GetSceneAt(i).isDirty, Is.False, "The test needs a clean Scene setup.");
            var active = SceneManager.GetActiveScene();
            _untitledSetup = active.IsValid() && active.rootCount != 0
                ? NewSceneSetup.DefaultGameObjects : NewSceneSetup.EmptyScene;
            var guid = AssetDatabase.CreateFolder("Assets", "OsmRunner-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            _folder = AssetDatabase.GUIDToAssetPath(guid);
            Assert.That(_folder, Is.Not.Empty);
        }

        internal Scene Create(string name)
        {
            // EditMode can start in an untitled Scene, which Unity cannot keep open when creating additively.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Assert.That(EditorSceneManager.SaveScene(scene, $"{_folder}/{name}.unity"), Is.True);
            return scene;
        }

        public void Dispose()
        {
            try
            {
                if (_previous.Any(scene => scene.isActive) && _previous.All(scene => !string.IsNullOrEmpty(scene.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(_previous);
                else
                    EditorSceneManager.NewScene(_untitledSetup, NewSceneMode.Single);
            }
            finally
            {
                Assert.That(AssetDatabase.DeleteAsset(_folder), Is.True, "The temporary Scene folder must be removed.");
            }
        }
    }
}
