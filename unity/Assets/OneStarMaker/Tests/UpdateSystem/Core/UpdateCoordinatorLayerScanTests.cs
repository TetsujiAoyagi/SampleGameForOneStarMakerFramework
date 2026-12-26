#nullable enable

using System;
using System.Collections.Generic;
using NUnit.Framework;
using OneStarMaker.Foundation.UpdateSystem;
using OneStarMaker.Foundation.UpdateSystem.World;

namespace OneStarMaker.Tests.UpdateSystem
{
    [TestFixture]
    public sealed class UpdateCoordinatorLayerScanTests
    {
        private sealed class Element : IUpdateElement
        {
            private readonly string _name;
            private readonly List<string> _events;
            public Action? Start;
            public Action? Update;
            public Action? Late;

            public Element(string name, List<string> events)
            {
                _name = name;
                _events = events;
            }

            public void OnElementStart()
            {
                _events.Add(_name + ".Start");
                Start?.Invoke();
            }

            public void OnElementUpdate(in UpdateFrameContext context)
            {
                _events.Add($"{_name}.Update{context.FrameIndex}");
                Update?.Invoke();
            }

            public void OnElementLateUpdate(in UpdateFrameContext context)
            {
                _events.Add($"{_name}.LateUpdate{context.FrameIndex}");
                Late?.Invoke();
            }
        }

        private sealed class NativeTrace : IUpdateExecutionBackend
        {
            private readonly List<string> _events;
            private readonly string _name;
            public Action<UpdateExecutionPhase>? OnTick;

            public NativeTrace(string name, List<string> events)
            {
                _name = name;
                _events = events;
            }

            public void ExecuteManaged(in ManagedExecutionBatch batch) => throw new NotSupportedException();

            public void ExecuteNative<TState>(NativeExecutionBatch<TState> batch) where TState : unmanaged
            {
                _events.Add($"{_name}.{batch.Phase}{batch.Context.FrameIndex}");
                OnTick?.Invoke(batch.Phase);
            }
        }

        private sealed class Scenario
        {
            public readonly UpdateCoordinator World = new();
            public readonly List<string> Events = new();
            public readonly Element X;
            public readonly Element M;
            public readonly Element T;

            public Scenario()
            {
                X = Add("X", 0, "X");
                M = Add("M", 10, "M");
                T = Add("T", 30, "T");
            }

            public Element Add(string layer, int order, string name)
            {
                var result = new Element(name, Events);
                World.RegisterElement(layer, result, layerOrder: order);
                return result;
            }

            public NativeTrace AddNative(string layer, int order, NativeStateRegistry<int> registry)
            {
                var backend = new NativeTrace("native" + layer, Events);
                World.RegisterNative(registry, backend, new Element("mirror", Events), 1, out _,
                    layerId: layer, layerOrder: order);
                return backend;
            }

            public void Begin()
            {
                Assert.AreEqual(3, World.ActivatePendingRegistrations());
                Expect("X.Start", "M.Start", "T.Start");
            }

            public void Tick()
            {
                World.RunUpdate(1f, 1f);
                World.RunLateUpdate(1f, 1f);
            }

            public void Expect(params string[] expected)
            {
                CollectionAssert.AreEqual(expected, Events);
                Events.Clear();
            }

            public void ExpectFrame(int index, params string[] names)
            {
                var expected = new List<string>();
                foreach (var phase in new[] { "Update", "LateUpdate" })
                    foreach (var name in names)
                        expected.Add($"{name}.{phase}{index}");
                Expect(expected.ToArray());
            }
        }

        private static void Once(Element source, bool late, Action action)
        {
            if (late)
                source.Late = () => { source.Late = null; action(); };
            else
                source.Update = () => { source.Update = null; action(); };
        }

        [Test]
        public void ManagedInsertion_VisitsEachLayerOnce()
        {
            foreach (var late in new[] { false, true })
            foreach (var precreated in new[] { false, true })
            {
                Check("M", "B", 5, "X B M T");
                Check("M", "B", 10, "X B M T");
                Check("M", "Z", 10, "X M B T");
                Check("M", "B", 20, "X M B T");
                Check("M", "T", 30, "X M T B");
                Check("M", "B", -1, "C B X M T", addTwo: true);
                Check("X", "B", -1, "B X M T");
                Check("T", "B", 5, "X B M T");
                Check("M", "B", 5, "B M T", pause: true);

                void Check(string source, string layer, int order, string next, bool addTwo = false, bool pause = false)
                {
                    var s = new Scenario();
                    if (precreated)
                    {
                        s.World.GetOrCreateLayer(layer, order);
                        if (addTwo) s.World.GetOrCreateLayer("C", -2);
                    }
                    if (pause) s.World.GetOrCreateLayer("X", 0).IsPaused = true;
                    s.Begin();
                    Once(source == "X" ? s.X : source == "T" ? s.T : s.M, late, () =>
                    {
                        s.Add(layer, order, "B");
                        if (addTwo) s.Add("C", -2, "C");
                    });
                    s.Tick();
                    if (pause) s.ExpectFrame(1, "M", "T");
                    else s.ExpectFrame(1, "X", "M", "T");

                    Assert.AreEqual(addTwo ? 2 : 1, s.World.ActivatePendingRegistrations());
                    if (addTwo) s.Expect("C.Start", "B.Start");
                    else s.Expect("B.Start");
                    s.Tick();
                    s.ExpectFrame(2, next.Split(' '));
                }
            }
        }

