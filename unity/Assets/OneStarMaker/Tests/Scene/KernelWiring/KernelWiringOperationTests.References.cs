#nullable enable

using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem.KernelWiring
{
    /// <summary>
    /// O17: 旧い世代の unload の途中の、旧い UnloadScene の相手。
    /// O18: 出口の種類ごとに 64 回くり返した後、個体・要求・撤去を持つ入れ物の数が、同じ個体が生きている時の数へ戻るか。
    /// </summary>
    public sealed partial class KernelWiringOperationTests
    {
        // ── O17 ──

        [UnityTest]
        public IEnumerator O17_LegacyUnloadWhileOlderGenerationUnloads() => Branch("O17", new[]
        {
            "legacy_unload_returns", "first_ends", "second_ready", "second_stays",
        }, async () =>
        {
            Build("D");
            ISceneInstance first = await Ready("D");
            Hold("Unload:D#1");
            Settled removal = Watch(Scenes.Remove(first));
            await Arrive("D#1 の unload", () => Seen("Unload+:D#1"));
            Settled second = Watch(Scenes.Add("D"));
            await Frames(3);
            Observe("second_waits", second);
            UniTask legacy = Director.UnloadScene("D");
            await Frames(3);
            Expect("legacy_unload_returns", legacy.Status == UniTaskStatus.Succeeded, legacy.Status.ToString());
            Open("Unload:D#1");
            await Until(() => removal.Done && second.Done);
            Expect("first_ends", removal.Done && removal.Error == null, removal.ToString());
            Expect("second_ready", IsReady(second), second.ToString());
            await Frames(10);
            Expect("second_stays", IsReady(second) && second.Outcome.Instance!.IsAvailable && !Seen("PreUnload+:D#2"));
        });

        // ── O18 ──

        private static readonly string[] ReferenceUnits = { "every_exit_happened", "references_return" };

        private static readonly string[] LateUnits = { "every_exit_happened", "references_return", "ended_before_late_return", "late_stage_returned" };

        [UnityTest]
        public IEnumerator O18a_WithdrawDuringPreLoad() => Branch("O18-preload_withdraw", ReferenceUnits, () => Rounds(async () =>
        {
            Hold("PreLoad:D");
            using var cts = new CancellationTokenSource();
            Settled add = Watch(Scenes.Add("D", cts.Token));
            await Arrive("D の OnPreLoaded", () => Seen("PreLoad+:" + LabelOf("D")));
            cts.Cancel();
            Open("PreLoad:D");
            await Arrive("取り下げの決着と D の終わり", () => add.Done && Gone("D"));
            return add.Outcome.Status == SceneRequestStatus.Withdrawn;
        }));

        [UnityTest]
        public IEnumerator O18b_RemoveDuringLoad() => Branch("O18-load_remove", ReferenceUnits, () => Rounds(async () =>
        {
            Hold("Load:D");
            Settled add = Watch(Scenes.Add("D"));
            await Arrive("D のロード", () => Seen("Load+:" + LabelOf("D")));
            Settled removal = Watch(Scenes.Remove(_scenes["D"].Me));
            Open("Load:D");
            await Arrive("Remove の決着と D の終わり", () => add.Done && removal.Done && Gone("D"));
            return removal.Error == null;
        }));

        [UnityTest]
        public IEnumerator O18c_HookFails([Values("Loaded", "Stabled")] string stage) => Branch("O18-fail_" + stage, ReferenceUnits, () =>
        {
            Do(stage + ":D", () => throw new InvalidOperationException("O18: " + stage + " fault"));
            return Rounds(async () =>
            {
                Settled add = Watch(Scenes.Add("D"));
                await Arrive("失敗の決着と D の終わり", () => add.Done && Gone("D"));
                return add.Outcome.Status == SceneRequestStatus.NotReady && add.Outcome.End is { Reason: SceneEndReason.Failed };
            });
        });

        [UnityTest]
        public IEnumerator O18d_ParentRemovedWithLoadingChild() => Branch("O18-parent_of_loading", ReferenceUnits, () => Rounds(async () =>
        {
            Hold("Load:D");
            Settled add = Watch(Scenes.Add("D"));
            await Arrive("D のロード", () => Seen("Load+:" + LabelOf("D")));
            Settled removal = Watch(Scenes.Remove("P"));
            Open("Load:D");
            await Arrive("P の撤去の決着", () => add.Done && removal.Done && Gone("P") && Gone("D"));
            await Ready("P");
            return removal.Error == null;
        }));

        [UnityTest]
        public IEnumerator O18e_RejectedUnderLeavingParent() => Branch("O18-rejected_leaving", ReferenceUnits, () => Rounds(async () =>
        {
            Hold("Unload:P");
            ISceneInstance p = Scenes.Find("P")!;
            Settled removal = Watch(Scenes.Remove(p));
            await Arrive("P の unload", () => Seen("Unload+:" + LabelOf("P")));
            Settled add = Watch(Scenes.AddChild(p, "D"));
            Open("Unload:P");
            await Arrive("拒否と P の終わり", () => add.Done && removal.Done && Gone("P"));
            await Ready("P");
            return add.Outcome.Status == SceneRequestStatus.Rejected && add.Outcome.Rejection == SceneRejectReason.ParentLeaving;
        }));

        [UnityTest]
        public IEnumerator O18f_RejectedQuarantinedName() => Branch("O18-rejected_quarantined", ReferenceUnits, () => Rounds(async () =>
        {
            Settled add = Watch(Scenes.Add("X"));
            await Arrive("拒否", () => add.Done);
            return add.Outcome.Status == SceneRequestStatus.Rejected && add.Outcome.Rejection == SceneRejectReason.ReleaseFailed;
        }, async () =>
        {
            Do("Unload:X", () => throw new InvalidOperationException("O18: release fault"));
            Settled removal = Watch(Scenes.Remove(await Ready("X")));
            await Arrive("X の隔離", () => removal.Done);
        }));

        [UnityTest]
        public IEnumerator O18g_RemoveEndedInstance() => Branch("O18-remove_ended", ReferenceUnits, () =>
        {
            ISceneInstance? ended = null;
            return Rounds(async () =>
            {
                Settled removal = Watch(Scenes.Remove(ended!));
                await Arrive("2 回目の Remove の決着", () => removal.Done);
                return removal.Error == null && removal.End.Reason == SceneEndReason.Removed;
            }, async () =>
            {
                ended = await Ready("D");
                Settled removal = Watch(Scenes.Remove(ended));
                await Arrive("D の終わり", () => removal.Done && Gone("D"));
            });
        });

        /// <summary>遅れて戻る段: 握ったまま外し、個体の終わりを確かめてから戻す。今の Director は、段の戻りを待ってから外す。</summary>
        [UnityTest]
        public IEnumerator O18h_LateStageReturns([Values("Stabled", "ViewIn")] string stage, [Values] bool fails)
            => Branch("O18-late_" + stage + (fails ? "_fails" : ""), LateUnits, async () =>
        {
            int endedFirst = 0, returned = 0, rounds = 0;
            string held = "";
            _on[stage + ":D"] = async () =>
            {
                await _gates[stage + ":D"].Task;
                returned++;
                if (fails) throw new InvalidOperationException("O18: late " + stage);
            };
            await Rounds(async () =>
            {
                rounds++;
                Hold(stage + ":D");
                Settled add = Watch(Scenes.Add("D"));
                await Arrive("D の " + stage, () => Seen(stage + "+:" + LabelOf("D")));
                Settled removal = Watch(Scenes.Remove(_scenes["D"].Me));
                await Frames(3);
                if (removal.Done && Gone("D")) endedFirst++;
                held = Director.DescribeKernelReferences();
                Open(stage + ":D");
                await Arrive("D の終わり", () => add.Done && removal.Done && Gone("D"));
                return removal.Error == null;
            });
            Observe("held", held);
            Expect("ended_before_late_return", Director.WiredKernel == null || endedFirst == rounds, endedFirst + "/" + rounds);
            Expect("late_stage_returned", returned == rounds, returned + "/" + rounds);
        });

        /// <summary>P が Ready の状態を基準に、prepare と 1 度の暖機の後の数と、さらに 64 回の後の数を比べる。</summary>
        private async UniTask Rounds(Func<UniTask<bool>> round, Func<UniTask>? prepare = null)
        {
            const int count = 64;
            Build("P", "D:P:dem", "X:P:dem");
            await Ready("P");
            if (prepare != null) await prepare();
            int happened = await round() ? 1 : 0;
            await Frames(3);
            string before = Director.DescribeKernelReferences();
            for (int i = 0; i < count; i++)
            {
                _log.Clear();
                if (await round()) happened++;
            }

            await Frames(3);
            string after = Director.DescribeKernelReferences();
            Observe("references_before", before);
            Observe("references_after", after);
            Expect("every_exit_happened", happened == count + 1, happened + "/" + (count + 1));
            Expect("references_return", before == after);
        }

        private bool Gone(string name) => Scenes.Find(name) == null && !Director.ContainsScene(name);
    }
}
