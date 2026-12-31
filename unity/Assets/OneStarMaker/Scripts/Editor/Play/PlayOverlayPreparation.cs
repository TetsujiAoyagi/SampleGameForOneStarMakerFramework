#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using UnityEngine;

namespace OneStarMaker.Editor.Play
{
    internal static class PlayOverlayPreparation
    {
        internal sealed class SelectionException : InvalidOperationException
        {
            internal SelectionException(string message) : base(message) { }
        }

        internal static PlayEntryOverlayPorts Create<TBase>(PlayEntryHost host, BuildPurposeDeclaration declaration, TBase overlayBase,
            IReadOnlyList<string> suppliedSceneKeys, string overlayContentSet, Func<double> now,
            Func<TBase, BuildPlan, BuildMaterializationSnapshot, IEnumerable<string>, string, string,
                BuildPurposeDeclaration?, IReadOnlyList<BuildPurposeRequirement>?, ContentOverlayPlan> planOverlay)
            where TBase : class
        {
            if (overlayBase == null) throw new ArgumentNullException(nameof(overlayBase));
            if (string.IsNullOrWhiteSpace(overlayContentSet)) throw new ArgumentException("The overlay content set is empty.", nameof(overlayContentSet));
            if (declaration == null) throw new ArgumentNullException(nameof(declaration));
            BuildContentCoordinator.PreflightOutput(host.ContentArtifactsRoot, host.ContentArtifactsRoot);
            var bootstrap = host.Bootstrap ?? throw new InvalidOperationException("This Play host does not provide Built preparation.");
            var nodeTags = host.NodeTags ?? throw new InvalidOperationException("This Play host does not provide a tag policy.");
            PreparedSceneContent? prepared = null;
            ContentOverlayPlan? overlay = null;

            // 作り直せない root は止めずに、今回の計画の集合をそのまま認める（owner の裁定。示すのは入口）。
            ContentOverlayPlan Acknowledged()
            {
                var current = overlay ?? throw new InvalidOperationException("The overlay plan has not been made.");
                return current.Acknowledge(current.Unbuildable.Select(x => x.Root));
            }

            PlayEntryOverlayPorts ports = null!; // 名前は build の時に読む（入口が port を作った後に入れる）。
            ports = new PlayEntryOverlayPorts
            {
                Now = now,
                Prepare = () =>
                {
                    prepared = null;
                    overlay = null;
                    var selection = SceneResourceBuildPreparation.PrepareAllowingAbsentSources(declaration, nodeTags, bootstrap);
                    if (selection.Plan == null)
                        throw new SelectionException("Selection failed: " +
                            string.Join("; ", selection.Resolution.Selection.Issues.Select(x => x.Code + ":" + x.Subject + ":" + x.SubjectKey)));
                    prepared = selection;
                },
                Plan = () =>
                {
                    var current = prepared ?? throw new InvalidOperationException("The selection has not been prepared.");
                    overlay = planOverlay(overlayBase, current.Plan!, current.Snapshot!, suppliedSceneKeys,
                        overlayContentSet, host.ContentArtifactsRoot, declaration, current.Resolution.Requirements);
                    return new PlayEntryOverlayPlanSummary(
                        overlay.State switch
                        {
                            ContentOverlayPlanState.NotRequired => PlayEntryOverlayPlanState.NotRequired,
                            ContentOverlayPlanState.BuildRequired => PlayEntryOverlayPlanState.BuildRequired,
                            _ => PlayEntryOverlayPlanState.UnbuildableOnly,
                        },
                        overlay.OverlayRoots.Count,
                        overlay.Unbuildable.Select(x => new PlayEntryUnbuildableRoot(x.Root.LogicalKey, x.Root.Kind, x.Root.Representation,
                            x.Reason.ToString())).ToArray(),
                        overlay.OverlayRoots.Select(x => x.Root.LogicalKey).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                        overlay.UnitOverlayBaseUnitsValue, overlay, overlay.AliasedBaseProblems);
                },
                AcknowledgeAndReuse = () =>
                {
                    var reused = Acknowledged().GetReusableResult();
                    return reused == null ? null : Artifact(reused);
                },
                AcknowledgeAndBuild = () =>
                {
                    var result = new BuildContentCoordinator().Build(new BuildContentRequest(Acknowledged(), ports.AliasedSupply?.Supply));
                    if (result.IsSuccess)
                        Debug.Log(PlayEntryRecord.LogPrefix + "Overlay (" + overlayContentSet + "): " + result.ContentPath + " / outcome: " + result.OutcomePath);
                    return Artifact(result);
                },
            };
            return ports;
        }

        // 失敗の理由は issue の code と対象を含める（文言でなく code で原因を追えるように）。
        private static PlayEntryOverlayArtifact Artifact(BuildContentResult result) =>
            new(result.IsSuccess, result.Identity, result.ContentPath ?? string.Empty,
                result.IsSuccess ? string.Empty
                    : string.Join("; ", result.Issues.Select(x => x.Code + " " + x.Key + ": " + x.Detail)) + " (outcome: " + result.OutcomePath + ")",
                result.ReuseRecordFailure);

    }
}
