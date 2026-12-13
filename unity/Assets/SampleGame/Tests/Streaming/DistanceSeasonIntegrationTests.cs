#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Streaming;
using OneStarMaker.Tests.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using SampleGame.InGame.Streaming;
using SampleGame.InGame.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Streaming
{
    /// <summary>
    /// 実 SceneDirector の状態機械と Game の季節切替を、同じイベント列で照合する。
    /// Unity Scene の I/O だけを TestableSceneDirector で差し替え、辞書・状態遷移・合流・通知は本番の経路を通す。
    /// 待ちはシグナルと有限のフレーム上限で行い、時間で待たない。
    /// </summary>
    [TestFixture]
    public sealed class DistanceSeasonIntegrationTests : DistanceSeasonTestHost
    {
        /// <summary>
        /// 距離 Add の Unity ロード中に保持圏外へ出て Remove を保留させ、解放する。
        /// Remove は先に戻り、セルは Add の復帰より前に Removed で終わる。
        /// 旧セルへ再入せずに Summer の源流まで切替が進むこと。
        /// </summary>
        [UnityTest]
        public IEnumerator DeferredRemove_SwitchesWithoutReentry()
            => UniTask.ToCoroutine(async () =>
        {
            var world = DistanceWorld.Build(this);
            await world.EnsureSpringAsync();

            var cell = DistanceWorld.SpringCell;
            var gate = new UniTaskCompletionSource();
            world.Director.SceneLoadGates[cell] = gate;
            try
            {
                world.Tick(DistanceWorld.NearPoint);
                await world.WaitAsync(
                    "AC1 near",
                    () => world.Director.ContainsScene(cell)
                          && world.Director.GetSceneState(cell) == SceneState.Loading);

                world.Tick(DistanceWorld.FarPoint);
                await world.WaitAsync(
                    "AC1 deferred",
                    () => world.Director.HasPendingUnload(cell) && world.Backend.RemoveReturned(cell) == 1);
                Assert.That(world.Backend.AddReturned(cell), Is.EqualTo(0), world.Describe("AC1 deferred: Add returned early"));

                gate.TrySetResult();
                await world.WaitAsync(
                    "AC1 released",
                    () => !world.Director.ContainsScene(cell) && world.Backend.AddReturned(cell) == 1);
                Assert.That(world.RemovedBeforeAddReturned(cell), Is.True, world.Describe("AC1: Removed did not precede Add return"));

                var summerCreatedBefore = world.CreatedCount(DistanceWorld.SummerOrigin);
                var cellCreatedBefore = world.CreatedCount(cell);
                using var cts = new CancellationTokenSource();
                var switching = world.Season.RequestSeasonAsync("Summer", 0, 4, cts.Token);
                await world.WaitAsync(
                    "AC1 switch",
                    () => switching.Status != UniTaskStatus.Pending);
                await switching;

                Assert.That(world.CreatedCount(DistanceWorld.SummerOrigin), Is.EqualTo(summerCreatedBefore + 1), world.Describe("AC1: Summer origin"));
                Assert.That(world.Director.IsSceneStable(DistanceWorld.SummerOrigin), Is.True, world.Describe("AC1: Summer origin stable"));
                Assert.That(world.CreatedCount(cell), Is.EqualTo(cellCreatedBefore), world.Describe("AC1: re-entered old cell"));
                Assert.That(world.Season.Registry.HasIncomplete(), Is.False, world.Describe("AC1: old registry"));
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        /// <summary>
        /// 季節・源流・非源流の距離セルを持つ木と、実 Director・実 backend・実 controller の組立。
        /// DistanceBranchClosureTests と共有する。
        /// </summary>
        internal sealed class DistanceWorld
        {
            internal const string SpringSeason = "Season_Spring";
            internal const string SpringLighting = "Spring_Lighting";
            internal const string SpringOrigin = "Spring_Cell_0_4";
            internal const string SpringCell = "Spring_Cell_1_4";
            internal const string SummerSeason = "Season_Summer";
            internal const string SummerLighting = "Summer_Lighting";
            internal const string SummerOrigin = "Summer_Cell_0_4";

            /// <summary>失敗とみなすフレーム上限（§5 の 120 フレーム）。</summary>
            internal const int FrameLimit = 120;

            // 源流を原点とした XZ。対象と近点は X=+250、遠点は X=-350。
            // 源流まで 350（保持圏 550 内）、対象まで 600（保持圏外）なので、源流を保ったまま対象だけを出し入れできる。
            private static readonly Vector3 OriginCenter = new(125f, 48f, 1125f);
            private static readonly Vector3 CellSize = new(250f, 96f, 250f);
            internal static readonly Vector3 NearPoint = OriginCenter + new Vector3(250f, 0f, 0f);
            internal static readonly Vector3 FarPoint = OriginCenter + new Vector3(-350f, 0f, 0f);

            private readonly List<string> _events = new();
            private readonly Dictionary<string, int> _created = new(StringComparer.Ordinal);
            private SessionWorldStreamingDriver? _driver;

            private DistanceWorld(
                TestableSceneDirector director,
                FakeSceneFactory factory,
                SessionSeasonController season,
                RecordingBackend backend,
                SceneDirectorTerminalEvents terminals)
            {
                Director = director;
                Factory = factory;
                Season = season;
                Backend = backend;
                Terminals = terminals;
            }

            internal TestableSceneDirector Director { get; }
            internal FakeSceneFactory Factory { get; }
            internal SessionSeasonController Season { get; }
            internal RecordingBackend Backend { get; }
            internal SceneDirectorTerminalEvents Terminals { get; }
            internal IReadOnlyList<string> Events => _events;

            internal SessionWorldStreamingDriver Driver
                => _driver ?? throw new InvalidOperationException("streaming driver is not created yet");

            internal static DistanceWorld Build(DistanceSeasonTestHost host)
            {
                var spring = host.TrackResource(SceneTestHelper.CreateSceneResource(SpringSeason));
                var springLight = host.TrackResource(SceneTestHelper.CreateSceneResource(SpringLighting, LoadType.NecessaryAlways, spring));
                SceneTestHelper.AddChild(spring, springLight);
                var springOrigin = host.TrackResource(SceneTestHelper.CreateSceneResource(
                    SpringOrigin, parent: spring, streamByDistance: true, volume: new Bounds(OriginCenter, CellSize)));
                SceneTestHelper.AddChild(spring, springOrigin);
                var springCell = host.TrackResource(SceneTestHelper.CreateSceneResource(
                    SpringCell, parent: spring, streamByDistance: true, volume: new Bounds(NearPoint, CellSize)));
                SceneTestHelper.AddChild(spring, springCell);

                var summer = host.TrackResource(SceneTestHelper.CreateSceneResource(SummerSeason));
                var summerLight = host.TrackResource(SceneTestHelper.CreateSceneResource(SummerLighting, LoadType.NecessaryAlways, summer));
                SceneTestHelper.AddChild(summer, summerLight);
                var summerOrigin = host.TrackResource(SceneTestHelper.CreateSceneResource(
                    SummerOrigin, parent: summer, streamByDistance: true, volume: new Bounds(OriginCenter, CellSize)));
                SceneTestHelper.AddChild(summer, summerOrigin);

                var map = host.TrackResource(SceneTestHelper.CreateSceneResourceMap(
                    spring, springLight, springOrigin, springCell, summer, summerLight, summerOrigin));
                var director = host.CreateDirector(map);
                var terminals = new SceneDirectorTerminalEvents(director);
                var backend = new RecordingBackend(new SceneDirectorStreamingBackend(director));
                DistanceWorld? world = null;
                var season = new SessionSeasonController(
                    director,
                    director,
                    director,
                    backend,
                    terminals,
                    CellCompanionSet.Full,
                    () => null,
                    NullLogger.Instance,
                    streamingDriverFactory: (issued, candidates) =>
                    {
                        // focus は null のまま。ループは Focus 待ちで止まり、Tick はテストが直接進める。
                        var driver = new SessionWorldStreamingDriver(issued, candidates, () => null, NullLogger.Instance);
                        world!._driver = driver;
                        return driver;
                    });
                world = new DistanceWorld(director, host.SceneFactory, season, backend, terminals);
                backend.Owner = world;
                host.Register(world);
                director.OnSceneEvent.Subscribe(sceneEvent => world.OnSceneEvent(sceneEvent));
                host.SceneFactory.OnCreated = created =>
                {
                    var id = created.SceneResource.Identity;
                    world._created.TryGetValue(id, out var count);
                    world._created[id] = count + 1;
                    world.OnCreated?.Invoke(created);
                };
                return world;
            }

            /// <summary>Factory の生成直後に呼ぶ追加のフック（AC9 の切替開始点など）。</summary>
            internal Action<TestSceneBase>? OnCreated { get; set; }

            internal int CreatedCount(string identity) => _created.TryGetValue(identity, out var count) ? count : 0;

            internal async UniTask EnsureSpringAsync()
            {
                await Season.EnsureInitialWorldAsync(CancellationToken.None);
                Assert.That(Director.IsSceneStable(SpringOrigin), Is.True, "Spring origin must be stable after ensure");
            }

            internal void Tick(Vector3 focus) => Driver.Controller.Tick(focus);

            internal void Record(string entry) => _events.Add(entry);

            /// <summary>Removed（終端）が Add の復帰より先に記録されたか。</summary>
            internal bool RemovedBeforeAddReturned(string identity)
            {
                var removed = _events.IndexOf("Removed:" + identity);
                var added = _events.IndexOf("AddReturned:" + identity);
                return removed >= 0 && added >= 0 && removed < added;
            }

            /// <summary>
            /// 条件が成り立つまで Update を 1 フレームずつ進める。上限を越えたら場面と現在の状態を添えて失敗させる。
            /// </summary>
            internal async UniTask WaitAsync(string scene, Func<bool> condition, int frameLimit = FrameLimit)
            {
                for (var frame = 0; frame <= frameLimit; frame++)
                {
                    if (condition())
                    {
                        return;
                    }

                    await UniTask.Yield(PlayerLoopTiming.Update);
                }

                Assert.Fail(Describe(scene + ": not reached within " + frameLimit + " frames"));
            }

            /// <summary>到達点から Update を 3 フレーム進め、各回で条件が保たれることを確かめる。</summary>
            internal async UniTask HoldAsync(string scene, Func<bool> condition)
            {
                Assert.That(condition(), Is.True, Describe(scene + ": at arrival"));
                await UniTask.Yield(PlayerLoopTiming.Update);
                for (var frame = 1; frame <= 3; frame++)
                {
                    await UniTask.Yield(PlayerLoopTiming.Update);
                    Assert.That(condition(), Is.True, Describe(scene + ": frame " + frame));
                }
            }

            internal string Describe(string scene)
            {
                var states = new List<string>();
                foreach (var id in new[] { SpringSeason, SpringLighting, SpringOrigin, SpringCell, SummerSeason, SummerLighting, SummerOrigin })
                {
                    states.Add(id + "=" + (Director.ContainsScene(id) ? Director.GetSceneState(id).ToString() : "-"));
                }

                var lastEvent = _events.Count > 0 ? _events[_events.Count - 1] : "(none)";
                return scene
                       + " | states: " + string.Join(", ", states)
                       + " | lastEvent: " + lastEvent
                       + " | registryIncomplete: " + Season.Registry.HasIncomplete()
                       + " | summerCreated: " + CreatedCount(SummerSeason)
                       + " | adds: " + Backend.AddCount + " removes: " + Backend.RemoveCount;
            }

            private void OnSceneEvent(SceneEvent sceneEvent)
            {
                switch (sceneEvent.Type)
                {
                    case SceneEventType.Removed:
                        _events.Add("Removed:" + sceneEvent.SceneIdentify);
                        break;
                    case SceneEventType.CancelCleanedUp:
                        _events.Add("CancelCleanedUp:" + sceneEvent.SceneIdentify);
                        break;
                    case SceneEventType.Added:
                        _events.Add("Added:" + sceneEvent.SceneIdentify);
                        break;
                }
            }

            internal void Dispose()
            {
                Season.Dispose();
                Terminals.Dispose();
            }
        }

        /// <summary>
        /// 実 backend の前に置く記録用の転送。要求の復帰の時点と回数だけを数え、結果は変えない。
        /// </summary>
        internal sealed class RecordingBackend : ISceneStreamingBackend
        {
            private readonly ISceneStreamingBackend _inner;
            private readonly Dictionary<string, int> _addReturned = new(StringComparer.Ordinal);
            private readonly Dictionary<string, int> _removeReturned = new(StringComparer.Ordinal);

            internal RecordingBackend(ISceneStreamingBackend inner)
            {
                _inner = inner;
            }

            internal DistanceWorld? Owner { get; set; }
            internal int AddCount { get; private set; }
            internal int RemoveCount { get; private set; }

            internal int AddReturned(string id) => _addReturned.TryGetValue(id, out var count) ? count : 0;
            internal int RemoveReturned(string id) => _removeReturned.TryGetValue(id, out var count) ? count : 0;

            public async UniTask RequestAdd(string cellId, int priority)
            {
                AddCount++;
                Owner?.Record("AddIssued:" + cellId);
                try
                {
                    await _inner.RequestAdd(cellId, priority);
                }
                finally
                {
                    _addReturned.TryGetValue(cellId, out var count);
                    _addReturned[cellId] = count + 1;
                    Owner?.Record("AddReturned:" + cellId);
                }
            }

            public async UniTask RequestRemove(string cellId)
            {
                RemoveCount++;
                Owner?.Record("RemoveIssued:" + cellId);
                try
                {
                    await _inner.RequestRemove(cellId);
                }
                finally
                {
                    _removeReturned.TryGetValue(cellId, out var count);
                    _removeReturned[cellId] = count + 1;
                    Owner?.Record("RemoveReturned:" + cellId);
                }
            }

            public bool IsLoaded(string cellId) => _inner.IsLoaded(cellId);
        }
    }

    /// <summary>
    /// 距離セルの統合テストの共通基底。SceneDirectorTestBase の Factory・AssetManagement・後片付けをそのまま使い、
    /// 組み立てた DistanceWorld を Director より先に破棄する（NUnit は派生の TearDown を基底より先に呼ぶ）。
    /// </summary>
    public abstract class DistanceSeasonTestHost : SceneDirectorTestBase
    {
        private readonly List<DistanceSeasonIntegrationTests.DistanceWorld> _worlds = new();

        [TearDown]
        public void TearDownWorlds()
        {
            foreach (var world in _worlds)
            {
                world.Dispose();
            }

            _worlds.Clear();
        }

        internal FakeSceneFactory SceneFactory => Factory;

        internal T TrackResource<T>(T asset)
            where T : ScriptableObject
        {
            CreatedSOs.Add(asset);
            return asset;
        }

        internal TestableSceneDirector CreateDirector(SceneResourceMap map)
        {
            Map = map;
            Director = new TestableSceneDirector(Factory, UICommon, map, AssetManagement);
            return Director;
        }

        internal void Register(DistanceSeasonIntegrationTests.DistanceWorld world) => _worlds.Add(world);
    }
}
