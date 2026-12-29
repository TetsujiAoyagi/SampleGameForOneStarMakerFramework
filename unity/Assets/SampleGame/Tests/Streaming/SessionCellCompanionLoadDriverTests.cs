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
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.Rendering.Vfx;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using R3;
using SampleGame.InGame.Streaming;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Streaming
{
    /// <summary>
    /// resident のセルの companion の選び方（profile・role の重複・構造でない子）と、セルの個体を親にした発行。
    /// 実 Director の季節の個体の下にセル（CellScene）を載せ、driver の AddChild を、実 Director へそのまま転送する記録の口で数える。
    /// </summary>
    [TestFixture]
    public sealed class SessionCellCompanionLoadDriverTests : DistanceSeasonTestHost
    {
        private const string SeasonId = "Season_Spring";
        private const string CellId = "Spring_Cell_0_0";
        private const int FrameLimit = DistanceSeasonIntegrationTests.DistanceWorld.FrameLimit;

        [UnityTest]
        public IEnumerator Reconcile_ParentNotStable_AddsNothing()
            => UniTask.ToCoroutine(async () =>
        {
            var gate = new UniTaskCompletionSource();
            try
            {
                var fixture = await CreateFixtureAsync(CellCompanionSet.Full, cellLoadGate: gate, "Spring_Environment_0_0");

                await fixture.Driver.ReconcileOnceAsync(CancellationToken.None);

                Assert.That(fixture.Scenes.Added, Is.Empty);
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        [UnityTest]
        public IEnumerator Reconcile_Planner_LoadsEventsOnlyFromChildren()
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = await CreateFixtureAsync(CellCompanionSet.Planner, null, "Spring_Environment_0_0", "Spring_Events_0_0");

            await fixture.Driver.ReconcileOnceAsync(CancellationToken.None);

            Assert.That(fixture.Scenes.Added, Is.EqualTo(new[] { "Spring_Events_0_0" }));
            Assert.That(fixture.Scenes.Parents.All(parent => ReferenceEquals(parent, fixture.Cell)), Is.True, "companion はセルの個体を親に出す");
        });

        [UnityTest]
        public IEnumerator Reconcile_EachProfile_LoadsOnlyItsIncludedRoles(
            [Values(CellCompanionSet.Full, CellCompanionSet.Planner, CellCompanionSet.Lighting, CellCompanionSet.Vfx)] CellCompanionSet set)
            => UniTask.ToCoroutine(async () =>
        {
            var expectedRoles = set switch
            {
                CellCompanionSet.Full => "Environment,Lighting,VFX,Events",
                CellCompanionSet.Planner => "Events",
                CellCompanionSet.Lighting => "Environment,Lighting",
                _ => "Environment,Lighting,VFX",
            };
            var fixture = await CreateFixtureAsync(
                set,
                null,
                "Spring_Environment_0_0",
                "Spring_Lighting_0_0",
                "Spring_VFX_0_0",
                "Spring_Events_0_0");

            await fixture.Driver.ReconcileOnceAsync(CancellationToken.None);

            var expected = expectedRoles.Split(',');
            Assert.That(fixture.Scenes.Added, Is.EquivalentTo(Array.ConvertAll(expected, role => $"Spring_{role}_0_0")));
        });

        [UnityTest]
        public IEnumerator Reconcile_DuplicateSameRole_AddsNoneForRole()
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = await CreateFixtureAsync(CellCompanionSet.Full, null, "Spring_Environment_0_0", "Qualified_Environment_west_east");

            await fixture.Driver.ReconcileOnceAsync(CancellationToken.None);

            Assert.That(fixture.Scenes.Added, Is.Empty);
        });

        [UnityTest]
        public IEnumerator Reconcile_InFlightDuplicate_OnlyOneAdd()
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = await CreateFixtureAsync(CellCompanionSet.Full, null, "Spring_Environment_0_0");
            var gate = new UniTaskCompletionSource();
            fixture.Director.SceneLoadGates["Spring_Environment_0_0"] = gate;
            try
            {
                var first = fixture.Driver.ReconcileOnceAsync(CancellationToken.None);
                await fixture.Driver.ReconcileOnceAsync(CancellationToken.None);

                Assert.That(fixture.Scenes.Added, Has.Count.EqualTo(1));
                gate.TrySetResult();
                await Within(first);
                await fixture.Driver.ReconcileOnceAsync(CancellationToken.None);
                Assert.That(fixture.Scenes.Added, Has.Count.EqualTo(1), "Ready の companion には出さない");
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        // D-3: Add の後に親のセルを名前で引き直して外す処理は無い。セルの撤去が部分木として companion を閉じる。
        [UnityTest]
        public IEnumerator Reconcile_ParentLeavesResidentsDuringAdd_UnloadsChild()
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = await CreateFixtureAsync(CellCompanionSet.Full, null, "Spring_Environment_0_0");
            var gate = new UniTaskCompletionSource();
            fixture.Director.SceneLoadGates["Spring_Environment_0_0"] = gate;
            try
            {
                var reconcile = fixture.Driver.ReconcileOnceAsync(CancellationToken.None);
                var companion = ((IScenes)fixture.Director).Find("Spring_Environment_0_0")!;
                fixture.Residents.Clear();
                var removal = ((IScenes)fixture.Director).Remove(fixture.Cell);
                gate.TrySetResult();
                await Within(removal.AsUniTask().AsUniTask());
                await Within(reconcile);

                Assert.That(companion.WhenEnded.Status, Is.Not.EqualTo(UniTaskStatus.Pending), "セルの撤去が companion を閉じる");
                Assert.That(fixture.Scenes.Removed, Is.Empty, "companion を名前で外さない");
                Assert.That(fixture.Logger.ErrorCount + fixture.Logger.WarningCount, Is.Zero, "ロードの途中でセルが外れたのは正常な終わり");
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        // companion だけがロードの途中で外れた時も、正常な終わりである。生成の失敗は Warning を 1 回出す。
        [UnityTest]
        public IEnumerator Reconcile_CompanionEndsWhileLoading_WarnsOnlyForAFailure([Values(false, true)] bool fails)
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = await CreateFixtureAsync(CellCompanionSet.Full, null, "Spring_Environment_0_0");
            var gate = new UniTaskCompletionSource();
            fixture.Director.SceneLoadGates["Spring_Environment_0_0"] = gate;
            try
            {
                var reconcile = fixture.Driver.ReconcileOnceAsync(CancellationToken.None);
                if (fails)
                {
                    LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("companion load fault"));
                    gate.TrySetException(new InvalidOperationException("companion load fault"));
                }
                else
                {
                    ((IScenes)fixture.Director).Remove("Spring_Environment_0_0");
                    gate.TrySetResult();
                }

                await Within(reconcile);
                Assert.That(fixture.Logger.WarningCount, Is.EqualTo(fails ? 1 : 0));
                Assert.That(fixture.Logger.ErrorCount, Is.Zero);
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        // AC5: 照合の間にセルが同じ名前の次の世代に入れ替わっても、引いたセルの個体を親に出し、次の世代の下には companion を作らない。
        [UnityTest]
        public IEnumerator Reconcile_ParentReloadedWithSameIdentity_UnloadsChild()
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = await CreateFixtureAsync(CellCompanionSet.Full, null, "Spring_Environment_0_0", "Spring_Events_0_0");
            var gate = new UniTaskCompletionSource();
            fixture.Director.SceneLoadGates["Spring_Environment_0_0"] = gate;
            try
            {
                var reconcile = fixture.Driver.ReconcileOnceAsync(CancellationToken.None);
                // 1 つ目の companion のロード中にセルを入れ替える（セルの撤去はロード中の companion の終わりを待つ）。
                var removal = ((IScenes)fixture.Director).Remove(fixture.Cell);
                gate.TrySetResult();
                await Within(removal.AsUniTask().AsUniTask());
                var next = await Within(((IScenes)fixture.Director).AddChild(fixture.Season, CellId).AsUniTask());
                await Within(reconcile);

                await HoldAsync(() =>
                    ((IScenes)fixture.Director).Find("Spring_Events_0_0") is not { } events || !ReferenceEquals(events.Parent, next));
                Assert.That(fixture.Scenes.Parents.All(parent => ReferenceEquals(parent, fixture.Cell)), Is.True, "引いたセルの個体だけを親にする");
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        // driver の token（Dispose で取り消される）は要求の取り下げとして渡す。取り下げた companion は Framework が回収する。
        [UnityTest]
        public IEnumerator Reconcile_CancelledAfterAdd_UnloadsChild()
            => UniTask.ToCoroutine(async () =>
        {
            var fixture = await CreateFixtureAsync(CellCompanionSet.Full, null, "Spring_Environment_0_0");
            using var cts = new CancellationTokenSource();
            // 取り下げは Ready の前に届く必要がある（Ready の後の取り下げは個体を終わらせない）。fake のロードは同期に進むので、
            // companion の Unity ロードを止めた間に取り消す。
            var gate = new UniTaskCompletionSource();
            fixture.Director.SceneLoadGates["Spring_Environment_0_0"] = gate;
            fixture.Scenes.AfterAddChild = () => cts.Cancel();
            try
            {
                var reconcile = fixture.Driver.ReconcileOnceAsync(cts.Token);
                Assert.That(fixture.Scenes.Added, Has.Count.EqualTo(1));
                gate.TrySetResult();
                await Within(reconcile);

                await WaitAsync(() => ((IScenes)fixture.Director).Find("Spring_Environment_0_0") == null);
                Assert.That(fixture.Logger.WarningCount, Is.Zero, "取り下げは警告しない");
            }
            finally
            {
                gate.TrySetResult();
            }
        });

        // 実 asset の Spring_Cell_4_2 と、その子の実 Spring_VFX_4_2 で profile ごとの選択を見る（複製して test の季節の下に置く）。
        // 合成した identity だけでは、作成した Scene の命名が role の分類から外れても気付けない。
        [UnityTest]
        public IEnumerator Reconcile_RealSpringCell42_SelectsVfxSceneOnlyForVfxProfiles(
            [Values(CellCompanionSet.Full, CellCompanionSet.Vfx, CellCompanionSet.Planner, CellCompanionSet.Lighting)] CellCompanionSet set)
            => UniTask.ToCoroutine(async () =>
        {
            var expected = set is CellCompanionSet.Full or CellCompanionSet.Vfx;
            const string cellPath = "Assets/SampleGame/InGame/InGameSession/Seasons/Spring/Cells/Spring_Cell_4_2/Spring_Cell_4_2.asset";
            var real = UnityEditor.AssetDatabase.LoadAssetAtPath<SceneResource>(cellPath);
            Assert.That(real != null, Is.True, $"実 Cell の SceneResource が無い: {cellPath}");
            var vfx = real!.Children.SingleOrDefault(child => child != null && child.Identity == "Spring_VFX_4_2");
            Assert.That(vfx != null, Is.True, "前提: 実 Spring_Cell_4_2 の子に Spring_VFX_4_2 がある");
            Assert.That(vfx!.StreamByDistance, Is.False);

            var season = TrackResource(SceneTestHelper.CreateSceneResource(SeasonId));
            var cell = Clone(real, season);
            var resources = new List<SceneResource> { season, cell };
            foreach (var child in real.Children)
            {
                if (child != null)
                {
                    resources.Add(Clone(child, cell));
                }
            }

            var fixture = await StartAsync(set, resources, cell.Identity, null);

            await fixture.Driver.ReconcileOnceAsync(CancellationToken.None);

            Assert.That(fixture.Scenes.Added.Contains("Spring_VFX_4_2"), Is.EqualTo(expected),
                $"profile {set} の選択: {string.Join(",", fixture.Scenes.Added)}");
        });

        private async UniTask<Fixture> CreateFixtureAsync(CellCompanionSet set, UniTaskCompletionSource? cellLoadGate, params string[] childIdentities)
        {
            var season = TrackResource(SceneTestHelper.CreateSceneResource(SeasonId));
            var cell = TrackResource(SceneTestHelper.CreateSceneResource(
                CellId, parent: season, streamByDistance: true, volume: new Bounds(Vector3.zero, new Vector3(250f, 96f, 250f))));
            SceneTestHelper.AddChild(season, cell);
            var resources = new List<SceneResource> { season, cell };
            foreach (var identity in childIdentities)
            {
                var child = TrackResource(SceneTestHelper.CreateSceneResource(identity, parent: cell));
                SceneTestHelper.AddChild(cell, child);
                resources.Add(child);
            }

            return await StartAsync(set, resources, CellId, cellLoadGate);
        }

        private async UniTask<Fixture> StartAsync(CellCompanionSet set, List<SceneResource> resources, string cellId, UniTaskCompletionSource? cellLoadGate)
        {
            var map = TrackResource(SceneTestHelper.CreateSceneResourceMap(resources.ToArray()));
            var director = CreateDirector(map, new DistanceSeasonIntegrationTests.WorldSceneFactory(SceneFactory, cellScenes: true, _ => { }));
            var season = await Within(((IScenes)director).Add(SeasonId).AsUniTask());
            ISceneInstance cell;
            if (cellLoadGate != null)
            {
                director.SceneLoadGates[cellId] = cellLoadGate;
                cell = ((IScenes)director).AddChild(season, cellId).Instance!;
            }
            else
            {
                cell = await Within(((IScenes)director).AddChild(season, cellId).AsUniTask());
            }

            var scenes = new RecordingScenes(director);
            var residents = new List<string> { cellId };
            var logger = new FakeVfxLogger();
            var driver = new SessionCellCompanionLoadDriver(scenes, season, () => residents, set, logger);
            return new Fixture(director, scenes, season, cell, residents, driver, logger);
        }

        private SceneResource Clone(SceneResource original, SceneResource parent)
        {
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var clone = TrackResource(UnityEngine.Object.Instantiate(original));
            clone.name = original.name;
            typeof(SceneResource).GetField("_children", instance)!.SetValue(clone, new List<SceneResource>());
            typeof(SceneResource).GetField("_parent", instance)!.SetValue(clone, null);
            SceneTestHelper.AddChild(parent, clone);
            return clone;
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
            internal Fixture(TestableSceneDirector director, RecordingScenes scenes, ISceneInstance season, ISceneInstance cell, List<string> residents, SessionCellCompanionLoadDriver driver, FakeVfxLogger logger)
            {
                Director = director;
                Scenes = scenes;
                Season = season;
                Cell = cell;
                Residents = residents;
                Driver = driver;
                Logger = logger;
            }

            internal TestableSceneDirector Director { get; }
            internal RecordingScenes Scenes { get; }
            internal ISceneInstance Season { get; }
            internal ISceneInstance Cell { get; }
            internal List<string> Residents { get; }
            internal SessionCellCompanionLoadDriver Driver { get; }
            internal FakeVfxLogger Logger { get; }
        }

        /// <summary>実 Director の <see cref="IScenes"/> へそのまま転送し、AddChild と Remove の呼び出しだけを記録する。</summary>
        private sealed class RecordingScenes : IScenes
        {
            private readonly IScenes _inner;

            internal RecordingScenes(IScenes inner)
            {
                _inner = inner;
            }

            internal List<string> Added { get; } = new();
            internal List<ISceneInstance> Parents { get; } = new();
            internal List<ISceneInstance> Removed { get; } = new();
            internal Action? AfterAddChild { get; set; }

            public SceneRequest Add(string identity, CancellationToken ct = default, SceneAddOptions? options = null)
            {
                Added.Add(identity);
                return _inner.Add(identity, ct, options);
            }

            public SceneRequest AddChild(ISceneInstance parent, string identity, CancellationToken ct = default, SceneAddOptions? options = null)
            {
                Added.Add(identity);
                Parents.Add(parent);
                var request = _inner.AddChild(parent, identity, ct, options);
                AfterAddChild?.Invoke();
                return request;
            }

            public SceneRemoval Remove(ISceneInstance scene, CancellationToken ct = default, SceneRemoveOptions? options = null)
            {
                Removed.Add(scene);
                return _inner.Remove(scene, ct, options);
            }

            public SceneRemoval Remove(string identity, CancellationToken ct = default, SceneRemoveOptions? options = null)
            {
                if (_inner.Find(identity) is { } found)
                {
                    Removed.Add(found);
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
