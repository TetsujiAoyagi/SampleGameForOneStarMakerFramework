#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.Rendering.Vfx;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using SampleGame.InGame.Streaming;
using SampleGame.InGame.World;
using UnityEngine;
using UnityEngine.TestTools;
using DistanceWorld = OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.DistanceWorld;

namespace OneStarMaker.Tests.Streaming
{
    /// <summary>
    /// major Event の driver: 受理（純関数）、1 枝 1 件、完了と終わりの観測。
    /// 受理の表は純関数で、状態は実 Director の季節の個体の下で確かめる。完了の通知は、要求の context で個体に渡った通知先を test が呼ぶ。
    /// Add・Remove の回数は、実 Director へそのまま転送する記録の口（<see cref="CountingScenes"/>）で数える。
    /// </summary>
    [TestFixture]
    public sealed class MajorEventDriverTests : DistanceSeasonTestHost
    {
        private const string SeasonId = "Season_Spring";
        private const string EventId = "Spring_Event_MultiCellProof";
        private const string OtherEventId = "Spring_Event_Other";
        private const int FrameLimit = DistanceWorld.FrameLimit;

        public enum AdmitCase
        {
            SeasonNotLoaded,
            SeasonReplaced,
            SeasonNotStable,
            BranchBusy,
            Stopped,
            OtherSeasonEvent,
            Unknown,
            Lighting,
            Cell,
        }

        public enum ActiveState
        {
            Loading,
            Live,
            Ending,
        }

        // ─── 受理の表（純関数） ───

        // AC2: 受理の理由。Season・枝・停止・構造の各条件。季節の生死・入れ替わり・利用可能は個体の 3 つの読みで渡す。
        [TestCase(AdmitCase.SeasonNotLoaded, nameof(MajorEventRejectReason.SeasonNotLoaded))]
        [TestCase(AdmitCase.SeasonReplaced, nameof(MajorEventRejectReason.SeasonReplaced))]
        [TestCase(AdmitCase.SeasonNotStable, nameof(MajorEventRejectReason.SeasonNotStable))]
        [TestCase(AdmitCase.BranchBusy, nameof(MajorEventRejectReason.BranchBusy))]
        [TestCase(AdmitCase.Stopped, nameof(MajorEventRejectReason.Stopped))]
        [TestCase(AdmitCase.OtherSeasonEvent, nameof(MajorEventRejectReason.NotSeasonChild))]
        [TestCase(AdmitCase.Unknown, nameof(MajorEventRejectReason.NotSeasonChild))]
        [TestCase(AdmitCase.Lighting, nameof(MajorEventRejectReason.NotOnDemand))]
        [TestCase(AdmitCase.Cell, nameof(MajorEventRejectReason.StreamByDistance))]
        public void Admit_RejectsWithReason(AdmitCase admitCase, string expected)
        {
            var spring = CreateSpringResource();
            var ended = false;
            var latest = true;
            var available = true;
            var branchBusy = false;
            var stopped = false;
            var identity = EventId;
            switch (admitCase)
            {
                case AdmitCase.SeasonNotLoaded:
                    ended = true;
                    break;
                case AdmitCase.SeasonReplaced:
                    latest = false;
                    break;
                case AdmitCase.SeasonNotStable:
                    available = false;
                    break;
                case AdmitCase.BranchBusy:
                    branchBusy = true;
                    break;
                case AdmitCase.Stopped:
                    stopped = true;
                    break;
                case AdmitCase.OtherSeasonEvent:
                    identity = "Summer_Event_X";
                    break;
                case AdmitCase.Unknown:
                    identity = "Spring_Foo";
                    break;
                case AdmitCase.Lighting:
                    identity = "Spring_Lighting";
                    break;
                case AdmitCase.Cell:
                    identity = "Spring_Cell_4_2";
                    break;
            }

            var result = MajorEventDriver.Admit(
                identity,
                spring,
                ended,
                latest,
                available,
                branchBusy,
                stopped,
                MajorEventDriverState.Idle,
                activeEventIdentity: null,
                out var reason);

            Assert.That(result, Is.EqualTo(MajorEventRequestResult.Rejected));
            Assert.That(reason.ToString(), Is.EqualTo(expected));
        }

