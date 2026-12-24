# W2 で新しく落ちた件（Δ1）。候補の配線は、旧い入口の span だけを書き、ScenePhase と新しい入口の span・要求の記録を写さない（S7）。
# 数をまとめて比べる Spy.Check には、Continued.Pick で選んだ期待値を渡す。
f = File('OneStarMaker/Tests/Scene/SceneTelemetryOffTests.cs')
f.raw('''
        /// <summary>その stage の記録の数。Off の時は両側とも 0。</summary>
        private static void ReplacedRows(TelemetryLevel level, FakeTelemetrySink sink, TelemetryStartType name, string stage, int control, int candidate)
            => Continued.Replaced("telemetry " + level + ": " + name + "/" + stage,
                sink.Records.Count(record => record.Name == name && record.Payload.Stage == stage),
                level == TelemetryLevel.Off ? 0 : control, level == TelemetryLevel.Off ? 0 : candidate);

        /// <summary>撤去の span の終端を待つ。候補では来ないので、続けて 10 frame 待って来なければ進む。</summary>
        private static async UniTask WaitRemoveSpanAsync(Spy spy, ISceneInstance instance)
        {
            var arrived = Continued.Or(() => spy.RemoveCalls > 0, () => Continued.IsEnded(instance));
            while (!arrived())
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            Continued.Replaced("telemetry: 撤去の span の終端の数", spy.RemoveCalls, 1, 0);
        }
''')
PHASES = 'Continued.Pick("telemetry: ScenePhase", true, false)'

f.m('CheckNormalCancelAndFailure', lambda b: b.a('var director = SetupSingleScene();', 'Continued.NextCase();')
    .all('phases: true', 'phases: ' + PHASES, 3)
    .r('await director.UnloadScene(Identity);\n                Assert.That(director.ContainsScene(Identity), Is.False);',
       'await Continued.Clean(director.UnloadScene(Identity), Identity);\n                Assert.That(director.ContainsScene(Identity), Is.False);')
    .a('Assert.That(actual, Is.SameAs(failure));', 'Continued.AssertClean("失敗", Identity);', 'Continued.Seen("G1 G2", level + ": 通常・取消・失敗の Add と Unload が決着し、片付いている");'))
f.m('CheckJoined', lambda b: b.a('var director = SetupSingleScene();', 'Continued.NextCase();').r('phases: true', 'phases: ' + PHASES)
    .r('Assert.That(director.GetSceneState(Identity), Is.EqualTo(SceneState.Stable));', 'Assert.That(director.GetSceneState(Identity), Is.EqualTo(SceneState.Stable));\n                Continued.Seen("G1", level + ": 合流した Add が両方決着");'))
f.m('CheckDeferredUnload', lambda b: b.a('var director = SetupSingleScene();', 'Continued.NextCase();')
    .a('var add =', 'var ended = Continued.Clean(director.GetCurrentInstance(Identity)!.WhenEnded, Identity).Preserve();')
    .s('Assert.That(director.HasPendingUnload(Identity)', 'false')
    .r('spy.CheckRow(level, TelemetryStartType.SceneUnload, "Deferred");', 'spy.CheckRow(level, TelemetryStartType.SceneUnload, Continued.Pick("telemetry: 1 回目の Unload の stage", "Deferred", "CancelRequested"));')
    .a('await add;', 'await ended;', 'Continued.Seen("G1 G2", level + ": ロード中の Unload の後、Add が決着し、個体の終わりの時点で片付いている");'))
# Build の合図は、対照では生成の手順の終わり、候補では個体の終わりに出る（KernelWiringProjection.ApplyEnded）。Remove の前に待つと候補では来ない。
f.m('CheckImmediateRemove', lambda b: b.a('var director = SetupSingleScene();', 'Continued.NextCase();')
    .r('await ((SceneInstance)instance).Build!.Task;', '''var build = ((SceneInstance)instance).Build!.Task;
                var built = Continued.Or(() => build.Status != UniTaskStatus.Pending, () => instance.HasReachedReady);
                while (!built())
                {
                    await UniTask.Yield(PlayerLoopTiming.Update);
                }
''')
    .r('spy.Check(level, "new entry add", memory: 2, loadSpans: 1, phases: true);',
       'spy.Check(level, "new entry add", memory: Continued.Pick("telemetry: 新しい Add の memory", 2, 0), loadSpans: Continued.Pick("telemetry: 新しい Add の span", 1, 0), phases: ' + PHASES + ');')
    .r('spy.CheckRow(level, TelemetryStartType.SceneLoad, "Completed", instance.Sequence);', 'ReplacedRows(level, sink, TelemetryStartType.SceneLoad, "Completed", 1, 0);')
    .r('var removal = scenes.Remove(instance);', 'var removal = Continued.Clean(scenes.Remove(instance), Identity).Preserve();')
    .r('                // Ended は観測の終端より先に決着しうるので、終端の委譲が戻った合図の後に採る。\n                var finished = await spy.RemoveFinished;\n                var end = await removal;\n\n                Assert.That(finished, Is.SameAs(instance));\n',
       '                var end = await removal;\n                await WaitRemoveSpanAsync(spy, instance);\n')
    .r('                Assert.That(spy.RemoveCalls, Is.EqualTo(1));\n', '                Continued.Seen("G1 G2", level + ": 新しい Add と Remove が決着し、片付いている");\n')
    .r('spy.Check(level, "immediate remove", memory: 2, unloadSpans: 1, phases: true);',
       'spy.Check(level, "immediate remove", memory: Continued.Pick("telemetry: 新しい Remove の memory", 2, 0), unloadSpans: Continued.Pick("telemetry: 新しい Remove の span", 1, 0), phases: ' + PHASES + ');')
    .r('spy.CheckRow(level, TelemetryStartType.SceneUnload, "Completed", instance.Sequence);', 'ReplacedRows(level, sink, TelemetryStartType.SceneUnload, "Completed", 1, 0);'))

