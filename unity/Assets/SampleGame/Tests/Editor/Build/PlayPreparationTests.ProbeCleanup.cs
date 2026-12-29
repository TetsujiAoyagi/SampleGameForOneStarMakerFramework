#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    public sealed partial class PlayPreparationTests
    {
        [TestCase("marker")]
        [TestCase("save-null")]
        [TestCase("save-throws")]
        [TestCase("prepare")]
        [TestCase("stale-unimported")]
        [TestCase("saved-delete-false")]
        [TestCase("root-meta-delete-fails")]
        [TestCase("root-delete-fails")]
        [TestCase("operation-and-cleanup-fail")]
        [TestCase("linked-parent")]
        [TestCase("standalone-meta")]
        [TestCase("wrong-marker")]
        [TestCase("unexpected-file")]
        [TestCase("delete-true-leaves-root")]
        public void ProbeCleanup(string scenario)
        {
            using var workspace = new ProbeCleanupWorkspace();
            switch (scenario)
            {
                case "marker":
                case "save-null":
                case "save-throws":
                case "prepare":
                    ProbeRecoversAfterOperationFailure(workspace, scenario);
                    break;
                case "stale-unimported":
                case "saved-delete-false":
                    ProbeRemovesWhenAssetDeleteReturnsFalse(workspace, scenario);
                    break;
                case "root-meta-delete-fails":
                case "root-delete-fails":
                    ProbeStopsAtFailedDirectDelete(workspace, scenario);
                    break;
                case "operation-and-cleanup-fail":
                    ProbeReportsBothFailures(workspace);
                    break;
                default:
                    ProbeRefusesUnsafeCleanup(workspace, scenario);
                    break;
            }
        }

        private static void ProbeRecoversAfterOperationFailure(ProbeCleanupWorkspace workspace, string scenario)
        {
            var error = new InvalidOperationException(scenario);
            var hooks = new SmokeProbeScope.TestHooks();
            GameObject? saveSource = null;
            var saveCalls = 0;
            if (scenario == "marker")
                hooks.AfterMarker = () =>
                {
                    Assert.That(File.ReadAllText(workspace.Marker), Is.EqualTo(ProbeCleanupWorkspace.OwnerValue));
                    Assert.That(AssetDatabase.IsValidFolder(workspace.Root), Is.False);
                    throw error;
                };
            if (scenario == "save-null" || scenario == "save-throws")
                hooks.SavePrefab = (source, _) =>
                {
                    ++saveCalls;
                    saveSource = source;
                    if (scenario == "save-throws")
                        throw error;
                    return null;
                };

            var thrown = Assert.Throws<InvalidOperationException>(() => workspace.Run(hooks, path =>
            {
                Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(path) != null, Is.True);
                throw error;
            }));
            if (scenario == "save-null")
                Assert.That(thrown!.Message, Does.Contain(workspace.Prefab));
            else
                Assert.That(thrown, Is.SameAs(error));
            if (scenario == "save-null" || scenario == "save-throws")
            {
                Assert.That(saveCalls, Is.EqualTo(1));
                Assert.That(saveSource == null, Is.True, "The probe GameObject should be destroyed.");
            }
            Assert.That(workspace.BuildCalls, Is.EqualTo(scenario == "prepare" ? 1 : 0));
            workspace.AssertAbsent();
            workspace.AssertRestarts();
        }

        private static void ProbeRemovesWhenAssetDeleteReturnsFalse(ProbeCleanupWorkspace workspace, string scenario)
        {
            var unimported = scenario == "stale-unimported";
            if (unimported)
            {
                workspace.WriteMarker();
                Assert.That(AssetDatabase.IsValidFolder(workspace.Root), Is.False);
            }

            var deletions = new List<string>();
            var expectedSavedDeletions = new List<string>();
            var assetDeletes = 0;
            var hooks = new SmokeProbeScope.TestHooks
            {
                DeleteAsset = path =>
                {
                    Assert.That(path, Is.EqualTo(workspace.Root));
                    Assert.That(Directory.Exists(workspace.DiskRoot), Is.True);
                    ++assetDeletes;
                    return false;
                },
                DeleteFile = path => { deletions.Add(Path.GetFileName(path)); File.Delete(path); }
            };
            workspace.AssertRestarts(hooks, () =>
            {
                if (unimported)
                    Assert.That(deletions, Is.EqualTo(new[] { ".bs4-fixture-owner" }), "Stale probe should be gone before preparation.");
                else
                {
                    expectedSavedDeletions.Add("Bs4Probe.prefab");
                    if (File.Exists(Path.Combine(workspace.DiskRoot, "Bs4Probe.prefab.meta")))
                        expectedSavedDeletions.Add("Bs4Probe.prefab.meta");
                    File.WriteAllText(workspace.Marker + ".meta", "test marker sidecar");
                    expectedSavedDeletions.Add(".bs4-fixture-owner.meta");
                    if (File.Exists(workspace.RootMeta))
                        expectedSavedDeletions.Add("Probe.meta");
                    expectedSavedDeletions.Add(".bs4-fixture-owner");
                }
            });
            Assert.That(assetDeletes, Is.EqualTo(unimported ? 2 : 1));
            if (!unimported)
                Assert.That(deletions, Is.EqualTo(expectedSavedDeletions));
            workspace.AssertRestarts();
        }

        private static void ProbeStopsAtFailedDirectDelete(ProbeCleanupWorkspace workspace, string scenario)
        {
            Assert.That(AssetDatabase.CreateFolder(workspace.Parent, "Probe"), Is.Not.Empty);
            workspace.WriteMarker();
            var error = new IOException(scenario);
            var rootMetaFailure = scenario == "root-meta-delete-fails";
            var originalMeta = File.ReadAllBytes(workspace.RootMeta);
            var generations = 0;
            var failOnce = true;
            var hooks = new SmokeProbeScope.TestHooks
            {
                AfterMarker = () => ++generations,
                DeleteAsset = _ => false,
                DeleteFile = path =>
                {
                    if (rootMetaFailure && failOnce && path == workspace.RootMeta)
                    {
                        failOnce = false;
                        throw error;
                    }
                    File.Delete(path);
                },
                DeleteDirectory = path =>
                {
                    if (!rootMetaFailure)
                        throw error;
                    Directory.Delete(path);
                }
            };

            Assert.That(Assert.Throws<IOException>(() => workspace.Run(hooks)), Is.SameAs(error));
            Assert.That(generations, Is.Zero);
            Assert.That(workspace.BuildCalls, Is.Zero);
            if (rootMetaFailure)
            {
                Assert.That(File.ReadAllBytes(workspace.RootMeta), Is.EqualTo(originalMeta));
                Assert.That(File.ReadAllText(workspace.Marker), Is.EqualTo(ProbeCleanupWorkspace.OwnerValue));
                workspace.AssertRestarts(hooks);
                Assert.That(generations, Is.EqualTo(1));
            }
            else
            {
                Assert.That(Directory.GetFileSystemEntries(workspace.DiskRoot), Is.Empty);
                Assert.That(File.Exists(workspace.RootMeta), Is.False);
                Assert.That(Assert.Throws<InvalidOperationException>(() => workspace.Run(hooks))!.Message, Does.Contain("ownership marker"));
                Assert.That(generations, Is.Zero);
                Assert.That(workspace.BuildCalls, Is.Zero);
                Assert.That(Directory.GetFileSystemEntries(workspace.DiskRoot), Is.Empty);
            }
        }

        private static void ProbeReportsBothFailures(ProbeCleanupWorkspace workspace)
        {
            var operation = new InvalidOperationException("after marker");
            var cleanup = new IOException("marker deletion");
            var hooks = new SmokeProbeScope.TestHooks
            {
                AfterMarker = () => throw operation,
                DeleteAsset = _ => false,
                DeleteFile = _ => throw cleanup
            };
            var thrown = Assert.Throws<AggregateException>(() => workspace.Run(hooks));
            Assert.That(thrown!.InnerExceptions, Is.EqualTo(new Exception[] { operation, cleanup }));
            Assert.That(workspace.BuildCalls, Is.Zero);
            Assert.That(File.ReadAllText(workspace.Marker), Is.EqualTo(ProbeCleanupWorkspace.OwnerValue));
            workspace.AssertRestarts();
        }

        private static void ProbeRefusesUnsafeCleanup(ProbeCleanupWorkspace workspace, string scenario)
        {
            var generations = 0;
            var deleteCalls = 0;
            var hooks = new SmokeProbeScope.TestHooks
            {
                AfterMarker = () => ++generations,
                DeleteAsset = _ => { ++deleteCalls; return true; }
            };
            var untouched = Path.Combine(workspace.DiskParent, "untouched.txt");
            var reason = "link";
            switch (scenario)
            {
                case "linked-parent":
                    hooks.GetAttributes = path => path == workspace.DiskParent
                        ? FileAttributes.Directory | FileAttributes.ReparsePoint : File.GetAttributes(path);
                    break;
                case "standalone-meta":
                    untouched = workspace.RootMeta;
                    reason = "unowned folder meta";
                    break;
                case "wrong-marker":
                    Directory.CreateDirectory(workspace.DiskRoot);
                    untouched = workspace.Marker;
                    reason = "ownership marker";
                    break;
                case "unexpected-file":
                    workspace.WriteMarker();
                    untouched = Path.Combine(workspace.DiskRoot, "unrelated.txt");
                    reason = "Unexpected entry";
                    break;
                case "delete-true-leaves-root":
                    workspace.WriteMarker();
                    reason = "remains after cleanup";
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(scenario), scenario, null);
            }
            File.WriteAllText(untouched, "preserve this");

            Assert.That(Assert.Throws<InvalidOperationException>(() => workspace.Run(hooks))!.Message, Does.Contain(reason));
            Assert.That(generations, Is.Zero);
            Assert.That(workspace.BuildCalls, Is.Zero);
            Assert.That(deleteCalls, Is.EqualTo(scenario == "delete-true-leaves-root" ? 1 : 0));
            Assert.That(File.ReadAllText(untouched), Is.EqualTo("preserve this"));
            if (scenario == "linked-parent" || scenario == "standalone-meta")
                Assert.That(Directory.Exists(workspace.DiskRoot), Is.False);
            if (scenario == "unexpected-file" || scenario == "delete-true-leaves-root")
                Assert.That(File.ReadAllText(workspace.Marker), Is.EqualTo(ProbeCleanupWorkspace.OwnerValue));
        }

        private sealed class ProbeCleanupWorkspace : IDisposable
        {
            internal const string OwnerValue = "BS4-FIXTURE-V1";
            internal string Parent { get; }
            internal string Root => Parent + "/Probe";
            internal string Prefab => Root + "/Bs4Probe.prefab";
            internal string DiskParent { get; }
            internal string DiskRoot => Path.Combine(DiskParent, "Probe");
            internal string Marker => Path.Combine(DiskRoot, ".bs4-fixture-owner");
            internal string RootMeta => DiskRoot + ".meta";
            internal int BuildCalls { get; private set; }

            internal ProbeCleanupWorkspace()
            {
                var name = "__ProbeCleanup_" + Guid.NewGuid().ToString("N");
                Parent = "Assets/" + name;
                DiskParent = Path.GetFullPath(Path.Combine(Application.dataPath, name));
                Assert.That(AssetDatabase.CreateFolder("Assets", name), Is.Not.Empty);
            }

            internal void WriteMarker()
            {
                Directory.CreateDirectory(DiskRoot);
                File.WriteAllText(Marker, OwnerValue);
            }

            internal string Run(SmokeProbeScope.TestHooks? hooks = null, Func<string, string>? prepare = null) =>
                SmokeProbeScope.Run(Root, "cleanup-test-token", path =>
                {
                    ++BuildCalls;
                    return prepare == null ? path : prepare(path);
                }, hooks);

            internal void AssertRestarts(SmokeProbeScope.TestHooks? hooks = null, Action? beforeCleanup = null)
            {
                var previousBuildCalls = BuildCalls;
                var result = Run(hooks, path =>
                {
                    Assert.That(path, Is.EqualTo(Prefab));
                    Assert.That(File.ReadAllText(Marker), Is.EqualTo(OwnerValue));
                    Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(path) != null, Is.True);
                    beforeCleanup?.Invoke();
                    return path;
                });
                Assert.That(result, Is.EqualTo(Prefab));
                Assert.That(BuildCalls, Is.EqualTo(previousBuildCalls + 1));
                AssertAbsent();
            }

            internal void AssertAbsent()
            {
                Assert.That(Directory.Exists(DiskRoot), Is.False);
                Assert.That(File.Exists(RootMeta), Is.False);
                Assert.That(AssetDatabase.IsValidFolder(Root), Is.False);
                Assert.That(AssetDatabase.LoadMainAssetAtPath(Prefab) == null, Is.True);
            }

            public void Dispose()
            {
                // The entire unique parent belongs to this test, including the deliberately unowned fixtures.
                Assert.That(AssetDatabase.DeleteAsset(Parent), Is.True, Parent);
            }
        }
    }
}
