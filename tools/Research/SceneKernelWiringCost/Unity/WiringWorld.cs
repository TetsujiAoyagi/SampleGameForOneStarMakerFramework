#nullable enable

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using OneStarMaker.Runtime.UISystem;
using UnityEngine;

namespace OneStarMaker.SceneKernelCost
{
    /// <summary>
    /// 1 つの Director と、同期に終わる偽の factory・hook・I/O。違うのは環境変数の切替だけで、両側が同じ file を通る。
    /// </summary>
    internal sealed class WiringWorld : IDisposable
    {
        private readonly CostDirector _director;

        internal WiringWorld(SceneResourceMap map, UICommon ui)
        {
            _director = new CostDirector(this, ui, map);
        }

        internal IScenes Scenes => _director;

        /// <summary>実体の unload の発行の数。</summary>
        internal int Unloads;

        /// <summary>計時を止める相手（撤去の対象自身）。</summary>
        internal string? Target;

        /// <summary>立てると、実体のロードを終わらせずに握る。</summary>
        internal bool HoldLoads;

        internal readonly List<UniTaskCompletionSource> HeldLoads = new List<UniTaskCompletionSource>();

        internal void OpenLoads()
        {
            HoldLoads = false;
            foreach (UniTaskCompletionSource gate in HeldLoads) gate.TrySetResult();
        }

        public void Dispose() => _director.Dispose();

        /// <summary>中核の定義の木と同じ形の SceneResource の木。</summary>
        internal static SceneResourceMap MapOf(KernelDefinitions definitions)
        {
            const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
            FieldInfo children = typeof(SceneResource).GetField("_children", hidden)!;
            FieldInfo description = typeof(SceneResource).GetField("_sceneAssetDescription", hidden)!;
            FieldInfo loadType = typeof(SceneAssetDescription).GetField("_loadType", hidden)!;
            var table = new Dictionary<string, SceneResource>();
            var all = new SceneResource[definitions.Count];
            for (int i = 0; i < definitions.Count; i++)
            {
                var resource = ScriptableObject.CreateInstance<SceneResource>();
                resource.Identity = definitions.NameOf(i);
                KernelChildKind kind = definitions.KindOf(i);
                if (kind == KernelChildKind.Required || kind == KernelChildKind.Incremental)
                {
                    var d = new SceneAssetDescription();
                    loadType.SetValue(d, kind == KernelChildKind.Required ? LoadType.NecessaryAlways : LoadType.IncrementalAlways);
                    description.SetValue(resource, d);
                }

                all[i] = resource;
                table.Add(resource.Identity, resource);
            }

            for (int i = 0; i < all.Length; i++)
            {
                int parent = definitions.ParentOf(i);
                if (parent < 0) continue;
                all[i].Parent = all[parent];
                ((List<SceneResource>)children.GetValue(all[parent])!).Add(all[i]);
            }

            var map = ScriptableObject.CreateInstance<SceneResourceMap>();
            typeof(SceneResourceMap).GetField("_dictionary", hidden)!.SetValue(map, table);
            return map;
        }

        private sealed class CostDirector : SceneDirector
        {
            private readonly WiringWorld _world;

            internal CostDirector(WiringWorld world, UICommon ui, SceneResourceMap map)
                : base(new Factory(), ui, map, new NoDisplay(), new NoAssets(), "")
            {
                _world = world;
            }

            protected override UniTask<(bool BackendSceneLoaded, GameObject[] RootObjects)> PerformUnitySceneLoad(
                string sceneIdentify, SceneResource sceneResource, int priority)
                => _world.HoldLoads ? Held() : UniTask.FromResult((false, Array.Empty<GameObject>()));

            private async UniTask<(bool, GameObject[])> Held()
            {
                var gate = new UniTaskCompletionSource();
                _world.HeldLoads.Add(gate);
                await gate.Task;
                return (false, Array.Empty<GameObject>());
            }

            protected override UniTask PerformUnitySceneUnload(string sceneIdentify, bool backendSceneLoaded)
            {
                _world.Unloads++;
                if (sceneIdentify == _world.Target) KernelWiringClock.End();
                return UniTask.CompletedTask;
            }
        }

        private sealed class CostSceneBase : SceneBase
        {
            internal CostSceneBase(SceneResource resource, ISceneQuery query, ISceneController controller) : base(resource, query, controller)
            {
            }
        }

        private sealed class Factory : ISceneFactory
        {
            public SceneBase? CreateSceneClass(SceneResource resource, ISceneQuery query, ISceneController controller)
                => new CostSceneBase(resource, query, controller);
        }

        private sealed class NoDisplay : ILoadingDisplay
        {
            public UniTask Show(LoadingDisplayType displayType, CancellationToken ct) => UniTask.CompletedTask;

            public UniTask Hide(CancellationToken ct) => UniTask.CompletedTask;
        }

        /// <summary>寿命の手順が呼ぶのは ReleaseScene だけ。ほかが呼ばれたら場面の誤りである。</summary>
        private sealed class NoAssets : IAssetManagement
        {
            public void ReleaseScene(string sceneIdentity)
            {
            }

            public void ReleaseAll()
            {
            }

            public void Release(IAssetHandle handle) => throw new NotSupportedException();

            public UniTask<IAssetHandle<T>> LoadAssetAsync<T>(AssetKey key, AssetOwner owner, CancellationToken ct = default)
                where T : UnityEngine.Object => throw new NotSupportedException();

            public UniTask<IAssetHandle<T>> LoadContentAssetAsync<T>(string logicalKey, string representation, AssetOwner owner,
                CancellationToken ct = default) where T : UnityEngine.Object => throw new NotSupportedException();

            public UniTask<ISceneHandle> LoadContentSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options = default,
                CancellationToken ct = default) => throw new NotSupportedException();

            public UniTask<GameObject> InstantiateContentAsync(string logicalKey, string representation, Transform? parent = null,
                bool worldSpace = false, CancellationToken ct = default) => throw new NotSupportedException();

            public IAssetHandle<T> LoadAppAssetSync<T>(AssetKey key) where T : UnityEngine.Object => throw new NotSupportedException();

            public UniTask<ISceneHandle> LoadSceneAsync(string sceneIdentity, SceneAssetDescription desc, string variant = "",
                SceneLoadOptions options = default, CancellationToken ct = default) => throw new NotSupportedException();

            public UniTask UnloadSceneAsync(string sceneIdentity, CancellationToken ct = default) => throw new NotSupportedException();

            public UniTask<GameObject> InstantiateAsync(AssetKey key, Transform? parent = null, bool worldSpace = false,
                CancellationToken ct = default) => throw new NotSupportedException();
        }
    }
}