        [Test]
        public void StartInsertion_ActivatesOnlyUnvisitedLayers()
        {
            foreach (var precreated in new[] { false, true })
            {
                var s = new Scenario();
                if (precreated)
                {
                    s.World.GetOrCreateLayer("A", -2);
                    s.World.GetOrCreateLayer("B", -1);
                    s.World.GetOrCreateLayer("Y", 20);
                }
                s.M.Start = () =>
                {
                    s.Add("M", 10, "anotherM");
                    s.Add("X", 0, "anotherX");
                    s.World.GetOrCreateLayer("A", -2);
                    s.World.GetOrCreateLayer("B", -1);
                    s.Add("Y", 20, "Y");
                    s.Add("T", 30, "anotherT");
                };

                Assert.AreEqual(5, s.World.ActivatePendingRegistrations());
                s.Expect("X.Start", "M.Start", "Y.Start", "T.Start", "anotherT.Start");
                Assert.AreEqual(2, s.World.ActivatePendingRegistrations());
                s.Expect("anotherX.Start", "anotherM.Start");
                Assert.AreEqual(0, s.World.ActivatePendingRegistrations());
                s.Expect();
            }
        }

        [Test]
        public void NativeInsertion_PreservesPhaseOrder()
        {
            foreach (var precreated in new[] { false, true })
            {
                foreach (var late in new[] { false, true })
                foreach (var fromNative in new[] { false, true })
                {
                    using var registry = new NativeStateRegistry<int>();
                    var s = new Scenario();
                    s.Begin();
                    var backend = s.AddNative("M", 10, registry);
                    if (precreated) s.World.GetOrCreateLayer("B", 5);
                    void Insert() => s.World.GetOrCreateLayer("B", 5);
                    if (fromNative)
                    {
                        backend.OnTick = phase =>
                        {
                            if ((phase == UpdateExecutionPhase.LateUpdate) != late) return;
                            backend.OnTick = null;
                            Insert();
                        };
                    }
                    else
                    {
                        Once(s.M, late, Insert);
                    }
                    s.Tick();
                    s.ExpectFrame(1, "X", "nativeM", "M", "T");
                }

                using var before = new NativeStateRegistry<int>();
                using var after = new NativeStateRegistry<int>();
                var scenario = new Scenario();
                scenario.Begin();
                if (precreated)
                {
                    scenario.World.GetOrCreateLayer("B", 5);
                    scenario.World.GetOrCreateLayer("Y", 20);
                }
                Once(scenario.M, false, () =>
                {
                    scenario.AddNative("B", 5, before);
                    scenario.AddNative("Y", 20, after);
                });
                scenario.Tick();
                scenario.Expect("X.Update1", "M.Update1", "nativeY.Update1", "T.Update1",
                    "X.LateUpdate1", "nativeB.LateUpdate1", "M.LateUpdate1", "nativeY.LateUpdate1", "T.LateUpdate1");
            }
        }

        [Test]
        public void NestedActivation_LeavesOuterPositionIntact()
        {
            foreach (var late in new[] { false, true })
            foreach (var precreated in new[] { false, true })
            {
                var s = new Scenario();
                s.Begin();
                if (precreated) s.World.GetOrCreateLayer("B", 5);
                int activated = -1;
                Once(s.M, late, () =>
                {
                    s.Add("B", 5, "B");
                    activated = s.World.ActivatePendingRegistrations();
                });
                s.Tick();
                Assert.AreEqual(1, activated);
                if (late)
                    s.Expect("X.Update1", "M.Update1", "T.Update1",
                        "X.LateUpdate1", "M.LateUpdate1", "B.Start", "T.LateUpdate1");
                else
                    s.Expect("X.Update1", "M.Update1", "B.Start", "T.Update1",
                        "X.LateUpdate1", "B.LateUpdate1", "M.LateUpdate1", "T.LateUpdate1");
                s.Tick();
                s.ExpectFrame(2, "X", "B", "M", "T");

                var conflict = new Scenario();
                conflict.Begin();
                if (precreated) conflict.World.GetOrCreateLayer("B", 5);
                bool rejected = false;
                Once(conflict.M, late, () =>
                {
                    try { conflict.World.RegisterElement("B", conflict.M, layerOrder: 5); }
                    catch (InvalidOperationException) { rejected = true; }
                });
                conflict.Tick();
                Assert.IsTrue(rejected);
                Assert.IsTrue(conflict.World.TryGetLayer("B", out _));
                conflict.ExpectFrame(1, "X", "M", "T");
            }
        }
    }
}
