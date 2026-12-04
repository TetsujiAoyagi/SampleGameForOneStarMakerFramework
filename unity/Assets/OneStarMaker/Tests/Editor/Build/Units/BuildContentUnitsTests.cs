#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>
    /// 単位の build（偽 adapter）と単位の publish。Unity の Content Directory build は起動しない。
    /// 偽 adapter は単位ごとに manifest と固有の file と、全ての単位で同じ bytes の file を workspace に書く。
    /// </summary>
    public sealed class BuildContentUnitsTests
    {
        private readonly List<string> _cleanup = new();
        private readonly List<IDisposable> _locks = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var value in _locks) value.Dispose();
            _locks.Clear();
            foreach (var directory in _cleanup.Where(Directory.Exists)) Directory.Delete(directory, true);
            _cleanup.Clear();
        }

        private string Temp()
        {
            var directory = Path.Combine(Path.GetTempPath(), "osm-s44b1-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(directory);
            _cleanup.Add(directory);
            return directory;
        }

        private (BuildContentResult Result, UnitAdapter Adapter, string Root) Build(BuildContentMode mode = BuildContentMode.Full,
            UnitAdapter? adapter = null, UnitTopology? topology = null)
        {
            var t = topology ?? UnitTopology.Create();
            var root = UnitTopology.NewArtifactsRoot(_cleanup);
            adapter ??= new UnitAdapter();
            var result = new BuildContentCoordinator(adapter).Build(UnitTopology.Request(t, root, "units", t.Layout(), mode));
            return (result, adapter, root);
        }

        [Test]
        public void UnitBuild_CallsTheAdapterOncePerUnitWithTheUnitIdentityAndRoots()
        {
            var (result, adapter, root) = Build();

            Assert.That(result.IsSuccess, Is.True, result.Summary);
            Assert.That(result.ContentPath, Is.Null, "単位の build は 1 つの directory を返さない");
            Assert.That(adapter.Calls.Select(x => x.Identity), Is.EqualTo(new[] { "common", "Boot", "Group", "U2", "U1" }
                .Select(x => result.Identity + ".u." + x)), "親 → 子、同じ深さは名前の順");
            Assert.That(adapter.Calls.Select(x => x.Workspace).Distinct().Count(), Is.EqualTo(5));
            Assert.That(adapter.Calls.Select(x => Path.GetFileName(x.Workspace)), Is.EqualTo(new[] { "common", "Boot", "Group", "U2", "U1" }));
            var undeclared = Path.Combine(root, "work", BuildContentCoordinator.TargetName, "units") + Path.DirectorySeparatorChar;
            Assert.That(adapter.Calls.Where(x => x.Workspace.StartsWith(undeclared, StringComparison.OrdinalIgnoreCase)), Is.Empty,
                "単位の workspace は同じ contentSet の宣言の無い build の workspace の外（Incremental の写しに混ざらない）");
            Assert.That(adapter.Calls.Single(x => x.Identity.EndsWith(".u.U1")).Roots,
                Is.EquivalentTo(new[] { "U1", UnitTopology.AttachedKey("U1", "TexU1") }));
            Assert.That(adapter.Calls.Single(x => x.Identity.EndsWith(".u.common")).Roots,
                Is.EquivalentTo(new[] { UnitTopology.AttachedKey("Boot", "ProbeState") }));
            Assert.That(adapter.Calls.Single(x => x.Identity.EndsWith(".u.U1")).Files,
                Is.EquivalentTo(new[] { UnitTopology.G(3), UnitTopology.G(5), UnitTopology.G(6), UnitTopology.G(9) }), "単位の projection の file は単位の root の閉包だけ");

            Assert.That(result.Units!.Select(x => x.Name), Is.EqualTo(new[] { "common", "Boot", "Group", "U2", "U1" }));
            Assert.That(result.BootstrapUnit, Is.EqualTo("Boot"));
            foreach (var unit in result.Units!)
            {
                Assert.That(unit.Identity, Is.EqualTo(result.Identity + ".u." + unit.Name));
                Assert.That(unit.ContentPath, Is.EqualTo(Path.Combine(root, "content", unit.Identity)));
                Assert.That(File.Exists(unit.ManifestPointer), Is.True);
            }
            Assert.That(result.Units!.Single(x => x.Name == "U1").IndexEntries.Select(x => x.logicalKey + "|" + x.kind),
                Is.EquivalentTo(new[] { "U1|Scene", UnitTopology.AttachedKey("U1", "TexU1") + "|Object" }));
            var report = JsonUtility.FromJson<ContentUnitReportFile>(File.ReadAllText(result.UnitReportPath!));
            Assert.That(report.state, Is.EqualTo("Succeeded"));
            Assert.That(report.duplications.Select(x => x.guid + ":" + string.Join(",", x.units)), Is.EqualTo(new[] { UnitTopology.G(3) + ":U1,U2", UnitTopology.G(9) + ":U1,U2" }));
        }

        [Test]
        public void ThirdUnitFailure_RemovesThePublishedUnitsAndFails()
        {
            var adapter = new UnitAdapter { FailAt = 3 };
            var (result, _, root) = Build(adapter: adapter);

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Units, Is.Null, "失敗の result は成功の単位の一覧を返さない");
            Assert.That(Directory.Exists(Path.Combine(root, "content"))
                ? Directory.GetDirectories(Path.Combine(root, "content")) : Array.Empty<string>(), Is.Empty);
            Assert.That(result.Issues.Select(x => x.Code), Is.EqualTo(new[] { BuildContentIssueCode.BuildFailure }));
            Assert.That(File.ReadAllText(result.OutcomePath), Does.Contain("BuildFailure"));
            Assert.That(Directory.Exists(adapter.Calls[0].Workspace), Is.True, "workspace は残ってよい");
            Assert.Throws<InvalidOperationException>(() => ContentTransportPublisher.PublishUnits(result, Temp()));
        }

        [Test]
        public void UnremovablePublishedUnit_IsRecordedInTheOutcome()
        {
            var adapter = new UnitAdapter { FailAt = 3 };
            adapter.BeforeCall = call =>
            {
                // 3 回目の前に、1 つ目の単位の公開した file を開いたままにして消せなくする。
                if (call != 3) return;
                var first = Directory.GetDirectories(Path.Combine(adapter.Root!, "content")).Single(x => x.EndsWith(".u.common"));
                _locks.Add(new FileStream(Path.Combine(first, UnitAdapter.ManifestName), FileMode.Open, FileAccess.Read, FileShare.None));
            };
            var (result, _, _) = Build(adapter: adapter);

            Assert.That(result.IsSuccess, Is.False);
            var left = result.Issues.Where(x => x.Code == BuildContentIssueCode.UnitContentLeftBehind).ToArray();
            Assert.That(left.Select(x => Path.GetFileName(x.Key)), Is.EqualTo(new[] { result.Identity + ".u.common" }));
            Assert.That(File.ReadAllText(result.OutcomePath), Does.Contain("UnitContentLeftBehind"));
            var report = JsonUtility.FromJson<ContentUnitReportFile>(File.ReadAllText(result.UnitReportPath!));
            Assert.That(report.state, Is.EqualTo("Failed"));
            Assert.That(report.leftBehind.Length, Is.EqualTo(1));
        }

        [Test]
        public void InvalidLayout_FailsBeforeTheAdapter()
        {
            var t = UnitTopology.Create(u1Closure: new[] { (UnitTopology.G(8), "Assets/Fx/Boot/U2/TexU2.png") });
            var (result, adapter, _) = Build(topology: t);

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(adapter.Calls, Is.Empty, "Unity の build を始めない");
            var issue = result.Issues.Single();
            Assert.That(issue.Code, Is.EqualTo(BuildContentIssueCode.UnitLayoutInvalid));
            Assert.That(issue.Key, Is.EqualTo("U1"));
            StringAssert.Contains("SiblingAssetInClosure", issue.Detail);
            StringAssert.Contains("Assets/Fx/Boot/U2/TexU2.png", issue.Detail);
            var report = JsonUtility.FromJson<ContentUnitReportFile>(File.ReadAllText(result.UnitReportPath!));
            Assert.That(report.state, Is.EqualTo("Failed"));
            Assert.That(report.issues, Has.Length.EqualTo(1));
        }

        [Test]
        public void UndeclaredBuild_KeepsTheSingleDirectoryPath()
        {
            var t = UnitTopology.Create();
            var root = UnitTopology.NewArtifactsRoot(_cleanup);
            var adapter = new UnitAdapter();
            var result = new BuildContentCoordinator(adapter).Build(new BuildContentRequest(t.Plan, t.Snapshot, "units", root, null, null, BuildContentMode.Full));

            Assert.That(result.IsSuccess, Is.True, result.Summary);
            Assert.That(result.Units, Is.Null);
            Assert.That(result.UnitReportPath, Is.Null);
            Assert.That(adapter.Calls.Single().Identity, Is.EqualTo(result.Identity));
            Assert.That(adapter.Calls.Single().Workspace, Is.EqualTo(Path.Combine(root, "work", BuildContentCoordinator.TargetName, "units")));
            Assert.That(File.Exists(Path.Combine(Path.GetDirectoryName(result.OutcomePath)!, "units.json")), Is.False);
            Assert.Throws<InvalidOperationException>(() => ContentTransportPublisher.PublishUnits(result, Temp()));
        }

        // ───── publish ─────

        [Test]
        public void PublishUnits_WritesTheIndexAndAUnitTransportPerUnit()
        {
            var (result, _, _) = Build();
            MarkSourcesPresent(result);
            var publishRoot = Temp();

            var published = ContentTransportPublisher.PublishUnits(result, publishRoot);

            Assert.That(published.IndexPath, Is.EqualTo(Path.Combine(publishRoot, result.Identity, "revision.json")));
            var bytes = File.ReadAllBytes(published.IndexPath);
            Assert.That(ContentDeliveryFiles.Sha256(bytes), Is.EqualTo(published.IndexSha256));
            var index = ContentRevisionIndex.Read(bytes, published.IndexSha256);
            Assert.That(index.IsValid, Is.True, index.Detail);
            Assert.That((index.ContentSet, index.Revision, index.Target, index.BootstrapUnit),
                Is.EqualTo(("units", result.Identity, BuildContentCoordinator.TargetName, "Boot")));
            Assert.That(index.UnityVersion, Is.EqualTo(Application.unityVersion));
            Assert.That(index.PlanDigest, Has.Length.EqualTo(64));
            Assert.That(index.Units.Select(x => x.Name + "<" + (x.Parent ?? "")), Is.EqualTo(new[]
            {
                "common<", "Boot<common", "Group<Boot", "U2<Boot", "U1<Group"
            }));
            foreach (var unit in index.Units)
            {
                var directory = Path.Combine(publishRoot, unit.Identity);
                var manifestBytes = File.ReadAllBytes(Path.Combine(directory, "transport.json"));
                Assert.That(ContentDeliveryFiles.Sha256(manifestBytes), Is.EqualTo(unit.ManifestSha256), unit.Name);
                var manifest = JsonUtility.FromJson<ContentTransportManifest>(Encoding.UTF8.GetString(manifestBytes));
                ContentManifestValidation.ValidateRequiredFields(Encoding.UTF8.GetString(manifestBytes));
                ContentManifestValidation.Validate(manifest, unit.ManifestSha256, new ContentInstallRequest(unit.ManifestSha256, "units", unit.Identity,
                    BuildContentCoordinator.TargetName, ContentManifestValidation.SupportedUnityVersion, ContentManifestValidation.SupportedRootSchemaVersion, long.MaxValue));
                Assert.That(manifest.revision, Is.EqualTo(unit.Identity));
                Assert.That(manifest.files.Select(x => x.path), Is.EquivalentTo(new[] { UnitAdapter.ManifestName, "unit.cf", "shared.cf" }));
                Assert.That(manifest.index.entries.Select(x => x.logicalKey), Is.EquivalentTo(unit.Roots.Select(x => x.logicalKey)));
                Assert.That(unit.ContentBytes, Is.EqualTo(manifest.files.Sum(x => x.size)));
            }
            var u1 = JsonUtility.FromJson<ContentTransportManifest>(File.ReadAllText(Path.Combine(publishRoot, index.FindUnit("U1")!.Identity, "transport.json")));
            Assert.That(u1.sourceFiles.Select(x => x.path), Is.EquivalentTo(new[] { UnitTopology.G(3), UnitTopology.G(5), UnitTopology.G(6), UnitTopology.G(9) }
                .SelectMany(g => new[] { UnitTopology.Paths[g], UnitTopology.Paths[g] + ".meta" })), "sourceFiles は単位の root の閉包だけ");
            Assert.That(u1.sourceClosure.version, Is.EqualTo(1));
            Assert.That(u1.sourceClosure.roots.Select(x => x.logicalKey), Is.EquivalentTo(new[] { "U1", UnitTopology.AttachedKey("U1", "TexU1") }));
            Assert.That(u1.declaration.name, Is.EqualTo(""));
        }

        [Test]
        public void PublishUnits_ObservationsAreReadableFromTheIndex()
        {
            var (result, _, _) = Build();
            var published = ContentTransportPublisher.PublishUnits(result, Temp());
            var index = ContentRevisionIndex.Read(File.ReadAllBytes(published.IndexPath), published.IndexSha256);

            Assert.That(index.Duplications.Select(x => x.Guid + ":" + string.Join(",", x.Units)), Is.EqualTo(new[] { UnitTopology.G(3) + ":U1,U2", UnitTopology.G(9) + ":U1,U2" }));
            Assert.That(index.Duplications.Single(x => x.Guid == UnitTopology.G(3)).Path, Is.EqualTo(UnitTopology.Paths[UnitTopology.G(3)]));
            Assert.That(index.IdenticalFiles, Is.EqualTo(5), "shared.cf は 5 つの単位で同じ sha256");
            Assert.That(index.IdenticalBytes, Is.EqualTo(5 * UnitAdapter.Shared.Length));
            Assert.That(index.BootstrapClosureBytes, Is.EqualTo(index.FindUnit("Boot")!.ContentBytes + index.FindUnit("common")!.ContentBytes));
            Assert.That(index.Units.All(x => x.BuildMilliseconds >= 0), Is.True);
        }

        [Test]
        public void PublishUnits_TwiceFromTheSameResult_WritesTheSameIndexBytes()
        {
            var (result, _, _) = Build();
            var first = ContentTransportPublisher.PublishUnits(result, Temp());
            var second = ContentTransportPublisher.PublishUnits(result, Temp());
            Assert.That(File.ReadAllBytes(second.IndexPath), Is.EqualTo(File.ReadAllBytes(first.IndexPath)));
            Assert.That(second.IndexSha256, Is.EqualTo(first.IndexSha256));
        }

        [Test]
        public void PublishUnits_RetryIntoTheSameRoot_ReusesTheUnitsAndPublishesTheIndex()
        {
            var (result, _, _) = Build();
            var root = Temp();
            var first = ContentTransportPublisher.PublishUnits(result, root);
            File.Delete(first.IndexPath);
            Directory.Delete(Path.GetDirectoryName(first.IndexPath)!);

            var again = ContentTransportPublisher.PublishUnits(result, root);

            Assert.That(again.IndexSha256, Is.EqualTo(first.IndexSha256));
            Assert.That(File.Exists(again.IndexPath), Is.True);
        }

        [Test]
        public void PublishUnits_DifferentUnitAlreadyPublished_FailsWithoutTheIndex()
        {
            var (result, _, _) = Build();
            var root = Temp();
            // 2 つ目の単位（Boot）の公開先に、別の bytes の公開物を置く。
            var other = Path.Combine(root, result.Identity + ".u.Boot");
            Directory.CreateDirectory(other);
            File.WriteAllText(Path.Combine(other, "transport.json"), "{}");

            Assert.Throws<IOException>(() => ContentTransportPublisher.PublishUnits(result, root));
            Assert.That(Directory.Exists(Path.Combine(root, result.Identity)), Is.False, "索引を公開しない（revision の commit point の前）");
            Assert.That(Directory.Exists(Path.Combine(root, result.Identity + ".u.common")), Is.True, "先に公開した単位は索引から指されない公開物として残る");
        }

        [Test]
        public void PublishUnits_IndexEntriesThatDisagreeWithTheRootRecord_AreNotPublished()
        {
            var (result, _, _) = Build();
            var report = JsonUtility.FromJson<ContentUnitReportFile>(File.ReadAllText(result.UnitReportPath!));
            report.units.Single(x => x.name == "U1").roots = report.units.Single(x => x.name == "U1").roots.Take(1).ToArray();
            File.WriteAllText(result.UnitReportPath!, JsonUtility.ToJson(report, true));
            var root = Temp();

            Assert.Throws<InvalidOperationException>(() => ContentTransportPublisher.PublishUnits(result, root));
            Assert.That(Directory.Exists(Path.Combine(root, result.Identity)), Is.False);
        }

        [Test]
        public void PublishUnits_RejectsIncrementalOverlayAndSingleDirectoryResults()
        {
            var (incremental, _, _) = Build(BuildContentMode.Incremental);
            Assert.That(incremental.IsSuccess, Is.True, incremental.Summary);
            var root = Temp();
            Assert.Throws<InvalidOperationException>(() => ContentTransportPublisher.PublishUnits(incremental, root));
            Assert.That(Directory.GetFileSystemEntries(root), Is.Empty);

            var full = Build().Result;
            Assert.Throws<InvalidOperationException>(() => ContentTransportPublisher.Publish(full, Path.Combine(Temp(), "single")),
                "単位の result は 1 directory の publish では配らない");

            var overlay = new BuildContentCoordinator(new ContentOverlaySelectionTests.ManifestAdapter()).Build(
                new BuildContentRequest(ContentOverlaySelection.Select(ContentOverlaySelectionTests.Topology.Create().Plan,
                        ContentOverlaySelectionTests.Topology.Create().Snapshot, new[] { ContentOverlaySelectionTests.EditedTex }),
                    ContentOverlaySelectionTests.BaseIdentity(null), "overlay_a", UnitTopology.NewArtifactsRoot(_cleanup), null, null));
            Assert.That(overlay.IsSuccess, Is.True, overlay.Summary);
            Assert.Throws<InvalidOperationException>(() => ContentTransportPublisher.PublishUnits(overlay, Temp()));
        }

        // build の前の hash の記録を「在る」にする（fixture の source は disk に無いので、閉包の記録と sourceFiles の絞りを見るため）。
        private static void MarkSourcesPresent(BuildContentResult result)
        {
            var preflight = JsonUtility.FromJson<ContentReportFile>(File.ReadAllText(result.PreflightPath));
            foreach (var hash in preflight.sourceHashes) { hash.present = true; hash.sha256 = new string('0', 64); }
            File.WriteAllText(result.PreflightPath, JsonUtility.ToJson(preflight, true));
        }

        /// <summary>Unity の代わりに workspace へ manifest・単位の file・共通の file を書く。呼び出しを記録し、指定の回で失敗する。</summary>
        internal sealed class UnitAdapter : IContentDirectoryAdapter
        {
            internal const string ManifestName = "manifest.txt";
            internal const string Shared = "shared-bytes";
            internal readonly List<(string Identity, string Workspace, string[] Roots, string[] Files)> Calls = new();
            internal int FailAt;
            internal Action<int>? BeforeCall;
            internal string? Root;

            public void ValidateTarget() { }

            public ContentDirectoryBuild Build(BuildContentProjectionResult projection, string identity, string workspace,
                BuildPurposeDeclaration? declaration, ContentOverlayBaseIdentity? overlayBase, string contentSet)
            {
                Root ??= Path.GetFullPath(Path.Combine(workspace, "..", "..", "..", ".."));
                BeforeCall?.Invoke(Calls.Count + 1);
                Calls.Add((identity, workspace, projection.Roots.Select(x => x.Candidate.LogicalKey).ToArray(),
                    projection.Files.Select(x => x.Guid).ToArray()));
                if (Calls.Count == FailAt) throw new InvalidOperationException("fake unit build failure");
                var manifest = Path.Combine(workspace, ManifestName);
                File.WriteAllText(manifest, identity);
                File.WriteAllText(Path.Combine(workspace, "unit.cf"), "unit-" + identity);
                File.WriteAllText(Path.Combine(workspace, "shared.cf"), Shared);
                return new ContentDirectoryBuild("ok", manifest, workspace);
            }
        }
    }
}
