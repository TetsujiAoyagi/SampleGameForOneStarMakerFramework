f = File('OneStarMaker/Tests/Rendering/Vfx/VfxSystemSceneDirectorTests.cs')
# N3: PreLoad で取り消した個体は、実体の unload を呼ばない。
f.m('CancelDuringPreLoad_DestroysAtLoadCanceled', lambda b: b
    .s('_destroyCountAtUnitySceneUnload["TestScene"]', '-1', what='unload に入った時の VFX の破棄の数（-1 は unload なし）',
       actual='_destroyCountAtUnitySceneUnload.TryGetValue("TestScene", out var atUnload) ? atUnload : -1')
    .end('Continued.AssertClean("TestScene", "TestScene");', 'Continued.Seen("G9", "Scene の終わりの通知より先に、所有する VFX が破棄されている");'))

STAGES = 'private static async UniTask StagesAsync'
f = File('OneStarMaker/Tests/Streaming/SceneStreamingBackendTests.cs')
f.raw('''
        /// <summary>S7: 新しい入口の撤去の span は、対照だけが書く（候補の配線は写さない）。</summary>
        private static UniTask StagesAsync(FakeTelemetrySink sink, string cell, string scene, params (string Stage, TelemetryLevel Level)[] expected)
        {
            string written = string.Join(",", expected.Select(e => e.Stage + ":" + e.Level));
            return Continued.Pick(scene + ": 撤去の span", written, "") == ""
                ? AssertStagesAsync(sink, cell, scene)
                : AssertStagesAsync(sink, cell, scene, expected);
        }
''')
f.m('RequestAdd_AfterParentClosing_IsRejectedAndObserved', lambda b: b
    .s('Assert.That(loads, Is.Not.Empty)', 'false', what='telemetry: セルの SceneLoad の span が在る', control='true', actual='loads.Length > 0')
    .r('Within(bound.RequestRemove("Cell_0_0"))', 'Within(Continued.Clean(bound.RequestRemove("Cell_0_0"), "Cell_0_0"))')
    .a('Is.EqualTo(SceneRejectReason.ParentLeaving).Or', 'Continued.Seen("G1 G8", "閉じる途中の親の下への Add が、理由つきの拒否で決着");')
    .r('await Within(removal.AsUniTask().AsUniTask());', 'await Within(Continued.Clean(removal, World).AsUniTask());')
    .a('no cell under the closing parent', 'Continued.Seen("G8", "閉じる途中の親の下に、セルを作らない");'))
f.m('RequestRemove_WritesVerboseUnloadSpan', lambda b: b
    .all('await AssertStagesAsync(', 'await StagesAsync(', 5)
    .r('Within(backend.RequestRemove("Cell_0_0"))', 'Within(Continued.Clean(backend.RequestRemove("Cell_0_0"), "Cell_0_0"))')
    .r('var removeB = backend.RequestRemove("Cell_1_0").Preserve();', 'var removeB = Continued.Clean(backend.RequestRemove("Cell_1_0"), "Cell_1_0").Preserve();')
    .r('var removeC = backend.RequestRemove("Cell_2_0").Preserve();', 'var removeC = Continued.Clean(backend.RequestRemove("Cell_2_0"), "Cell_2_0").Preserve();')
    .r('var plainC = scenes.Remove(scenes.Find("Cell_2_0")!);', 'var plainC = Continued.Clean(scenes.Remove(scenes.Find("Cell_2_0")!), "Cell_2_0").Preserve();')
    .r('Within(plainC.AsUniTask().AsUniTask())', 'Within(plainC.AsUniTask())')
    .a('await WaitAsync(() => !director.ContainsScene("Cell_0_1"));', 'Continued.AssertClean("(d)", "Cell_0_1");')
    .r('var plainF = scenes.Remove(scenes.Find("Cell_1_1")!);', 'var plainF = Continued.Clean(scenes.Remove(scenes.Find("Cell_1_1")!), "Cell_1_1").Preserve();')
    .r('var joinF = backend.RequestRemove("Cell_1_1").Preserve();', 'var joinF = Continued.Clean(backend.RequestRemove("Cell_1_1"), "Cell_1_1").Preserve();')
    .r('Within(plainF.AsUniTask().AsUniTask())', 'Within(plainF.AsUniTask())')
    .r('Within(joinF)', 'Within(joinF);\n                Continued.Seen("G2", "5 つのセルの撤去の決着の時点で片付いている")'))

