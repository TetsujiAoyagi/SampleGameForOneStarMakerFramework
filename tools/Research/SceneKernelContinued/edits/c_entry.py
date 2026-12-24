f = File('OneStarMaker/Tests/Scene/SceneDirectorTelemetryTests.cs')
f.m('DeferredUnloadAndRepeat_AreSeparateRequests', lambda b: b
    .a('var add =', 'var ended = Continued.Clean(director.GetCurrentInstance("TestScene")!.WhenEnded, "TestScene").Preserve();')
    .s('r.Payload.Stage == "Deferred"', '0', what='Unload の span: Deferred')
    .a('await add;', 'await ended;', 'Continued.Seen("G2", "個体の終わりで片付いている");')
    .s('"AlreadyDeferred"', '1', what='Unload の span: AlreadyDeferred'))

f.m('StableMarkerBindsExactInstanceBeforeReady', lambda b: b
    .r('var stable = sink.Records.Single(r => r.Payload.StreamingStats.DirectorObservationId.HasValue);',
       '''var stable = string.Join(",", sink.Records.Where(r => r.Payload.StreamingStats.DirectorObservationId.HasValue).Select(r =>
                    r.Name + "/" + r.Payload.Stage + "/" + (r.Payload.InstanceSequence == request.Instance.Sequence)
                    + "/" + (r.Payload.StreamingStats.DirectorObservationId == director.DirectorObservationId)
                    + "/" + r.Payload.StreamingStats.ObservationMicroseconds.HasValue));
                Continued.Replaced("telemetry: Stable の印", stable, TelemetryStartType.ScenePhase + "/Initializing/True/True/True", "");''')
    .r('                Assert.That(stable.Name, Is.EqualTo(TelemetryStartType.ScenePhase));\n', '')
    .r('                Assert.That(stable.Payload.Stage, Is.EqualTo("Initializing"));\n', '')
    .r('                Assert.That(stable.Payload.InstanceSequence, Is.EqualTo(request.Instance.Sequence));\n', '')
    .r('                Assert.That(stable.Payload.StreamingStats.DirectorObservationId, Is.EqualTo(director.DirectorObservationId));\n', '')
    .r('                Assert.That(stable.Payload.StreamingStats.ObservationMicroseconds, Is.Not.Null);\n', '')
    .s('Assert.That(sink.Records.Count(', '0', what='telemetry: Stable の印の数')
    .r('await scenes.Remove(request.Instance!);', 'await Continued.Clean(scenes.Remove(request.Instance!), identity);')
    .r('var parentRemoval = scenes.Remove(parent);', 'var parentRemoval = Continued.Clean(scenes.Remove(parent), "Parent", identity);')
    .r('parentRemoval.AsUniTask()', 'parentRemoval')
    .a("Parent removal must finish while the child's ViewIn is held.", 'Continued.Seen("G2", "子と親の Remove の決着で、対象と部分木が片付いている");')
    .a('Is.EqualTo(SceneEndReason.ParentRemoved)', 'Continued.Seen("G1", "Ready の要求と、親の撤去で Ready に達しない要求が決着");')
    .r('Assert.That(phases.Select(row => row.Payload.Stage), Does.Contain("PreUnloading"));',
       'Continued.Replaced("telemetry: PreUnloading の span", phases.Any(row => row.Payload.Stage == "PreUnloading"), true, false);')
    .r('var initializing = phases.Single(row => row.Payload.Stage == "Initializing");',
       '''var initializing = string.Join(",", phases.Where(row => row.Payload.Stage == "Initializing").Select(row =>
                    row.Payload.StreamingStats.DirectorObservationId.HasValue + "/" + row.Payload.StreamingStats.ObservationMicroseconds.HasValue));
                Continued.Replaced("telemetry: Initializing の span に印が無い", initializing, "False/False", "");''')
    .r('                Assert.That(initializing.Payload.StreamingStats.DirectorObservationId, Is.Null);\n', '')
    .r('                Assert.That(initializing.Payload.StreamingStats.ObservationMicroseconds, Is.Null);\n', ''))

