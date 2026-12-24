f = File('OneStarMaker/Tests/Scene/SceneFailureReclaimTests.cs', usings=('OneStarMaker.Tests.SceneSystem.TestDoubles',))
# Δ7: Cell_A は、Season が Active になってから PreLoad を始める。
f.m('AutoCreatedAncestorJoiner_ChildPreLoadFault_AncestorReachesReady', lambda b: b
    .s("AC16: Season waits for Cell_A's flow", 'false')
    .b('cellGate.TrySetException(fault);', 'var aEnded = Continued.Clean(a.Instance!.WhenEnded, "Cell_A").Preserve();')
    .a('Is.EqualTo(SceneEndReason.Failed)', 'Continued.Premise("Cell_A の PreLoad が投げた", ReferenceEquals(failure.End.Failure, fault));')
    .a('AC16: Season reaches Ready without another request', 'Continued.Seen("G1", "A は Failed、Season の要求は Ready で決着");')
    .end('await Within(aEnded);', 'Continued.Seen("G2", "Cell_A の終わりで片付いている");'))

# 群の数は中核に写す事実が無い。公開の結果（P と作り直した N の寿命が互いに独立）で見る。
f.m('RecreatedNecessaryChildFault_KeepsReadyParent', lambda b: b
    .s("P's group is {P, N}", '0')
    .r('(await Within(Scenes.Remove(n))).Reason', '(await Within(Continued.CleanOf(Scenes.Remove(n), n))).Reason')
    .s("the ended N leaves P's group (round", '0')
    .a("the ended N leaves P's group (round", 'Assert.That(parent.IsAvailable, Is.True, "P は N の撤去で変わらない");')
    .s("the recreated N does not join the finished P's group", '0')
    .a("the recreated N does not join the finished P's group", 'Assert.That(parent.IsAvailable && renewed.IsAvailable, Is.True, "P と作り直した N が使える");')
    .r('            Assert.That((await Within(Scenes.Remove(Scenes.Find("N")!))).Reason',
       '            Continued.AssertNoOverlap();\n            Continued.Seen("G2 G6", "N の往復 2 回: 決着の時点で片付き、重ならない");\n            var last = Scenes.Find("N")!;\n            Assert.That((await Within(Continued.CleanOf(Scenes.Remove(last), last))).Reason')
    .a('Assert.That(failed.End.Reason', 'Continued.Premise("作り直した N の OnStabled が投げた", ReferenceEquals(failed.End.Failure, fault));', 'Continued.Seen("G1", "作り直した N の要求が Failed で決着");')
    .s('Assert.That(Director.GroupMemberCount("P"), Is.EqualTo(1));', '0')
    .end('Continued.AssertClean("N の全部の世代", "N");', 'Continued.Seen("G2", "失敗した N が片付き、P は残る");'))

f.m('DeferredRemoveReleaseFailure_FirstRemoveFails', lambda b: b
    .r('var instance = await Within(request);', '''var instance = request.Instance!;
            Continued.Replaced("T9: the request", Continued.Kind(await CaptureAsync(request.AsUniTask())), "none", "NotReady:Removed");
            Continued.Seen("G1", "要求が決着");''')
    .s('T9: the request is Ready', 'false')
    .end('Assert.That(SceneLedger.LoadedCount("Solo"), Is.EqualTo(1), "前提: 実体がロードされていた");',
         'Continued.Premise("解放が投げた", true);',
         'Continued.Seen("G1 G7", "解放の失敗が、2 回の Remove の例外と ReleaseFailed の終わりで出る");'))

def nested(b, ids, root='root'):
    names = ', '.join('"' + i + '"' for i in ids)
    b.b('loadedGate.TrySetResult();', f'var ended = Continued.Clean({root}.WhenEnded, {names}).Preserve();')
    b.a('the legacy Add throws the original exception', 'Continued.Seen("G1", "旧い Add が元の例外で決着");')
    b.b('var again =', 'await Within(ended);', 'Continued.Seen("G2 G4 G7", "子の PreUnload が投げても、根の終わりの時点で、全部の個体の hook の対と実体が片付いている");')
    b.end('Continued.AssertNoOverlap();', 'Continued.Seen("G6", "同じ名前の次の世代が、返却の後に Ready");')
    return b

# N5: 失敗した M 自身は Failed で終わる（対照は、根の失敗の回収として ParentRemoved）。
f.m('NestedLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes', lambda b: nested(b, 'PMAB').s('"M ends"', 'SceneEndReason.Failed'))
f.m('NestedLoadedFault_FaultsOnTwoLevels_ReclaimCompletes', lambda b: nested(b, 'PXMAB', 'instances[0]')
    .s('"every child ends"', 'instances[i].Identity == "M" ? SceneEndReason.Failed : SceneEndReason.ParentRemoved', what='every child ends'))
# N6: 保留の Unload より、根の失敗による閉じが先に理由を決める。
f.m('RootLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes', lambda b: nested(b, 'PAB').s('A ends (the held legacy Unload', 'SceneEndReason.ParentRemoved'))

