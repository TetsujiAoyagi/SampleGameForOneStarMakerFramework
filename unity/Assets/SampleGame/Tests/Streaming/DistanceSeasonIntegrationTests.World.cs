#nullable enable

using System;
using System.Collections.Generic;
using System.Reflection;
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

namespace OneStarMaker.Tests.Streaming
{
    public sealed partial class DistanceSeasonIntegrationTests
    {
        /// <summary>
        /// 季節・源流・非源流の距離セルを持つ木と、実 Director・実 backend・実 controller の組立。
        /// DistanceBranchClosureTests・SessionSeasonControllerTests と共有する。
        /// </summary>
        /// <remarks>
        /// controller には、実 Director の <see cref="IScenes"/> をそのまま転送する観測の口（<see cref="ObservedScenes"/>）を渡す。
        /// 観測の口は契約を写さず、季節の Remove の回数と、その Remove が戻った直後の枝の状態だけを記録する。
        /// </remarks>
        internal sealed class DistanceWorld
        {
            internal const string SpringSeason = "Season_Spring";
            internal const string SpringLighting = "Spring_Lighting";
            internal const string SpringAtmosphere = "Spring_AtmosphereVFX";
            internal const string SpringOrigin = "Spring_Cell_0_4";
            internal const string SpringCell = "Spring_Cell_1_4";
            // 近点から 250 の 2 つ目の非源流セル（1 回の Tick で 2 つの Add を出す木）。
            internal const string SpringSecondCell = "Spring_Cell_1_5";
            internal const string SummerSeason = "Season_Summer";
            internal const string SummerLighting = "Summer_Lighting";
            internal const string SummerOrigin = "Summer_Cell_0_4";
            internal const string SpringEnvironment = "Spring_Environment_0_4";
            internal const string SpringCellEnvironment = "Spring_Environment_1_4";
            internal const string SpringEvent = "Spring_Event_MultiCellProof";
            internal const string SpringOtherEvent = "Spring_Event_Other";

            /// <summary>失敗とみなすフレーム上限（§5 の 120 フレーム）。</summary>
            internal const int FrameLimit = 120;

            // 源流を原点とした XZ。対象と近点は X=+250、遠点は X=-350。
            // 源流まで 350（保持圏 550 内）、対象まで 600（保持圏外）なので、源流を保ったまま対象だけを出し入れできる。
            private static readonly Vector3 OriginCenter = new(125f, 48f, 1125f);
            private static readonly Vector3 CellSize = new(250f, 96f, 250f);
            internal static readonly Vector3 NearPoint = OriginCenter + new Vector3(250f, 0f, 0f);
            internal static readonly Vector3 FarPoint = OriginCenter + new Vector3(-350f, 0f, 0f);
            // 源流だけを候補にする木で、源流を保持圏外（550 超）へ出す点。
            internal static readonly Vector3 OriginFarPoint = OriginCenter + new Vector3(-600f, 0f, 0f);
            internal static readonly Vector3 OriginNearPoint = OriginCenter;

            private static readonly FieldInfo ContextField =
                typeof(SceneBase).GetField("_context", BindingFlags.Instance | BindingFlags.NonPublic)!;

            private readonly List<string> _events = new();
            private readonly Dictionary<string, int> _created = new(StringComparer.Ordinal);
            private readonly Dictionary<string, int> _unloads = new(StringComparer.Ordinal);
            private readonly Dictionary<string, SceneBase> _latestCreated = new(StringComparer.Ordinal);
            private readonly List<ISceneInstance> _instances = new();
            private SessionWorldStreamingDriver? _driver;

            private DistanceWorld(TestableSceneDirector director, FakeSceneFactory factory)
            {
                Director = director;
                Factory = factory;
                Scenes = new ObservedScenes(director, this);
            }

            internal TestableSceneDirector Director { get; }
            internal FakeSceneFactory Factory { get; }
            internal ObservedScenes Scenes { get; }
            internal SessionSeasonController Season { get; private set; } = null!;
            internal BackendLog Backend { get; } = new();
            internal IReadOnlyList<string> Events => _events;

