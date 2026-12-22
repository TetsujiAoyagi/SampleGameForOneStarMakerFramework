#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem.KernelWiring
{
    /// <summary>O12: 4 つの時点の閉鎖と ReleaseAll、その後で戻る hook・I/O。(b) は実の AssetManagement の台帳を通す。</summary>
    public sealed partial class KernelWiringOperationTests
    {
        private static readonly string[] CloseUnits = { "a_pending_settled", "a_no_scope_left", "b_assets_released", "c_nothing_changes_later" };

        [UnityTest]
        public IEnumerator O12a_ClosedDuringPreLoad() => Branch("O12-preload", CloseUnits, () => CloseAt("PreLoad"));

        [UnityTest]
        public IEnumerator O12b_ClosedDuringLoad() => Branch("O12-load", CloseUnits, () => CloseAt("Load"));

        [UnityTest]
        public IEnumerator O12c_ClosedWhileReady() => Branch("O12-ready", CloseUnits, () => CloseAt("Ready"));

        [UnityTest]
        public IEnumerator O12d_ClosedDuringUnload() => Branch("O12-unload", CloseUnits, () => CloseAt("Unload"));

        private async UniTask CloseAt(string stage)
        {
            Build("D");
            _on["PreLoad:D"] = async () => await AssetManagement.LoadAssetAsync<TextAsset>(AssetKey.FromAddress("k2b/o12"), AssetOwner.Scene("D"));
            if (stage != "Ready") Hold(stage + ":D");
            Settled add = Watch(Scenes.Add("D"));
            Settled? removal = null;
            if (stage == "Ready" || stage == "Unload") await Arrive("D の Ready", () => add.Done);
            if (stage == "Unload") removal = Watch(Scenes.Remove("D"));
            if (stage != "Ready") await Arrive("D の " + stage, () => Seen(stage + "+:D#1"));
            Observe("assets_before_close", AssetManagement.LoadedAssetCountForTests);
            Director.Dispose();
            await Until(() => add.Done && (removal == null || removal.Done), 10);
            Expect("a_pending_settled", add.Done && (removal == null || removal.Done), add + " / " + removal);
            Expect("a_no_scope_left", !Director.ContainsScene("D") && Count("Create:D#1") == Count("Dispose:D#1"),
                "Dispose=" + Count("Dispose:D#1"));
            AssetManagement.ReleaseAll();
            Expect("b_assets_released", AssetManagement.LoadedAssetCountForTests == 0, "assets=" + AssetManagement.LoadedAssetCountForTests);

            string before = add + " / " + removal + " / " + _scenes["D"].Lifecycle.State;
            int events = _log.Count(x => x.StartsWith("Event:", StringComparison.Ordinal));
            if (stage != "Ready") Open(stage + ":D");
            await Frames(10);
            string after = add + " / " + removal + " / " + _scenes["D"].Lifecycle.State;
            int late = _log.Count(x => x.StartsWith("Event:", StringComparison.Ordinal)) - events;
            Expect("c_nothing_changes_later", before == after && late == 0 && !Director.ContainsScene("D")
                && AssetManagement.LoadedAssetCountForTests == 0, before + " → " + after + " events=" + late);
        }

        // ── (b) 実の AssetManagement ──

        private static readonly string[] LedgerUnits =
        {
            "a_pending_settled", "b_ledger_unloaded", "c_ledger_not_registered_later", "c_nothing_changes_later",
        };

        [UnityTest]
        public IEnumerator O12e_LedgerClosedWhileReady() => Branch("O12b-ready", LedgerUnits, () => CloseWithLedger(false));

        [UnityTest]
        public IEnumerator O12f_LedgerClosedDuringLoad() => Branch("O12b-load", LedgerUnits, () => CloseWithLedger(true));

        private async UniTask CloseWithLedger(bool duringLoad)
        {
            SceneResourceMap map = MapOf(new[] { "D" }, resource =>
            {
                var description = new SceneAssetDescription();
                description.AddPayload("", new AssetReference("00000000000000000000000000000d12"));
                typeof(SceneResource).GetField("_sceneAssetDescription", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(resource, description);
            });
            var backend = new HeldBackend();
            var assets = new Runtime.AssetManagement.AssetManagement(backend);
            using var director = new SceneDirector(new OpFactory(this), UICommon, map, new FakeLoadingDisplay(), assets);
            int events = 0;
            director.OnSceneEvent.Subscribe(_ => events++);

            // backend の完了の前で握る（台帳への登録は、完了の後に AssetManagement が行う）。
            if (duringLoad) backend.Gate = new UniTaskCompletionSource();
            Settled add = Watch(((IScenes)director).Add("D"));
            await Arrive("D の実体のロード", () => backend.Started == 1 && (duringLoad || add.Done));
            Observe("ledger_before_close", Rows(assets));
            director.Dispose();
            await Until(() => add.Done, 10);
            Expect("a_pending_settled", add.Done, add.ToString());
            assets.ReleaseAll();
            Expect("b_ledger_unloaded", Ledger(assets).All(x => x.IsUnloaded), Rows(assets));
            Observe("ledger_after_ReleaseAll", Rows(assets));
            Observe("backend_loaded_after_ReleaseAll", backend.Loaded);
            Observe("backend_unload_calls", backend.Unloads);
            Observe("unity_teardown", "経ていない（EditMode の test の中で閉じた）");

            string before = add + " / " + _scenes["D"].Lifecycle.State;
            int eventsBefore = events, rows = Ledger(assets).Count;
            backend.Gate?.TrySetResult();
            await Frames(10);
            Expect("c_ledger_not_registered_later", Ledger(assets).Count == rows && Ledger(assets).All(x => x.IsUnloaded), Rows(assets));
            Expect("c_nothing_changes_later", before == add + " / " + _scenes["D"].Lifecycle.State && events == eventsBefore
                && !director.ContainsScene("D"), before + " → " + add + " / " + _scenes["D"].Lifecycle.State);
            Observe("ledger_after_late_return", Rows(assets));
            Observe("backend_loaded_after_late_return", backend.Loaded);
        }

        private static IReadOnlyList<AssetRegistry.LoadedScene> Ledger(Runtime.AssetManagement.AssetManagement assets)
            => ((AssetRegistry)typeof(Runtime.AssetManagement.AssetManagement)
                .GetField("_registry", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(assets)!).GetScenes();

        private static string Rows(Runtime.AssetManagement.AssetManagement assets)
            => "[" + string.Join(" ", Ledger(assets).Select(x => x.Identity + (x.IsUnloaded ? ":unloaded" : ":loaded"))) + "]";

        /// <summary>実体のロードの完了を握れる backend。Scene だけを扱う。</summary>
        private sealed class HeldBackend : IAssetBackend
        {
            internal UniTaskCompletionSource? Gate { get; set; }

            internal int Started { get; private set; }

            internal int Loaded { get; private set; }

            internal int Unloads { get; private set; }

            public async UniTask<IBackendScene> LoadSceneAsync(string address, SceneLoadOptions options, CancellationToken ct)
            {
                Started++;
                if (Gate != null) await Gate.Task;
                Loaded++;
                return new Held(address);
            }

            public UniTask UnloadSceneAsync(IBackendScene scene, CancellationToken ct)
            {
                Unloads++;
                Loaded--;
                return UniTask.CompletedTask;
            }

            public UniTask<IBackendAsset> LoadAssetAsync<T>(string address, CancellationToken ct) where T : UnityEngine.Object
                => throw new NotSupportedException();

            public IBackendAsset LoadAssetSync<T>(string address) where T : UnityEngine.Object => throw new NotSupportedException();

            public UniTask<IBackendInstance> InstantiateAsync(string address, Transform? parent, bool worldSpace, CancellationToken ct)
                => throw new NotSupportedException();

            public void Release(IBackendAsset asset)
            {
            }

            private sealed class Held : IBackendScene
            {
                internal Held(string name)
                {
                    Name = name;
                }

                public bool IsLoaded => true;

                public string Name { get; }

                public GameObject[] GetRootGameObjects() => Array.Empty<GameObject>();
            }
        }
    }
}
