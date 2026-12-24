#nullable enable

using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    public sealed class PlayEntryMenuRootTests
    {
        [Test]
        public void AllMenusAreUnderOneStarMaker()
        {
            var menus = TypeCache.GetMethodsWithAttribute<MenuItem>()
                .Where(method => method.DeclaringType?.Assembly.GetName().Name is { } name
                    && (name.StartsWith("OneStarMaker.", StringComparison.Ordinal) || name.StartsWith("SampleGame.", StringComparison.Ordinal)))
                .SelectMany(method => method.GetCustomAttributes(typeof(MenuItem), false).Cast<MenuItem>())
                .Select(menu => menu.menuItem).ToArray();
            Assert.That(menus, Does.Contain("OneStarMaker/Play Entry").And.Contain("OneStarMaker/Content/Delivery"));
            Assert.That(menus.All(menu => menu.StartsWith("OneStarMaker/", StringComparison.Ordinal)), Is.True);
            Assert.That(menus.Any(menu => menu.StartsWith("OneStarMaker/Play As/", StringComparison.Ordinal)
                || menu.StartsWith("OneStarMaker/Content/Verify Play/", StringComparison.Ordinal)), Is.False);

            var project = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            var files = Directory.GetFiles(Path.Combine(Application.dataPath, "SampleGame"), "*.cs", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(Path.Combine(Application.dataPath, "OneStarMaker", "Scripts"), "*.cs", SearchOption.AllDirectories))
                .Concat(Directory.GetFiles(Path.Combine(project, "tools"), "*.ps1"));
            var oldRoot = "Tools/" + "OSM/";
            var allowed = new[] { "PlayHostBoundaryTests.cs", "PurposeLaunchSettingsTests.cs" };
            Assert.That(files.Where(file => !allowed.Contains(Path.GetFileName(file)) && File.ReadAllText(file).Contains(oldRoot)).ToArray(), Is.Empty);
        }
    }
}