            /// <summary>controller が枝ごとに距離の driver へ渡した backend（作られた順）。</summary>
            internal List<ISceneStreamingBackend> BranchBackends { get; } = new();

            /// <summary>controller が枝ごとに作った companion の driver（作られた順）。</summary>
            internal List<SessionCellCompanionLoadDriver> CompanionDrivers { get; } = new();

            private static readonly string[] AllIdentities = { SpringSeason, SpringLighting, SpringOrigin, SpringCell, SummerSeason, SummerLighting, SummerOrigin };

            internal SessionWorldStreamingDriver Driver
                => _driver ?? throw new InvalidOperationException("streaming driver is not created yet");

            /// <param name="cellScenes">距離のセルを <see cref="CellScene"/> で作る（companion の driver がセルの子を読む木）。</param>
            internal static DistanceWorld Build(
                DistanceSeasonTestHost host,
                bool includeSpringCell = true,
                bool includeCompanionAndEvent = false,
                bool includeSpringAtmosphere = false,
                bool cellScenes = false,
                bool includeSecondCell = false,
                CellCompanionSet? companionSet = null,
                Microsoft.Extensions.Logging.ILogger? logger = null)
            {
                var spring = host.TrackResource(SceneTestHelper.CreateSceneResource(SpringSeason));
                var springLight = host.TrackResource(SceneTestHelper.CreateSceneResource(SpringLighting, LoadType.NecessaryAlways, spring));
                SceneTestHelper.AddChild(spring, springLight);
                var springOrigin = host.TrackResource(SceneTestHelper.CreateSceneResource(
                    SpringOrigin, parent: spring, streamByDistance: true, volume: new Bounds(OriginCenter, CellSize)));
                SceneTestHelper.AddChild(spring, springOrigin);
                SceneResource? springCell = null;
                if (includeSpringCell)
                {
                    springCell = host.TrackResource(SceneTestHelper.CreateSceneResource(
                        SpringCell, parent: spring, streamByDistance: true, volume: new Bounds(NearPoint, CellSize)));
                    SceneTestHelper.AddChild(spring, springCell);
                }

                var summer = host.TrackResource(SceneTestHelper.CreateSceneResource(SummerSeason));
                var summerLight = host.TrackResource(SceneTestHelper.CreateSceneResource(SummerLighting, LoadType.NecessaryAlways, summer));
                SceneTestHelper.AddChild(summer, summerLight);
                var summerOrigin = host.TrackResource(SceneTestHelper.CreateSceneResource(
                    SummerOrigin, parent: summer, streamByDistance: true, volume: new Bounds(OriginCenter, CellSize)));
                SceneTestHelper.AddChild(summer, summerOrigin);

                var resources = new List<SceneResource> { spring, springLight, springOrigin, summer, summerLight, summerOrigin };
                if (includeSpringAtmosphere)
                {
                    var atmosphere = host.TrackResource(SceneTestHelper.CreateSceneResource(SpringAtmosphere, LoadType.NecessaryAlways, spring));
                    SceneTestHelper.AddChild(spring, atmosphere);
                    resources.Add(atmosphere);
                }

                if (includeCompanionAndEvent)
                {
                    // 源流の Environment companion と、季節の直下の major Event（OnDemand）。
                    var environment = host.TrackResource(SceneTestHelper.CreateSceneResource(SpringEnvironment, parent: springOrigin));
                    SceneTestHelper.AddChild(springOrigin, environment);
                    var springEvent = host.TrackResource(SceneTestHelper.CreateSceneResource(SpringEvent, parent: spring));
                    SceneTestHelper.AddChild(spring, springEvent);
                    var otherEvent = host.TrackResource(SceneTestHelper.CreateSceneResource(SpringOtherEvent, parent: spring));
                    SceneTestHelper.AddChild(spring, otherEvent);
                    resources.Add(environment);
                    resources.Add(springEvent);
                    resources.Add(otherEvent);
                    if (springCell != null)
                    {
                        var cellEnvironment = host.TrackResource(SceneTestHelper.CreateSceneResource(SpringCellEnvironment, parent: springCell));
                        SceneTestHelper.AddChild(springCell, cellEnvironment);
                        resources.Add(cellEnvironment);
                    }
                }

                if (springCell != null)
                {
                    resources.Add(springCell);
                }

                if (includeSecondCell)
                {
                    var second = host.TrackResource(SceneTestHelper.CreateSceneResource(
                        SpringSecondCell, parent: spring, streamByDistance: true, volume: new Bounds(NearPoint + new Vector3(0f, 0f, 250f), CellSize)));
                    SceneTestHelper.AddChild(spring, second);
                    resources.Add(second);
                }

                var map = host.TrackResource(SceneTestHelper.CreateSceneResourceMap(resources.ToArray()));
                DistanceWorld? world = null;
                var factory = new WorldSceneFactory(host.SceneFactory, cellScenes, created => world!.OnSceneCreated(created));
                var director = host.CreateDirector(map, factory);
                world = new DistanceWorld(director, host.SceneFactory);
                var set = companionSet ?? CellCompanionSet.Full;
                world.Season = new SessionSeasonController(
                    world.Scenes,
                    sessionParent: null,
                    director,
                    set,
                    () => null,
                    logger ?? NullLogger.Instance,
                    streamingDriverFactory: (issued, candidates) =>
                    {
                        // focus は null のまま。ループは Focus 待ちで止まり、Tick はテストが直接進める。
                        world!.BranchBackends.Add(issued);
                        var driver = new SessionWorldStreamingDriver(new RecordingBackend(issued, world.Backend), candidates, () => null, NullLogger.Instance);
                        world._driver = driver;
                        return driver;
                    },
                    companionDriverFactory: (scenes, season, residents) =>
                    {
                        var companion = new SessionCellCompanionLoadDriver(scenes, season, residents, set, logger ?? NullLogger.Instance);
                        world!.CompanionDrivers.Add(companion);
                        return companion;
                    });
                world.Backend.Owner = world;
                host.Register(world);
                director.OnSceneEvent.Subscribe(sceneEvent => world.OnSceneEvent(sceneEvent));
                director.UnitySceneUnloadAction = id =>
                {
                    world._unloads.TryGetValue(id, out var unloads);
                    world._unloads[id] = unloads + 1;
                    if (world.UnloadFaults.TryGetValue(id, out var fault))
                    {
                        return UniTask.FromException(fault);
                    }

                    return world.UnloadGates.TryGetValue(id, out var unloadGate) ? unloadGate.Task : UniTask.CompletedTask;
                };
                return world;
            }

