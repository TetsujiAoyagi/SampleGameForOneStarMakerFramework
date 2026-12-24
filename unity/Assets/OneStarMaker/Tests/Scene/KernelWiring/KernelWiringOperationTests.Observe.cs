#nullable enable

using System;
using System.Collections;
using System.Diagnostics;
using System.Linq;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.UpdateSystem;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using OneStarMaker.Runtime.UpdateSystem.Api;
using OneStarMaker.Runtime.UpdateSystem.Hosting;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem.KernelWiring
{
    /// <summary>O13〜O16: 観測だけの操作（合否を持たない）。</summary>
    public sealed partial class KernelWiringOperationTests
    {
        // ── O13 ──

        [UnityTest]
        public IEnumerator O13_TransitionToChildOfStuckParent() => Branch("O13", new string[0], async () =>
        {
            var display = new FakeLoadingDisplay();
            Build(display, null, "A", "P", "N:P:req");
            ISceneInstance a = await Ready("A");
            Hold("Loaded:P");
            SceneTransition transition = Director.Transitions.Switch(a, "N");
            await Arrive("N の Ready", () => Seen("Event:Ready:N"));
            await Frames(10);
            ObserveTransition("parent_stuck", transition, display);
            SceneKernel? kernel = Director.WiredKernel;
            if (kernel != null)
            {
                KernelInstance parent = kernel.Instances.Last(x => kernel.Definitions.NameOf(x.Name) == "P");
                Observe("abandoned", kernel.Abandon(parent));
                await Frames(10);
                ObserveTransition("after_abandon", transition, display);
            }

            Open("Loaded:P");
            await Until(() => transition.Status != SceneTransitionStatus.Pending);
            ObserveTransition("parent_returned", transition, display);
        });

        private void ObserveTransition(string when, SceneTransition transition, FakeLoadingDisplay display)
        {
            string result = "-";
            if (transition.Status != SceneTransitionStatus.Pending)
            {
                SceneTransitionResult r = transition.Result.GetAwaiter().GetResult();
                result = r + " to=" + (r.ToOutcome is { } o ? Describe(o) : "-");
            }

            Observe(when, transition.Status + " history=" + Director.Transitions.History.Count + " hide=" + display.HideCallCount
                + " busy=" + Director.Transitions.IsBusy + " result=" + result);
        }

        // ── O14 ──

        [UnityTest]
        public IEnumerator O14_UpdateRegistrationWhileOtherSceneIsLoading() => Branch("O14", new string[0], async () =>
        {
            Build("P", "B");
            using var host = new UpdateSystemHost();
            host.BindSceneDirector(Director);
            await Ready("B");
            var existing = new CountingElement();
            UpdateSystemRuntime.RegisterElement("Gameplay", existing);
            DriverFrame(host);
            Hold("Loaded:P");
            Settled add = Watch(Scenes.Add("P"));
            await Arrive("P の OnLoaded", () => Seen("Loaded+:P#1"));
            var ofB = new CountingElement();
            var ofP = new CountingElement();
            UpdateSystemRuntime.RegisterElement("Gameplay", ofB);
            UpdateSystemRuntime.RegisterElement("Gameplay", ofP);
            DriverFrame(host);
            Observe("while_P_loading", "existing=" + existing.Updates + " B=" + ofB.Updates + " P=" + ofP.Updates);
            Open("Loaded:P");
            await Until(() => add.Done);
            DriverFrame(host);
            Observe("after_P_ready", "existing=" + existing.Updates + " B=" + ofB.Updates + " P=" + ofP.Updates);
        });

        private static void DriverFrame(UpdateSystemHost host)
        {
            if (host.TryConsumeActivationRequest()) host.Coordinator.ActivatePendingRegistrations();
            host.Coordinator.RunUpdate(0.016f, 0.016f);
        }

        private sealed class CountingElement : IUpdateElement
        {
            internal int Updates { get; private set; }

            public void OnElementStart()
            {
            }

            public void OnElementUpdate(in UpdateFrameContext context) => Updates++;

            public void OnElementLateUpdate(in UpdateFrameContext context)
            {
            }
        }

        // ── O15・O16 ──

        [UnityTest]
        public IEnumerator O15_ManyRoundTrips() => Branch("O15", new[] { "all_round_trips", "references_do_not_grow" }, async () =>
        {
            const int trips = 1024, edge = 64;
            Build("P", "D:P:dem");
            await Ready("P");
            var first = new Stopwatch();
            var last = new Stopwatch();
            int done = 0;
            string at64 = "", at1024 = "";
            for (; done < trips; done++)
            {
                Stopwatch? watch = done < edge ? first : done >= trips - edge ? last : null;
                watch?.Start();
                Settled add = Watch(Scenes.Add("D"));
                await Until(() => add.Done);
                if (!IsReady(add)) break;
                Settled removal = Watch(Scenes.Remove(add.Outcome.Instance!));
                await Until(() => removal.Done);
                watch?.Stop();
                if (!removal.Done) break;
                _log.Clear();
                foreach (UnityEngine.GameObject root in _roots) UnityEngine.Object.DestroyImmediate(root);
                _roots.Clear();
                if (done == edge - 1) at64 = Director.DescribeKernelReferences();
                if (done == trips - 1) at1024 = Director.DescribeKernelReferences();
            }

            Observe("references_64", at64);
            Observe("references_1024", at1024);
            Expect("all_round_trips", done == trips, done.ToString());
            Expect("references_do_not_grow", at64 != "" && at64 == at1024);
            Observe("instances_kept", Director.LiveGenerationCount);
            Observe("first_64_ms", first.Elapsed.TotalMilliseconds.ToString("F2"));
            Observe("last_64_ms", last.Elapsed.TotalMilliseconds.ToString("F2"));
        });

        /// <summary>撤去が待たない 2 つの戻り（OnStabled、入場の ViewIn）を握ったまま外し、戻した後に控えの数が元へ戻るか。</summary>
        [UnityTest]
        public IEnumerator O15b_LateReturnsReleaseReferences([Values("Stabled", "ViewIn")] string stage, [Values] bool fails)
            => Branch("O15b-" + stage + (fails ? "-fails" : ""), new string[0], async () =>
        {
            Build("P", "D:P:dem");
            await Ready("P");
            Observe("before", Director.DescribeKernelReferences());
            Hold(stage + ":D");
            if (fails) _on[stage + ":D"] = async () =>
            {
                await _gates[stage + ":D"].Task;
                throw new InvalidOperationException("late " + stage);
            };
            Settled add = Watch(Scenes.Add("D"));
            await Arrive("D の " + stage, () => Seen(stage + "+:D#1"));
            Settled removal = Watch(Scenes.Remove(Scenes.Find("D")!));
            await Until(() => removal.Done);
            Observe("held", "add=" + add + " removal=" + removal + " " + Director.DescribeKernelReferences());
            Open(stage + ":D");
            await Frames(3);
            Observe("returned", "add=" + add + " removal=" + removal + " " + Director.DescribeKernelReferences());
        });

        [UnityTest]
        public IEnumerator O16_ManyChildrenRemovedWithParent() => Branch("O16", new string[0], async () =>
        {
            const int children = 255; // 親と合わせて、規模の上限の 256 個体
            Build(new[] { "P" }.Concat(Enumerable.Range(0, children).Select(i => "C" + i + ":P:dem")).ToArray());
            Director.RootObjectsFactory = null;
            ISceneInstance p = await Ready("P");
            int ready = 0;
            for (int i = 0; i < children; i++)
            {
                if (IsReady(Watch(Scenes.Add("C" + i)))) ready++;
            }

            _log.Clear();
            Observe("children_ready", ready);
            var watch = Stopwatch.StartNew();
            Settled? removal = null;
            try
            {
                removal = Watch(Scenes.Remove(p));
            }
            catch (Exception ex)
            {
                Observe("remove_threw", ex.GetType().Name + " " + ex.Message);
            }

            await Until(() => removal == null || removal.Done);
            Observe("removal", removal?.ToString() ?? "threw");
            Observe("removal_ms", watch.ElapsedMilliseconds);
            Observe("children_disposed", _log.Count(x => x.StartsWith("Dispose:C", StringComparison.Ordinal)));
            _log.Clear();
        });
    }
}