f = File('OneStarMaker/Tests/Streaming/StreamingIntegrationTests.cs')
f.m('PendingUnload_CellStabilizes_ThenAutoUnloads', lambda b: b
    .s('保留アンロードへ登録されるべき', 'false')
    .b('loadGate.TrySetResult();', 'var ended = Continued.Clean(director.GetCurrentInstance(targetCell)!.WhenEnded, targetCell).Preserve();')
    .end('Continued.Replaced("対象のセルの終わり", (await ended).ReachedReady, true, false);', 'Continued.Seen("G2", "対象のセルの終わりの時点で片付いている");'))
f.m('Backend_RequestAdd_PropagatesPriorityAndVerboseTelemetry', lambda b: b
    .r('Assert.IsNotNull(loadRecord, "SceneLoad スパンのテレメトリレコードが出力されるべき");', 'Continued.Replaced("telemetry: SceneLoad の span が在る", loadRecord != null, true, false);')
    .b('await WaitForConvergenceAsync(controller, backend, candidates, settings, farFocus);',
       'var nearEnded = Continued.Clean(director.GetCurrentInstance(cellNear)!.WhenEnded, cellNear).Preserve();',
       'var farEnded = Continued.Clean(director.GetCurrentInstance(cellFar)!.WhenEnded, cellFar).Preserve();')
    .a('Assert.IsFalse(director.ContainsScene(cellFar));', 'await nearEnded;', 'await farEnded;', 'Continued.Seen("G2", "2 つのセルの終わりの時点で片付いている");')
    .r('Assert.IsNotNull(unloadRecord, "SceneUnload スパンのテレメトリレコードが出力されるべき");', 'Continued.Replaced("telemetry: SceneUnload の span", unloadRecord == null ? "none" : unloadRecord.Value.Level.ToString(), "Verbose", "none");')
    .r('                Assert.AreEqual(TelemetryLevel.Verbose, unloadRecord!.Value.Level);\n', ''))

W = 'DistanceWorld.'
f = File('SampleGame/Tests/Streaming/DistanceSeasonIntegrationTests.cs')
f.raw('''
        /// <summary>個体の終わりの通知の位置（Removed か CancelCleanedUp。無ければ -1）。</summary>
        private static int EndIndexOf(DistanceWorld world, string identity)
            => Math.Max(IndexOf(world, "Removed:" + identity), IndexOf(world, "CancelCleanedUp:" + identity));

        private static int CountEnds(DistanceWorld world, string identity)
            => world.CountEvents("Removed:" + identity) + world.CountEvents("CancelCleanedUp:" + identity);
''')
f.m('DeferredRemove_SwitchesWithoutReentry', lambda b: b
    .r('() => world.Director.HasPendingUnload(cell) && world.Backend.RemoveCount == 1);', '''Continued.Or(
                        () => world.Director.HasPendingUnload(cell) && world.Backend.RemoveCount == 1,
                        () => world.Backend.RemoveCount == 1 && world.Find(cell) is { IsClosing: true }));
                Continued.Replaced("AC1: 保留の Unload", world.Director.HasPendingUnload(cell), true, false);
                var ended = Continued.Clean(world.Find(cell)!.WhenEnded, cell).Preserve();''')
    .r('Assert.That(IndexOf(world, "Removed:" + cell), Is.LessThan(', '''await ended;
                Continued.Seen("G2", "セルの終わりの時点で片付いている");
                Continued.Replaced("AC1: Removed の数", world.CountEvents("Removed:" + cell), 1, 0);
                Assert.That(CountEnds(world, cell), Is.EqualTo(1), world.Describe("AC1: the cell ends once"));
                Assert.That(EndIndexOf(world, cell), Is.LessThan(''')
    .a('AC1: re-entered old cell', 'Continued.AssertNoOverlap();', 'Continued.Seen("G2 G6", "旧い枝の残りが 0 の後に Summer が 1 回始まり、旧いセルを作り直さない");'))
