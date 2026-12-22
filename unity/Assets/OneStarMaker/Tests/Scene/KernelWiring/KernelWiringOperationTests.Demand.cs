#nullable enable

using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Streaming;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem.KernelWiring
{
    /// <summary>O1〜O4: hook の中の待ち、ロード中の撤去と求め直し、親の撤去。</summary>
    public sealed partial class KernelWiringOperationTests
    {
        // ── O1 ──

        [UnityTest]
        public IEnumerator O1a_StabledWaitsForRootRemoval() => Branch("O1a", new string[0], () => StabledWaits("P"));

        [UnityTest]
        public IEnumerator O1b_StabledWaitsForMiddleRemoval() => Branch("O1b", new string[0], () => StabledWaits("N"));

        private async UniTask StabledWaits(string removed)
        {
            Build("P", "N:P:req", "M:N:req");
            Settled? removal = null;
            _on["Stabled:M"] = async () =>
            {
                SceneRemoval r = Scenes.Remove(_scenes[removed].Me);
                removal = Watch(r);
                try
                {
                    await r;
                }
                catch (Exception ex)
                {
                    Observe("hook_wait_threw", ex.GetType().Name);
                }
            };
            Settled add = Watch(Scenes.Add("P"));
            await Arrive("M の OnStabled", () => removal != null);
            Observe("removal_settled", await Until(() => removal!.Done));
            Observe("removal", removal);
            Observe("add", add);
            Observe("hook_returned", Seen("Stabled-:M#1"));
        }

        [UnityTest]
        public IEnumerator O1c_ChildActiveDuringRemovalWaitsForParent() => Branch("O1c", new[] { "removal_settles", "child_add_settles" }, async () =>
        {
            Build("P", "D:P:dem");
            ISceneInstance p = await Ready("P");
            Hold("Load:D");
            SceneRemoval? removal = null;
            _on["Stabled:D"] = async () => await removal!;
            Settled add = Watch(Scenes.Add("D"));
            await Arrive("D のロード", () => Seen("Load+:D#1"));
            removal = Scenes.Remove(p);
            Settled removed = Watch(removal);
            Open("Load:D");
            Expect("removal_settles", await Until(() => removed.Done), removed.ToString());
            Expect("child_add_settles", await Until(() => add.Done), add.ToString());
            Observe("child_hooks", HooksOf("D#1"));
        });

        // ── O2 ──

        [UnityTest]
        public IEnumerator O2a_RemoveWhileLoading() => Branch("O2a", RemovalUnits, () => RemoveThenAdd("Load"));

        [UnityTest]
        public IEnumerator O2b_RemoveWhileStabled() => Branch("O2b", RemovalUnits, () => RemoveThenAdd("Stabled"));

        private static readonly string[] RemovalUnits =
        {
            "first_ready_or_removed", "removal_after_release", "old_released_before_next", "second_ready",
        };

        private async UniTask RemoveThenAdd(string held)
        {
            Build("P", "D:P:dem");
            await Ready("P");
            Hold(held + ":D");
            Settled first = Watch(Scenes.Add("D"));
            await Arrive("D の " + held, () => Seen(held + "+:D#1"));
            Settled removal = Watch(Scenes.Remove(_scenes["D"].Me));
            await Frames(10);
            Observe("removal_settled_while_held", removal.Done);
            Observe("disposed_while_held", Seen("Dispose:D#1"));
            Observe("first_while_held", first);
            Open(held + ":D");
            Settled second = Watch(Scenes.Add("D"));
            await Until(() => first.Done && removal.Done && second.Done);
            Expect("first_ready_or_removed", first.Done && (first.Outcome.Status == SceneRequestStatus.Ready
                || (first.Outcome.Status == SceneRequestStatus.NotReady && first.Outcome.End is { Reason: SceneEndReason.Removed, Failure: null })),
                first.ToString());
            Expect("removal_after_release", removal.Done && removal.Error == null && At("Dispose:D#1") >= 0 && At("Dispose:D#1") < removal.LogAt
                && At("Unload-:D#1") >= 0 && At("Unload-:D#1") < removal.LogAt, removal.ToString());
            Expect("old_released_before_next", ReleasedBeforeNext("D"));
            Expect("second_ready", IsReady(second), second.ToString());
            Observe("first_hooks", HooksOf("D#1"));
        }

        [UnityTest]
        public IEnumerator O2a_StreamingBackend() => Branch("O2a-streaming",
            new[] { "first_classified", "removal_settles", "old_released_before_next", "second_completed" }, async () =>
        {
            Build("P", "D:P:dem");
            ISceneInstance p = await Ready("P");
            var backend = new SceneDirectorStreamingBackend(Scenes, p);
            Hold("Load:D");
            var first = new StreamingAttempt("k2b", 1, 1, "D", true);
            bool firstDone = false, removeDone = false, secondDone = false;
            Follow(backend.RequestAdd("D", 0, first), () => firstDone = true);
            await Arrive("D のロード", () => Seen("Load+:D#1"));
            Follow(backend.RequestRemove("D"), () => removeDone = true);
            Open("Load:D");
            var second = new StreamingAttempt("k2b", 1, 2, "D", true);
            Follow(backend.RequestAdd("D", 0, second), () => secondDone = true);
            await Until(() => firstDone && removeDone && secondDone);
            Expect("first_classified", firstDone
                && (first.Outcome == StreamingAddEnd.Completed || first.Outcome == StreamingAddEnd.RemovedBeforeReady), first.Outcome.ToString());
            Expect("removal_settles", removeDone);
            Expect("old_released_before_next", ReleasedBeforeNext("D"));
            Expect("second_completed", secondDone && second.Outcome == StreamingAddEnd.Completed && backend.IsLoaded("D"), second.Outcome.ToString());
            Observe("first_AddEnded", first.Outcome);
        });

        private static void Follow(UniTask task, Action done)
        {
            Run().Forget();

            async UniTaskVoid Run()
            {
                try
                {
                    await task;
                }
                catch (Exception)
                {
                    // 結末は StreamingAttempt の Outcome で読む。
                }

                done();
            }
        }

        // ── O3 ──

        [UnityTest]
        public IEnumerator O3_WithdrawThenAdd() => Branch("O3", new[] { "second_ready" }, async () =>
        {
            Build("P", "D:P:dem");
            await Ready("P");
            Hold("Load:D");
            using var cts = new CancellationTokenSource();
            Settled first = Watch(Scenes.Add("D", cts.Token));
            await Arrive("D のロード", () => Seen("Load+:D#1"));
            cts.Cancel();
            Settled second = Watch(Scenes.Add("D"));
            Open("Load:D");
            await Until(() => second.Done);
            Expect("second_ready", IsReady(second), second.ToString());
            Observe("first", first);
            Observe("generations", _created["D"]);
        });

        // ── O4 ──

        [UnityTest]
        public IEnumerator O4a_ParentRemovedWhileChildLoads() => Branch("O4a", ParentRemovalUnits, () => RemoveParentAt("Load"));

        [UnityTest]
        public IEnumerator O4b_ParentRemovedInChildInitialize() => Branch("O4b", ParentRemovalUnits, () => RemoveParentAt("Initialize"));

        [UnityTest]
        public IEnumerator O4c_ParentRemovedWhileChildOnLoaded() => Branch("O4c", ParentRemovalUnits, () => RemoveParentAt("Loaded"));

        private static readonly string[] ParentRemovalUnits =
        {
            "removal_after_child_end", "G3_exits_before_first_unload", "G4_cleanup_pairs", "G5_parent_released_last", "child_add_settles",
        };

        private async UniTask RemoveParentAt(string stage)
        {
            Build("P", "D:P:dem");
            ISceneInstance p = await Ready("P");
            Settled? removal = null;
            if (stage == "Initialize")
            {
                Do("Initialize:D", () => removal = Watch(Scenes.Remove(p)));
            }
            else
            {
                Hold(stage + ":D");
            }

            Settled add = Watch(Scenes.Add("D"));
            await Arrive("D の " + stage, () => Seen(stage + "+:D#1"));
            if (stage != "Initialize")
            {
                removal = Watch(Scenes.Remove(p));
                await Frames(5);
                Observe("removal_settled_while_held", removal.Done);
                Open(stage + ":D");
            }

            await Until(() => removal!.Done && add.Done);
            Expect("removal_after_child_end", removal!.Done && removal.Error == null
                && At("Dispose:D#1") >= 0 && At("Dispose:D#1") < removal.LogAt && At("Dispose:P#1") < removal.LogAt, removal.ToString());
            Expect("G3_exits_before_first_unload", ExitsBeforeFirstUnload("P#1", out string late), late);
            Expect("G4_cleanup_pairs", CleanupPairs(out string pairs), pairs);
            Expect("G5_parent_released_last", Before("Dispose:D#1", "Unload+:P#1") && Before("Dispose:D#1", "Dispose:P#1"));
            Expect("child_add_settles", add.Done, add.ToString());
            Observe("child_hooks", HooksOf("D#1"));
        }
    }
}