            /// <summary>Summer の季節が最初に生成される直前の Spring の枝の残り。</summary>
            internal Remnants? BeforeSummer { get; private set; }

            /// <summary>controller が季節の個体へ Remove を出した回数。</summary>
            internal int RemoveCalls { get; private set; }

            /// <summary>最初の季節の Remove が正常に戻った直後の、その季節の枝の残り。</summary>
            internal Remnants? AtRemoveReturn { get; private set; }

            /// <summary>名前ごとの Unity の unload の失敗（解放の失敗の差し込み）。</summary>
            internal Dictionary<string, Exception> UnloadFaults { get; } = new(StringComparer.Ordinal);

            /// <summary>
            /// その季節の枝（季節と、季節の名前を接頭辞に持つ子孫）の残り。名前の最新の世代が残る数と、通知で見た個体のうち終わっていない数。
            /// </summary>
            internal Remnants SnapshotBranch(string season, string? excludeIdentity = null)
            {
                var names = new HashSet<string>(StringComparer.Ordinal);
                var liveInstances = 0;
                foreach (var instance in _instances)
                {
                    if (!InBranch(instance.Identity, season) || instance.Identity == excludeIdentity)
                    {
                        continue;
                    }

                    names.Add(instance.Identity);
                    if (instance.WhenEnded.Status == UniTaskStatus.Pending)
                    {
                        liveInstances++;
                    }
                }

                var liveNames = 0;
                foreach (var name in names)
                {
                    if (((IScenes)Director).Find(name) != null)
                    {
                        liveNames++;
                    }
                }

                return new Remnants(liveNames, liveInstances);
            }

            private static bool InBranch(string identity, string season)
                => identity == "Season_" + season || identity.StartsWith(season + "_", StringComparison.Ordinal);