# Δ1: 自分の OnStabled の中の切り替えは、OnStabled の戻り（Ready）を待たずに P を外す。N・M は hook の中で捕まえておく。
def held(b, label, issue):
    b.b(issue, 'n = Director.GetCurrentInstance("N");', 'm = Director.GetCurrentInstance("M");')
    b.b('Factory.OnCreated = created =>', 'ISceneInstance? n = null;', 'ISceneInstance? m = null;', 'var threw = false;')
    b.b('throw new InvalidOperationException("AC25: P OnStabled fault");', 'threw = true;')
    b.r('            var n = Director.GetCurrentInstance("N")!;\n            var m = Director.GetCurrentInstance("M")!;\n',
        '            var ended = UniTask.WhenAll(Continued.Clean(p.WhenEnded, "P", "N", "M"), Continued.Clean(n!.WhenEnded, "N"), Continued.Clean(m!.WhenEnded, "M")).Preserve();\n')
    b.s(label + ': the Add of Y has not started', 'false', control='true', actual=b.text.split('Assert.That(')[1].split(', Is.Null')[0] + ' == null')
    b.a(label + ': did not settle', 'await ended;', 'Continued.Premise("P の OnStabled が投げた", threw);',
        'Continued.Seen("G2", "P・N・M の終わりで片付いている");',
        'Continued.Replaced("P の要求", Continued.Kind(await CaptureAsync(request.AsUniTask())), "InvalidOperationException", "NotReady:Removed");',
        'Continued.Seen("G1", "P の要求と、切り替えと、旧い枝の撤去が決着");')
    return b

f = File('OneStarMaker/Tests/Scene/SceneDirectorTransitionTests.cs')
f.m('SwitchScene_FromOwnOnStabled_ThenHookThrows_Returns', lambda b: held(b, 'AC25b', 'legacySwitch = Director.SwitchScene('))

f = File('OneStarMaker/Tests/Scene/SceneTransitionsTests.cs')
f.m('Switch_FromOwnOnStabled_ThenHookThrows_ResultIsTerminal', lambda b: held(b, 'AC25a', 'transition = Transitions.Switch(Scenes.Find("P"), "Y");')
    .s('AC25a: accepted', 'SceneTransitionStatus.Completed'))

# N1: Ready を公開した後の出口は、次の frame を待たずに始まる。In は、要求が戻った時にはもう終わっている。
f.m('TransitionChain_ResultShape_ExitsAfterReady', lambda b: b
    .r('var inScene = Scenes.Find("In")!;', 'Continued.Replaced("In が、要求の戻りの時点でまだ在る", Scenes.Find("In") != null, true, false);\n            var inScene = result.Parent!;')
    .a('var exitResult = await Within(exit!.Result);', 'Continued.AssertClean("G2: 切り替えの完了の時点", "Result", "In");')
    .a('Assert.That(inScene.WhenEnded.Status', 'Continued.Seen("G2", "切り替えの完了の時点で、Result・In が終わり、片付いている");',
       'Assert.That(await CaptureAsync(request.AsUniTask()), Is.Null, "Result の要求は Ready");', 'Continued.Seen("G1", "Result の要求が Ready、切り替えが Completed で決着");'))

f = File('OneStarMaker/Tests/Scene/SceneLegacyCompatTests.cs')
f.m('PendingInstance_AfterTaskAndHideRunAfterRemovalStarts', lambda b: b
    .a('instance = Director.GetCurrentInstance("Solo");', 'var ended = Continued.Clean(instance!.WhenEnded, "Solo").Preserve();')
    .s('the Unload is deferred', 'false')
    .a('await Within(legacy);', 'Continued.Seen("G1", "旧い Add が戻る");')
    .s('afterOnLoadedTask runs after the removal started', 'null')
    .end('await ended;', 'Continued.Seen("G2", "個体の終わりで片付いている");'))