f.m('RepeatedVisits_KeepOnlyLiveTargets', lambda b: b
    .b('for (var visit = 0; visit < 100; visit++)', 'var pendingSeen = 0;')
    .b('world.Director.SceneLoadGates[cell] = gate;', 'var removes = world.Backend.RemoveCount;')
    .r('() => world.Director.HasPendingUnload(cell));', '''Continued.Or(
                        () => world.Director.HasPendingUnload(cell),
                        () => world.Backend.RemoveCount == removes + 1 && world.Find(cell) is { IsClosing: true }));
                    pendingSeen += world.Director.HasPendingUnload(cell) ? 1 : 0;''')
    .b('var held = new UniTaskCompletionSource();', 'Continued.Replaced("AC5: 保留の Unload の回数", pendingSeen, 50, 0);', 'Continued.AssertClean("100 回の訪問の後", cell);',
       'Continued.AssertNoOverlap();', 'Continued.Seen("G1 G2", "100 回の Add と Remove が全部決着し、セルが片付いている");')
    .s('AC5 held: director keeps the in-flight Add', 'false', control='true', actual='world.Director.InFlightOperationCount > 0')
    .end('Continued.AssertClean("最後", cell);', 'Continued.Seen("G1 G2", "止めたロードの間の Remove と、再入の後の Remove も決着し、片付いている");'))
f.m('ParentExit_WaitsForLoadingCell', lambda b: b
    .b('gate.TrySetResult();\n                await world.WaitAsync("AC4 switched"', 'var seasonEnded = Continued.Clean(world.Find(DistanceWorld.SpringSeason)!.WhenEnded, DistanceWorld.SpringSeason, DistanceWorld.SpringLighting, DistanceWorld.SpringOrigin, cell).Preserve();')
    .s('AC4: cell removed once', '0')
    .a('AC4: cell removed once', 'Assert.That(CountEnds(world, cell), Is.EqualTo(1), world.Describe("AC4: the cell ends once"));',
       'Assert.That(EndIndexOf(world, cell), Is.GreaterThanOrEqualTo(0));', 'Assert.That(EndIndexOf(world, DistanceWorld.SpringLighting), Is.GreaterThanOrEqualTo(0));')
    .r('Assert.That(IndexOf(world, "Removed:" + cell), Is.LessThan(seasonRemoved)', 'Assert.That(EndIndexOf(world, cell), Is.LessThan(seasonRemoved)')
    .a('AC4: Summer once', 'await seasonEnded;', 'Continued.Seen("G2 G5", "セルと Lighting が季節より先に終わり、季節の終わりの時点で枝が片付いている");'))

f = File('SampleGame/Tests/Streaming/DistanceBranchClosureTests.cs')
# N8: 子の片付けは、兄弟と一緒に段を進む。子の終わりの待ちを、兄弟の unload を開けた後へ移す（S5）。
f.m('ReclaimFromEventAsync', lambda b: b
    .r('                await world.WaitAsync(scene + " child reclaimed", () => !world.Director.ContainsScene(cell) && world.Backend.AddReturned(cell) == 1);\n', '')
    .r('                          && world.CreatedCount(DistanceWorld.SummerSeason) == 0\n                          && !world.Director.ContainsScene(cell));',
       '                          && world.CreatedCount(DistanceWorld.SummerSeason) == 0);\n                sibling.TrySetResult();\n                await world.WaitAsync(scene + " child reclaimed", () => !world.Director.ContainsScene(cell) && world.Backend.AddReturned(cell) == 1);')
    .s('the cancel cleanup calls the unload once', '0')
    .a('the canceled Add ends as not ready', 'Continued.Seen("G1", scene + ": セルの Add が、Ready に達しない理由で決着");')
    .r('\n                sibling.TrySetResult();\n                await world.WaitAsync(scene + " switched"', '\n                await world.WaitAsync(scene + " switched"')
    .a('await switching!.Value;', 'var cellEnd = world.Events.ToList().IndexOf("CancelCleanedUp:" + cell);',
       'var seasonEnd = world.Events.ToList().IndexOf("Removed:" + DistanceWorld.SpringSeason);',
       'Assert.That(cellEnd, Is.GreaterThanOrEqualTo(0), world.Describe(scene + ": セルの終わりの記録"));',
       'Assert.That(cellEnd, Is.LessThan(seasonEnd), world.Describe(scene + ": G5: セルの終わりが季節より先"));',
       'Continued.AssertClean(scene, DistanceWorld.SpringSeason, DistanceWorld.SpringLighting, DistanceWorld.SpringOrigin, cell);',
       'Continued.Seen("G2 G5", scene + ": セルが 1 回だけ、季節より先に終わり、旧い枝が片付いている");'))
