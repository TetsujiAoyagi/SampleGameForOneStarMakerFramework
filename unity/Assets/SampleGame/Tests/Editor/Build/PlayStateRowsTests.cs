#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    public sealed class PlayStateRowsTests
    {
        [Test]
        public void EveryViewFieldAppearsInARow()
        {
            var view = new PlayStateView();
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var fields = typeof(PlayStateView).GetProperties(flags).SelectMany(section =>
                section.PropertyType.GetProperties(flags).Where(field => field.PropertyType == typeof(PlayStateValue))
                    .Select(field => section.Name + "." + field.Name));
            var rows = PlayStateRows.Build(view);
            Assert.That(rows.Select(row => row.Key), Is.EquivalentTo(fields));
            var gameKeys = PlayStateRows.GameView(rows).Select(row => row.Key);
            Assert.That(gameKeys, Is.SupersetOf(new[] { "Record.Membership", "Record.State", "Record.PressedAt", "Record.Route",
                "Record.RunPurpose", "Record.PlannedRevision", "Record.WiredRevision" }));
            view.Record.RefusalCode = PlayStateValue.Known("NoCompatibleCandidate");
            Assert.That(PlayStateRows.GameView(view).Select(row => row.Key), Is.SupersetOf(new[] { "Record.Reason", "Record.NextAction" }));
            view.Policy.Host = PlayStateValue.Known("Ready");
            rows = PlayStateRows.Build(view);
            Assert.That(PlayStateRows.Toolbar(rows, false).Select(row => row.Key),
                Is.EqualTo(new[] { "Policy.Route", "Policy.RunPurpose", "Record.Membership", "Record.State" }));
            Assert.That(PlayStateRows.Toolbar(rows, true), Is.EqualTo(PlayStateRows.GameView(rows)));
        }

        [Test]
        public void DisplaysDrawOnlyFromRows()
        {
            var root = Path.Combine(Application.dataPath, "OneStarMaker", "Scripts");
            string Read(string file) => File.ReadAllText(Path.Combine(root, "Editor", "Play", file));
            var window = Read("PlayEntryWindow.cs");
            Assert.That(window, Does.Contain("PlayStateRows.Build(_shownView)"));
            Assert.That(window, Does.Contain("PlayStateRows.Toolbar("));
            foreach (var oldSource in new[] { "PlayEntryRecord.Load", "ContentPinFile.", "ContentBaseSelection.", "ContentOriginSettings.",
                         "ContentDeliverySettings.", "ContentAcquireLauncher.LastResult", "ContentAcquireLauncher.Progress" })
                Assert.That(window, Does.Not.Contain(oldSource));
            var drawer = Read("PlayStateGameView.cs");
            Assert.That(drawer, Does.Contain("PlayStateRows.GameView(PlayStateReader.Read())"));
            Assert.That(drawer, Does.Not.Contain("PlayEntryRecord.").And.Not.Contain("PlayEntrySettings."));
            Assert.That(drawer, Does.Contain("row.Label + \": \" + row.Text"));
            var component = File.ReadAllText(Path.Combine(root, "Runtime", "Bootstrap", "PlayStateGameViewGui.cs"));
            Assert.That(component, Does.Contain("#if UNITY_EDITOR").And.Not.Contain("UnityEditor").And.Not.Contain("PlayStateReader"));
            Assert.That(Read("PlayStateReader.cs"), Does.Not.Contain("ContentCacheStore").And.Not.Contain("ContentRetentionHost"));
        }

        [Test]
        public void ToolbarShowsOnlyTheNonReadyHostState()
        {
            var hosts = new[]
            {
                PlayHostRead.Unadopted(),
                PlayHostRead.NotReady("Registration is in progress."),
                PlayHostRead.Invalid("Registration failed.")
            };
            foreach (var host in hosts)
            {
                var view = new PlayStateView();
                view.Policy.Host = PlayStateValue.Known(host.State.ToString(), host.Refusal!.ForDisplay());
                var rows = PlayStateRows.Build(view);
                Assert.That(rows.Single(row => row.Key == "Policy.Host").Text, Does.Contain(host.Reason).And.Contain("\nNext: "));
                Assert.That(PlayEntryWindow.ToolbarLabel(rows, playing: false), Is.EqualTo("Play Entry: " + host.State));
                Assert.That(PlayEntryWindow.ToolbarLabel(rows, playing: true), Is.EqualTo("Play Entry: " + host.State));
            }
        }

        [Test]
        public void ToolbarRefreshReflectsCurrentSelection()
        {
            var oldPurpose = PlayEntrySettings.StoredRunPurpose;
            var oldRoute = PlayEntrySettings.StoredRoute;
            var host = PlayHostAccess.Default.Read().Require();
            try
            {
                var initial = host.Default.Name;
                var selected = host.Names.First(name => name != initial);
                PlayEntryWindow.SelectRunPurpose(initial);
                PlayEntryWindow.SelectRoute(PlayEntryRoute.Source);
                Assert.That(PlayEntryWindow.ToolbarLabel(), Does.Contain(initial).And.Contain("Source"));
                PlayEntryWindow.SelectRunPurpose(selected);
                PlayEntryWindow.SelectRoute(PlayEntryRoute.Built);
                Assert.That(PlayEntryWindow.ToolbarLabel(), Does.Contain(selected).And.Contain("Built"));
            }
            finally
            {
                EditorUserSettings.SetConfigValue(PlayEntrySettings.RunPurposeKey, oldPurpose);
                EditorUserSettings.SetConfigValue(PlayEntrySettings.RouteKey, oldRoute);
                PlayEntryWindow.RefreshToolbar();
            }
        }
    }
}
