#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem.KernelWiring
{
    /// <summary>
    /// K2b の利用者の操作 O1〜O16（HANDOFF §2.3）の共通の道具。1 つの test は操作の 1 つの枝で、期待 1 つごとに答えの行
    /// （K2B-OP &lt;枝&gt;.&lt;期待&gt; PASS / FAIL）を出す。途中の期待が落ちても続け、最後にまとめて落とす。届かなかった期待は
    /// NOT_REACHED の FAIL にする。観測だけの値は K2B-OBS に書き、合否を持たない。
    /// </summary>
    public sealed partial class KernelWiringOperationTests : SceneDirectorTestBase
    {
        private const int FrameLimit = 120;

        private readonly List<string> _log = new List<string>();
        private readonly Dictionary<string, int> _created = new Dictionary<string, int>();
        private readonly Dictionary<string, OpScene> _scenes = new Dictionary<string, OpScene>();
        private readonly Dictionary<string, UniTaskCompletionSource> _gates = new Dictionary<string, UniTaskCompletionSource>();
        private readonly Dictionary<string, Func<UniTask>> _on = new Dictionary<string, Func<UniTask>>();
        private readonly List<GameObject> _roots = new List<GameObject>();
        private readonly List<string> _pendingUnits = new List<string>();
        private readonly List<string> _failures = new List<string>();
        private string _branch = "";
        private UIView.UILayer _layer = UIView.UILayer.Normal;
        private bool _logChanged;
        private bool _ignoredBefore;

        private IScenes Scenes => Director;

        [TearDown]
        public void CleanUpOperation()
        {
            foreach (GameObject root in _roots)
            {
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
            }

            if (_logChanged) LogAssert.ignoreFailingMessages = _ignoredBefore;
        }

        // ── 枝と答えの行 ─────────────────────────────────────────

        private IEnumerator Branch(string branch, string[] units, Func<UniTask> body) => UniTask.ToCoroutine(async () =>
        {
            _ignoredBefore = LogAssert.ignoreFailingMessages;
            _logChanged = true;
            LogAssert.ignoreFailingMessages = true;
            _branch = branch;

            // NUnit は fixture の個体を test の間で使い回すので、前の枝の記録を消す。
            _log.Clear();
            _created.Clear();
            _scenes.Clear();
            _gates.Clear();
            _on.Clear();
            _roots.Clear();
            _failures.Clear();
            _pendingUnits.Clear();
            _layer = UIView.UILayer.Normal;
            _pendingUnits.AddRange(units);
            Exception? thrown = null;
            try
            {
                await body();
            }
            catch (Exception ex)
            {
                thrown = ex;
                Observe("body_threw", ex);
            }

            foreach (string unit in _pendingUnits.ToArray())
            {
                Expect(unit, false, "NOT_REACHED");
            }

            TestContext.Out.WriteLine("K2B-LOG " + branch + " " + string.Join(" ", _log));
            for (int i = 0; i < 5; i++) await UniTask.Yield(PlayerLoopTiming.Update);
            Assert.That(_failures, Is.Empty, string.Join("\n", _failures));
            Assert.That(thrown, Is.Null);
        });

        private void Expect(string unit, bool ok, string detail = "")
        {
            if (!_pendingUnits.Remove(unit)) throw new InvalidOperationException("宣言していないか、2 回目の期待: " + unit);
            string line = "K2B-OP " + _branch + "." + unit + (ok ? " PASS" : " FAIL") + (detail == "" ? "" : " " + detail);
            TestContext.Out.WriteLine(line);
            KernelWiringRecord.Write("OP", _branch + "." + unit, ok ? "PASS" : "FAIL", detail);
            if (!ok) _failures.Add(line);
        }

        private void Observe(string item, object? value)
        {
            TestContext.Out.WriteLine("K2B-OBS " + _branch + "." + item + " " + value);
            KernelWiringRecord.Write("OBS", _branch + "." + item, value ?? "null");
        }

        // ── 時点の記録・握り・差し込み ─────────────────────────────

        /// <summary>段の入口で記録し、差し込みを呼び、握られていれば待ち、出口で記録する。key は「段:名前」か「段:名前#世代」。</summary>
        private async UniTask At(string stage, string label)
        {
            string name = label.Substring(0, label.IndexOf('#'));
            _log.Add(stage + "+:" + label);
            if (_on.TryGetValue(stage + ":" + label, out Func<UniTask>? action) || _on.TryGetValue(stage + ":" + name, out action))
            {
                await action();
            }

            if (_gates.TryGetValue(stage + ":" + label, out UniTaskCompletionSource? gate) || _gates.TryGetValue(stage + ":" + name, out gate))
            {
                await gate.Task;
            }

            _log.Add(stage + "-:" + label);
        }

        private void Hold(params string[] keys)
        {
            foreach (string key in keys) _gates[key] = new UniTaskCompletionSource();
        }

        private void Open(params string[] keys)
        {
            foreach (string key in keys) _gates[key].TrySetResult();
        }

        private void Do(string key, Action action) => _on[key] = () =>
        {
            action();
            return UniTask.CompletedTask;
        };

        private int At(string entry) => _log.IndexOf(entry);

        private bool Seen(string entry) => _log.Contains(entry);

        /// <summary>両方が在って、a が b より前。</summary>
        private bool Before(string a, string b) => At(a) >= 0 && At(b) >= 0 && At(a) < At(b);

        private int Count(string entry) => _log.Count(x => x == entry);

        private async UniTask<bool> Until(Func<bool> condition, int limit = FrameLimit)
        {
            for (int frame = 0; frame <= limit; frame++)
            {
                if (condition()) return true;
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            return false;
        }

        private UniTask Frames(int count) => UniTask.DelayFrame(count, PlayerLoopTiming.Update);

        /// <summary>前提が成り立つまで待つ。成り立たなければ、残りの期待は NOT_REACHED になる。</summary>
        private async UniTask Arrive(string what, Func<bool> condition)
        {
            if (!await Until(condition)) throw new InvalidOperationException("前提に届かない: " + what);
        }

        // ── 要求と Remove の決着 ─────────────────────────────────

        private sealed class Settled
        {
            internal bool Done;
            internal SceneAddOutcome Outcome;
            internal SceneEnd End;
            internal Exception? Error;

            /// <summary>決着の時点の時点の記録の長さ（継続の中で読む）。</summary>
            internal int LogAt = -1;

            public override string ToString() => !Done ? "Pending" : Error != null ? Error.GetType().Name
                : Outcome.Status != SceneRequestStatus.Pending ? Describe(Outcome) : End.ToString();
        }

        private static string Describe(SceneAddOutcome o)
            => o.Status + (o.Status == SceneRequestStatus.Rejected ? "/" + o.Rejection : "")
               + (o.End is { } end ? "/" + end.Reason + (end.Failure == null ? "" : "/" + end.Failure.GetType().Name) : "")
               + (o.CleanupFailure == null ? "" : "/cleanup:" + o.CleanupFailure.GetType().Name);

        private Settled Watch(SceneRequest request)
        {
            var s = new Settled();
            Run().Forget();
            return s;

            async UniTaskVoid Run()
            {
                s.Outcome = await request.Outcome;
                s.LogAt = _log.Count;
                s.Done = true;
            }
        }

        private Settled Watch(SceneRemoval removal)
        {
            var s = new Settled();
            Run().Forget();
            return s;

            async UniTaskVoid Run()
            {
                try
                {
                    s.End = await removal;
                }
                catch (Exception ex)
                {
                    s.Error = ex;
                }

                s.LogAt = _log.Count;
                s.Done = true;
            }
        }

        private async UniTask<ISceneInstance> Ready(string name)
        {
            Settled s = Watch(Scenes.Add(name));
            await Arrive(name + " の Ready", () => s.Done);
            if (s.Outcome.Status != SceneRequestStatus.Ready) throw new InvalidOperationException(name + " が Ready にならない: " + s);
            return s.Outcome.Instance!;
        }

        private static bool IsReady(Settled s) => s.Done && s.Error == null && s.Outcome.Status == SceneRequestStatus.Ready;

        // ── 木と Director ────────────────────────────────────────

        /// <summary>"P"、"N:P:req"、"D:P:dem"、"I:P:inc" の並びで木と Director を組む。</summary>
        private void Build(params string[] nodes) => Build(null, null, nodes);

        private void Build(ILoadingDisplay? display, IAssetManagement? assets, params string[] nodes)
        {
            Map = MapOf(nodes, null);
            var director = new OpDirector(this, new OpFactory(this), UICommon, Map, assets ?? AssetManagement, display);
            Director = director;
            Director.RootObjectsFactory = CreateRoots;
            Director.OnSceneEvent.Subscribe(e => _log.Add(
                "Event:" + (e.Type == SceneEventType.StateChanged ? e.State.ToString() : e.Type.ToString()) + ":" + e.SceneIdentify));
        }

        private SceneResourceMap MapOf(string[] nodes, Action<SceneResource>? onCreated)
        {
            var resources = new Dictionary<string, SceneResource>();
            foreach (string node in nodes)
            {
                string[] parts = node.Split(':');
                LoadType type = parts.Length < 3 || parts[2] == "dem" ? LoadType.OnDemand
                    : parts[2] == "req" ? LoadType.NecessaryAlways : LoadType.IncrementalAlways;
                SceneResource? parent = parts.Length > 1 ? resources[parts[1]] : null;
                SceneResource resource = SceneTestHelper.CreateSceneResource(parts[0], type, parent);
                if (parent != null) SceneTestHelper.AddChild(parent, resource);
                CreatedSOs.Add(resource);
                resources.Add(parts[0], resource);
                onCreated?.Invoke(resource);
            }

            SceneResourceMap map = SceneTestHelper.CreateSceneResourceMap(resources.Values.ToArray());
            CreatedSOs.Add(map);
            return map;
        }

        private GameObject[] CreateRoots(string name)
        {
            var root = new GameObject("K2bRoot_" + name);
            _roots.Add(root);
            var view = root.AddComponent<OpViews.View>();
            view.Host = this;
            view.Label = name + "#" + _created[name];
            view.Layer = _layer;
            return new[] { root };
        }

        private string LabelOf(string name) => name + "#" + (_created.TryGetValue(name, out int n) ? n : 0);

        internal static class OpViews
        {
            internal sealed class View : UIView
            {
                internal KernelWiringOperationTests? Host;
                internal string Label = "";
                internal UILayer Layer;

                public override UILayer GetUILayer() => Layer;

                public override UniTask ViewIn(CancellationToken ct) => Host == null ? UniTask.CompletedTask : Host.At("ViewIn", Label);

                public override UniTask ViewOut() => Host == null ? UniTask.CompletedTask : Host.At("ViewOut", Label);
            }
        }

        private sealed class OpDirector : TestableSceneDirector
        {
            private readonly KernelWiringOperationTests _host;

            internal OpDirector(KernelWiringOperationTests host, ISceneFactory factory, UICommon ui, SceneResourceMap map,
                IAssetManagement assets, ILoadingDisplay? display) : base(factory, ui, map, assets, display)
            {
                _host = host;
            }

            protected override async UniTask<(bool BackendSceneLoaded, GameObject[] RootObjects)> PerformUnitySceneLoad(
                string sceneIdentify, SceneResource sceneResource, int priority)
            {
                await _host.At("Load", _host.LabelOf(sceneIdentify));
                return await base.PerformUnitySceneLoad(sceneIdentify, sceneResource, priority);
            }

            protected override async UniTask PerformUnitySceneUnload(string sceneIdentify, bool addressablesSceneLoaded)
            {
                await _host.At("Unload", _host.LabelOf(sceneIdentify));
                await base.PerformUnitySceneUnload(sceneIdentify, addressablesSceneLoaded);
            }
        }

        private sealed class OpFactory : ISceneFactory
        {
            private readonly KernelWiringOperationTests _host;

            internal OpFactory(KernelWiringOperationTests host)
            {
                _host = host;
            }

            public SceneBase? CreateSceneClass(SceneResource resource, ISceneQuery query, ISceneController controller)
            {
                _host._created.TryGetValue(resource.Identity, out int n);
                _host._created[resource.Identity] = n + 1;
                var scene = new OpScene(_host, resource.Identity + "#" + (n + 1), resource, query, controller);
                _host._scenes[resource.Identity] = scene;
                _host._log.Add("Create:" + scene.Label);
                return scene;
            }
        }

        private sealed class OpScene : SceneBase
        {
            private readonly KernelWiringOperationTests _host;

            internal OpScene(KernelWiringOperationTests host, string label, SceneResource resource, ISceneQuery query, ISceneController controller)
                : base(resource, query, controller)
            {
                _host = host;
                Label = label;
            }

            internal string Label { get; }

            internal ISceneInstance Me => Self;

            internal ISceneInstance? MyParent => ParentScene;

            protected override void OnInitialize() => _host.At("Initialize", Label).GetAwaiter().GetResult();

            protected override UniTask OnPreLoadedImpl(CancellationToken ct) => _host.At("PreLoad", Label).AttachExternalCancellation(ct);

            protected override UniTask OnLoadedImpl(CancellationToken ct) => _host.At("Loaded", Label);

            protected override UniTask OnStabledImpl() => _host.At("Stabled", Label);

            protected override UniTask OnPreUnLoadedImpl() => _host.At("PreUnload", Label);

            protected override UniTask OnAfterUnLoadedImpl() => _host.At("AfterUnload", Label);

            protected override void Dispose(bool disposing)
            {
                base.Dispose(disposing);
                _host._log.Add("Dispose:" + Label);
            }
        }

        // ── 保証の読み方（時点の記録から） ──────────────────────────

        /// <summary>
        /// G3: 最初の実体の unload の後に、一緒に外す個体の ViewOut・OnPreUnLoaded が始まっても終わってもいない。
        /// 撤去の対象の個体自身は (iv) で最後に外れるので入れない（05 §5.14「木を閉じる」の「3 相の保証の範囲」）。
        /// </summary>
        private bool ExitsBeforeFirstUnload(string target, out string detail)
        {
            int first = _log.FindIndex(x => x.StartsWith("Unload+:", StringComparison.Ordinal));
            List<string> late = first < 0 ? new List<string>()
                : _log.Skip(first).Where(x => (x.StartsWith("ViewOut", StringComparison.Ordinal) || x.StartsWith("PreUnload", StringComparison.Ordinal))
                    && !x.EndsWith(":" + target, StringComparison.Ordinal)).ToList();
            detail = first < 0 ? "unload が始まっていない" : string.Join(" ", late);
            return first >= 0 && late.Count == 0;
        }

        /// <summary>G4: OnPreLoaded を始めた個体に OnAfterUnLoaded が、作った個体に Dispose が 1 回だけ来た。</summary>
        private bool CleanupPairs(out string detail)
        {
            var bad = new List<string>();
            foreach (string entry in _log)
            {
                if (entry.StartsWith("PreLoad+:", StringComparison.Ordinal) && Count("AfterUnload+:" + entry.Substring(9)) != 1)
                    bad.Add("AfterUnload " + entry.Substring(9) + "=" + Count("AfterUnload+:" + entry.Substring(9)));
                if (entry.StartsWith("Create:", StringComparison.Ordinal) && Count("Dispose:" + entry.Substring(7)) != 1)
                    bad.Add("Dispose " + entry.Substring(7) + "=" + Count("Dispose:" + entry.Substring(7)));
            }

            detail = string.Join(" ", bad);
            return bad.Count == 0;
        }

        /// <summary>G6: 旧い個体の実体の unload と Dispose が済んだ後に、次の個体が作られた。</summary>
        private bool ReleasedBeforeNext(string name)
            => Before("Dispose:" + name + "#1", "Create:" + name + "#2")
               && (!Seen("Load+:" + name + "#1") || Before("Unload-:" + name + "#1", "Create:" + name + "#2"));

        private string HooksOf(string label)
            => string.Join(",", _log.Where(x => x.EndsWith("+:" + label, StringComparison.Ordinal)).Select(x => x.Substring(0, x.IndexOf('+'))));
    }
}
