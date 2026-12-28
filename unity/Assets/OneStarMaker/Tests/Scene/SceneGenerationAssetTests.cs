#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.AssetManagement;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 親の撤去と、同じ名前の次の世代。親の撤去は、ロード中の子が借りた asset を返し終えてから終わる。終わった個体の hook が後から
    /// 戻っても、次の個体の Ready・View・asset は変わらず、旧い分の貸し出しは残らない。
    /// </summary>
    [TestFixture]
    public sealed class SceneGenerationAssetTests : SceneOperationTestBase
    {
        private const string Season = "Season";
        private const string Cell = "Cell";
        private const string LateKey = "Assets/Test/Late.asset";
        private const string SharedKey = "Assets/Test/Shared.asset";

        private readonly List<GameObject> _roots = new();
        private KeyedBackend _backend = null!;

        private IScenes Scenes => Director;

        [SetUp]
        public void SetUpBackend()
        {
            _backend = new KeyedBackend();
            AssetManagement = new Runtime.AssetManagement.AssetManagement(_backend);
        }

        [TearDown]
        public void DestroyObjects()
        {
            foreach (var root in _roots)
            {
                if (root != null)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            _roots.Clear();
            _backend.DestroyAssets();
        }

        /// <summary>季節とセルが PreLoad で 1 つずつ借りる。セルのロード中に季節を外す。</summary>
        [UnityTest]
        public IEnumerator ParentRemoval_WaitsForTheLoadingCell_AndNothingStaysBorrowed() => UniTask.ToCoroutine(async () =>
        {
            BuildSeason();
            var before = Counts();
            Borrow(Season, "Assets/Test/SeasonOwn.asset");
            Borrow(Cell, "Assets/Test/CellOwn.asset");
            var season = await Within(Scenes.Add(Season));
            var load = new UniTaskCompletionSource();
            Director.SceneLoadGates[Cell] = load;
            var add = Scenes.AddChild(season, Cell);
            await WaitAsync("the cell loads", () => StateIs(Cell, SceneState.Loading));
            Assert.That(Owned(Season), Is.EqualTo(1));
            Assert.That(Owned(Cell), Is.EqualTo(1), "the cell borrows before the season leaves");

            var order = new List<string>();
            var unload = Director.UnitySceneUnloadAction!;
            Director.UnitySceneUnloadAction = id =>
            {
                order.Add("Unload:" + id);
                return unload(id);
            };
            _backend.OnRelease = address => order.Add("Release:" + address);
            var removal = Scenes.Remove(season);
            await HoldAsync("the season waits for the loading cell", () => !removal.IsSettled && Owned(Season) == 1 && Owned(Cell) == 1);
            load.TrySetResult();
            Assert.That((await Within(removal)).Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That((await NotReadyAsync(add)).End.Reason, Is.EqualTo(SceneEndReason.ParentRemoved));

            Assert.That(order, Is.EqualTo(new[]
            {
                "Unload:" + Cell, "Release:Assets/Test/CellOwn.asset", "Unload:" + Season, "Release:Assets/Test/SeasonOwn.asset",
            }));
            Assert.That(Owned(Season) + Owned(Cell), Is.Zero);
            Assert.That(Counts(), Is.EqualTo(before));
        });

        public enum Late
        {
            StabledReturns,
            AssetArrives,
            ViewInReturns,
            TokenCanceled,
        }

        /// <summary>季節を外した後に同じ名前のセルを出す。旧いセルに残っていた仕事が後から戻っても、新しいセルは変わらない。</summary>
        [UnityTest]
        public IEnumerator LateReturnOfTheOldCell_DoesNotTouchTheNext([Values] Late late) => UniTask.ToCoroutine(async () =>
        {
            BuildSeason();
            var gate = new UniTaskCompletionSource();
            var entered = new UniTaskCompletionSource();
            Exception? oldLoadEnded = null;
            var generation = 0;
            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity != Cell)
                {
                    return;
                }

                var own = ++generation;
                scene.PreLoadAction = async ct => await scene.LoadSceneScopedAssetForTest<Texture2D>(AssetKey.FromAddress("Assets/Test/Own" + own + ".asset"), ct);
                if (own != 1)
                {
                    return;
                }

                if (late == Late.StabledReturns)
                {
                    scene.StabledAction = () =>
                    {
                        entered.TrySetResult();
                        return gate.Task;
                    };
                }
                else if (late == Late.AssetArrives)
                {
                    _backend.Hold(LateKey);
                    scene.StabledAction = async () =>
                    {
                        var wait = scene.LoadSceneScopedAssetForTest<Texture2D>(AssetKey.FromAddress(LateKey));
                        entered.TrySetResult();
                        try { await wait; }
                        catch (Exception ex) { oldLoadEnded = ex; }
                    };
                }
            };
            Director.RootObjectsFactory = id => id == Cell
                ? new[] { CreateView(generation == 1 && late == Late.ViewInReturns ? gate : null, entered) }
                : Array.Empty<GameObject>();

            using var cts = new CancellationTokenSource();
            var season = await Within(Scenes.Add(Season));
            var first = Scenes.AddChild(season, Cell, cts.Token);
            if (late == Late.TokenCanceled)
            {
                await Within(first);
            }
            else
            {
                await Within(entered.Task);
            }

            await Within(Scenes.Remove(season));
            Assert.That(first.Instance!.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded), "the old cell does not wait for its late work");
            Assert.That(Owned(Cell), Is.Zero);

            season = await Within(Scenes.Add(Season));
            var next = await Within(Scenes.AddChild(season, Cell));
            var view = UICommon.GetUIView(Cell);
            Assert.That(view != null, Is.True);
            Assert.That(Owned(Cell), Is.EqualTo(1));

            gate.TrySetResult();
            _backend.Complete(LateKey);
            cts.Cancel();
            await WaitAsync("the late work returns", () => Director.OpenStageCount == 0);
            await HoldAsync("the next cell stays", () => next.IsAvailable && UICommon.GetUIView(Cell) == view && Owned(Cell) == 1);
            Assert.That(AssetManagement.GetOwners(AssetKey.FromAddress(LateKey)), Is.Empty, "nothing of the old cell stays borrowed");
            if (late == Late.AssetArrives)
            {
                Assert.That(oldLoadEnded, Is.InstanceOf<OperationCanceledException>());
                Assert.That(_backend.Released, Does.Contain(LateKey), "what arrived late was returned");
            }
        });

        /// <summary>
        /// 旧いセルの OnStabled が読み始めた key を、次のセルが別の token で求めて合流する。旧い token の取消は旧い待ちだけを止める。
        /// </summary>
        [UnityTest]
        public IEnumerator SharedLoad_OldCellsCancellation_LeavesTheNextCellLoading() => UniTask.ToCoroutine(async () =>
        {
            BuildSeason();
            _backend.Hold(SharedKey);
            using var oldToken = new CancellationTokenSource();
            using var newToken = new CancellationTokenSource();
            var entered = new UniTaskCompletionSource();
            Exception? oldEnded = null;
            var generation = 0;
            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity != Cell)
                {
                    return;
                }

                if (++generation == 1)
                {
                    scene.StabledAction = async () =>
                    {
                        var wait = scene.LoadSceneScopedAssetForTest<Texture2D>(AssetKey.FromAddress(SharedKey), oldToken.Token);
                        entered.TrySetResult();
                        try { await wait; }
                        catch (Exception ex) { oldEnded = ex; }
                    };
                }
                else
                {
                    scene.PreLoadAction = async _ =>
                        await scene.LoadSceneScopedAssetForTest<Texture2D>(AssetKey.FromAddress(SharedKey), newToken.Token);
                }
            };
            var season = await Within(Scenes.Add(Season));
            var first = Scenes.AddChild(season, Cell);
            await Within(entered.Task);
            await Within(Scenes.Remove(first.Instance!));
            var second = Scenes.AddChild(season, Cell);
            await WaitAsync("the next cell waits for the same key", () => StateIs(Cell, SceneState.PreLoading));
            Assert.That(_backend.LoadCount(SharedKey), Is.EqualTo(1), "one backend load");

            oldToken.Cancel();
            await WaitAsync("the old wait ends", () => oldEnded != null);
            Assert.That(oldEnded, Is.InstanceOf<OperationCanceledException>());
            await HoldAsync("the next cell keeps waiting", () => second.Status == SceneRequestStatus.Pending);

            _backend.Complete(SharedKey);
            var next = await Within(second);
            Assert.That(_backend.LoadCount(SharedKey), Is.EqualTo(1));
            Assert.That(AssetManagement.GetOwners(AssetKey.FromAddress(SharedKey)), Has.Count.EqualTo(1));
            Assert.That(Owned(Cell), Is.EqualTo(1));
            await Within(Scenes.Remove(next));
            Assert.That(_backend.Released.FindAll(address => address == SharedKey), Has.Count.EqualTo(1), "returned once");
        });

        /// <summary>次の個体が居なくても、Dispose(bool) が投げる個体でも、終わった後に届いた asset は返る。</summary>
        [UnityTest]
        public IEnumerator LateAsset_IsReturnedWithoutANextCell([Values(false, true)] bool disposeThrows) => UniTask.ToCoroutine(async () =>
        {
            BuildSeason();
            _backend.Hold(LateKey);
            var entered = new UniTaskCompletionSource();
            Exception? ended = null;
            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity != Cell)
                {
                    return;
                }

                scene.StabledAction = async () =>
                {
                    var wait = scene.LoadSceneScopedAssetForTest<Texture2D>(AssetKey.FromAddress(LateKey));
                    entered.TrySetResult();
                    try { await wait; }
                    catch (Exception ex) { ended = ex; }
                };
                if (disposeThrows)
                {
                    scene.DisposeAction = () => throw new InvalidOperationException("cell dispose fault");
                }
            };
            if (disposeThrows)
            {
                LogAssert.Expect(LogType.Error, new Regex("Cleanup failure: Dispose of " + Cell + ".*cell dispose fault", RegexOptions.Singleline));
            }

            var season = await Within(Scenes.Add(Season));
            var cell = Scenes.AddChild(season, Cell);
            await Within(entered.Task);
            await Within(Scenes.Remove(cell.Instance!));
            _backend.Complete(LateKey);
            await WaitAsync("the late load ends", () => ended != null);
            Assert.That(ended, Is.InstanceOf<OperationCanceledException>());
            Assert.That(Owned(Cell), Is.Zero);
            Assert.That(AssetManagement.GetOwners(AssetKey.FromAddress(LateKey)), Is.Empty);
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>破棄の後に始めたロードは、backend を呼ばずに取消で終わる。</summary>
        [UnityTest]
        public IEnumerator LoadStartedAfterTheEnd_NeverReachesTheBackend() => UniTask.ToCoroutine(async () =>
        {
            BuildSeason();
            await Within(Scenes.Add(Season));
            var scene = Factory.GetCreated(Season);
            await Within(Scenes.Remove(Season));
            var failure = await CaptureAsync(scene.LoadSceneScopedAssetForTest<Texture2D>(AssetKey.FromAddress(LateKey)).AsUniTask());
            Assert.That(failure, Is.InstanceOf<OperationCanceledException>());
            Assert.That(_backend.LoadCount(LateKey), Is.Zero);
            Assert.That(Owned(Season), Is.Zero);
        });

        /// <summary>終わった個体の参照を持ち続けても、中核の個体（と、その祖先）は手放されている。残数は往復の前に戻る。</summary>
        [UnityTest]
        public IEnumerator HeldEndedInstances_DoNotKeepTheirLifetimeFacts() => UniTask.ToCoroutine(async () =>
        {
            BuildSeason();
            Borrow(Cell, "Assets/Test/CellOwn.asset");
            var before = Counts();
            var held = new List<SceneInstance>();
            for (var round = 0; round < 3; round++)
            {
                var season = await Within(Scenes.Add(Season));
                var cell = await Within(Scenes.AddChild(season, Cell));
                held.Add((SceneInstance)season);
                held.Add((SceneInstance)cell);
                await Within(Scenes.Remove(season));
                Assert.That(Counts(), Is.EqualTo(before), "round " + round);
            }

            foreach (var instance in held)
            {
                Assert.That(instance.IsEnded, Is.True);
                Assert.That(instance.Facts, Is.Null, instance.ToString());
            }

            Assert.That(Owned(Cell), Is.Zero);
        });

        // ─── 組み立て ───

        private void BuildSeason()
            => BuildTree((Season, null, LoadType.OnDemand), (Cell, Season, LoadType.OnDemand));

        /// <summary>その Scene に、PreLoad で Scene 所有の asset を 1 つ借りさせる。</summary>
        private void Borrow(string id, string address)
        {
            var previous = Factory.OnCreated;
            Factory.OnCreated = scene =>
            {
                previous?.Invoke(scene);
                if (scene.SceneResource.Identity == id)
                {
                    scene.PreLoadAction = async ct => await scene.LoadSceneScopedAssetForTest<Texture2D>(AssetKey.FromAddress(address), ct);
                }
            };
        }

        private int Owned(string id) => AssetManagement.GetOwnedAssets(AssetOwner.Scene(id)).Count;

        private (int Instances, int Requests, int Removals, int Stages) Counts()
            => (Director.LiveGenerationCount, Director.OpenRequestCount, Director.OpenRemovalCount, Director.OpenStageCount);

        private GameObject CreateView(UniTaskCompletionSource? gate, UniTaskCompletionSource entered)
        {
            var root = new GameObject("generation test view");
            _roots.Add(root);
            var view = root.AddComponent<GatedViewInUIView>();
            view.Gate = gate;
            view.Entered = entered;
            return root;
        }

        private sealed class GatedViewInUIView : UIView
        {
            public UniTaskCompletionSource? Gate;
            public UniTaskCompletionSource? Entered;

            public override UniTask ViewIn(CancellationToken ct)
            {
                if (Gate == null)
                {
                    return UniTask.CompletedTask;
                }

                Entered!.TrySetResult();
                return Gate.Task;
            }
        }

        /// <summary>
        /// address ごとにロードを保留できる backend。受けた token が取り消されると、実物と同じくロードごと失敗する。Scene の I/O は使わない。
        /// </summary>
        private sealed class KeyedBackend : IAssetBackend
        {
            private readonly Dictionary<string, UniTaskCompletionSource<IBackendAsset>> _held = new(StringComparer.Ordinal);
            private readonly Dictionary<string, int> _loads = new(StringComparer.Ordinal);
            private readonly List<KeyedAsset> _assets = new();

            public List<string> Released { get; } = new();

            public Action<string>? OnRelease { get; set; }

            public void Hold(string address) => _held[address] = new UniTaskCompletionSource<IBackendAsset>();

            public void Complete(string address)
            {
                if (_held.TryGetValue(address, out var held))
                {
                    held.TrySetResult(Create(address));
                }
            }

            public int LoadCount(string address) => _loads.TryGetValue(address, out var count) ? count : 0;

            public void DestroyAssets()
            {
                foreach (var asset in _assets)
                {
                    if (asset.Asset != null)
                    {
                        UnityEngine.Object.DestroyImmediate(asset.Asset);
                    }
                }
            }

            public UniTask<IBackendAsset> LoadAssetAsync<T>(string address, CancellationToken ct) where T : UnityEngine.Object
            {
                _loads[address] = LoadCount(address) + 1;
                if (!_held.TryGetValue(address, out var held))
                {
                    return UniTask.FromResult<IBackendAsset>(Create(address));
                }

                if (ct.CanBeCanceled)
                {
                    ct.Register(() => held.TrySetCanceled(ct));
                }

                return held.Task;
            }

            public IBackendAsset LoadAssetSync<T>(string address) where T : UnityEngine.Object => throw new NotSupportedException();

            public UniTask<IBackendScene> LoadSceneAsync(string address, SceneLoadOptions options, CancellationToken ct)
                => throw new NotSupportedException();

            public UniTask UnloadSceneAsync(IBackendScene scene, CancellationToken ct) => throw new NotSupportedException();

            public UniTask<IBackendInstance> InstantiateAsync(string address, Transform? parent, bool worldSpace, CancellationToken ct)
                => throw new NotSupportedException();

            public void Release(IBackendAsset asset)
            {
                var keyed = (KeyedAsset)asset;
                keyed.IsValid = false;
                Released.Add(keyed.Address);
                OnRelease?.Invoke(keyed.Address);
            }

            private KeyedAsset Create(string address)
            {
                var asset = new KeyedAsset(address, new Texture2D(1, 1));
                _assets.Add(asset);
                return asset;
            }
        }

        private sealed class KeyedAsset : IBackendAsset
        {
            internal KeyedAsset(string address, UnityEngine.Object asset)
            {
                Address = address;
                Asset = asset;
            }

            internal string Address { get; }

            public UnityEngine.Object? Asset { get; }

            public bool IsValid { get; internal set; } = true;
        }
    }
}
