#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 要求と個体の test の共通基底。テストごとの合成木、通知の記録、名前ごとの実撤去のゲートと回数、
    /// フレーム上限つきの待ちを持つ。SceneDirectorTestBase の Factory・AssetManagement・後片付けをそのまま使う。
    /// </summary>
    public abstract class SceneOperationTestBase : SceneDirectorTestBase
    {
        protected const int FrameLimit = 120;

        private readonly List<string> _events = new();
        private readonly Dictionary<string, int> _unloads = new(StringComparer.Ordinal);

        /// <summary>名前ごとの実撤去のゲート。</summary>
        protected Dictionary<string, UniTaskCompletionSource> UnloadGates { get; } = new(StringComparer.Ordinal);

        /// <summary>null でなければ BuildTree の Director へ AssetManagement の代わりに渡す（解放の失敗を差し込む包み）。</summary>
        protected Runtime.AssetManagement.IAssetManagement? DirectorAssets { get; set; }

        /// <summary>通知を記録した直後に呼ぶフック（通知からの同期再入の場面）。</summary>
        protected Action<SceneEvent>? OnEvent { get; set; }

        /// <summary>(名前, 親の名前, LoadType) の並びで木を作り、新しい Director を組む。前の Director は呼び手が破棄する。</summary>
        protected TestableSceneDirector BuildTree(params (string Id, string? Parent, LoadType LoadType)[] nodes)
            => BuildTree(null, nodes);

        protected TestableSceneDirector BuildTree(ILoadingDisplay? loadingDisplay, params (string Id, string? Parent, LoadType LoadType)[] nodes)
        {
            _events.Clear();
            _unloads.Clear();
            UnloadGates.Clear();
            OnEvent = null;
            Factory = new FakeSceneFactory();
            var resources = new Dictionary<string, SceneResource>(StringComparer.Ordinal);
            foreach (var node in nodes)
            {
                SceneResource? parent = node.Parent != null ? resources[node.Parent] : null;
                var resource = SceneTestHelper.CreateSceneResource(node.Id, node.LoadType, parent);
                if (parent != null)
                {
                    SceneTestHelper.AddChild(parent, resource);
                }

                CreatedSOs.Add(resource);
                resources[node.Id] = resource;
            }

            Map = SceneTestHelper.CreateSceneResourceMap(new List<SceneResource>(resources.Values).ToArray());
            CreatedSOs.Add(Map);
            Director = new TestableSceneDirector(Factory, UICommon, Map, DirectorAssets ?? AssetManagement, loadingDisplay);
            Director.OnSceneEvent.Subscribe(Record);
            Director.UnitySceneUnloadAction = id =>
            {
                _unloads.TryGetValue(id, out var count);
                _unloads[id] = count + 1;
                return UnloadGates.TryGetValue(id, out var gate) ? gate.Task : UniTask.CompletedTask;
            };
            return Director;
        }

        protected int UnloadCount(string id) => _unloads.TryGetValue(id, out var count) ? count : 0;

        protected int CountEvents(string entry)
        {
            var count = 0;
            foreach (var recorded in _events)
            {
                if (recorded == entry)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>記録した通知の中の位置（無ければ -1）。通知の順を比べる。</summary>
        protected int IndexOfEvent(string entry) => _events.IndexOf(entry);

        /// <summary>記録した通知の中の最後の位置（無ければ -1）。</summary>
        protected int LastIndexOfEvent(string entry) => _events.LastIndexOf(entry);

        protected bool StateIs(string id, SceneState state)
            => Director.ContainsScene(id) && Director.GetSceneState(id) == state;

        protected static bool IsState(SceneEvent sceneEvent, SceneState state, string id)
            => sceneEvent.Type == SceneEventType.StateChanged && sceneEvent.State == state && sceneEvent.SceneIdentify == id;

        protected static string EventName(SceneEvent sceneEvent)
            => sceneEvent.Type switch
            {
                SceneEventType.StateChanged => sceneEvent.State + ":" + sceneEvent.SceneIdentify,
                _ => sceneEvent.Type + ":" + sceneEvent.SceneIdentify,
            };

        protected async UniTask WaitAsync(string scene, Func<bool> condition)
        {
            for (var frame = 0; frame <= FrameLimit; frame++)
            {
                if (condition())
                {
                    return;
                }

                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            Assert.Fail(scene + ": not reached within " + FrameLimit + " frames | " + Describe());
        }

        /// <summary>到達点から Update を 3 フレーム進め、各回で条件が保たれることを確かめる。</summary>
        protected async UniTask HoldAsync(string scene, Func<bool> condition)
        {
            Assert.That(condition(), Is.True, scene + ": at arrival | " + Describe());
            await UniTask.Yield(PlayerLoopTiming.Update);
            for (var frame = 1; frame <= 3; frame++)
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
                Assert.That(condition(), Is.True, scene + ": frame " + frame + " | " + Describe());
            }
        }

        /// <summary>完了を待って例外を返す（成功なら null）。FrameLimit の上限つき（届かなければ失敗）。</summary>
        protected async UniTask<Exception?> CaptureAsync(
            UniTask task,
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0)
        {
            try
            {
                await Within(task, member, line);
                return null;
            }
            catch (AssertionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        /// <summary>
        /// FrameLimit の上限つきで完了を待つ。上限までに完了しなければ失敗にする（誤った実装で次の検査へ進まず止まる事をなくす）。
        /// 完了の後の継続は完了の source の中で同期に走るとは限らない。完了の時点の状態を読む言明は、完了の source の直接の継続で読む。
        /// </summary>
        protected async UniTask Within(UniTask task, [CallerMemberName] string member = "", [CallerLineNumber] int line = 0)
        {
            using var limit = new CancellationTokenSource();
            task = task.Preserve();
            var winner = await UniTask.WhenAny(task, FrameLimitTask(limit.Token));
            limit.Cancel();
            if (winner != 0)
            {
                Assert.Fail(member + ":" + line + ": not completed within " + FrameLimit + " frames | " + Describe());
            }

            // 完了済み。例外はここで伝わる。
            await task;
        }

        /// <inheritdoc cref="Within(UniTask, string, int)"/>
        protected async UniTask<T> Within<T>(UniTask<T> task, [CallerMemberName] string member = "", [CallerLineNumber] int line = 0)
        {
            using var limit = new CancellationTokenSource();
            var (completed, result) = await UniTask.WhenAny(task, FrameLimitTask(limit.Token));
            limit.Cancel();
            if (!completed)
            {
                Assert.Fail(member + ":" + line + ": not completed within " + FrameLimit + " frames | " + Describe());
            }

            return result;
        }

        /// <inheritdoc cref="Within(UniTask, string, int)"/>
        protected UniTask<ISceneInstance> Within(SceneRequest request, [CallerMemberName] string member = "", [CallerLineNumber] int line = 0)
            => Within(request.AsUniTask(), member, line);

        /// <inheritdoc cref="Within(UniTask, string, int)"/>
        protected UniTask<SceneEnd> Within(SceneRemoval removal, [CallerMemberName] string member = "", [CallerLineNumber] int line = 0)
            => Within(removal.AsUniTask(), member, line);

        private static UniTask FrameLimitTask(CancellationToken ct)
            => UniTask.DelayFrame(FrameLimit, PlayerLoopTiming.Update, ct).SuppressCancellationThrow().AsUniTask();

        protected string Describe()
            => "lastEvent: " + (_events.Count > 0 ? _events[_events.Count - 1] : "(none)")
               + " ops/claims: " + Director.InFlightOperationCount + "/" + Director.UnloadClaimCount;

        private void Record(SceneEvent sceneEvent)
        {
            _events.Add(EventName(sceneEvent));
            OnEvent?.Invoke(sceneEvent);
        }
    }
}