# Δ7: Cell は、World が Active になるまで始まらない。需要の無くなった World は、Ready を待たずに外れる（Δ1）。
f.m('UnloadDuringAncestorLoad_CancelsInWindow', lambda b: b
    .r('() => StateIs("World", SceneState.Loading) && Director.ContainsScene("Cell")',
       'Continued.Or(() => StateIs("World", SceneState.Loading) && Director.ContainsScene("Cell"),\n                    () => StateIs("World", SceneState.Loading) && Continued.NotStarted(((IScenes)Director).Find("Cell")))')
    .a('var world = Director.GetCurrentInstance("World");', 'Continued.Premise("Cell が、World のロード中に始まっている", Director.ContainsScene("Cell"), true, false);',
       'var worldEnded = Continued.Clean(world!.WhenEnded, "World", "Cell").Preserve();', 'var cellEnded = Continued.Clean(((IScenes)Director).Find("Cell")!.WhenEnded, "Cell").Preserve();')
    .a('D2b: the legacy Add returns normally', 'Continued.Seen("G1", "旧い Add が戻る");')
    .s('Assert.That(CountEvents("CancelCleanedUp:Cell")', '0')
    .r('Within(world!.WhenEnded)', 'Within(worldEnded)')
    .a('D2b: the ancestor without demand is removed after Ready', 'await Within(cellEnded);', 'Continued.Seen("G2 G4", "Cell と World の終わりで hook の対と実体が片付いている");')
    .s('worldEnd.ReachedReady', 'false'))

f = File('OneStarMaker/Tests/Scene/ScenesDebugCommandTests.cs')
f.cls = 'ScenesDebugCommandHandlerTests'
f.m('Handler_PendingUnloadAfterPointOfNoReturn_IsMarkedOnlyOnThatRow', lambda b: b
    .b('await director.UnloadScene("TestScene");', 'var ended = Continued.Clean(director.GetCurrentInstance("TestScene")!.WhenEnded, "TestScene").Preserve();')
    .s('前提: PoNR の後の UnloadScene は待ちに入る', 'false')
    .s('Assert.That(rows.Where(r => r.pendingUnload)', '""', what='pendingUnload の行', control='"TestScene"', actual='string.Join(",", rows.Where(r => r.pendingUnload).Select(r => r.id))')
    .a('await addTask;', 'await ended;', 'Continued.Seen("G2", "個体の終わりで片付いている");'))

f = File('OneStarMaker/Tests/Scene/SceneOperationBoundaryTests.cs')
f.m('OnDemandChild_JoinsEndsAndReenters', lambda b: b
    .b('var deferred =', 'var ended = Continued.Clean(director.GetCurrentInstance("Detail")!.WhenEnded, "Detail").Preserve();')
    .s('AC6: deferred"', 'false')
    .a('await follower.Request;', 'Continued.Seen("G1", "先発と後発の Add が戻る");', 'await Within(ended);')
    .s('AC6: reason read after the fact', 'SceneLifetimeEnd.CancelCleanedUp')
    .s('AC6: reason read again', 'SceneLifetimeEnd.CancelCleanedUp')
    .a('AC6 next stable', 'Continued.AssertNoOverlap();', 'Continued.Seen("G6", "次の個体が、前の個体の返却の後に始まり、Stable になる");')
    .r('await operations.BeginUnload("Detail").Request;', 'await Continued.Clean(operations.BeginUnload("Detail").Request, "Detail");\n            Continued.Seen("G2", "1 つ目は個体の終わり、2 つ目は Unload の戻りの時点で片付いている");'))

# N9: 状態を書いてから通知するので、通知の中の閉鎖では、書いた状態（PreLoading）が残る。
f.m('DisposeDuringHooks_BlocksFurtherTransitions', lambda b: b
    .a('AC7: no PreLoaded notification', 'Continued.Seen("G10", "PreLoad の途中の閉鎖: 要求が決着し、遅れた戻りが何も変えない");')
    .a('AC7 no PreUnloaded', 'Continued.Seen("G10", "PreUnload の途中の閉鎖: 要求が決着し、遅れた戻りが何も変えない");')
    .s('AC7: no transition after disposal', 'SceneState.PreLoading')
    .a('AC7: dictionary cleared', 'Assert.That(notified.DisposeCount, Is.EqualTo(1), "G10: 閉鎖で SceneBase を 1 回破棄する");', 'Continued.Seen("G10", "通知の中の閉鎖: 要求が決着し、hook を始めず、scope を残さない");')
    .a('AC7: other subscribers notified', 'Continued.Seen("G10", "Closed の購読者が投げても閉鎖が終わる");'))
