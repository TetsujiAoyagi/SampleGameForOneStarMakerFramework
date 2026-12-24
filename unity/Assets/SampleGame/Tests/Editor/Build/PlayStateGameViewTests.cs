#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;
using UnityEngine;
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
        public void OneDrawerAndNoStartupFailure()
        {
            var root = Path.Combine(Application.dataPath, "SampleGame", "DependOnAll");
            var source = File.ReadAllText(Path.Combine(root, "Editor", "Build", "PlayStateGameView.cs")) +
                File.ReadAllText(Path.Combine(root, "PlayStateGameViewGui.cs"));
            foreach (var begin in new[] { "GUILayout.", "BeginArea(", "BeginVertical(", "BeginHorizontal(", "BeginGroup(", "BeginScrollView(" })
                Assert.That(source, Does.Not.Contain(begin));

            var before = PlayEntryRecord.LoadJson();
            var view = new PlayStateView();
            var rows = PlayStateRows.GameView(view);
            var firstCallbackCalls = 0;
            var replacementCalls = 0;
            var drawn = rows.Select(row => row.Key).ToArray();
            try
            {
                var drawer = PlayStateGameView.AttachForTest(_ => firstCallbackCalls++);
                Assert.That(drawer.hideFlags, Is.EqualTo(HideFlags.HideAndDontSave));
                Assert.That(PlayStateGameView.AttachForTest(_ => firstCallbackCalls++), Is.SameAs(drawer));
                Assert.That(PlayStateGameView.Count, Is.EqualTo(1));
                // A reload drops the delegates. Reconnecting finds the existing component.
                PlayStateGameView.AttachForTest(type => PlayStateGameView.DrawForTest(type, rows, _ => replacementCalls++));
                var callback = PlayStateGameView.CallbackForTest()!;
                callback(EventType.Layout);
                Assert.That(PlayStateGameView.Attempts, Is.Zero);
                callback(EventType.Repaint);
                Assert.That(PlayStateGameView.Completed, Is.EqualTo(1));
                Assert.That(replacementCalls, Is.EqualTo(rows.Count));
                Assert.That(firstCallbackCalls, Is.Zero);
                Assert.That(PlayStateGameView.LastDrawn.Select(row => row.Key), Is.EqualTo(drawn));

                PlayStateGameView.DrawForTest(EventType.Repaint, rows, _ => throw new InvalidOperationException("draw failed"));
                Assert.That(PlayStateGameView.Attempts, Is.EqualTo(2));
                Assert.That(PlayStateGameView.Completed, Is.EqualTo(1));
                Assert.That(PlayStateGameView.Failures, Is.EqualTo(1));
                Assert.That(PlayEntryRecord.LoadJson(), Is.EqualTo(before));
                var script = drawer.GetComponents<MonoBehaviour>().Single();
                foreach (var message in new[] { "Update", "FixedUpdate", "LateUpdate" })
                    Assert.That(script.GetType().GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), Is.Null);
                LogAssert.NoUnexpectedReceived();
            }
            finally { PlayStateGameView.Disconnect(); }
            Assert.That(PlayStateGameView.Count, Is.Zero);
        }
    }
}