        // AC2 の優先順位: 停止と枝・Season の生存は driver の状態より先に見る。消えかけの Event に
        // AlreadyActive / Ending と答えない（同じ identity の要求でも、理由は停止・枝・Season のもの）。
        [Test]
        public void Admit_StopBranchAndSeasonOutrankDriverState(
            [Values(AdmitCase.Stopped, AdmitCase.BranchBusy, AdmitCase.SeasonNotLoaded, AdmitCase.SeasonReplaced, AdmitCase.SeasonNotStable)]
            AdmitCase admitCase,
            [Values] ActiveState activeState)
        {
            var state = activeState switch
            {
                ActiveState.Loading => MajorEventDriverState.Loading,
                ActiveState.Live => MajorEventDriverState.Live,
                _ => MajorEventDriverState.Ending,
            };
            var spring = CreateSpringResource();
            var ended = false;
            var latest = true;
            var available = true;
            var branchBusy = false;
            var stopped = false;
            MajorEventRejectReason expected;
            switch (admitCase)
            {
                case AdmitCase.Stopped:
                    stopped = true;
                    expected = MajorEventRejectReason.Stopped;
                    break;
                case AdmitCase.BranchBusy:
                    branchBusy = true;
                    expected = MajorEventRejectReason.BranchBusy;
                    break;
                case AdmitCase.SeasonNotLoaded:
                    ended = true;
                    expected = MajorEventRejectReason.SeasonNotLoaded;
                    break;
                case AdmitCase.SeasonReplaced:
                    latest = false;
                    expected = MajorEventRejectReason.SeasonReplaced;
                    break;
                default:
                    available = false;
                    expected = MajorEventRejectReason.SeasonNotStable;
                    break;
            }

            var result = MajorEventDriver.Admit(
                EventId,
                spring,
                ended,
                latest,
                available,
                branchBusy,
                stopped,
                state,
                activeEventIdentity: EventId,
                out var reason);

            Assert.That(result, Is.EqualTo(MajorEventRequestResult.Rejected));
            Assert.That(reason, Is.EqualTo(expected));
        }

        // AC2 の優先順位: Season の生存は構造より先（Idle の Season 終了 × Lighting は SeasonNotLoaded）、
        // 段 2 の内部は枝が先（枝の切替中 × Season 終了は BranchBusy）。
        [TestCase("Spring_Lighting", false, nameof(MajorEventRejectReason.SeasonNotLoaded))]
        [TestCase(EventId, true, nameof(MajorEventRejectReason.BranchBusy))]
        public void Admit_SeasonNotLoaded_CombinedOrder(string identity, bool branchBusy, string expected)
        {
            var result = MajorEventDriver.Admit(
                identity,
                CreateSpringResource(),
                seasonEnded: true,
                seasonIsLatest: false,
                seasonAvailable: false,
                branchBusy,
                stopped: false,
                MajorEventDriverState.Idle,
                activeEventIdentity: null,
                out var reason);

            Assert.That(result, Is.EqualTo(MajorEventRequestResult.Rejected));
            Assert.That(reason.ToString(), Is.EqualTo(expected));
        }

        // AC2: driver の拒否は Add 0・Warning 1 回（Season・枝・停止・構造の代表）。季節の状態は実 Director の個体で作る。
        [UnityTest]
        public IEnumerator Request_Rejected_DoesNotIssueAndWarnsOnce(
            [Values(AdmitCase.SeasonNotLoaded, AdmitCase.SeasonReplaced, AdmitCase.SeasonNotStable, AdmitCase.BranchBusy,
                AdmitCase.Stopped, AdmitCase.OtherSeasonEvent, AdmitCase.Lighting, AdmitCase.Cell)]
            AdmitCase admitCase)
            => UniTask.ToCoroutine(async () =>
        {
            var f = await CreateFixtureAsync();
            var identity = EventId;
            var branchBusy = false;
            var seasonGate = new UniTaskCompletionSource();
            try
            {
                switch (admitCase)
                {
                    case AdmitCase.SeasonNotLoaded:
                        await Within(f.Scenes.Remove(f.Season).AsUniTask().AsUniTask());
                        break;
                    case AdmitCase.SeasonReplaced:
                        f.UnloadGates[SeasonId] = seasonGate;
                        f.Scenes.Remove(f.Season);
                        f.Scenes.Add(SeasonId);
                        break;
                    case AdmitCase.SeasonNotStable:
                        f.UnloadGates[SeasonId] = seasonGate;
                        f.Scenes.Remove(f.Season);
                        break;
                    case AdmitCase.BranchBusy:
                        branchBusy = true;
                        break;
                    case AdmitCase.Stopped:
                        f.Driver.Stop();
                        break;
                    case AdmitCase.OtherSeasonEvent:
                        identity = "Summer_Event_X";
                        break;
                    case AdmitCase.Lighting:
                        identity = "Spring_Lighting";
                        break;
                    case AdmitCase.Cell:
                        identity = "Spring_Cell_4_2";
                        break;
                }

                var adds = f.Scenes.AddChildCount;
                var result = f.Driver.Request(identity, branchBusy);

                Assert.That(result, Is.EqualTo(MajorEventRequestResult.Rejected));
                Assert.That(f.Scenes.AddChildCount, Is.EqualTo(adds));
                Assert.That(f.Logger.WarningCount, Is.EqualTo(1));
                Assert.That(f.Driver.State, Is.EqualTo(MajorEventDriverState.Idle));
            }
            finally
            {
                seasonGate.TrySetResult();
            }
        });