            /// <summary>Factory の生成直後に呼ぶ追加のフック（AC9 の切替開始点など）。TestSceneBase で作った Scene だけ。</summary>
            internal Action<TestSceneBase>? OnCreated { get; set; }

            internal int CreatedCount(string identity) => _created.TryGetValue(identity, out var count) ? count : 0;

            /// <summary>その名前で最後に作られた Scene。</summary>
            internal SceneBase LatestCreated(string identity) => _latestCreated[identity];

            /// <summary>Unity Scene の実撤去（PerformUnitySceneUnload）の回数。</summary>
            internal int UnloadCount(string identity) => _unloads.TryGetValue(identity, out var count) ? count : 0;

            /// <summary>名前ごとの実撤去のゲート。登録した名前の Unity Scene 撤去だけを止める。</summary>
            internal Dictionary<string, UniTaskCompletionSource> UnloadGates { get; } = new(StringComparer.Ordinal);

            /// <summary>Scene の通知を受けた直後に呼ぶ追加のフック（通知からの同期再入の場面）。</summary>
            internal Action<SceneEvent>? OnEvent { get; set; }

            /// <summary>その名前の最新の世代（<see cref="IScenes.Find"/>）。</summary>
            internal ISceneInstance? Find(string identity) => ((IScenes)Director).Find(identity);

            /// <summary>その Scene の要求の context にある major Event の完了の通知先（無ければ null）。</summary>
            internal static MajorEventCompletion? CompletionOf(SceneBase scene)
                => (ContextField.GetValue(scene) as SceneContext)?.Get<MajorEventCompletion>();

            internal int CountEvents(string entry)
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
                foreach (var id in AllIdentities)
                {
                    states.Add(id + "=" + (Director.ContainsScene(id) ? Director.GetSceneState(id).ToString() : "-"));
                }

                var lastEvent = _events.Count > 0 ? _events[_events.Count - 1] : "(none)";
                return scene
                       + " | states: " + string.Join(", ", states)
                       + " | lastEvent: " + lastEvent
                       + " | spring remnants: " + SnapshotBranch("Spring")
                       + " | director stages/removals: " + Director.OpenStageCount + "/" + Director.OpenRemovalCount
                       + " | summerCreated: " + CreatedCount(SummerSeason)
                       + " | adds: " + Backend.AddCount + " removes: " + Backend.RemoveCount
                       + " | season removes: " + RemoveCalls;
            }

            private void OnSceneCreated(SceneBase created)
            {
                var id = created.SceneResource.Identity;
                if (id == SummerSeason && BeforeSummer == null)
                {
                    // Summer の Add 自身は Spring の枝に入らない。旧枝の残りだけを見る。
                    BeforeSummer = SnapshotBranch("Spring");
                }

                _created.TryGetValue(id, out var count);
                _created[id] = count + 1;
                _latestCreated[id] = created;
                if (created is TestSceneBase testScene)
                {
                    OnCreated?.Invoke(testScene);
                }
            }

            private void OnSceneEvent(SceneEvent sceneEvent)
            {
                if (sceneEvent.Instance != null && !_instances.Contains(sceneEvent.Instance))
                {
                    _instances.Add(sceneEvent.Instance);
                }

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
                    case SceneEventType.StateChanged when sceneEvent.State is SceneState.PreLoading or SceneState.PreLoaded or SceneState.PreUnloading:
                        _events.Add(sceneEvent.State + ":" + sceneEvent.SceneIdentify);
                        break;
                }

                OnEvent?.Invoke(sceneEvent);
            }

            internal void OnSeasonRemove(ISceneInstance season, SceneRemoval removal)
            {
                RemoveCalls++;
                Record("SeasonRemove:" + season.Identity);
                ObserveSeasonRemoveAsync(season, removal).Forget();
            }

            private async UniTaskVoid ObserveSeasonRemoveAsync(ISceneInstance season, SceneRemoval removal)
            {
                // controller の await より先に継続を登録しているので、戻った直後（controller が次へ進む前）の状態を記録する。
                try
                {
                    await removal;
                }
                catch (Exception)
                {
                    return;
                }

                AtRemoveReturn ??= SnapshotBranch(season.Identity.Substring("Season_".Length));
            }