f.usings.append('System.Linq')
f.m('CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild', lambda b: b.all('await ReclaimFromEventAsync(', 'await ReclaimFromEventAsync_Continued(', 2))
f.m('CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel', lambda b: b.r('await ReclaimFromEventAsync(', 'await ReclaimFromEventAsync_Continued('))
f.m('CloseAtPreLoaded_StabledCancel_ReclaimsChild', lambda b: b.r('await ReclaimFromEventAsync(', 'await ReclaimFromEventAsync_Continued('))

f = File('SampleGame/Tests/Streaming/MajorEventDriverTests.cs')
def major(b):
    return (b.a('var instance = f.Scenes.Find(EventId)!;', 'var ended = Continued.Clean(instance.WhenEnded, EventId).Preserve();')
            .r('await WaitAsync(() => instance.HasReachedReady);', 'await WaitAsync(Continued.Or(() => instance.HasReachedReady, () => SceneLedger.UnloadStartedCount(EventId) == 1));\n                Continued.Replaced("Event が Ready に達した", instance.HasReachedReady, true, false);')
            .a('await WaitAsync(() => f.Driver.State == MajorEventDriverState.Idle);', 'await Within(ended);', 'Continued.AssertClean("Idle", EventId);'))
f.m('CompletionDuringLoading_EndsAndUnloadsOnce', lambda b: major(b)
    .a('Has.Count.EqualTo(1)', 'Continued.Seen("G2 G4", "Event の終わりの時点で、hook の対と実体が 1 回ずつ片付いている");'))
f.m('TerminalDuringLoading_ReturnsToIdleOnlyAfterAddEnds', lambda b: major(b)
    .r('f.Scenes.Remove(instance);', 'var removal = Continued.Clean(f.Scenes.Remove(instance), EventId).Preserve();')
    .a('Continued.AssertClean("Idle", EventId);', 'await Within(removal);')
    .a('Assert.That(f.Scenes.AddChildCount', 'Continued.AssertNoOverlap();', 'Continued.Seen("G2 G6", "Event が片付いた後に、次の要求が受理される");'))

f = File('SampleGame/Tests/Rendering/Vfx/SeasonMajorEventPlayTests.cs')
f.m('SessionUnloadDuringEventLoad_EventEndsAfterPending_AndRequestsAreRejected', lambda b: b
    .b('var unload = scenes.Director.UnloadScene(', 'var eventInstance = ((IScenes)scenes.Director).Find(EventIdentity)!;')
    .a('前提: 要求の前に Event が終端した', 'Assert.That(Continued.IsEnded(eventInstance), Is.False, "前提: 要求の前に Event が終わった");')
    .s('Assert.That(scenes.Director.GetLoadedScene(SeasonIdentity) != null', 'false')
    .r('''Assert.That(
                        scenes.EventStateAtSeasonUnload,
                        Is.Not.EqualTo(SceneState.Loading).And.Not.EqualTo(SceneState.Loaded).And.Not.EqualTo(SceneState.WaitLoadChildScene),
                        "Event のロード中に Season の unload が始まった（drain の前）");''', '''Continued.Replaced("Event のロード中に Season の unload が始まった（drain の前）",
                        scenes.EventStateAtSeasonUnload is SceneState.Loading or SceneState.Loaded or SceneState.WaitLoadChildScene, false, true);''')
    .a('Session の unload の開始の後の要求は Add しない', 'Continued.Seen("G8", "閉じる途中の Session の下の要求は拒む");')
    .r('                await unload;\n', '                await unload;\n                Assert.That(Continued.IsEnded(eventInstance), Is.True, "Session の unload が、Event の終わりの前に戻った");\n')
    .s('Session の unload が Event の終端の前に戻った', '0')
    .a('Event の所有者が残る', 'Continued.Seen("G2", "Session の unload の戻りの時点で Event が終わり、実体・VFX・所有者が残らない");'))