        // AC7（P15）: 季節が閉じ始めた後に同じ名前の季節の次の世代が受理されると、要求は SeasonReplaced で拒否する
        // （季節の入れ替わりは名前の最新の世代と枝の季節の個体の参照の比較で読む）。
        [UnityTest]
        public IEnumerator Request_AfterSameNameSeasonGeneration_IsRejectedAsReplaced()
            => UniTask.ToCoroutine(async () =>
        {
            var f = await CreateFixtureAsync();
            var seasonGate = new UniTaskCompletionSource();
            f.UnloadGates[SeasonId] = seasonGate;
            try
            {
                f.Scenes.Remove(f.Season);
                var next = f.Scenes.Add(SeasonId);
                Assert.That(next.Instance, Is.Not.Null.And.Not.SameAs(f.Season), "前提: 次の世代が受理された");
                Assert.That(f.Scenes.Find(SeasonId), Is.SameAs(next.Instance), "前提: 名前の最新の世代は次の世代");

                var result = f.Driver.Request(EventId, false);

                Assert.That(result, Is.EqualTo(MajorEventRequestResult.Rejected));
                Assert.That(f.Logger.Messages, Has.Exactly(1).Contains(nameof(MajorEventRejectReason.SeasonReplaced)));
                Assert.That(f.Scenes.AddChildCount, Is.Zero);
            }
            finally
            {
                seasonGate.TrySetResult();
            }
        });

        // ─── 状態（実 Director） ───