            internal void Dispose()
            {
                Season.Dispose();
            }
        }

        /// <summary>季節の枝の残り（名前の最新の世代が残る数・通知で見た個体のうち終わっていない数）。</summary>
        internal sealed class Remnants
        {
            internal Remnants(int liveNames, int liveInstances)
            {
                LiveNames = liveNames;
                LiveInstances = liveInstances;
            }

            internal int LiveNames { get; }
            internal int LiveInstances { get; }

            public override string ToString() => "names=" + LiveNames + " instances=" + LiveInstances;
        }

        /// <summary>
        /// 実 Director の <see cref="IScenes"/> をそのまま転送し、季節の個体の Remove と Add の発行だけを記録する観測の口。
        /// 受理・拒否・個体は実 Director の物で、契約は写さない。
        /// </summary>
        internal sealed class ObservedScenes : IScenes
        {
            private readonly IScenes _inner;
            private readonly DistanceWorld _world;

            internal ObservedScenes(IScenes inner, DistanceWorld world)
            {
                _inner = inner;
                _world = world;
            }

            /// <summary>Add / AddChild が出された名前（発行の順）。</summary>
            internal List<string> AddIssued { get; } = new();

            /// <summary>Add / AddChild の直前に呼ぶ追加のフック。</summary>
            internal Action<string>? BeforeAdd { get; set; }

            public SceneRequest Add(string identity, CancellationToken ct = default, SceneAddOptions? options = null)
            {
                AddIssued.Add(identity);
                BeforeAdd?.Invoke(identity);
                return _inner.Add(identity, ct, options);
            }

            public SceneRequest AddChild(ISceneInstance parent, string identity, CancellationToken ct = default, SceneAddOptions? options = null)
            {
                AddIssued.Add(identity);
                BeforeAdd?.Invoke(identity);
                return _inner.AddChild(parent, identity, ct, options);
            }

            public SceneRemoval Remove(ISceneInstance scene, CancellationToken ct = default, SceneRemoveOptions? options = null)
            {
                var removal = _inner.Remove(scene, ct, options);
                if (scene.Identity.StartsWith("Season_", StringComparison.Ordinal))
                {
                    _world.OnSeasonRemove(scene, removal);
                }

                return removal;
            }

            public SceneRemoval Remove(string identity, CancellationToken ct = default, SceneRemoveOptions? options = null)
                => _inner.Remove(identity, ct, options);

            public UniTask<bool> RetryRelease(ISceneInstance scene, CancellationToken ct = default)
                => _inner.RetryRelease(scene, ct);

            public ISceneInstance? Find(string identity) => _inner.Find(identity);

            public CancellationToken Closed => _inner.Closed;

            public Observable<SceneEvent> Events => _inner.Events;

            internal int CountAdds(string identity)
            {
                var count = 0;
                foreach (var issued in AddIssued)
                {
                    if (issued == identity)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>全部の枝の距離の backend の記録（発行と復帰の時点と回数）。</summary>
        internal sealed class BackendLog
        {
            private readonly Dictionary<string, int> _addReturned = new(StringComparer.Ordinal);
            private readonly Dictionary<string, int> _removeReturned = new(StringComparer.Ordinal);
            private readonly Dictionary<string, Exception> _addFailures = new(StringComparer.Ordinal);

            internal DistanceWorld? Owner { get; set; }
            internal int AddCount { get; private set; }
            internal int RemoveCount { get; private set; }

            /// <summary>発行の直前に呼ぶ追加のフック（同期で切替を始める場面など）。</summary>
            internal Action<string>? BeforeAdd { get; set; }

            internal int AddReturned(string id) => _addReturned.TryGetValue(id, out var count) ? count : 0;

            /// <summary>その名前の Add が最後に失敗した例外。成功・未復帰なら null。</summary>
            internal Exception? AddFailure(string id) => _addFailures.TryGetValue(id, out var failure) ? failure : null;

            internal int RemoveReturned(string id) => _removeReturned.TryGetValue(id, out var count) ? count : 0;

            internal void OnAddIssued(string cellId)
            {
                AddCount++;
                Owner?.Record("AddIssued:" + cellId);
                BeforeAdd?.Invoke(cellId);
            }

            internal void OnRemoveIssued(string cellId)
            {
                RemoveCount++;
                Owner?.Record("RemoveIssued:" + cellId);
            }

            internal void OnAddReturned(string cellId, Exception? failure)
            {
                if (failure != null)
                {
                    _addFailures[cellId] = failure;
                }
                else
                {
                    _addFailures.Remove(cellId);
                }

                _addReturned.TryGetValue(cellId, out var count);
                _addReturned[cellId] = count + 1;
                Owner?.Record("AddReturned:" + cellId);
            }

            internal void OnRemoveReturned(string cellId)
            {
                _removeReturned.TryGetValue(cellId, out var count);
                _removeReturned[cellId] = count + 1;
                Owner?.Record("RemoveReturned:" + cellId);
            }
        }

        /// <summary>
        /// 枝の backend の前に置く記録用の転送。要求の発行と復帰の時点と回数だけを数え、結果はそのまま渡す。
        /// </summary>
        internal sealed class RecordingBackend : ISceneStreamingBackend
        {
            private readonly ISceneStreamingBackend _inner;
            private readonly BackendLog _log;

            internal RecordingBackend(ISceneStreamingBackend inner, BackendLog log)
            {
                _inner = inner;
                _log = log;
            }

            public UniTask RequestAdd(string cellId, int priority)
            {
                _log.OnAddIssued(cellId);
                return ObserveAdd(_inner.RequestAdd(cellId, priority), cellId);
            }

            public UniTask RequestRemove(string cellId)
            {
                _log.OnRemoveIssued(cellId);
                return ObserveRemove(_inner.RequestRemove(cellId), cellId);
            }

            public bool IsLoaded(string cellId) => _inner.IsLoaded(cellId);

            private async UniTask ObserveAdd(UniTask request, string cellId)
            {
                try
                {
                    await request;
                }
                catch (Exception ex)
                {
                    _log.OnAddReturned(cellId, ex);
                    throw;
                }

                _log.OnAddReturned(cellId, null);
            }

            private async UniTask ObserveRemove(UniTask request, string cellId)
            {
                try
                {
                    await request;
                }
                finally
                {
                    _log.OnRemoveReturned(cellId);
                }
            }
        }

        /// <summary>
        /// 木の Scene を作る factory。距離のセルを <see cref="CellScene"/> で作る指定の時だけセルを差し替え、他は
        /// <see cref="FakeSceneFactory"/>（TestSceneBase）に任せる。どちらも生成を world へ知らせる。
        /// </summary>
        internal sealed class WorldSceneFactory : ISceneFactory
        {
            private readonly FakeSceneFactory _inner;
            private readonly bool _cellScenes;
            private readonly Action<SceneBase> _onCreated;

            internal WorldSceneFactory(FakeSceneFactory inner, bool cellScenes, Action<SceneBase> onCreated)
            {
                _inner = inner;
                _cellScenes = cellScenes;
                _onCreated = onCreated;
            }

            public SceneBase? CreateSceneClass(SceneResource sceneResource, ISceneQuery sceneQuery)
            {
                SceneBase? created = _cellScenes && sceneResource.StreamByDistance
                    ? new CellScene(sceneResource, sceneQuery)
                    : _inner.CreateSceneClass(sceneResource, sceneQuery);
                if (created != null)
                {
                    _onCreated(created);
                }

                return created;
            }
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

        internal TestableSceneDirector CreateDirector(SceneResourceMap map, ISceneFactory? factory = null)
        {
            Map = map;
            Director = new TestableSceneDirector(factory ?? Factory, UICommon, map, AssetManagement);
            return Director;
        }

        internal void Register(DistanceSeasonIntegrationTests.DistanceWorld world) => _worlds.Add(world);

        /// <summary>同じテストの中で別の木を組む前に、今の木と Director を破棄する。</summary>
        internal void DisposeCurrentDirector()
        {
            TearDownWorlds();
            Director?.Dispose();
        }
    }
}
