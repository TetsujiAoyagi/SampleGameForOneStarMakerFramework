#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 親の個体に束縛した子の操作（AC12・AC21）と、親子の Ready と service（AC19）を、実 Director の合成の木で見る。
    /// </summary>
    [TestFixture]
    public sealed class SceneBoundChildTests : SceneOperationTestBase
    {
        private IScenes Scenes => Director;

        private static bool IsScene(TestSceneBase created, string id) => created.SceneResource.Identity == id;

        private readonly List<GameObject> _roots = new();

        [TearDown]
        public void DestroyRoots()
        {
            for (var i = 0; i < _roots.Count; i++)
            {
                if (_roots[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_roots[i]);
                }
            }

            _roots.Clear();
        }

        // ─── AC12 ───

        /// <summary>AC12-a: 親の撤去の開始の後は ParentLeaving、Ended の後は ParentEnded で拒む。同じ名前の次の世代の親へは結ばれない。</summary>
        [UnityTest]
        public IEnumerator BoundAdd_RejectedAfterParentClosingOrEnded()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var parent = await Within(Scenes.Add("P"));
            var gate = new UniTaskCompletionSource();
            UnloadGates["P"] = gate;

            var removal = Scenes.Remove(parent);
            var leaving = Scenes.AddChild(parent, "C");
            Assert.That(leaving.Status, Is.EqualTo(SceneRequestStatus.Rejected), "AC12: rejected while the parent is closing");
            Assert.That(leaving.Rejection, Is.EqualTo(SceneRejectReason.ParentLeaving));
            Assert.That(leaving.Instance, Is.Null);
            Assert.That(await CaptureAsync(leaving.AsUniTask()), Is.InstanceOf<SceneRequestRejectedException>());

            gate.TrySetResult();
            await Within(removal);
            var ended = Scenes.AddChild(parent, "C");
            Assert.That(ended.Status, Is.EqualTo(SceneRequestStatus.Rejected));
            Assert.That(ended.Rejection, Is.EqualTo(SceneRejectReason.ParentEnded), "AC12: rejected after the parent ended");

            var next = await Within(Scenes.Add("P"));
            Assert.That(next, Is.Not.SameAs(parent));
            var stale = Scenes.AddChild(parent, "C");
            Assert.That(stale.Rejection, Is.EqualTo(SceneRejectReason.ParentEnded), "AC12: not bound to the next generation of the parent");
            await HoldAsync("AC12 no child", () => !Director.ContainsScene("C") && !Factory.WasCreated("C"));
        });

        /// <summary>
        /// AC12-b: 名前だけの Add が撤去を始めた親に当たる（T13）。親を作り直さず、子は残らない。
        /// 新しい入口は同期に Rejected(ParentLeaving)（SS-2 §4.3）、旧い入口は InvalidOperationException。
        /// </summary>
        [UnityTest]
        public IEnumerator NameOnlyAdd_ClosingParent_NoRecreateNoResidue()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var parentCreated = 0;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "P"))
                {
                    parentCreated++;
                }
            };
            await Within(Scenes.Add("P"));
            var gate = new UniTaskCompletionSource();
            Factory.GetCreated("P").PreUnLoadAction = () => gate.Task;

            var removal = Scenes.Remove("P");
            await WaitAsync("AC12 parent pre-unloading", () => StateIs("P", SceneState.PreUnloading));
            var request = Scenes.Add("C");
            var legacy = Director.AddScene("C", null, CancellationToken.None);
            gate.TrySetResult();
            await Within(removal);

            Assert.That(request.Status, Is.EqualTo(SceneRequestStatus.Rejected), "SS-2: the new request is rejected at admission");
            Assert.That(request.Rejection, Is.EqualTo(SceneRejectReason.ParentLeaving));
            Assert.That(request.Instance, Is.Null, "SS-2: no generation is created under the closing parent");
            Assert.That(await CaptureAsync(request.AsUniTask()), Is.InstanceOf<SceneRequestRejectedException>());
            Assert.That(await CaptureAsync(legacy), Is.InstanceOf<InvalidOperationException>(), "AC12: the legacy request keeps its type");
            await HoldAsync("AC12 no residue", () => !Director.ContainsScene("C") && !Director.ContainsScene("P"));
            Assert.That(parentCreated, Is.EqualTo(1), "AC12: the parent is not recreated");
        });

        /// <summary>AC12-c: この Director が作っていない個体（別の Director の個体、偽の実装）は同期の ArgumentException。</summary>
        [UnityTest]
        public IEnumerator ForeignInstance_RejectedWithArgumentException()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var other = new TestableSceneDirector(new FakeSceneFactory(), UICommon, Map, AssetManagement);
            try
            {
                var foreign = await Within(((IScenes)other).Add("P"));
                Assert.Throws<ArgumentException>(() => Scenes.AddChild(foreign, "C"), "AC12: another Director's instance as the parent");
                Assert.Throws<ArgumentException>(() => Scenes.Remove(foreign), "AC12: another Director's instance as the target");

                var fake = new FakeInstance("P");
                Assert.Throws<ArgumentException>(() => Scenes.AddChild(fake, "C"), "AC12: a fake implementation as the parent");
                Assert.Throws<ArgumentException>(() => Scenes.Remove(fake), "AC12: a fake implementation as the target");
            }
            finally
            {
                other.Dispose();
            }
        });

        // ─── AC19 ───

        /// <summary>
        /// AC19-a: NecessaryAlways の子 N は、hook から戻った後の継続で親の WaitService を待つ。待ちは親の Stable で完了し、
        /// 子の Ready は親の Stable より前に立つ（子の Ready を妨げない）。
        /// </summary>
        [UnityTest]
        public IEnumerator NecessaryChild_WaitServiceInContinuation()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            var gate = new UniTaskCompletionSource();
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "P"))
                {
                    created.LoadedAction = _ => gate.Task;
                }
            };

            UniTask<SceneBase>? wait = null;
            var parentStableAtChildReady = true;
            OnEvent = sceneEvent =>
            {
                if (sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "N" && wait == null)
                {
                    parentStableAtChildReady = StateIs("P", SceneState.Stable);
                    // 子の継続（hook の外）で親の service を待つ。
                    wait = sceneEvent.Instance!.Parent!.WaitService<SceneBase>();
                }
            };

            var request = Scenes.Add("P");
            await WaitAsync("AC19 child ready", () => wait != null);
            Assert.That(parentStableAtChildReady, Is.False, "AC19: the child's Ready comes before the parent's Stable");
            var pending = wait!.Value;
            await HoldAsync("AC19 wait pending", () => pending.Status == UniTaskStatus.Pending);
            gate.TrySetResult();
            var service = await Within(pending);
            Assert.That(service, Is.SameAs(Factory.GetCreated("P")), "AC19: the parent's service at its Stable");
            await Within(request);
        });

        /// <summary>
        /// AC19-b: 親の ViewIn の間（Initializing）に受理した OnDemand の子は、hook の中で親の WaitService を待ってよい（実測 M8 の形）。
        /// 親の Stable は OnDemand の子を待たないので、待ちは親の Stable で完了する。
        /// </summary>
        [UnityTest]
        public IEnumerator OnDemandChildDuringParentInitializing_WaitServiceInHook()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var viewInEntered = new UniTaskCompletionSource();
            var viewInRelease = new UniTaskCompletionSource();
            Director.RootObjectsFactory = id =>
            {
                if (id != "P")
                {
                    return Array.Empty<GameObject>();
                }

                var go = new GameObject("GatedRoot");
                var view = go.AddComponent<GatedViewInUIView>();
                view.Entered = viewInEntered;
                view.Release = viewInRelease;
                _roots.Add(go);
                return new[] { go };
            };

            SceneBase? serviceInHook = null;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "C"))
                {
                    created.PreLoadAction = async ct =>
                    {
                        var self = Director.GetCurrentInstance("C")!;
                        serviceInHook = await self.Parent!.WaitService<SceneBase>(ct);
                    };
                }
            };

            var parentRequest = Scenes.Add("P");
            await viewInEntered.Task;
            Assert.That(StateIs("P", SceneState.Initializing), Is.True);
            var child = Scenes.Add("C");
            await HoldAsync("AC19 hook waiting", () => serviceInHook == null && child.Status == SceneRequestStatus.Pending);
            viewInRelease.TrySetResult();
            await Within(parentRequest);
            await Within(child);
            Assert.That(serviceInHook, Is.SameAs(Factory.GetCreated("P")), "AC19: the hook's wait completes at the parent's Stable");
        });

        /// <summary>
        /// AC19-c: 親の撤去の開始で TryGetService は false、WaitService は SceneServiceUnavailableException。型の違う WaitService は
        /// InvalidCastException。親の Stable の後に受理した OnDemand の子の hook では TryGetService が true。
        /// </summary>
        [UnityTest]
        public IEnumerator ServiceWithdrawnAtClosing_AndTypeMismatch()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            bool? publishedInChildHook = null;
            Factory.OnCreated = created =>
            {
                if (IsScene(created, "C"))
                {
                    created.PreLoadAction = ct =>
                    {
                        publishedInChildHook = Director.GetCurrentInstance("C")!.Parent!.TryGetService<SceneBase>(out _);
                        return UniTask.CompletedTask;
                    };
                }
            };

            // Q28: P の OnStabled を止め、P が Stable かつ Ready の前の間に C を受理する（公開は Stable の時点で、Ready ではない）。
            var stabledGate = new UniTaskCompletionSource();
            Factory.OnCreated += created =>
            {
                if (IsScene(created, "P"))
                {
                    created.StabledAction = () => stabledGate.Task;
                }
            };
            var parentRequest = Scenes.Add("P");
            var parent = parentRequest.Instance!;
            await WaitAsync("Q28 P stable, not ready", () => Director.IsSceneStable("P") && !parent.HasReachedReady);
            Assert.That(parent.TryGetService<SceneBase>(out var service), Is.True, "AC19: published at Stable");
            Assert.That(service, Is.SameAs(Factory.GetCreated("P")));
            Assert.That(await CaptureAsync(parent.WaitService<IComparable>().AsUniTask()), Is.InstanceOf<InvalidCastException>(), "AC19: type mismatch");

            var child = Scenes.Add("C");
            await WaitAsync("Q28 C preloaded", () => publishedInChildHook.HasValue);
            Assert.That(parent.HasReachedReady, Is.False, "Q28: P is still before Ready when C's hook runs");
            Assert.That(publishedInChildHook, Is.True, "AC19: published in the hook of a child admitted after the parent's Stable");
            stabledGate.TrySetResult();
            await Within(parentRequest);
            await Within(child);

            var gate = new UniTaskCompletionSource();
            UnloadGates["P"] = gate;
            var removal = Scenes.Remove(parent);
            Assert.That(parent.TryGetService<SceneBase>(out _), Is.False, "AC19: withdrawn at the start of the removal");
            Assert.That(parent.IsServicePublished, Is.False);
            Assert.That(await CaptureAsync(parent.WaitService<SceneBase>().AsUniTask()), Is.InstanceOf<SceneServiceUnavailableException>());
            gate.TrySetResult();
            await Within(removal);
        });

        // ─── AC21 ───

        /// <summary>
        /// AC21: ダイアログの形。親 H の下の子 D を AddChild で開き、D を外すと、開いた側の WhenEnded は Removed。
        /// 別の場合に H ごと外すと、D の WhenEnded は ParentRemoved。
        /// </summary>
        [UnityTest]
        public IEnumerator DialogUseCase_OpenWaitClose()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("H", null, LoadType.OnDemand), ("D", "H", LoadType.OnDemand));
            var host = await Within(Scenes.Add("H"));
            var dialog = await Within(Scenes.AddChild(host, "D"));
            Assert.That(dialog.Parent, Is.SameAs(host));
            // D が自分を外す（ConfirmDialogScene の Scenes.Remove(Self) と同じ操作）。
            Scenes.Remove(dialog);
            var closed = await Within(dialog.WhenEnded);
            Assert.That(closed.Reason, Is.EqualTo(SceneEndReason.Removed), "AC21: the opener reads that the dialog closed");
            Assert.That(host.IsAvailable, Is.True);

            var second = await Within(Scenes.AddChild(host, "D"));
            Assert.That(second, Is.Not.SameAs(dialog));
            await Within(Scenes.Remove(host));
            var parentGone = await Within(second.WhenEnded);
            Assert.That(parentGone.Reason, Is.EqualTo(SceneEndReason.ParentRemoved), "AC21: removed together with the host");
        });

        // ─── 偽物 ───

        private sealed class GatedViewInUIView : UIView
        {
            public UniTaskCompletionSource? Entered;
            public UniTaskCompletionSource? Release;

            public override async UniTask ViewIn(CancellationToken ct)
            {
                Entered?.TrySetResult();
                if (Release != null)
                {
                    await Release.Task;
                }
            }
        }

        private sealed class FakeInstance : ISceneInstance
        {
            public FakeInstance(string identity) => Identity = identity;

            public string Identity { get; }

            public ISceneInstance? Parent => null;

            public long Sequence => 1;

            public bool HasReachedReady => true;

            public bool IsClosing => false;

            public bool IsAvailable => true;

            public bool IsServicePublished => false;

            public UniTask<bool> WhenReady => UniTask.FromResult(true);

            public UniTask<SceneEnd> WhenEnded => UniTask.Never<SceneEnd>(CancellationToken.None);

            public UniTask<SceneLifetimeEnd> Ended => UniTask.Never<SceneLifetimeEnd>(CancellationToken.None);

            public bool TryGetService<T>(out T service) where T : class
            {
                service = null!;
                return false;
            }

            public UniTask<T> WaitService<T>(CancellationToken ct = default) where T : class
                => UniTask.FromException<T>(new InvalidOperationException("fake"));
        }
    }
}