        // AC6・AC1: 要求 1 回で AddChild 1 回。返る前に Loading で、個体の context に完了の通知先が入っている。
        [UnityTest]
        public IEnumerator Request_WhileSeasonStable_IssuesOneAddAndAttachesCompletionBeforeReturn()
            => UniTask.ToCoroutine(async () =>
        {
            var f = await CreateFixtureAsync();
            var gate = new UniTaskCompletionSource();
            f.Director.SceneLoadGates[EventId] = gate;
            try
            {
                var result = f.Driver.Request(EventId, branchBusy: false);

                Assert.That(result, Is.EqualTo(MajorEventRequestResult.Accepted));
                Assert.That(f.Scenes.AddChildCount, Is.EqualTo(1));
                Assert.That(f.Scenes.AddChildParents[0], Is.SameAs(f.Season), "Event は季節の個体を親に出す");
                Assert.That(f.Driver.State, Is.EqualTo(MajorEventDriverState.Loading));
                await WaitAsync(() => f.Director.ContainsScene(EventId) && f.Director.GetSceneState(EventId) == SceneState.Loading);
                Assert.That(DistanceWorld.CompletionOf(f.Factory.GetCreated(EventId)), Is.Not.Null, "context に完了の通知先がある");
                gate.TrySetResult();
                await WaitAsync(() => f.Driver.State == MajorEventDriverState.Live);
                Assert.That(f.Logger.WarningCount, Is.Zero);
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        // AC2（Request 経由）: Loading の間に季節の撤去が始まると、同じ identity の要求は Rejected・Warning 1 回で、
        // Add も Remove も増えず、状態は Loading のまま（拒否は遷移させない）。撤去の始まった季節は利用可能でない（SeasonNotStable）。
        [UnityTest]
        public IEnumerator Request_WhileLoading_AfterSeasonUnloadStarts_IsRejectedWithoutTransition()
            => UniTask.ToCoroutine(async () =>
        {
            var f = await CreateFixtureAsync();
            var gate = new UniTaskCompletionSource();
            f.Director.SceneLoadGates[EventId] = gate;
            try
            {
                Assert.That(f.Driver.Request(EventId, false), Is.EqualTo(MajorEventRequestResult.Accepted));
                await WaitAsync(() => f.Director.ContainsScene(EventId) && f.Director.GetSceneState(EventId) == SceneState.Loading);
                f.Scenes.Remove(f.Season);
                var removes = f.Scenes.RemoveCount;

                var result = f.Driver.Request(EventId, false);

                Assert.That(result, Is.EqualTo(MajorEventRequestResult.Rejected));
                Assert.That(f.Logger.WarningCount, Is.EqualTo(1));
                Assert.That(f.Logger.Messages, Has.Exactly(1).Contains(nameof(MajorEventRejectReason.SeasonNotStable)));
                Assert.That(f.Scenes.AddChildCount, Is.EqualTo(1));
                Assert.That(f.Scenes.RemoveCount, Is.EqualTo(removes));
                Assert.That(f.Driver.State, Is.EqualTo(MajorEventDriverState.Loading));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        // AC3: Loading・Live の同じ identity は AlreadyActive。同じ同期区間の 2 回で Add 1。
        [UnityTest]
        public IEnumerator Request_WhileLoadingOrLive_IsAlreadyActive_AndIssuesNoSecondAdd()
            => UniTask.ToCoroutine(async () =>
        {
            var f = await CreateFixtureAsync();
            var gate = new UniTaskCompletionSource();
            f.Director.SceneLoadGates[EventId] = gate;
            try
            {
                Assert.That(f.Driver.Request(EventId, false), Is.EqualTo(MajorEventRequestResult.Accepted));
                Assert.That(f.Driver.Request(EventId, false), Is.EqualTo(MajorEventRequestResult.AlreadyActive));
                Assert.That(f.Driver.State, Is.EqualTo(MajorEventDriverState.Loading));

                gate.TrySetResult();
                await WaitAsync(() => f.Driver.State == MajorEventDriverState.Live);
                Assert.That(f.Driver.Request(EventId, false), Is.EqualTo(MajorEventRequestResult.AlreadyActive));
                Assert.That(f.Scenes.AddChildCount, Is.EqualTo(1));
                Assert.That(f.Logger.WarningCount, Is.Zero);
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        // AC7: 完了の後（Ending）の要求は Rejected で Add 0。Idle に戻るのは個体の WhenEnded を観測した後だけで、Remove の発行では戻らない。
        // 終わりの後の要求は Add 1。
        [UnityTest]
        public IEnumerator Request_AfterCompletion_RejectedUntilTerminal_ThenIssuesAgain()
            => UniTask.ToCoroutine(async () =>
        {
            var f = await CreateFixtureAsync();
            Assert.That(f.Driver.Request(EventId, false), Is.EqualTo(MajorEventRequestResult.Accepted));
            await WaitAsync(() => f.Driver.State == MajorEventDriverState.Live);
            var instance = f.Scenes.Find(EventId)!;
            var unload = new UniTaskCompletionSource();
            f.UnloadGates[EventId] = unload;
            try
            {
                Notify(f, EventId);
                Assert.That(f.Driver.State, Is.EqualTo(MajorEventDriverState.Ending));
                Assert.That(f.Scenes.RemovedInstances, Is.EqualTo(new[] { instance }));
                Assert.That(f.Driver.Request(EventId, false), Is.EqualTo(MajorEventRequestResult.Rejected));
                Assert.That(f.Scenes.AddChildCount, Is.EqualTo(1));
                await HoldAsync(() => f.Driver.State == MajorEventDriverState.Ending && instance.WhenEnded.Status == UniTaskStatus.Pending);

                // Idle への遷移は WhenEnded を観測した継続の中で起きる（driver の継続の後に走る WhenEnded の継続からは Idle に見える）。
                MajorEventDriverState? stateAtEnd = null;
                ObserveStateAfterEndAsync(instance, f.Driver, state => stateAtEnd = state).Forget();
                unload.TrySetResult();
                await WaitAsync(() => stateAtEnd != null);
                Assert.That(stateAtEnd, Is.EqualTo(MajorEventDriverState.Idle));
                Assert.That(f.Driver.Request(EventId, false), Is.EqualTo(MajorEventRequestResult.Accepted));
                Assert.That(f.Scenes.AddChildCount, Is.EqualTo(2));
            }
            finally
            {
                unload.TrySetResult();
            }
        });

        // AC7: 個体が外から外されても、要求の決着と個体の終わりの両方を観測するまで Idle に戻らない。終わった後の要求は Add 1。
        [UnityTest]
        public IEnumerator TerminalDuringLoading_ReturnsToIdleOnlyAfterAddEnds()
            => UniTask.ToCoroutine(async () =>
        {
            var f = await CreateFixtureAsync();
            var load = new UniTaskCompletionSource();
            var unload = new UniTaskCompletionSource();
            f.Director.SceneLoadGates[EventId] = load;
            f.UnloadGates[EventId] = unload;
            try
            {
                f.Driver.Request(EventId, false);
                await WaitAsync(() => f.Director.ContainsScene(EventId) && f.Director.GetSceneState(EventId) == SceneState.Loading);
                var instance = f.Scenes.Find(EventId)!;
                // ロード中の個体を外から外す（今の段の戻りの後に外れる）。
                f.Scenes.Remove(instance);
                Assert.That(f.Driver.State, Is.Not.EqualTo(MajorEventDriverState.Idle));
                Assert.That(f.Driver.Request(EventId, false), Is.Not.EqualTo(MajorEventRequestResult.Accepted));

                load.TrySetResult();
                await WaitAsync(() => f.Director.GetSceneState(EventId) == SceneState.LoadCanceled);
                Assert.That(instance.HasReachedReady, Is.False);
                await HoldAsync(() => f.Driver.State != MajorEventDriverState.Idle && instance.WhenEnded.Status == UniTaskStatus.Pending);
                Assert.That(f.Driver.Request(EventId, false), Is.Not.EqualTo(MajorEventRequestResult.Accepted));

                unload.TrySetResult();
                await WaitAsync(() => f.Driver.State == MajorEventDriverState.Idle);
                Assert.That(f.Driver.Request(EventId, false), Is.EqualTo(MajorEventRequestResult.Accepted));
                Assert.That(f.Scenes.AddChildCount, Is.EqualTo(2));
            }
            finally
            {
                load.TrySetResult();
                unload.TrySetResult();
            }
        });

        // AC7: 完了の通知が Ready の前（Loading）に届いても Ending になり、個体の Remove が 1 回出る。Ready の継続は Ending を Live に戻さない。
        [UnityTest]
        public IEnumerator CompletionDuringLoading_EndsAndUnloadsOnce()
            => UniTask.ToCoroutine(async () =>
        {
            var f = await CreateFixtureAsync();
            var load = new UniTaskCompletionSource();
            var unload = new UniTaskCompletionSource();
            f.Director.SceneLoadGates[EventId] = load;
            f.UnloadGates[EventId] = unload;
            try
            {
                f.Driver.Request(EventId, false);
                await WaitAsync(() => f.Director.ContainsScene(EventId) && f.Director.GetSceneState(EventId) == SceneState.Loading);
                var instance = f.Scenes.Find(EventId)!;

                Notify(f, EventId);
                Notify(f, EventId);
                Assert.That(f.Driver.State, Is.EqualTo(MajorEventDriverState.Ending));
                Assert.That(f.Scenes.RemovedInstances, Is.EqualTo(new[] { instance }));

                load.TrySetResult();
                await WaitAsync(() => f.Director.GetSceneState(EventId) == SceneState.LoadCanceled);
                await HoldAsync(() => f.Driver.State == MajorEventDriverState.Ending && !instance.HasReachedReady);

                unload.TrySetResult();
                await WaitAsync(() => f.Driver.State == MajorEventDriverState.Idle);
                Assert.That(f.Scenes.RemovedInstances, Has.Count.EqualTo(1));
            }
            finally
            {
                load.TrySetResult();
                unload.TrySetResult();
            }
        });

        // AC7: 完了の通知が AddChild の戻りより前（生成が同期に進み、OnStabled の中で通知が届く配置）でも落とさず、
        // AddChild の戻りの後に個体の Remove が 1 回出る。
        [UnityTest]
        public IEnumerator CompletionBeforeAddChildReturns_RemovesOnce()
            => UniTask.ToCoroutine(async () =>
        {
            var f = await CreateFixtureAsync();
            var notifiedBeforeReturn = 0;
            f.Scenes.AfterAddChild = () =>
            {
                // driver へ AddChild が戻る前に、生成が同期に進んだ個体の context の通知先へ完了を届ける。
                if (f.Factory.WasCreated(EventId) && DistanceWorld.CompletionOf(f.Factory.GetCreated(EventId)) is { } completion)
                {
                    notifiedBeforeReturn++;
                    Assert.That(f.Scenes.RemoveCount, Is.Zero, "前提: 参照を持つ前なので Remove はまだ出ていない");
                    completion.Notify();
                }
            };
            var load = new UniTaskCompletionSource();
            f.Director.SceneLoadGates[EventId] = load;
            try
            {
                f.Driver.Request(EventId, false);
                Assert.That(notifiedBeforeReturn, Is.EqualTo(1), "前提: 通知は AddChild の戻りより前に届いた");
                Assert.That(f.Driver.State, Is.EqualTo(MajorEventDriverState.Ending));
                Assert.That(f.Scenes.RemovedInstances, Has.Count.EqualTo(1));
                Assert.That(f.Scenes.RemovedInstances[0], Is.SameAs(f.Scenes.Find(EventId)));
                load.TrySetResult();
                await WaitAsync(() => f.Driver.State == MajorEventDriverState.Idle);
            }
            finally
            {
                load.TrySetResult();
            }
        });

        // AC7（P8）: 完了の撤去は個体の参照で出す。E1 の撤去を実体の unload で止め、その間に名前の Add で E1' を受理させてから
        // E1 の完了を通知しても、E1' は IsAvailable のまま残る。
        [UnityTest]
        public IEnumerator Completion_RemovesCapturedInstanceNotName()
            => UniTask.ToCoroutine(async () =>
        {
            var f = await CreateFixtureAsync();
            Assert.That(f.Driver.Request(EventId, false), Is.EqualTo(MajorEventRequestResult.Accepted));
            await WaitAsync(() => f.Driver.State == MajorEventDriverState.Live);
            var e1 = f.Scenes.Find(EventId)!;
            var e1Scene = f.Factory.GetCreated(EventId);
            var unload = new UniTaskCompletionSource();
            f.UnloadGates[EventId] = unload;
            try
            {
                f.Director.Remove(e1);
                var next = ((IScenes)f.Director).Add(EventId);
                Assert.That(next.Instance, Is.Not.Null.And.Not.SameAs(e1), "前提: E1' は次の世代として受理された");

                DistanceWorld.CompletionOf(e1Scene)!.Notify();
                Assert.That(f.Scenes.RemovedInstances, Is.EqualTo(new[] { e1 }), "完了は E1 の参照で Remove する");

                unload.TrySetResult();
                var e1Next = await Within(next.AsUniTask());
                await HoldAsync(() => e1Next.IsAvailable && f.Scenes.Find(EventId) == e1Next);
            }
            finally
            {
                unload.TrySetResult();
            }
        });

        // AC3: A が Loading・Live の間の別 identity B は Rejected で Add 0。A の終わりの後の B は Add 1。
        [UnityTest]
        public IEnumerator OtherIdentity_WhileActive_IsRejected_ThenAcceptedAfterTerminal()
            => UniTask.ToCoroutine(async () =>
        {
            var f = await CreateFixtureAsync();
            var gate = new UniTaskCompletionSource();
            f.Director.SceneLoadGates[EventId] = gate;
            try
            {
                f.Driver.Request(EventId, false);
                Assert.That(f.Driver.Request(OtherEventId, false), Is.EqualTo(MajorEventRequestResult.Rejected));
                gate.TrySetResult();
                await WaitAsync(() => f.Driver.State == MajorEventDriverState.Live);
                Assert.That(f.Driver.Request(OtherEventId, false), Is.EqualTo(MajorEventRequestResult.Rejected));
                Assert.That(f.Scenes.AddChildIdentities, Is.EqualTo(new[] { EventId }));
                Assert.That(f.Logger.WarningCount, Is.EqualTo(2));

                Notify(f, EventId);
                await WaitAsync(() => f.Driver.State == MajorEventDriverState.Idle);
                Assert.That(f.Driver.Request(OtherEventId, false), Is.EqualTo(MajorEventRequestResult.Accepted));
                Assert.That(f.Scenes.AddChildIdentities, Is.EqualTo(new[] { EventId, OtherEventId }));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        // 停止の後は完了の通知で撤去を発行しない（回収は Framework の親子の撤去に任せる）。
        [UnityTest]
        public IEnumerator Stop_IgnoresLaterCompletion()
            => UniTask.ToCoroutine(async () =>
        {
            var f = await CreateFixtureAsync();
            f.Driver.Request(EventId, false);
            await WaitAsync(() => f.Driver.State == MajorEventDriverState.Live);

            f.Driver.Stop();
            Notify(f, EventId);

            Assert.That(f.Scenes.RemovedInstances, Is.Empty);
            Assert.That(f.Driver.Request(EventId, false), Is.EqualTo(MajorEventRequestResult.Rejected));
        });

        // AC7: 同期の拒否（AddChild の戻りの Instance が null）は Add の失敗と同じに扱い、Error を 1 回ログして Idle へ戻る。
        // Request の戻りは Accepted（Add を 1 回発行した）のまま。
        [UnityTest]
        public IEnumerator SyncRejectedIssue_LogsErrorOnceAndReturnsToIdle()
            => UniTask.ToCoroutine(async () =>
        {
            var f = await CreateFixtureAsync();
            var seasonGate = new UniTaskCompletionSource();
            f.UnloadGates[SeasonId] = seasonGate;
            // 受理の判定の後・AddChild の前に季節が閉じ始める順を作る（AddChild は同期に拒否する）。
            f.Scenes.BeforeAddChild = () => f.Director.Remove(f.Season);
            try
            {
                var result = f.Driver.Request(EventId, false);

                Assert.That(result, Is.EqualTo(MajorEventRequestResult.Accepted));
                Assert.That(f.Scenes.LastRequest!.Instance, Is.Null, "前提: AddChild は同期に拒否した");
                Assert.That(f.Driver.State, Is.EqualTo(MajorEventDriverState.Idle));
                Assert.That(f.Logger.ErrorCount, Is.EqualTo(1));
                Assert.That(f.Scenes.AddChildCount, Is.EqualTo(1));
            }
            finally
            {
                seasonGate.TrySetResult();
            }
        });

        // ロードの途中で、完了の撤去か季節の撤去が Event を外した時は、正常な終わりである。Error も Warning も出さない。
        [UnityTest]
        public IEnumerator RemovedWhileLoading_IsANormalEnd([Values(false, true)] bool bySeason)
            => UniTask.ToCoroutine(async () =>
        {
            var f = await CreateFixtureAsync();
            var load = new UniTaskCompletionSource();
            f.Director.SceneLoadGates[EventId] = load;
            try
            {
                f.Driver.Request(EventId, false);
                await WaitAsync(() => f.Director.ContainsScene(EventId) && f.Director.GetSceneState(EventId) == SceneState.Loading);
                if (bySeason)
                {
                    f.Director.Remove(f.Season);
                }
                else
                {
                    Notify(f, EventId);
                }

                load.TrySetResult();
                await WaitAsync(() => f.Driver.State == MajorEventDriverState.Idle);
                var outcome = await Within(f.Scenes.LastRequest!.Outcome);
                Assert.That(outcome.Status, Is.EqualTo(SceneRequestStatus.NotReady), "前提: Ready の前に外れた");
                Assert.That(outcome.End!.Value.Reason, Is.EqualTo(bySeason ? SceneEndReason.ParentRemoved : SceneEndReason.Removed));
                Assert.That(f.Logger.ErrorCount + f.Logger.WarningCount, Is.Zero);
            }
            finally
            {
                load.TrySetResult();
            }
        });

        // 生成の失敗は、これまで通り Error を 1 回ログする。
        [UnityTest]
        public IEnumerator FailedLoad_LogsErrorOnce()
            => UniTask.ToCoroutine(async () =>
        {
            var f = await CreateFixtureAsync();
            var load = new UniTaskCompletionSource();
            f.Director.SceneLoadGates[EventId] = load;
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("major event load fault"));
            f.Driver.Request(EventId, false);
            load.TrySetException(new InvalidOperationException("major event load fault"));
            await WaitAsync(() => f.Driver.State == MajorEventDriverState.Idle);
            Assert.That(f.Logger.ErrorCount, Is.EqualTo(1));
        });

        // ─── 組み立て ───

        private SceneResource CreateSpringResource()
        {
            var spring = TrackResource(SceneTestHelper.CreateSceneResource(SeasonId));
            AddChild(spring, "Spring_Lighting", LoadType.NecessaryAlways);
            AddChild(spring, "Spring_Cell_4_2", LoadType.OnDemand, streamByDistance: true);
            AddChild(spring, EventId, LoadType.OnDemand);
            AddChild(spring, OtherEventId, LoadType.OnDemand);
            return spring;
        }

        private SceneResource AddChild(SceneResource parent, string identity, LoadType loadType, bool streamByDistance = false)
        {
            var child = TrackResource(SceneTestHelper.CreateSceneResource(
                identity, loadType, parent, streamByDistance, streamByDistance ? new Bounds(Vector3.zero, Vector3.one) : (Bounds?)null));
            SceneTestHelper.AddChild(parent, child);
            return child;
        }

        private async UniTask<Fixture> CreateFixtureAsync()
        {
            var spring = CreateSpringResource();
            var resources = new List<SceneResource>(spring.Children) { spring };
            var summer = TrackResource(SceneTestHelper.CreateSceneResource("Season_Summer"));
            resources.Add(summer);
            resources.Add(AddChild(summer, "Summer_Event_X", LoadType.OnDemand));
            var map = TrackResource(SceneTestHelper.CreateSceneResourceMap(resources.ToArray()));
            var director = CreateDirector(map);
            var unloadGates = new Dictionary<string, UniTaskCompletionSource>(StringComparer.Ordinal);
            director.UnitySceneUnloadAction = id => unloadGates.TryGetValue(id, out var gate) ? gate.Task : UniTask.CompletedTask;
            var season = await Within(((IScenes)director).Add(SeasonId).AsUniTask());
            var scenes = new CountingScenes(director);
            var logger = new FakeVfxLogger();
            var driver = new MajorEventDriver(scenes, season, spring, logger);
            return new Fixture(director, SceneFactory, scenes, season, driver, logger, unloadGates);
        }

        private static void Notify(Fixture f, string identity)
            => DistanceWorld.CompletionOf(f.Factory.GetCreated(identity))!.Notify();

        private static async UniTaskVoid ObserveStateAfterEndAsync(ISceneInstance instance, MajorEventDriver driver, Action<MajorEventDriverState> record)
        {
            await instance.WhenEnded;
            record(driver.State);
        }

        private static async UniTask WaitAsync(Func<bool> condition)
        {
            for (var frame = 0; frame <= FrameLimit; frame++)
            {
                if (condition())
                {
                    return;
                }

                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            Assert.Fail("not reached within " + FrameLimit + " frames");
        }

        private static async UniTask HoldAsync(Func<bool> condition)
        {
            Assert.That(condition(), Is.True, "at arrival");
            for (var frame = 1; frame <= 3; frame++)
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
                Assert.That(condition(), Is.True, "frame " + frame);
            }
        }

        private static async UniTask Within(UniTask task)
        {
            task = task.Preserve();
            var winner = await UniTask.WhenAny(task, UniTask.DelayFrame(FrameLimit, PlayerLoopTiming.Update));
            Assert.That(winner, Is.EqualTo(0), "not completed within " + FrameLimit + " frames");
            await task;
        }

        private static async UniTask<T> Within<T>(UniTask<T> task)
        {
            var (completed, result) = await UniTask.WhenAny(task, UniTask.DelayFrame(FrameLimit, PlayerLoopTiming.Update));
            Assert.That(completed, Is.True, "not completed within " + FrameLimit + " frames");
            return result;
        }

        private sealed class Fixture
        {
            internal Fixture(
                TestableSceneDirector director,
                FakeSceneFactory factory,
                CountingScenes scenes,
                ISceneInstance season,
                MajorEventDriver driver,
                FakeVfxLogger logger,
                Dictionary<string, UniTaskCompletionSource> unloadGates)
            {
                Director = director;
                Factory = factory;
                Scenes = scenes;
                Season = season;
                Driver = driver;
                Logger = logger;
                UnloadGates = unloadGates;
            }

            internal TestableSceneDirector Director { get; }
            internal FakeSceneFactory Factory { get; }
            internal CountingScenes Scenes { get; }
            internal ISceneInstance Season { get; }
            internal MajorEventDriver Driver { get; }
            internal FakeVfxLogger Logger { get; }
            internal Dictionary<string, UniTaskCompletionSource> UnloadGates { get; }
        }

        /// <summary>実 Director の <see cref="IScenes"/> へそのまま転送し、AddChild と Remove の呼び出しだけを記録する。</summary>
        private sealed class CountingScenes : IScenes
        {
            private readonly IScenes _inner;

            internal CountingScenes(IScenes inner)
            {
                _inner = inner;
            }

            internal List<string> AddChildIdentities { get; } = new();
            internal List<ISceneInstance> AddChildParents { get; } = new();
            internal List<ISceneInstance> RemovedInstances { get; } = new();
            internal int AddChildCount => AddChildIdentities.Count;
            internal int RemoveCount => RemovedInstances.Count;
            internal SceneRequest? LastRequest { get; private set; }
            internal Action? BeforeAddChild { get; set; }
            internal Action? AfterAddChild { get; set; }

            public SceneRequest Add(string identity, CancellationToken ct = default, SceneAddOptions? options = null)
                => _inner.Add(identity, ct, options);

            public SceneRequest AddChild(ISceneInstance parent, string identity, CancellationToken ct = default, SceneAddOptions? options = null)
            {
                AddChildIdentities.Add(identity);
                AddChildParents.Add(parent);
                BeforeAddChild?.Invoke();
                var request = _inner.AddChild(parent, identity, ct, options);
                LastRequest = request;
                AfterAddChild?.Invoke();
                return request;
            }

            public SceneRemoval Remove(ISceneInstance scene, CancellationToken ct = default, SceneRemoveOptions? options = null)
            {
                RemovedInstances.Add(scene);
                return _inner.Remove(scene, ct, options);
            }

            public SceneRemoval Remove(string identity, CancellationToken ct = default, SceneRemoveOptions? options = null)
            {
                var found = _inner.Find(identity);
                if (found != null)
                {
                    RemovedInstances.Add(found);
                }

                return _inner.Remove(identity, ct, options);
            }

            public UniTask<bool> RetryRelease(ISceneInstance scene, CancellationToken ct = default)
                => _inner.RetryRelease(scene, ct);

            public ISceneInstance? Find(string identity) => _inner.Find(identity);

            public CancellationToken Closed => _inner.Closed;

            public Observable<SceneEvent> Events => _inner.Events;
        }
    }
}
