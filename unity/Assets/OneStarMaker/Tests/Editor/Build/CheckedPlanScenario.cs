#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Build
{
    /// <summary>
    /// 検査つきの計画の test の世界: 偽の手元（<see cref="OverlayPlanWorld"/>）と、一時 folder の project（<see cref="BuildEnvironmentTree"/>）の組。
    /// 共有版の A と B が texture T を、C が M を使う。閉包の file は、Unity が import しない folder（<c>~</c>）に実際に書く
    /// （coordinator は build の前後に disk の file を hash するので）。
    /// </summary>
    internal sealed class CheckedPlanScenario : IDisposable
    {
        private readonly string _folder;

        internal CheckedPlanScenario()
        {
            var id = Guid.NewGuid().ToString("N").Substring(0, 8);
            _folder = "Assets/OsmCheckedUnit-" + id + "~";
            Artifacts = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "TestResults", "bs3-fixture", "checked-" + id));
            foreach (var name in new[] { "T.png", "M.mat", "A.prefab", "B.prefab", "C.prefab" }) World.Put(P(name));
            A = World.Root("A", "Full", P("A.prefab"), P("T.png"));
            B = World.Root("B", "Full", P("B.prefab"), P("T.png"));
            C = World.Root("C", "Full", P("C.prefab"), P("M.mat"));
            Base = Publish(A, B, C);
        }

        internal OverlayPlanWorld World { get; } = new() { Mirror = true };
        internal BuildEnvironmentTree Tree { get; } = new();
        internal string Artifacts { get; }
        internal OverlayPlanWorld.RootDef A { get; }
        internal OverlayPlanWorld.RootDef B { get; }
        internal OverlayPlanWorld.RootDef C { get; }
        internal OverlayPlanWorld.BaseManifest Base { get; set; }
        internal ContentOverlaySelectionTests.ManifestAdapter Adapter { get; } = new();

        internal string P(string name) => _folder + "/" + name;
        internal string T => P("T.png");

        /// <summary>今の世界の file と環境から共有版を作る。</summary>
        internal OverlayPlanWorld.BaseManifest Publish(params OverlayPlanWorld.RootDef[] roots)
        {
            var result = World.Publish(roots);
            result.Manifest.environment = BuildEnvironmentRecord.ToRecord(Tree.Value());
            return result.Refresh();
        }

        internal ContentOverlayPlanInput Input(IEnumerable<OverlayPlanWorld.RootDef>? selected = null, BuildPurposeDeclaration? declaration = null)
        {
            var (plan, snapshot) = World.Select(selected ?? new[] { A, B, C });
            return ContentOverlayPlanner.Input(plan, snapshot, Array.Empty<string>(), OverlayPlanWorld.OverlaySet, Artifacts, declaration, null);
        }

        internal ContentOverlayCheckedPlan Check(IEnumerable<ContentOverlayDifference>? accepted = null,
            IEnumerable<OverlayPlanWorld.RootDef>? selected = null, BuildPurposeDeclaration? declaration = null)
            => ContentOverlayPlanner.PlanChecked(Base.Bytes, Base.Digest, OverlayPlanWorld.ContentSet, OverlayPlanWorld.Revision,
                BuildContentCoordinator.TargetName, Input(selected, declaration), World.Local, Tree.Capture, accepted);

        /// <summary>挙がった違いの全てを認めて作り直した計画。</summary>
        internal ContentOverlayPlan Accepted(IEnumerable<OverlayPlanWorld.RootDef>? selected = null)
            => Check(Check(null, selected).Differences, selected).Plan ?? throw new InvalidOperationException("The accepted plan was not returned.");

        internal BuildContentResult Build(ContentOverlayPlan plan, Func<BuildEnvironmentCapture>? environment = null, string? baseDeclarationName = null)
            => new BuildContentCoordinator(Adapter, environment: environment ?? Tree.Capture).Build(new BuildContentRequest(plan, baseDeclarationName));

        internal void ChangeScript(string marker = "changed") => Tree.Write("Assets/Game/Code.cs", "class Code { } // " + marker + "\n");

        internal static string[] Text(IEnumerable<ContentOverlayDifference> differences) => differences.Select(x => x.Kind + " " + x.Target).ToArray();
        internal static string[] Keys(ContentOverlayPlan plan) => plan.OverlayRoots.Select(x => x.Root.LogicalKey).ToArray();

        internal static BuildPurposeDeclaration Declaration(string name, string representation) => new(name, new[] { "A" },
            new BuildRequest(Array.Empty<BuildTag>()),
            new BuildRepresentationSelection(representation == "Full" ? new[] { "Full" } : new[] { representation, "Full" }, BuildRepresentationMode.First),
            new Dictionary<string, string>());

        public void Dispose()
        {
            Tree.Dispose();
            foreach (var path in new[] { Path.Combine(OverlayPlanWorld.ProjectRoot, _folder), Artifacts })
                if (Directory.Exists(path)) Directory.Delete(path, true);
        }
    }
}
