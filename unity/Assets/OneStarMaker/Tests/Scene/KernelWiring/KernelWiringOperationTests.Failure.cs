#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.Rendering.Vfx;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.Rendering.Vfx;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem.KernelWiring
{
    /// <summary>O9〜O11: 表示の失敗の後の再表示、解放の失敗、VFX の回収。</summary>
    public sealed partial class KernelWiringOperationTests
    {
        // ── O9 ──

        [UnityTest]
        public IEnumerator O9_ViewInFailsThenShowsAgain() => Branch("O9", new[]
        {
            "failed_add_settles", "old_view_unregistered", "second_ready", "second_view_registered", "removal_settles",
            "second_view_got_ViewOut", "no_view_left",
        }, async () =>
        {
            Build("D");
            _layer = UIView.UILayer.Modal;
            Do("ViewIn:D#1", () => throw new InvalidOperationException("K2b O9: ViewIn fault"));
            Settled first = Watch(Scenes.Add("D"));
            await Until(() => first.Done && !Director.ContainsScene("D"));
            Expect("failed_add_settles", first.Done && first.Outcome.Status == SceneRequestStatus.NotReady && !Director.ContainsScene("D"), first.ToString());
            Expect("old_view_unregistered", ViewEntries(out string left) == 0, left);
            Settled second = Watch(Scenes.Add("D"));
            await Until(() => second.Done);
            Expect("second_ready", IsReady(second), second.ToString());
            Expect("second_view_registered", UICommon.GetUIView("D") is OpViews.View { Label: "D#2" });
            Settled removal = Watch(Scenes.Remove("D"));
            Expect("removal_settles", await Until(() => removal.Done) && removal.Error == null, removal.ToString());
            Expect("second_view_got_ViewOut", Seen("ViewOut-:D#2"));
            Expect("no_view_left", ViewEntries(out left) == 0, left);
            Observe("first_hooks", HooksOf("D#1"));
        });

        /// <summary>UICommon の登録の数。登録ごとに持ち主と blocker の有無を detail に書く。</summary>
        private int ViewEntries(out string detail)
        {
            var entries = (ICollection)typeof(UICommon).GetField("_entries", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(UICommon)!;
            var text = new List<string>();
            foreach (UICommon.UIViewEntry entry in entries)
            {
                text.Add(entry.OwnerId + (entry.Blocker != null ? "+blocker" : "") + ":" + ((entry.View as OpViews.View)?.Label ?? "?"));
            }

            detail = string.Join(" ", text);
            return entries.Count;
        }

        // ── O10 ──

        [UnityTest]
        public IEnumerator O10a_UnloadFails() => Branch("O10a", ReleaseUnits, () => ReleaseFails("Unload"));

        [UnityTest]
        public IEnumerator O10b_ReleaseSceneFails() => Branch("O10b", ReleaseUnits, () => ReleaseFails("ReleaseScene"));

        private static readonly string[] ReleaseUnits =
        {
            "removal_throws_release_failed", "x_ends_release_failed", "y_ends", "parent_ends", "add_x_rejected",
        };

        private async UniTask ReleaseFails(string where)
        {
            var assets = new OpAssets(AssetManagement);
            Build(null, assets, "P", "X:P:dem", "Y:P:dem");
            ISceneInstance p = await Ready("P");
            ISceneInstance x = await Ready("X");
            ISceneInstance y = await Ready("Y");
            var fault = new InvalidOperationException("K2b O10: release fault");
            if (where == "Unload") Do("Unload:X", () => throw fault);
            else assets.OnReleaseScene = id =>
            {
                if (id == "X") throw fault;
            };
            Settled removal = Watch(Scenes.Remove(p));
            await Until(() => removal.Done);
            Expect("removal_throws_release_failed", removal.Error is SceneReleaseFailedException, removal.ToString());
            Expect("x_ends_release_failed", End(x) == SceneEndReason.ReleaseFailed.ToString(), End(x));
            Expect("y_ends", y.WhenEnded.Status == UniTaskStatus.Succeeded && Seen("Dispose:Y#1") && Seen("Unload-:Y#1"), End(y));
            Expect("parent_ends", p.WhenEnded.Status == UniTaskStatus.Succeeded && Seen("Dispose:P#1") && Seen("Unload-:P#1"), End(p));
            await Ready("P");
            Settled again = Watch(Scenes.Add("X"));
            await Until(() => again.Done);
            Expect("add_x_rejected", again.Outcome.Status == SceneRequestStatus.Rejected
                && again.Outcome.Rejection == SceneRejectReason.ReleaseFailed, again.ToString());
            Observe("inner", removal.Error?.InnerException?.Message);
            Observe("x_disposed", Seen("Dispose:X#1"));
        }

        private static string End(ISceneInstance x)
            => x.WhenEnded.Status == UniTaskStatus.Succeeded ? x.WhenEnded.GetAwaiter().GetResult().Reason.ToString() : "not ended";

        /// <summary>ReleaseScene だけを差し込める包み。他は全部、中身へ渡す。</summary>
        private sealed class OpAssets : IAssetManagement
        {
            private readonly IAssetManagement _inner;

            internal OpAssets(IAssetManagement inner)
            {
                _inner = inner;
            }

            internal Action<string>? OnReleaseScene { get; set; }

            public void ReleaseScene(string sceneIdentity)
            {
                OnReleaseScene?.Invoke(sceneIdentity);
                _inner.ReleaseScene(sceneIdentity);
            }

            public UniTask<IAssetHandle<T>> LoadAssetAsync<T>(AssetKey key, AssetOwner owner, CancellationToken ct = default)
                where T : UnityEngine.Object => _inner.LoadAssetAsync<T>(key, owner, ct);

            public UniTask<IAssetHandle<T>> LoadContentAssetAsync<T>(string logicalKey, string representation, AssetOwner owner,
                CancellationToken ct = default) where T : UnityEngine.Object
                => _inner.LoadContentAssetAsync<T>(logicalKey, representation, owner, ct);

            public UniTask<ISceneHandle> LoadContentSceneAsync(string sceneIdentity, string representation, SceneLoadOptions options = default,
                CancellationToken ct = default) => _inner.LoadContentSceneAsync(sceneIdentity, representation, options, ct);

            public UniTask<GameObject> InstantiateContentAsync(string logicalKey, string representation, Transform? parent = null,
                bool worldSpace = false, CancellationToken ct = default)
                => _inner.InstantiateContentAsync(logicalKey, representation, parent, worldSpace, ct);

            public IAssetHandle<T> LoadAppAssetSync<T>(AssetKey key) where T : UnityEngine.Object => _inner.LoadAppAssetSync<T>(key);

            public UniTask<ISceneHandle> LoadSceneAsync(string sceneIdentity, SceneAssetDescription desc, string variant = "",
                SceneLoadOptions options = default, CancellationToken ct = default)
                => _inner.LoadSceneAsync(sceneIdentity, desc, variant, options, ct);

            public UniTask UnloadSceneAsync(string sceneIdentity, CancellationToken ct = default) => _inner.UnloadSceneAsync(sceneIdentity, ct);

            public UniTask<GameObject> InstantiateAsync(AssetKey key, Transform? parent = null, bool worldSpace = false,
                CancellationToken ct = default) => _inner.InstantiateAsync(key, parent, worldSpace, ct);

            public void Release(IAssetHandle handle) => _inner.Release(handle);

            public void ReleaseAll() => _inner.ReleaseAll();
        }

        // ── O11 ──

        private static readonly string[] VfxUnits = { "G9_destroyed_before_unload" };

        [UnityTest]
        public IEnumerator O11a_VfxNormalRemoval() => Branch("O11a", VfxUnits, () => Vfx(async spawn =>
        {
            await Ready("D");
            spawn();
            Watch(Scenes.Remove("D"));
        }));

        [UnityTest]
        public IEnumerator O11b_VfxRemovedWhileLoading() => Branch("O11b", VfxUnits, () => Vfx(async spawn =>
        {
            Do("PreLoad:D", spawn);
            Hold("Load:D");
            Watch(Scenes.Add("D"));
            await Arrive("D のロード", () => Seen("Load+:D#1"));
            Watch(Scenes.Remove(_scenes["D"].Me));
            Open("Load:D");
        }));

        [UnityTest]
        public IEnumerator O11c_VfxParentRemoval() => Branch("O11c", VfxUnits, () => Vfx(async spawn =>
        {
            await Ready("D");
            spawn();
            Watch(Scenes.Remove("P"));
        }));

        [UnityTest]
        public IEnumerator O11d_VfxGenerationFails() => Branch("O11d", VfxUnits, () => Vfx(spawn =>
        {
            Do("Loaded:D", () =>
            {
                spawn();
                throw new InvalidOperationException("K2b O11: OnLoaded fault");
            });
            Watch(Scenes.Add("D"));
            return UniTask.CompletedTask;
        }));

        private async UniTask Vfx(Func<Action, UniTask> leave)
        {
            Build("P", "D:P:dem");
            var backend = new FakeVfxBackend();
            using var system = new VfxSystem(backend, new FakeVfxLogger());
            var source = new GameObject("K2bVfxSource");
            _roots.Add(source);
            system.BindSceneLifecycle(Director.OnSceneEvent, Director);
            await Ready("P");
            int destroyedAtUnload = -1;
            bool active = false;
            Do("Unload:D", () => destroyedAtUnload = backend.DestroyCount);
            await leave(() => active = system.Spawn(new VfxSpawnRequest(source, Vector3.zero, Quaternion.identity), AssetOwner.Scene("D")).IsActive);
            await Until(() => destroyedAtUnload >= 0);
            Expect("G9_destroyed_before_unload", active && destroyedAtUnload == 1, "spawned=" + active + " destroyed=" + destroyedAtUnload);
        }
    }
}
