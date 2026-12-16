#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Streaming;
using OneStarMaker.Tests.Rendering.Vfx;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using SampleGame.InGame.Streaming;
using SampleGame.InGame.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Streaming
{
    /// <summary>
    /// S-4b: 枝操作の直列化、Add≠Stable、Stop 後の新規発行 0。SS-2: 偽の controller は木を閉じないので、撤去の順の言明は実 Director の
    /// DistanceSeasonIntegrationTests が持つ。ここでは発行元の停止の後に remover を 1 回呼び、その完了まで次の季節を出さない事を言明する。
    /// 時間はシグナル。具象 SceneDirector は使わない。
    /// </summary>
    [TestFixture]
    public sealed class SessionSeasonControllerTests
    {
        private readonly List<ScriptableObject> _assets = new();
        private readonly List<SessionSeasonController> _seasons = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var season in _seasons)
            {
                season.Dispose();
            }

            _seasons.Clear();
            foreach (var asset in _assets)
            {
                if (asset != null)
                {
                    UnityEngine.Object.DestroyImmediate(asset);
                }
            }

            _assets.Clear();
        }

        [UnityTest]
        public IEnumerator Ensure_DoesNotBlockCaller_UntilStable()
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = CreateFixture();
            fixture.Controller.HoldStableUntilReleased = true;

            var ensure = fixture.Season.EnsureInitialWorldAsync(CancellationToken.None);
            Assert.That(fixture.Season.IsWorldReady, Is.False);
            Assert.That(ensure.Status, Is.EqualTo(UniTaskStatus.Pending));

            fixture.Query.Stable.Add("Season_Spring");
            fixture.Query.Stable.Add("Spring_Lighting");
            fixture.Controller.ReleaseHeldAdds();
            await UniTask.WaitUntil(() => fixture.Query.IsSceneLoaded("Spring_Cell_0_4"));
            fixture.Query.Stable.Add("Spring_Cell_0_4");
            fixture.Controller.ReleaseHeldAdds();
            await ensure;

            Assert.That(fixture.Season.IsWorldReady, Is.True);
            Assert.That(fixture.Season.IsStreamingActive, Is.True);
        });

        [UnityTest]
        public IEnumerator Ensure_AddCompleteIsNotStable()
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = CreateFixture();
            fixture.Controller.HoldStableUntilReleased = true;

            var ensure = fixture.Season.EnsureInitialWorldAsync(CancellationToken.None);
            fixture.Query.Stable.Add("Season_Spring");
            fixture.Query.Stable.Add("Spring_Lighting");
            fixture.Controller.ReleaseHeldAdds();
            await UniTask.WaitUntil(() => fixture.Query.IsSceneLoaded("Spring_Cell_0_4"));
            Assert.That(fixture.Query.IsSceneLoaded("Spring_Cell_0_4"), Is.True);
            Assert.That(fixture.Query.IsSceneStable("Spring_Cell_0_4"), Is.False);
            Assert.That(fixture.Season.IsWorldReady, Is.False);

            fixture.Query.Stable.Add("Spring_Cell_0_4");
            fixture.Controller.ReleaseHeldAdds();
            await ensure;
            Assert.That(fixture.Season.IsWorldReady, Is.True);
        });

        [Test]
        public void RequestSeason_WhileBusy_RejectsOtherSeason()
        {
            var fixture = CreateFixture();
            fixture.Controller.HoldStableUntilReleased = true;
            var first = fixture.Season.EnsureInitialWorldAsync(CancellationToken.None);

            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await fixture.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));

            fixture.Season.StopWorldOperations();
            first.Forget();
        }

        // SS-2: 次 Season の Add は、捕捉した季節の個体への remover の完了の後。remover は 1 回。
        [UnityTest]
        public IEnumerator SeasonSwitch_IssuesNextSeasonOnlyAfterRemover()
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = CreateFixture();
            await fixture.Season.EnsureInitialWorldAsync(CancellationToken.None);

            fixture.Remover.Hold = true;
            fixture.Controller.HoldStableUntilReleased = true;
            var switchTask = fixture.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
            await AssertHeldOnRemoverAsync(fixture, switchTask, "Season_Spring");

            fixture.Remover.Release();
            await CompleteHeldSwitchAsync(fixture, "Season_Summer", "Summer_Lighting", "Summer_Cell_0_4");
            await switchTask;
            Assert.That(fixture.Remover.Calls.Count, Is.EqualTo(1), "remover は切替ごとに 1 回");
        });

        [UnityTest]
        public IEnumerator SeasonSwitch_WithEnvironmentCompanionAndDistanceRemove_RemovesBranchOnce()
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = CreateBranchConvergenceFixture();
            await fixture.Season.EnsureInitialWorldAsync(CancellationToken.None);
            await UniTask.WaitUntil(() => fixture.Controller.Added.Contains("Spring_Environment_0_4"));

            fixture.StreamingDriver!.Controller.Tick(new Vector3(125f, 48f, 1125f + 10000f));
            Assert.That(fixture.StreamingBackend!.Removed, Does.Contain("Spring_Cell_0_4"));

            fixture.Remover.Hold = true;
            fixture.Controller.HoldStableUntilReleased = true;
            var switchTask = fixture.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
            await AssertHeldOnRemoverAsync(fixture, switchTask, "Season_Spring");
            Assert.That(fixture.Season.IsStreamingActive, Is.False, "発行元（距離 Tick）は remover の前に止める");

            fixture.Remover.Release();
            await CompleteHeldSwitchAsync(fixture, "Season_Summer", "Summer_Lighting", "Summer_Cell_0_4");
            await switchTask;
            Assert.That(fixture.Remover.Calls.Count, Is.EqualTo(1));
        });

        // SS-2: Lighting など NecessaryAlways の子の終端は季節の Remove が待つ。Game は季節の個体だけを Remove し、往復で 1 回ずつ。
        [UnityTest]
        public IEnumerator SameSeasonReentry_RemovesEachSeasonInstanceOnce()
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = CreateFixture();
            await fixture.Season.EnsureInitialWorldAsync(CancellationToken.None);

            fixture.Remover.Hold = true;
            fixture.Controller.HoldStableUntilReleased = true;
            var toSummer = fixture.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
            await AssertHeldOnRemoverAsync(fixture, toSummer, "Season_Spring");
            fixture.Remover.Release();
            await CompleteHeldSwitchAsync(fixture, "Season_Summer", "Summer_Lighting", "Summer_Cell_0_4");
            await toSummer;

            fixture.Remover.Hold = true;
            var toSpring = fixture.Season.RequestSeasonAsync("Spring", 0, 4, CancellationToken.None);
            await UniTask.Yield();
            Assert.That(fixture.Remover.Calls.Count, Is.EqualTo(2));
            Assert.That(fixture.Remover.Calls[1].Identity, Is.EqualTo("Season_Summer"));
            Assert.That(toSpring.Status, Is.EqualTo(UniTaskStatus.Pending));
            fixture.Remover.Release();
            await CompleteHeldSwitchAsync(fixture, "Season_Spring", "Spring_Lighting", "Spring_Cell_0_4");
            await toSpring;
        });

        // Season 直下の Atmosphere VFX は Lighting と同じ NecessaryAlways の子。SS-2: その終端は季節の Remove が待ち、Game は季節だけを Remove する。
        [UnityTest]
        public IEnumerator SpringAtmosphereVfx_SwitchRemovesSeasonOnly()
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = CreateFixtureCore(includeOriginEnvironment: false, includeSpringAtmosphere: true);
            await fixture.Season.EnsureInitialWorldAsync(CancellationToken.None);
            Assert.That(fixture.Query.IsSceneStable("Spring_AtmosphereVFX"), Is.True,
                "前提: Season の Add が NecessaryAlways の Atmosphere を載せている");

            fixture.Remover.Hold = true;
            fixture.Controller.HoldStableUntilReleased = true;
            var toSummer = fixture.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
            await AssertHeldOnRemoverAsync(fixture, toSummer, "Season_Spring");
            fixture.Remover.Release();
            await CompleteHeldSwitchAsync(fixture, "Season_Summer", "Summer_Lighting", "Summer_Cell_0_4");
            await toSummer;
            Assert.That(fixture.Remover.Calls.Count, Is.EqualTo(1), "Atmosphere を個別に Remove しない");
        });

        [UnityTest]
        public IEnumerator StopWorldOperations_RejectsNewIssues_DoesNotDrain()
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = CreateFixture();
            await fixture.Season.EnsureInitialWorldAsync(CancellationToken.None);
            var addCount = fixture.Controller.Added.Count;

            fixture.Season.StopWorldOperations();
            Assert.That(fixture.Season.IsStreamingActive, Is.False);

            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await fixture.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None));
            Assert.That(fixture.Controller.Added.Count, Is.EqualTo(addCount));
            Assert.That(fixture.Season.Registry.HasIncomplete(), Is.True);
        });

        [UnityTest]
        public IEnumerator EnsureFailure_SetsWorldReadyException()
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = CreateFixture();
            fixture.Controller.FailIdentity = "Season_Spring";

            try
            {
                await fixture.Season.EnsureInitialWorldAsync(CancellationToken.None);
                Assert.Fail("expected exception");
            }
            catch (InvalidOperationException)
            {
            }

            try
            {
                await fixture.Season.WaitUntilWorldReady(CancellationToken.None);
                Assert.Fail("expected world ready exception");
            }
            catch (InvalidOperationException)
            {
            }

            Assert.That(fixture.Season.IsWorldReady, Is.False);
        });

        // AC4: Event が Live の間の切替は、Event の発行元を止めてから季節を Remove し、その完了の後に次の Season を Add する。
        [UnityTest]
        public IEnumerator SeasonSwitch_WithLiveMajorEvent_StopsEventBeforeRemover()
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = CreateFixtureCore(includeOriginEnvironment: false, includeMajorEvent: true);
            await fixture.Season.EnsureInitialWorldAsync(CancellationToken.None);
            Assert.That(fixture.Season.RequestMajorEvent(MajorEventId), Is.EqualTo(MajorEventRequestResult.Accepted));
            Assert.That(fixture.Query.IsSceneStable(MajorEventId), Is.True);

            fixture.Remover.Hold = true;
            fixture.Controller.HoldStableUntilReleased = true;
            var toSummer = fixture.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
            await AssertHeldOnRemoverAsync(fixture, toSummer, "Season_Spring");
            Assert.That(fixture.Season.RequestMajorEvent(MajorEventId), Is.EqualTo(MajorEventRequestResult.Rejected));

            // 季節の Remove が Event まで閉じた（偽の remover が終端を出す）後に remover が戻る。
            fixture.Remover.Release();
            await CompleteHeldSwitchAsync(fixture, "Season_Summer", "Summer_Lighting", "Summer_Cell_0_4");
            await toSummer;
            Assert.That(fixture.Season.Registry.HasIncompleteAdd(MajorEventId), Is.False);
            Assert.That(fixture.Remover.Calls.Count, Is.EqualTo(1));
        });

        // AC5 (i)〜(iii): Event の Add の await 中に切替を始める。(i) キャンセル窓の CancelCleanedUp（Add はその後に戻る）、
        // (ii) 窓の外のロードの後の Removed（Add が戻ってから終端）、(iii) Initializing の Removed（終端の後に Add が戻る）。
        // SS-2: どれも次の Season の Add は remover の完了の後で、Event の op は完了し、Event の個体は残らない。
        [UnityTest]
        public IEnumerator SeasonSwitch_DuringMajorEventAdd_WaitsForEventTerminal(
            [Values(EventAddPhase.CancelWindow, EventAddPhase.OutsideWindow, EventAddPhase.Initializing)] EventAddPhase phase)
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = CreateFixtureCore(includeOriginEnvironment: false, includeMajorEvent: true);
            await fixture.Season.EnsureInitialWorldAsync(CancellationToken.None);
            fixture.Controller.HoldStableUntilReleased = true;
            Assert.That(fixture.Season.RequestMajorEvent(MajorEventId), Is.EqualTo(MajorEventRequestResult.Accepted));
            Assert.That(fixture.Season.Registry.HasIncompleteAdd(MajorEventId), Is.True);

            fixture.Remover.Hold = true;
            var toSummer = fixture.Season.RequestSeasonAsync("Summer", 0, 4, CancellationToken.None);
            await AssertHeldOnRemoverAsync(fixture, toSummer, "Season_Spring");

            switch (phase)
            {
                case EventAddPhase.CancelWindow:
                    fixture.Terminals.Emit(MajorEventId, SceneTerminalKind.CancelCleanedUp);
                    fixture.Controller.ReleaseHeldAdds();
                    break;
                case EventAddPhase.OutsideWindow:
                    fixture.Controller.ReleaseHeldAdds();
                    await UniTask.Yield();
                    Assert.That(fixture.Controller.Added, Does.Not.Contain("Season_Summer"), "Add の戻りだけでは切替しない");
                    fixture.Terminals.Emit(MajorEventId, SceneTerminalKind.Removed);
                    break;
                case EventAddPhase.Initializing:
                    fixture.Terminals.Emit(MajorEventId, SceneTerminalKind.Removed);
                    fixture.Controller.ReleaseHeldAdds();
                    break;
            }

            await UniTask.Yield();
            Assert.That(fixture.Controller.Added, Does.Not.Contain("Season_Summer"), "Event の終わりだけでは切替しない（remover の完了の後）");
            fixture.Remover.Release();
            await CompleteHeldSwitchAsync(fixture, "Season_Summer", "Summer_Lighting", "Summer_Cell_0_4");
            await toSummer;
            Assert.That(fixture.Season.Registry.HasIncompleteAdd(MajorEventId), Is.False);
            Assert.That(fixture.Query.GetLoadedScene(MajorEventId), Is.Null);
            Assert.That(fixture.Remover.Calls.Count, Is.EqualTo(1));
        });

        // AC5 (iv): await より前に個体を捕捉できない発行。元の Add が例外で終わるまで 2 本目の Add を出さず、
        // 例外は Error 1 回で閉じ、未観測の例外を残さない。終わった後の要求は Add 1。
        [UnityTest]
        public IEnumerator MajorEventIssueWithoutCapture_WaitsForOriginalAddToFail()
            => UniTask.ToCoroutine(async () =>
        {
            var logger = new FakeVfxLogger();
            var fixture = CreateFixtureCore(includeOriginEnvironment: false, includeMajorEvent: true, logger: logger);
            await fixture.Season.EnsureInitialWorldAsync(CancellationToken.None);
            fixture.Controller.HoldStableUntilReleased = true;
            fixture.Controller.DeferQueryRegistration = true;
            fixture.Controller.FailAfterHoldIdentity = MajorEventId;

            Assert.That(fixture.Season.RequestMajorEvent(MajorEventId), Is.EqualTo(MajorEventRequestResult.Accepted));
            Assert.That(fixture.Season.RequestMajorEvent(MajorEventId), Is.EqualTo(MajorEventRequestResult.Rejected));
            Assert.That(CountAdds(fixture, MajorEventId), Is.EqualTo(1));
            Assert.That(logger.ErrorCount, Is.Zero);

            fixture.Controller.ReleaseHeldAdds();
            await UniTask.Yield();
            Assert.That(logger.ErrorCount, Is.EqualTo(1));
            Assert.That(fixture.Season.Registry.HasIncompleteAdd(MajorEventId), Is.False);

            fixture.Controller.HoldStableUntilReleased = false;
            fixture.Controller.DeferQueryRegistration = false;
            fixture.Controller.FailAfterHoldIdentity = null;
            Assert.That(fixture.Season.RequestMajorEvent(MajorEventId), Is.EqualTo(MajorEventRequestResult.Accepted));
            Assert.That(CountAdds(fixture, MajorEventId), Is.EqualTo(2));
        });

        public enum EventAddPhase
        {
            CancelWindow,
            OutsideWindow,
            Initializing,
        }

        private const string MajorEventId = "Spring_Event_MultiCellProof";

        private static int CountAdds(Fixture fixture, string identity)
            => fixture.Controller.Added.FindAll(added => added == identity).Count;

        /// <summary>切替が remover で止まっている事（Pending、remover は対象の季節に 1 回、次の季節は未発行）を 3 frame 保って確かめる。</summary>
        private static async UniTask AssertHeldOnRemoverAsync(Fixture fixture, UniTask switchTask, string seasonIdentity)
        {
            for (var frame = 0; frame < 3; frame++)
            {
                await UniTask.Yield();
                Assert.That(switchTask.Status, Is.EqualTo(UniTaskStatus.Pending), "remover の完了まで切替しない");
                Assert.That(fixture.Remover.Calls.Count, Is.EqualTo(1), "remover は 1 回");
                Assert.That(fixture.Remover.Calls[0].Identity, Is.EqualTo(seasonIdentity), "捕捉した季節の個体を Remove する");
                Assert.That(fixture.Controller.Added, Does.Not.Contain(NextSeason(seasonIdentity)), "remover の完了の前に次の Season を Add しない");
            }
        }

        private static string NextSeason(string seasonIdentity) => seasonIdentity == "Season_Spring" ? "Season_Summer" : "Season_Spring";

        private static async UniTask CompleteHeldSwitchAsync(
            Fixture fixture,
            string seasonIdentity,
            string lightingIdentity,
            string originIdentity)
        {
            await UniTask.WaitUntil(() => fixture.Query.IsSceneLoaded(seasonIdentity));
            fixture.Query.Stable.Add(seasonIdentity);
            fixture.Query.Stable.Add(lightingIdentity);
            fixture.Controller.ReleaseHeldAdds();
            await UniTask.WaitUntil(() => fixture.Query.IsSceneLoaded(originIdentity));
            fixture.Query.Stable.Add(originIdentity);
            fixture.Controller.ReleaseHeldAdds();
        }

        private Fixture CreateFixture()
        {
            return CreateFixtureCore(includeOriginEnvironment: false);
        }

        private Fixture CreateBranchConvergenceFixture()
        {
            return CreateFixtureCore(includeOriginEnvironment: true);
        }

        private Fixture CreateFixtureCore(
            bool includeOriginEnvironment,
            bool includeSpringAtmosphere = false,
            bool includeMajorEvent = false,
            Microsoft.Extensions.Logging.ILogger? logger = null)
        {
            var originVolume = new Bounds(new Vector3(125f, 48f, 1125f), new Vector3(250f, 96f, 250f));
            var spring = Track(SceneTestHelper.CreateSceneResource("Season_Spring"));
            var springLight = Track(SceneTestHelper.CreateSceneResource(
                "Spring_Lighting",
                loadType: LoadType.NecessaryAlways,
                parent: spring));
            SceneTestHelper.AddChild(spring, springLight);
            SceneResource? springAtmosphere = null;
            if (includeSpringAtmosphere)
            {
                // 実 asset と同じ形: Season 直下の NecessaryAlways で、streaming でない。
                springAtmosphere = Track(SceneTestHelper.CreateSceneResource(
                    "Spring_AtmosphereVFX",
                    loadType: LoadType.NecessaryAlways,
                    parent: spring));
                SceneTestHelper.AddChild(spring, springAtmosphere);
            }

            var springOrigin = Track(SceneTestHelper.CreateSceneResource(
                "Spring_Cell_0_4",
                parent: spring,
                streamByDistance: true,
                volume: originVolume));
            SceneTestHelper.AddChild(spring, springOrigin);
            SceneResource? springEnvironment = null;
            if (includeOriginEnvironment)
            {
                springEnvironment = Track(SceneTestHelper.CreateSceneResource(
                    "Spring_Environment_0_4",
                    parent: springOrigin));
                SceneTestHelper.AddChild(springOrigin, springEnvironment);
            }

            SceneResource? springEvent = null;
            if (includeMajorEvent)
            {
                springEvent = Track(SceneTestHelper.CreateSceneResource(MajorEventId, parent: spring));
                SceneTestHelper.AddChild(spring, springEvent);
            }

            var summer = Track(SceneTestHelper.CreateSceneResource("Season_Summer"));
            var summerLight = Track(SceneTestHelper.CreateSceneResource(
                "Summer_Lighting",
                loadType: LoadType.NecessaryAlways,
                parent: summer));
            SceneTestHelper.AddChild(summer, summerLight);
            var summerOrigin = Track(SceneTestHelper.CreateSceneResource(
                "Summer_Cell_0_4",
                parent: summer,
                streamByDistance: true,
                volume: originVolume));
            SceneTestHelper.AddChild(summer, summerOrigin);

            var resources = new Dictionary<string, SceneResource>(StringComparer.Ordinal)
            {
                [spring.Identity] = spring,
                [springLight.Identity] = springLight,
                [springOrigin.Identity] = springOrigin,
                [summer.Identity] = summer,
                [summerLight.Identity] = summerLight,
                [summerOrigin.Identity] = summerOrigin,
            };
            if (springEnvironment != null)
            {
                resources[springEnvironment.Identity] = springEnvironment;
            }

            if (springAtmosphere != null)
            {
                resources[springAtmosphere.Identity] = springAtmosphere;
            }

            if (springEvent != null)
            {
                resources[springEvent.Identity] = springEvent;
            }

            var query = new FakeQuery();
            var controller = new FakeBranchController(query, resources);
            var volumes = new FakeVolumeQuery();
            volumes.Volumes[springOrigin.Identity] = springOrigin.Volume;
            volumes.Volumes[summerOrigin.Identity] = summerOrigin.Volume;
            var terminals = new FakeTerminalEvents();
            ISceneStreamingBackend backend;
            QueryBackedStreamingBackend? queryBackend = null;
            DriverHolder? driverHolder = null;
            Func<ISceneStreamingBackend, StreamingCandidateSet, SessionWorldStreamingDriver>? driverFactory = null;
            if (includeOriginEnvironment)
            {
                queryBackend = new QueryBackedStreamingBackend(query, controller);
                backend = queryBackend;
                var holder = new DriverHolder();
                driverHolder = holder;
                driverFactory = (issuedBackend, candidates) =>
                {
                    var driver = new SessionWorldStreamingDriver(
                        issuedBackend,
                        candidates,
                        () => null,
                        NullLogger.Instance);
                    holder.Driver = driver;
                    return driver;
                };
            }
            else
            {
                backend = new FakeStreamingBackend();
            }

            var remover = new FakeBranchRemover();
            var season = new SessionSeasonController(
                controller,
                query,
                volumes,
                new TrackedTestBackend(backend, queryBackend != null ? query : null, terminals),
                terminals,
                CellCompanionSet.Full,
                () => null,
                logger ?? NullLogger.Instance,
                FakeReadyAdder(controller, query),
                remover.Create(controller, query, terminals),
                streamingDriverFactory: driverFactory);
            _seasons.Add(season);

            return new Fixture(season, query, controller, terminals, remover, driverHolder, queryBackend);
        }

        /// <summary>
        /// 偽の Director には新しい入口が無いので、Add の後に同じ個体の Stable を待つ旧い流れを test の側で持つ
        /// （本番は <see cref="SessionSeasonController.ReadyAdder"/> の IScenes.Add で、polling を書かない）。
        /// </summary>
        private static Func<string, CancellationToken, UniTask<ISceneInstance>> FakeReadyAdder(ISceneController controller, ISceneQuery query)
            => async (identity, ct) =>
            {
                await controller.AddScene(identity, afterOnLoadedTask: null, ct: ct);
                var captured = query.GetLoadedScene(identity)
                    ?? throw new InvalidOperationException($"AddScene('{identity}') 完了後に個体を捕捉できません。");
                await UniTask.WaitUntil(
                    () => ReferenceEquals(query.GetLoadedScene(identity), captured) && query.IsSceneStable(identity),
                    cancellationToken: ct);
                return new FakeSeasonInstance(captured);
            };

        /// <summary>偽の adder が返す個体。service は捕捉した SceneBase だけ。</summary>
        private sealed class FakeSeasonInstance : ISceneInstance
        {
            private readonly SceneBase _scene;

            internal FakeSeasonInstance(SceneBase scene) => _scene = scene;

            public string Identity => _scene.SceneResource.Identity;

            public ISceneInstance? Parent => null;

            public long Sequence => 1;

            public bool HasReachedReady => true;

            public bool IsClosing => false;

            public bool IsAvailable => true;

            public bool IsServicePublished => true;

            public UniTask<bool> WhenReady => UniTask.FromResult(true);

            public UniTask<SceneEnd> WhenEnded => UniTask.Never<SceneEnd>(CancellationToken.None);

            public UniTask<SceneLifetimeEnd> Ended => UniTask.Never<SceneLifetimeEnd>(CancellationToken.None);

            public bool TryGetService<T>(out T service) where T : class
            {
                if (_scene is T typed)
                {
                    service = typed;
                    return true;
                }

                service = null!;
                return false;
            }

            public UniTask<T> WaitService<T>(CancellationToken ct = default) where T : class
                => TryGetService<T>(out var service) ? UniTask.FromResult(service) : UniTask.FromException<T>(new InvalidOperationException("fake"));
        }

        /// <summary>
        /// 偽の remover。呼ばれた個体を記録し、偽の controller から季節の木を外し、外した個体の Removed を出す（実 Director の Remove が
        /// 部分木を閉じた後に戻るのと同じく、台帳の終端は remover の完了より前）。Hold の間は Release まで戻らない。
        /// </summary>
        private sealed class FakeBranchRemover
        {
            private UniTaskCompletionSource? _gate;

            internal List<ISceneInstance> Calls { get; } = new();

            internal bool Hold { get; set; }

            internal void Release()
            {
                Hold = false;
                _gate?.TrySetResult();
                _gate = null;
            }

            internal Func<ISceneInstance, CancellationToken, UniTask<SceneEnd>> Create(
                FakeBranchController controller,
                FakeQuery query,
                FakeTerminalEvents terminals)
                => async (instance, ct) =>
                {
                    Calls.Add(instance);
                    var before = new List<string>(query.Loaded);
                    await controller.UnloadScene(instance.Identity);
                    foreach (var identity in before)
                    {
                        if (!query.Loaded.Contains(identity))
                        {
                            terminals.Emit(identity, SceneTerminalKind.Removed);
                        }
                    }

                    if (Hold)
                    {
                        _gate ??= new UniTaskCompletionSource();
                        await _gate.Task.AttachExternalCancellation(ct);
                    }

                    return new SceneEnd(SceneEndReason.Removed, true, null);
                };
        }

        private SceneResource Track(SceneResource resource)
        {
            _assets.Add(resource);
            return resource;
        }

        private sealed class Fixture
        {
            internal Fixture(
                SessionSeasonController season,
                FakeQuery query,
                FakeBranchController controller,
                FakeTerminalEvents terminals,
                FakeBranchRemover remover,
                DriverHolder? streamingDriver = null,
                QueryBackedStreamingBackend? streamingBackend = null)
            {
                Season = season;
                Query = query;
                Controller = controller;
                Terminals = terminals;
                Remover = remover;
                StreamingDriverHolder = streamingDriver;
                StreamingBackend = streamingBackend;
            }

            internal SessionSeasonController Season { get; }
            internal FakeQuery Query { get; }
            internal FakeBranchController Controller { get; }
            internal FakeTerminalEvents Terminals { get; }
            internal FakeBranchRemover Remover { get; }
            internal DriverHolder? StreamingDriverHolder { get; }
            internal SessionWorldStreamingDriver? StreamingDriver => StreamingDriverHolder?.Driver;
            internal QueryBackedStreamingBackend? StreamingBackend { get; }
        }

        private sealed class DriverHolder
        {
            internal SessionWorldStreamingDriver? Driver;
        }

        /// <summary>
        /// 既存の単体テスト用 backend を追跡付きの契約へ包むテスト用の供給元。
        /// Add の対象は要求の復帰時、Remove の対象は発行時に FakeQuery の個体を捕捉し、FakeTerminalEvents の終端で寿命を閉じる。
        /// 個体を持たない backend（FakeStreamingBackend）では対象は null。実個体と終端の対応は実 backend の統合テストが確かめる。
        /// </summary>
        private sealed class TrackedTestBackend : ITrackedSceneStreamingBackend
        {
            private readonly ISceneStreamingBackend _inner;
            private readonly FakeQuery? _query;
            private readonly Dictionary<SceneBase, FakeLifetime> _lifetimes = new();
            private readonly CancellationTokenSource _closed = new();

            internal TrackedTestBackend(ISceneStreamingBackend inner, FakeQuery? query, FakeTerminalEvents terminals)
            {
                _inner = inner;
                _query = query;
                terminals.Subscribe(OnTerminal);
            }

            public CancellationToken Closed => _closed.Token;

            public SceneOperation BeginAdd(string cellId, int priority)
            {
                var target = new UniTaskCompletionSource<ISceneLifetime?>();
                return new SceneOperation(cellId, RunAsync(_inner.RequestAdd(cellId, priority), cellId, target, null), target.Task);
            }

            public SceneOperation BeginRemove(string cellId)
            {
                var target = new UniTaskCompletionSource<ISceneLifetime?>();
                var captured = Capture(cellId);
                return new SceneOperation(cellId, RunAsync(_inner.RequestRemove(cellId), cellId, target, captured), target.Task);
            }

            public UniTask RequestAdd(string cellId, int priority) => _inner.RequestAdd(cellId, priority);

            public UniTask RequestRemove(string cellId) => _inner.RequestRemove(cellId);

            public bool IsLoaded(string cellId) => _inner.IsLoaded(cellId);

            private async UniTask RunAsync(UniTask request, string cellId, UniTaskCompletionSource<ISceneLifetime?> target, ISceneLifetime? fixedTarget)
            {
                try
                {
                    await request;
                }
                finally
                {
                    target.TrySetResult(fixedTarget ?? Capture(cellId));
                }
            }

            private ISceneLifetime? Capture(string cellId)
            {
                var scene = _query?.GetLoadedScene(cellId);
                if (scene == null)
                {
                    return null;
                }

                if (!_lifetimes.TryGetValue(scene, out var lifetime))
                {
                    lifetime = new FakeLifetime(cellId);
                    _lifetimes[scene] = lifetime;
                }

                return lifetime;
            }

            private void OnTerminal(SceneTerminalEvent terminal)
            {
                foreach (var pair in _lifetimes)
                {
                    if (pair.Value.Identity == terminal.Identity)
                    {
                        pair.Value.End(terminal.Kind == SceneTerminalKind.Removed ? SceneLifetimeEnd.Removed : SceneLifetimeEnd.CancelCleanedUp);
                    }
                }
            }
        }

        private sealed class FakeLifetime : ISceneLifetime
        {
            private readonly UniTaskCompletionSource<SceneLifetimeEnd> _ended = new();

            internal FakeLifetime(string identity) => Identity = identity;

            internal string Identity { get; }

            public UniTask<SceneLifetimeEnd> Ended => _ended.Task;

            internal void End(SceneLifetimeEnd reason) => _ended.TrySetResult(reason);
        }

        private sealed class QueryBackedStreamingBackend : ISceneStreamingBackend
        {
            private readonly FakeQuery _query;
            private readonly FakeBranchController _controller;

            internal QueryBackedStreamingBackend(FakeQuery query, FakeBranchController controller)
            {
                _query = query;
                _controller = controller;
            }

            internal List<string> Removed { get; } = new();

            public async UniTask RequestAdd(string cellId, int priority)
            {
                await _controller.AddScene(
                    cellId,
                    afterOnLoadedTask: null,
                    CancellationToken.None);
            }

            public async UniTask RequestRemove(string cellId)
            {
                Removed.Add(cellId);
                await _controller.UnloadScene(cellId);
            }

            public bool IsLoaded(string cellId) => _query.IsSceneStable(cellId);
        }

        private sealed class FakeQuery : ISceneQuery
        {
            internal Dictionary<string, SceneBase> Scenes { get; } = new(StringComparer.Ordinal);
            internal HashSet<string> Loaded { get; } = new(StringComparer.Ordinal);
            internal HashSet<string> Stable { get; } = new(StringComparer.Ordinal);

            public SceneBase? GetLoadedScene(string identity)
                => Scenes.TryGetValue(identity, out var scene) ? scene : null;

            public bool IsSceneLoaded(string identity) => Loaded.Contains(identity);
            public bool IsSceneStable(string identity) => Stable.Contains(identity);
        }

        private sealed class FakeVolumeQuery : ISceneVolumeQuery
        {
            internal Dictionary<string, Bounds> Volumes { get; } = new(StringComparer.Ordinal);

            public bool TryGetSceneVolume(string identity, out Bounds volume)
                => Volumes.TryGetValue(identity, out volume);
        }

        private sealed class FakeBranchController : ISceneController
        {
            private readonly FakeQuery _query;
            private readonly Dictionary<string, SceneResource> _resources;
            private readonly Queue<UniTaskCompletionSource> _held = new();

            internal FakeBranchController(FakeQuery query, Dictionary<string, SceneResource> resources)
            {
                _query = query;
                _resources = resources;
            }

            internal bool HoldStableUntilReleased { get; set; }
            internal bool UnloadReturnsImmediately { get; set; }
            internal string? FailIdentity { get; set; }
            // 個体を Add の最初の await の後に辞書へ入れる（await より前に捕捉できない発行の再現）。
            internal bool DeferQueryRegistration { get; set; }
            internal string? FailAfterHoldIdentity { get; set; }
            internal List<string> Added { get; } = new();
            internal List<string> Unloaded { get; } = new();

            internal void ReleaseHeldAdds()
            {
                if (_held.Count == 0)
                {
                    return;
                }

                _held.Dequeue().TrySetResult();
            }

            public async UniTask AddScene(
                string sceneIdentify,
                Func<UniTask>? afterOnLoadedTask,
                CancellationToken ct,
                SceneContext? context = null,
                IProgress<SceneLoadProgress>? progress = null,
                LoadingDisplayType loadingDisplay = LoadingDisplayType.None,
                IReadOnlyDictionary<string, string>? telemetryTags = null,
                int priority = 100,
                TelemetryLevel telemetryLevel = TelemetryLevel.Summary)
            {
                Added.Add(sceneIdentify);
                if (string.Equals(FailIdentity, sceneIdentify, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException($"add failed: {sceneIdentify}");
                }

                if (!_resources.TryGetValue(sceneIdentify, out var resource))
                {
                    throw new InvalidOperationException($"unknown {sceneIdentify}");
                }

                var scene = resource.StreamByDistance
                    ? (SceneBase)new CellScene(resource, _query, this)
                    : new TestSceneBase(resource, _query, this);
                var deferRegistration = DeferQueryRegistration;
                if (!deferRegistration)
                {
                    _query.Scenes[sceneIdentify] = scene;
                }

                _query.Loaded.Add(sceneIdentify);

                foreach (var child in resource.Children)
                {
                    if (child.LoadType != LoadType.NecessaryAlways)
                    {
                        continue;
                    }

                    var childScene = new TestSceneBase(child, _query, this);
                    _query.Scenes[child.Identity] = childScene;
                    _query.Loaded.Add(child.Identity);
                    if (!HoldStableUntilReleased)
                    {
                        _query.Stable.Add(child.Identity);
                    }
                }

                if (HoldStableUntilReleased)
                {
                    var gate = new UniTaskCompletionSource();
                    _held.Enqueue(gate);
                    using (ct.Register(() => gate.TrySetCanceled(ct)))
                    {
                        await gate.Task;
                    }

                    if (string.Equals(FailAfterHoldIdentity, sceneIdentify, StringComparison.Ordinal))
                    {
                        _query.Loaded.Remove(sceneIdentify);
                        throw new InvalidOperationException($"add failed after hold: {sceneIdentify}");
                    }

                    if (deferRegistration)
                    {
                        _query.Scenes[sceneIdentify] = scene;
                    }

                    return;
                }

                _query.Stable.Add(sceneIdentify);
            }

            public UniTask UnloadScene(
                string sceneIdentify,
                LoadingDisplayType loadingDisplay = LoadingDisplayType.None,
                IReadOnlyDictionary<string, string>? telemetryTags = null,
                TelemetryLevel telemetryLevel = TelemetryLevel.Summary)
            {
                Unloaded.Add(sceneIdentify);
                // 親 Unload は子孫も query から外す（IsSceneLoaded false）。終端イベントは出さない。
                RemoveLoadedTree(sceneIdentify);
                return UniTask.CompletedTask;
            }

            private void RemoveLoadedTree(string identity)
            {
                if (_resources.TryGetValue(identity, out var resource))
                {
                    var children = resource.Children;
                    for (var i = 0; i < children.Count; i++)
                    {
                        var child = children[i];
                        if (child != null)
                        {
                            RemoveLoadedTree(child.Identity);
                        }
                    }
                }

                _query.Loaded.Remove(identity);
                _query.Stable.Remove(identity);
                _query.Scenes.Remove(identity);
            }

            public UniTask SwitchScene(
                string? fromSceneIdentify,
                string toSceneIdentify,
                CancellationToken ct,
                SceneContext? context = null,
                LoadingDisplayType loadingDisplay = LoadingDisplayType.BlackScreen,
                IReadOnlyDictionary<string, string>? telemetryTags = null)
                => UniTask.CompletedTask;

            public UniTask GoBack(
                CancellationToken ct,
                SceneContext? context = null,
                LoadingDisplayType loadingDisplay = LoadingDisplayType.BlackScreen,
                IReadOnlyDictionary<string, string>? telemetryTags = null)
                => UniTask.CompletedTask;

            public void ClearHistory()
            {
            }
        }
    }
}
