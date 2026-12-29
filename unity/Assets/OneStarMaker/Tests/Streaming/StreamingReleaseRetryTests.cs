#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Streaming;
using OneStarMaker.Tests.SceneSystem;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Streaming
{
    /// <summary>
    /// セルの解放の失敗が続く時、世界のほかの所まで止まらず、直った後に戻るかを見る（偽の I/O、本物の Director・backend・方針）。
    /// セルは X 方向に 100 m おき。同時に出す枠は 1 つで、近い順に出る。
    /// </summary>
    [TestFixture]
    public sealed class StreamingReleaseRetryTests : SceneOperationTestBase
    {
        private const string World = "World";
        private const string A = "Cell_0_0";
        private const string B = "Cell_1_0";
        private const string C = "Cell_9_0";
        private const string Fault = "injected unload fault";

        private static readonly Vector3 Far = new(-5000f, 0f, 0f);

        /// <summary>解放が失敗する Scene。</summary>
        private readonly HashSet<string> _faults = new(StringComparer.Ordinal);

        /// <summary>SceneBase を作った回数（中核が Add を受理して段を始めた回数）。</summary>
        private readonly Dictionary<string, int> _creations = new(StringComparer.Ordinal);

        private ISceneInstance _world = null!;
        private RecordingBackend _backend = null!;
        private WorldStreamingController _controller = null!;
        private Exception? _stopped;

        private IScenes Scenes => Director;

        private static Vector3 At(int x) => StreamingCandidateFixtures.CellCenter(x, 0, 100f);

        [UnityTest]
        public IEnumerator FailingCell_DoesNotHoldBackTheOthers_AndComesBackAfterTheRepair() => UniTask.ToCoroutine(async () =>
        {
            await OpenAsync((A, World, LoadType.OnDemand), (B, World, LoadType.OnDemand));
            await TickUntil(At(0), () => IsReady(A) && IsReady(B), "前提: A と B が出る");
            LogAssert.Expect(LogType.Exception, new Regex(Fault));
            _faults.Add(A);
            await TickUntil(Far, () => IsGone(A) && IsGone(B), "A と B から離れる");

            // 位置は A の上に固定する。A が毎回いちばん近い。
            await TickUntil(At(0), () => IsReady(B), "A が失敗し続けていても、B が出る");
            await TickFrames(At(0), 10, () => Assert.That(IsReady(A), Is.False, "旧い A が残る間は出ない"));
            Assert.That(UnloadCount(A), Is.GreaterThan(2), "A は何度もやり直している");

            _faults.Remove(A);
            await TickUntil(At(0), () => IsReady(A), "直した後は A も出る");
            LogAssert.NoUnexpectedReceived();
        });

        [UnityTest]
        public IEnumerator SeveralFailingCells_TakeTurns() => UniTask.ToCoroutine(async () =>
        {
            await OpenAsync((A, World, LoadType.OnDemand), (B, World, LoadType.OnDemand));
            await TickUntil(At(0), () => IsReady(A) && IsReady(B), "前提: A と B が出る");
            LogAssert.Expect(LogType.Exception, new Regex(Fault));
            LogAssert.Expect(LogType.Exception, new Regex(Fault));
            _faults.Add(A);
            _faults.Add(B);
            await TickUntil(Far, () => IsGone(A) && IsGone(B), "A と B から離れる");

            var firstA = UnloadCount(A);
            var firstB = UnloadCount(B);
            await TickUntil(At(0), () => UnloadCount(A) >= firstA + 2 && UnloadCount(B) >= firstB + 1, "A は 2 回、B も 1 回は失敗する");
            _faults.Remove(B);
            await TickUntil(At(0), () => IsReady(B), "A が失敗し続けていても、直した B に番が回る");
            _faults.Remove(A);
            await TickUntil(At(0), () => IsReady(A), "直した後は A も出る");
            LogAssert.NoUnexpectedReceived();
        });

        [UnityTest]
        public IEnumerator LeavingWhileTheRetryRuns_ReturnsTheSlot_AndDoesNotAddLater() => UniTask.ToCoroutine(async () =>
        {
            await OpenAsync((A, World, LoadType.OnDemand), (B, World, LoadType.OnDemand), (C, World, LoadType.OnDemand));
            await FailRemovalAsync(A, At(0), () => IsReady(A) && IsReady(B));
            var created = Creations(A);
            var unloads = UnloadCount(A);
            var retry = new UniTaskCompletionSource();
            UnloadGates[A] = retry;
            _faults.Remove(A);

            // やり直しの unload を止める。枠は A が持っている。
            await TickUntil(At(0), () => UnloadCount(A) == unloads + 1, "A のやり直しが始まる");
            await TickUntil(At(9), () => IsReady(C), "離れた後、枠が空いて別のセルが出る");
            UnloadGates.Remove(A);
            retry.TrySetResult();
            await TickFrames(At(9), 10, () => Assert.That(Creations(A), Is.EqualTo(created), "やり直しが成功しても、離れたセルは出さない"));

            // 取消は失敗に数えない: 近づき直した時、いちばん近い A が先に求められる。
            _backend.Adds.Clear();
            await TickUntil(At(0), () => IsReady(A) && IsReady(B), "近づき直すと出る");
            Assert.That(_backend.Adds[0], Is.EqualTo(A), "取消で、失敗の順は変わらない: " + string.Join(",", _backend.Adds));
            Assert.That(Creations(A), Is.EqualTo(created + 1), "1 回だけ出る");
            Assert.That(UnloadCount(A), Is.EqualTo(unloads + 1), "片付けも 1 回だけ");
            LogAssert.NoUnexpectedReceived();
        });

        [UnityTest]
        public IEnumerator CellWhoseChildFailed_ComesBack([Values(LoadType.NecessaryAlways, LoadType.OnDemand)] LoadType childType)
            => UniTask.ToCoroutine(async () =>
        {
            const string child = "Companion";
            await OpenAsync((A, World, LoadType.OnDemand), (child, A, childType));
            await TickUntil(At(0), () => IsReady(A), "前提: A が出る");
            if (childType == LoadType.OnDemand)
            {
                await Within(Scenes.AddChild(Scenes.Find(A)!, child));
            }

            LogAssert.Expect(LogType.Exception, new Regex(Fault));
            _faults.Add(child);
            await TickUntil(Far, () => IsGone(A) && IsGone(child), "A から離れる");
            await TickFrames(At(0), 10, () => Assert.That(IsReady(A), Is.False, "子の旧い Scene が残る間は出ない"));

            _faults.Remove(child);
            await TickUntil(At(0), () => IsReady(A), "直した後は A が出る");
            if (childType == LoadType.OnDemand)
            {
                await Within(Scenes.AddChild(Scenes.Find(A)!, child));
            }

            Assert.That(IsReady(child), Is.True, "子も出る");
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>出す途中の失敗の片付けで、解放も失敗したセル。撤去は一度も要求していない。</summary>
        [UnityTest]
        public IEnumerator CellThatFailedWhileLoading_ComesBack() => UniTask.ToCoroutine(async () =>
        {
            await OpenAsync((A, World, LoadType.OnDemand));
            const string loadFault = "injected load fault";
            var loadFails = true;
            Factory.OnCreated = created =>
            {
                Count(created.SceneResource.Identity);
                created.LoadedAction = _ => loadFails ? UniTask.FromException(new InvalidOperationException(loadFault)) : UniTask.CompletedTask;
            };
            LogAssert.Expect(LogType.Exception, new Regex(Fault));
            LogAssert.Expect(LogType.Exception, new Regex(loadFault));
            _faults.Add(A);
            await TickUntil(At(0), () => Creations(A) == 1 && IsGone(A), "出す途中で失敗する");
            loadFails = false;
            await TickFrames(At(0), 10, () => Assert.That(IsReady(A), Is.False));
            _faults.Remove(A);
            await TickUntil(At(0), () => IsReady(A), "直した後は A が出る");
            LogAssert.NoUnexpectedReceived();
        });

        [UnityTest]
        public IEnumerator StoppingTheBranchWhileTheRetryRuns_DoesNotAdd() => UniTask.ToCoroutine(async () =>
        {
            await OpenAsync((A, World, LoadType.OnDemand));
            await FailRemovalAsync(A, At(0), () => IsReady(A));
            var created = Creations(A);
            var unloads = UnloadCount(A);
            var retry = new UniTaskCompletionSource();
            UnloadGates[A] = retry;
            _faults.Remove(A);
            await TickUntil(At(0), () => UnloadCount(A) == unloads + 1, "A のやり直しが始まる");
            _stopped = new InvalidOperationException("stopped");
            UnloadGates.Remove(A);
            retry.TrySetResult();
            await TickFrames(At(0), 10, () => Assert.That(Creations(A), Is.EqualTo(created), "止めた枝にセルを出さない"));

            _stopped = null;
            await TickUntil(At(0), () => IsReady(A), "止めるのをやめれば出る");
            Assert.That(UnloadCount(A), Is.EqualTo(unloads + 1), "済んだ片付けを繰り返さない");
            LogAssert.NoUnexpectedReceived();
        });

        // ─── helper ───

        private async UniTask OpenAsync(params (string Id, string? Parent, LoadType LoadType)[] nodes)
        {
            _faults.Clear();
            _creations.Clear();
            _stopped = null;
            BuildTree(new[] { (World, (string?)null, LoadType.OnDemand) }.Concat(nodes).ToArray());
            var counting = Director.UnitySceneUnloadAction!;
            Director.UnitySceneUnloadAction = id =>
            {
                var task = counting(id);
                return _faults.Contains(id) ? UniTask.FromException(new InvalidOperationException(Fault + ": " + id)) : task;
            };
            Factory.OnCreated = created => Count(created.SceneResource.Identity);
            _world = await Within(Scenes.Add(World));
            _backend = new RecordingBackend(new SceneDirectorStreamingBackend(Scenes, _world, _ => _stopped));
            var candidates = nodes.Where(n => n.Parent == World)
                .Select(n => new Vector2Int(int.Parse(n.Id.Split('_')[1]), 0)).ToArray();
            _controller = new WorldStreamingController(
                StreamingCandidateFixtures.FromCoordinates(candidates, 100f), StreamingCandidateFixtures.Settings(150f, 250f, 1), _backend);
        }

        /// <summary>出した後に離れて、そのセルの解放を 1 回失敗させる。</summary>
        private async UniTask FailRemovalAsync(string cell, Vector3 near, Func<bool> ready)
        {
            await TickUntil(near, ready, "前提: 出ている");
            LogAssert.Expect(LogType.Exception, new Regex(Fault));
            _faults.Add(cell);
            await TickUntil(Far, () => IsGone(cell), cell + " から離れる");
            await UniTask.Yield(PlayerLoopTiming.Update);
        }

        private async UniTask TickUntil(Vector3 focus, Func<bool> reached, string what)
        {
            for (var frame = 0; frame < FrameLimit; frame++)
            {
                _controller.Tick(focus);
                if (reached())
                {
                    return;
                }

                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            Assert.Fail(what + ": not reached within " + FrameLimit + " frames | " + Describe());
        }

        private async UniTask TickFrames(Vector3 focus, int frames, Action check)
        {
            for (var frame = 0; frame < frames; frame++)
            {
                _controller.Tick(focus);
                check();
                await UniTask.Yield(PlayerLoopTiming.Update);
            }
        }

        private void Count(string id) => _creations[id] = Creations(id) + 1;

        private int Creations(string id) => _creations.TryGetValue(id, out var count) ? count : 0;

        private bool IsReady(string id) => Scenes.Find(id) is { IsAvailable: true };

        private bool IsGone(string id) => Scenes.Find(id) == null;

        /// <summary>求めた順を記録して、内側へ渡す。</summary>
        private sealed class RecordingBackend : ISceneStreamingBackend
        {
            private readonly ISceneStreamingBackend _inner;

            internal RecordingBackend(ISceneStreamingBackend inner) => _inner = inner;

            internal List<string> Adds { get; } = new();

            public UniTask RequestAdd(string cellId, int priority)
            {
                Adds.Add(cellId);
                return _inner.RequestAdd(cellId, priority);
            }

            public UniTask RequestRemove(string cellId) => _inner.RequestRemove(cellId);

            public bool IsLoaded(string cellId) => _inner.IsLoaded(cellId);
        }
    }
}