def deferred(b):
    return (b.a('var director = SetupSingleScene();', 'Continued.NextCase();').r('var removal = scenes.Remove(', 'var removal = Continued.Clean(scenes.Remove(')
            .r('new SceneRemoveOptions { TelemetryLevel = TelemetryLevel.Verbose });', 'new SceneRemoveOptions { TelemetryLevel = TelemetryLevel.Verbose }), Identity).Preserve();')
            .r('var finished = await spy.RemoveFinished;\n                var end = await removal;\n', 'var end = await removal;\n                await WaitRemoveSpanAsync(spy, instance);\n                Continued.Replaced("Add の結果", Continued.Kind((await Continued.Catch(add.AsUniTask())).Failure), "none", "NotReady:Removed");\n                Continued.Seen("G1 G2", "OnStabled の途中の Remove が決着し、片付いている");\n')
            .r('                Assert.That(finished, Is.SameAs(instance));\n', '')
            .r('Assert.That(end.ReachedReady, Is.True);', 'Continued.Replaced("end.ReachedReady", end.ReachedReady, true, false);')
            .r('                Assert.That(spy.RemoveCalls, Is.EqualTo(1));\n', ''))

f.m('CheckDeferredRemove', lambda b: deferred(b)
    .s('((SceneInstance)instance).RemoveTelemetryLevel', 'null')
    .r('spy.Check(level, "deferred remove accepted", unloadRequests: 1);', 'spy.Check(level, "deferred remove accepted", unloadRequests: Continued.Pick("telemetry: 新しい Remove の受理の記録", 1, 0));')
    .r('spy.CheckRow(level, TelemetryStartType.SceneUnload, "Deferred", instance.Sequence);', 'ReplacedRows(level, sink, TelemetryStartType.SceneUnload, "Deferred", 1, 0);')
    .r('spy.Check(level, "deferred remove", memory: 2, unloadSpans: 1, phases: true);',
       'spy.Check(level, "deferred remove", memory: Continued.Pick("telemetry: 遅らせた Remove の memory", 2, 0), unloadSpans: Continued.Pick("telemetry: 遅らせた Remove の span", 1, 0), phases: ' + PHASES + ');')
    .r('spy.CheckRow(level, TelemetryStartType.SceneUnload, "Completed", instance.Sequence);', 'ReplacedRows(level, sink, TelemetryStartType.SceneUnload, "Completed", 1, 0);'))
f.m('PreserveDeferredRemoveLevel', lambda b: deferred(b)
    .s('Assert.That(deferred.RemoveTelemetryLevel', 'null')
    .s('Assert.That(spy.UnloadSpans', '0')
    .r('''                var row = sink.Records.Single(record => record.Name == TelemetryStartType.SceneUnload &&
                    record.Payload.Stage == "Completed");
                Assert.That(row.Payload.InstanceSequence, Is.EqualTo(instance.Sequence));
                Assert.That(row.Level, Is.EqualTo(TelemetryLevel.Verbose));
''', '''                Continued.Replaced("telemetry: 撤去の span の行", string.Join(",", sink.Records.Where(record => record.Name == TelemetryStartType.SceneUnload
                    && record.Payload.Stage == "Completed").Select(row => (row.Payload.InstanceSequence == instance.Sequence) + "/" + row.Level)), "True/Verbose", "");
'''))
# 新しい Add の span は候補に無いので、「開始済みの span を Off で閉じる」の失敗の件は、span の数だけを替える。
f.m('ReleaseFailedSpanWhileOff', lambda b: b.a('var director = SetupSingleScene();', 'Continued.NextCase();')
    .r('var started = spy.TakeStarted("exception");', 'var before = spy.Closings.Count;')
    .r('await spy.SpanFinished;', 'var arrived = Continued.Or(() => spy.Closings.Count > before, () => Continued.IsEnded(request.Instance));\n                while (!arrived())\n                {\n                    await UniTask.Yield(PlayerLoopTiming.Update);\n                }\n')
    .r('spy.CheckReleased("exception", started, success: false);', 'Continued.Replaced("telemetry: 閉じた span", string.Join(",", spy.Closings.Select(c => c.Success + "/" + (c.After == null))), "False/True", "");\n                Continued.AssertClean("失敗", Identity);\n                Continued.Seen("G1 G2", "失敗した Add が決着し、片付いている");'))
f.m('OffSkipsObservationAcrossOutcomes', lambda b: b
    .r('CheckNormalCancelAndFailure(', 'CheckNormalCancelAndFailure_Continued(').r('CheckJoined(', 'CheckJoined_Continued(')
    .r('CheckDeferredUnload(', 'CheckDeferredUnload_Continued(').r('CheckImmediateRemove(', 'CheckImmediateRemove_Continued(')
    .r('CheckDeferredRemove(', 'CheckDeferredRemove_Continued(').r('ReleaseFailedSpanWhileOff(', 'ReleaseFailedSpanWhileOff_Continued(')
    .r('PreserveDeferredRemoveLevel(', 'PreserveDeferredRemoveLevel_Continued('))
