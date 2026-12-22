#nullable enable

using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using R3;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem.KernelWiring
{
    /// <summary>O5〜O8: 親子の始まりの順、兄弟の撤去の関門、同期の完了と再入。</summary>
    public sealed partial class KernelWiringOperationTests
    {
        // ── O5 ──

        [UnityTest]
        public IEnumerator O5_ChildUsesServiceOfUnfinishedParent() => Branch("O5", new[] { "service_used", "child_ready" }, async () =>
        {
            Build("P", "D:P:dem", "E");
            Hold("Loaded:P", "Stabled:P");
            Settled addP = Watch(Scenes.Add("P"));
            await Arrive("P の OnLoaded", () => Seen("Loaded+:P#1"));
            OpScene? service = null;
            _on["Loaded:D"] = async () => service = await _scenes["D"].MyParent!.WaitService<OpScene>();
            Settled addD = Watch(Scenes.AddChild(_scenes["P"].Me, "D"));
            Settled addE = Watch(Scenes.Add("E"));
            Open("Loaded:P");
            await Arrive("P の OnStabled", () => Seen("Stabled+:P#1"));
            await Frames(10);
            Observe("child_started_while_stabled_held", Seen("PreLoad+:D#1"));
            Observe("child_while_stabled_held", addD);
            Observe("independent_while_stabled_held", addE);
            Open("Stabled:P");
            await Until(() => addD.Done && addP.Done);
            Expect("service_used", ReferenceEquals(service, _scenes["P"]) && Seen("Loaded-:D#1"));
            Expect("child_ready", IsReady(addD), addD.ToString());
        });

        // ── O6 ──

        [UnityTest]
        public IEnumerator O6a_NameOnlyAddCreatesParent() => Branch("O6a", NameOnlyUnits, () => NameOnlyAdd(false));

        [UnityTest]
        public IEnumerator O6b_NameOnlyAddJoinsLoadingParent() => Branch("O6b", NameOnlyUnits, () => NameOnlyAdd(true));

        private static readonly string[] NameOnlyUnits = { "parent_found_in_OnLoaded", "parent_OnLoaded_done", "child_ready" };

        private async UniTask NameOnlyAdd(bool parentLoading)
        {
            Build("P", "D:P:dem", "E");
            Hold("Stabled:P");
            if (parentLoading)
            {
                Hold("Load:P");
                Watch(Scenes.Add("P"));
                await Arrive("P のロード", () => Seen("Load+:P#1"));
            }

            bool found = false, parentLoaded = false;
            int frameOfReady = -1, frames = 0;
            Do("Loaded:D", () =>
            {
                found = ReferenceEquals(Director.GetLoadedScene("P"), _scenes["P"]);
                parentLoaded = Seen("Loaded-:P#1");
            });
            Settled addD = Watch(Scenes.Add("D"));
            Settled addE = Watch(Scenes.Add("E"));
            if (parentLoading) Open("Load:P");
            for (; frames < 10; frames++)
            {
                if (addD.Done && frameOfReady < 0) frameOfReady = frames;
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            Observe("child_while_stabled_held", addD);
            Observe("child_ready_frame_while_held", frameOfReady);
            Observe("independent_while_stabled_held", addE);
            Open("Stabled:P");
            await Until(() =>
            {
                frames++;
                return addD.Done;
            });
            Expect("parent_found_in_OnLoaded", found);
            Expect("parent_OnLoaded_done", parentLoaded);
            Expect("child_ready", IsReady(addD), addD.ToString());
            Observe("child_PreLoad_before_parent_Load", Before("PreLoad+:D#1", "Load+:P#1"));
            Observe("child_PreLoad_before_parent_active", Before("PreLoad+:D#1", "Event:Added:P"));
            Observe("child_Load_before_parent_active", Before("Load+:D#1", "Event:Added:P"));
            Observe("frames_until_child_ready", frames);
        }

        // ── O7 ──

        [UnityTest]
        public IEnumerator O7_SiblingsLeaveTogether() => Branch("O7", new[] { "G3_at_first_unload", "removal_settles" }, async () =>
        {
            Build("P", "X:P:dem", "Y:P:dem");
            ISceneInstance p = await Ready("P");
            Hold("Load:X", "Load:Y");
            Settled addX = Watch(Scenes.Add("X"));
            Settled addY = Watch(Scenes.Add("Y"));
            await Frames(5);
            Observe("loads_overlap", Seen("Load+:X#1") && Seen("Load+:Y#1"));
            Open("Load:X", "Load:Y");
            await Arrive("X・Y の Ready", () => IsReady(addX) && IsReady(addY));

            // 実体の入口の中で、その場の記録を読む。
            string? atFirst = null;
            bool exited = false;
            foreach (string name in new[] { "X", "Y", "P" })
            {
                Do("Unload:" + name, () =>
                {
                    if (atFirst != null) return;
                    atFirst = _log[_log.Count - 1];
                    exited = Seen("ViewOut-:X#1") && Seen("PreUnload-:X#1") && Seen("ViewOut-:Y#1") && Seen("PreUnload-:Y#1")
                        && Seen("ViewOut-:P#1") && Seen("PreUnload-:P#1");
                });
            }

            Hold("Unload:X", "Unload:Y");
            Settled removal = Watch(Scenes.Remove(p));
            await Arrive("最初の unload", () => atFirst != null);
            await Frames(5);
            Observe("unloads_overlap", Seen("Unload+:X#1") && Seen("Unload+:Y#1"));
            Observe("first_unload", atFirst);
            Expect("G3_at_first_unload", exited);
            Open("Unload:X", "Unload:Y");
            Expect("removal_settles", await Until(() => removal.Done) && removal.Error == null, removal.ToString());
        });

        // ── O8 ──

        [UnityTest]
        public IEnumerator O8a_EverythingSynchronous() => Branch("O8a", new[] { "add_ready", "removal_settles", "G4_cleanup_pairs" }, async () =>
        {
            Build("P", "N:P:req");
            Settled add = Watch(Scenes.Add("P"));
            Observe("ready_inside_call", add.Done);
            Expect("add_ready", await Until(() => add.Done) && IsReady(add), add.ToString());
            Settled removal = Watch(Scenes.Remove(add.Outcome.Instance!));
            Observe("removed_inside_call", removal.Done);
            Expect("removal_settles", await Until(() => removal.Done) && removal.Error == null, removal.ToString());
            Expect("G4_cleanup_pairs", CleanupPairs(out string pairs), pairs);
        });

        [UnityTest]
        public IEnumerator O8b_SiblingsCompleteInReverse() => Branch("O8b", new[] { "both_ready", "removal_settles", "G3_exits_before_first_unload" }, async () =>
        {
            Build("P", "X:P:dem", "Y:P:dem");
            ISceneInstance p = await Ready("P");
            Hold("Load:X", "Load:Y", "Unload:X", "Unload:Y");
            Settled addX = Watch(Scenes.Add("X"));
            Settled addY = Watch(Scenes.Add("Y"));
            await Arrive("両方のロード", () => Seen("Load+:X#1") && Seen("Load+:Y#1"));
            Open("Load:Y", "Load:X");
            await Until(() => addX.Done && addY.Done);
            Expect("both_ready", IsReady(addX) && IsReady(addY), addX + " / " + addY);
            Settled removal = Watch(Scenes.Remove(p));
            await Arrive("両方の unload", () => Seen("Unload+:X#1") && Seen("Unload+:Y#1"));
            Open("Unload:Y", "Unload:X");
            Expect("removal_settles", await Until(() => removal.Done) && removal.Error == null, removal.ToString());
            Expect("G3_exits_before_first_unload", ExitsBeforeFirstUnload(out string late), late);
        });

        private static readonly string[] ReentryUnits =
        {
            "status_ready_inside", "closing_after_remove", "first_removed", "old_released_before_next", "second_ready",
        };

        [UnityTest]
        public IEnumerator O8c_ReentryFromWhenReady() => Branch("O8c", ReentryUnits, () => Reenter(false));

        [UnityTest]
        public IEnumerator O8d_ReentryFromReadyEvent() => Branch("O8d", ReentryUnits, () => Reenter(true));

        private async UniTask Reenter(bool fromEvent)
        {
            Build("A");
            Hold("Load:A#1");
            SceneRequest? request = null;
            Settled? removal = null, second = null;
            SceneRequestStatus inside = SceneRequestStatus.Pending;
            bool closing = false;
            void React(ISceneInstance a)
            {
                if (removal != null) return;
                inside = request!.Status;
                removal = Watch(Scenes.Remove(a));
                closing = a.IsClosing;
                second = Watch(Scenes.Add("A"));
            }

            using IDisposable subscription = Director.OnSceneEvent.Subscribe(e =>
            {
                if (fromEvent && e.Type == SceneEventType.Ready) React(e.Instance!);
            });
            request = Scenes.Add("A");
            Settled first = Watch(request);
            await Arrive("A のロード", () => Seen("Load+:A#1"));
            ISceneInstance instance = request.Instance!;
            if (!fromEvent) ReactWhenReady().Forget();
            Open("Load:A#1");
            await Until(() => removal != null && removal.Done && second!.Done);
            Expect("status_ready_inside", inside == SceneRequestStatus.Ready && IsReady(first), inside + " / " + first);
            Expect("closing_after_remove", closing);
            Expect("first_removed", removal is { Done: true, Error: null }, removal?.ToString() ?? "null");
            Expect("old_released_before_next", ReleasedBeforeNext("A"));
            Expect("second_ready", second != null && IsReady(second), second?.ToString() ?? "null");

            async UniTaskVoid ReactWhenReady()
            {
                if (await instance.WhenReady) React(instance);
            }
        }

        [UnityTest]
        public IEnumerator O8e_CanceledTokenAllSynchronous() => Branch("O8e", new[] { "withdrawn", "no_instance_left" }, () => AddCanceled(false));

        [UnityTest]
        public IEnumerator O8f_CanceledTokenLoadHeld() => Branch("O8f", new[] { "withdrawn", "no_instance_left" }, () => AddCanceled(true));

        private async UniTask AddCanceled(bool holdLoad)
        {
            Build("A");
            if (holdLoad) Hold("Load:A");
            Settled add = Watch(Scenes.Add("A", new CancellationToken(true)));
            await Frames(10);
            Observe("hooks_while_held", HooksOf("A#1"));
            if (holdLoad) Open("Load:A");
            await Until(() => add.Done && !Director.ContainsScene("A") && Scenes.Find("A") == null);
            Expect("withdrawn", add.Done && add.Outcome.Status == SceneRequestStatus.Withdrawn, add.ToString());
            Expect("no_instance_left", !Director.ContainsScene("A") && Scenes.Find("A") == null && CleanupPairs(out _));
            Observe("hooks", HooksOf("A#1"));
        }
    }
}