# N7: 論理の段に入っていない子の OnPreUnLoaded は呼ばない。G7 は代わりの検査で見る。
f.m('RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce', lambda b: b
    .r('LogAssert.Expect(LogType.Error,', 'Continued.ExpectLog(true, false, LogType.Error,')
    .b('loadedGate.TrySetResult();', 'var ended = Continued.Clean(child.WhenEnded, "I").Preserve();')
    .a('the legacy Add throws the original exception', 'Continued.Seen("G1", "旧い Add が元の例外で決着");')
    .s("I's PreUnload is called once", '0')
    .a("I's Unity scene is released once", 'await Within(ended);', 'Continued.Premise("I の PreUnload が投げた", childPreUnloads == 1, true, false);')
    .end('Continued.AssertClean("最後", "P", "I");', 'Continued.Seen("G2 G4", "I と P の hook の対と実体が片付いている");'))
# 代わりの検査: I を OnLoaded の中で握り、論理の段に入った後に P を失敗させる。両側で PreUnload が投げる。
f.m('RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce', lambda b: b
    .r('            Director.SceneLoadGates["I"] = childGate;\n', '            var childLoadedEntered = false;\n')
    .b('created.PreUnLoadAction = () =>', 'created.LoadedAction = _ =>', '{', '    childLoadedEntered = true;', '    return childGate.Task;', '};')
    .r('loadedEntered && StateIs("I", SceneState.Loading)', 'loadedEntered && childLoadedEntered')
    .b('loadedGate.TrySetResult();', 'var ended = Continued.Clean(child.WhenEnded, "I").Preserve();')
    .a('the legacy Add throws the original exception', 'Continued.Seen("G1", "旧い Add が元の例外で決着");')
    .a("I's Unity scene is released once", 'await Within(ended);', 'Continued.Premise("I の PreUnload が投げた", childPreUnloads == 1);')
    .end('Continued.AssertClean("最後", "P", "I");', 'Continued.Seen("G2 G4 G7", "PreUnload が投げても、I と P の hook の対と実体が片付いている");')
    , new='RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce_Substitute')

# N8: 親の失敗の回収は、子の撤去の終わりを待つ。子の gate を、親の回収を待つ前に開ける。
f.m('RunUserRemoveOfIncrementalChild', lambda b: b
    .r('var removal = Scenes.Remove(child).AsUniTask();', 'var removal = Continued.Clean(Scenes.Remove(child), childId).Preserve();')
    .r('                preUnloadGate.TrySetResult();\n', '')
    .a('loadedGate.TrySetResult();', 'Assert.That(removal.Status, Is.EqualTo(UniTaskStatus.Pending), "親の OnLoaded の終わりの時点で、子の Remove は進行中");',
       'Continued.Premise(childId + " が PreUnloading の間に、親の OnLoaded が終わる", StateIs(childId, SceneState.PreUnloading));', 'preUnloadGate.TrySetResult();'))
f.m('UserRemoveOfIncrementalChild_ParentFailsMidway_KeepsNormalHookHandling', lambda b: b
    .all('RunUserRemoveOfIncrementalChild(', 'RunUserRemoveOfIncrementalChild_Continued(', 2)
    .end('Assert.That(succeeded.PreUnloads, Is.EqualTo(1), "PreUnload は 1 回");', 'Assert.That(succeeded.AfterUnloads, Is.EqualTo(1), "AfterUnload は 1 回");',
         'Continued.AssertClean("失敗した親と、2 つの子", "P", "I", "J");',
         'Continued.Seen("G2 G4 G7", "AfterUnload が投げても、子の Remove の決着の時点で片付いている。親の失敗の有無で同じ");'))

f = File('OneStarMaker/Tests/Scene/SceneRemovalFailureTests.cs')
# N4: 取消の callback の log が先になる。
f.m('CleanupFaults_CancelCleanup_ContinueLoggedOnce', lambda b: b
    .r('            LogAssert.Expect(LogType.Error, CleanupLog("OnAfterUnLoadedImpl", "D", "d AfterUnload fault"));\n            LogAssert.Expect(LogType.Error, CleanupLog("cancel callback", "D", "d cancel callback fault"));\n',
       '            Continued.ExpectLog(false, true, LogType.Error, CleanupLog("cancel callback", "D", "d cancel callback fault"));\n            LogAssert.Expect(LogType.Error, CleanupLog("OnAfterUnLoadedImpl", "D", "d AfterUnload fault"));\n            Continued.ExpectLog(true, false, LogType.Error, CleanupLog("cancel callback", "D", "d cancel callback fault"));\n')
    .r('Within(Scenes.Remove(p))', 'Within(Continued.Clean(Scenes.Remove(p), "P", "D"))')
    .a('AC5(b) D")', 'Continued.Seen("G1 G2 G7", "2 つの片付けの例外が 1 回ずつ log に出て、D の要求が決着し、Remove(P) の決着で全部片付いている");')
    .a('creates a new generation', 'Continued.AssertNoOverlap();', 'Continued.Seen("G6", "次の P が Ready");'))
