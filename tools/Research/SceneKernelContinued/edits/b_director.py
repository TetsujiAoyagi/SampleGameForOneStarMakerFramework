END = 'Continued.Clean(director.GetCurrentInstance("{0}")!.WhenEnded, "{0}").Preserve()'
LEGACY_THROWS = '''            try
            {
                await addTask;
                Assert.Fail("InvalidOperationException が throw されるべき");
            }
            catch (InvalidOperationException%s)
            {
%s            }
'''

f = File('OneStarMaker/Tests/Scene/SceneDirectorCancellationTests.cs')
f.m('UnloadScene_AfterPNR_RegistersPendingUnload', lambda b: b
    .b('await director.UnloadScene("TestScene");', 'var ended = ' + END.format('TestScene') + ';')
    .s('PNR 通過後の UnloadScene はペンディングに登録されるべき', 'false')
    .a('await addTask;', 'await ended;', 'Continued.Seen("G2", "個体の終わりで片付いている");'))

# N3: PreLoad の中の取消では、実体の unload を呼ばない。
f = File('OneStarMaker/Tests/Scene/SceneDirectorContentLoaderTests.cs')
f.m('DeclaredSnapshotScene_CanceledInPreLoad_IsCleanedUpThroughTheRegistryOnly', lambda b: b
    .a('Assert.That(canceled, Is.True);', 'Continued.Seen("G1", "取消した Add が OCE で決着");')
    .s('名前の unload に落とさず', '""', control='"(Snap, True)"', actual='string.Join(",", director.Unloads)')
    .end('Continued.AssertClean("G2", "Snap");', 'Continued.Seen("G2", "Add の戻りの時点で Snap が片付いている");'))

f = File('OneStarMaker/Tests/Scene/SceneDirectorDebugSnapshotTests.cs')
f.m('Capture_DuringCancelCleanup_ShowsLoadCanceled', lambda b: b
    .r('Assert.That(duringCleanup, Is.Not.Null, "前提: 後始末の途中で写せた");',
       'Continued.AssertClean("G2", "TestScene");\n            Continued.Seen("G2", "Add の戻りの時点で片付いている");\n            Continued.Premise("取消の片付けの unload の中で写せた", duringCleanup != null, true, false);')
    .r('var entry = duringCleanup!.Scenes.Single(s => s.Id == "TestScene");',
       'var state = duringCleanup == null ? "none" : duringCleanup.Scenes.Single(s => s.Id == "TestScene").State.ToString();')
    .s('途中の状態をそのまま写す', '"none"', control='"LoadCanceled"', actual='state'))

f = File('OneStarMaker/Tests/Scene/SceneDirectorFailedLoadCleanupTests.cs')
f.m('Recover_ChildPreUnloadHookFails_RemovesWholeGroup', lambda b: b
    .b('await director.UnloadScene("ChildA");',
       'var ended = UniTask.WhenAll(',
       '    Continued.Clean(director.GetCurrentInstance("Parent")!.WhenEnded, "Parent", "ChildA", "ChildB"),',
       '    Continued.Clean(director.GetCurrentInstance("ChildA")!.WhenEnded, "ChildA"),',
       '    Continued.Clean(director.GetCurrentInstance("ChildB")!.WhenEnded, "ChildB")).Preserve();')
    .s('Assert.IsTrue(director.HasPendingUnload("ChildA"))', 'false')
    .a('Assert.AreEqual("ViewIn failure after ChildA unload", ex.Message);', 'Continued.Seen("G1", "旧い Add が元の例外で決着");')
    .b('Assert.IsFalse(director.ContainsScene("Parent"));', 'await ended;', 'Continued.Premise("ChildA の PreUnload が投げた", Factory.GetCreated("ChildA").PreUnLoadCount == 1);',
       'Continued.Seen("G2 G7", "hook が投げても、Parent・ChildA・ChildB が終わり、片付いている");'))

# Δ1: 論理に入る前に閉じるので、ViewIn も PreUnload も走らない。G7 は代わりの検査で見る。
f.m('Recover_PreUnloadHookFails_RemovesAndLogsHookOnce', lambda b: b
    .b('var unloadTask =', 'var ended = ' + END.format('TestScene') + ';')
    .s('Assert.IsTrue(director.HasPendingUnload("TestScene"))', 'false')
    .r('LogAssert.Expect(LogType.Error,', 'Continued.ExpectLog(true, false, LogType.Error,')
    .r(LEGACY_THROWS % (' ex', '                Assert.AreEqual("ViewIn failure", ex.Message, "the legacy Add throws the original failure");\n'),
       '''            var addFailure = await Continued.Catch(addTask);
            Continued.Replaced("the legacy Add throws the original failure", addFailure?.Message ?? "none", "ViewIn failure", "none");
            Continued.Seen("G1", "旧い Add が決着");
''')
    .a('await unloadTask;', 'await ended;', 'Continued.Premise("PreUnload が投げた", Factory.GetCreated("TestScene").PreUnLoadCount == 1, true, false);',
       'Continued.Seen("G2", "個体の終わりで片付いている");'))

# 代わりの検査: 同じ失敗（ViewIn と PreUnload の例外）を、論理に入った後の Unload で起こす。両側で PreUnload が投げる。
f.m('Recover_PreUnloadHookFails_RemovesAndLogsHookOnce', lambda b: b
    .r('var gate = new UniTaskCompletionSource();', 'var viewInEntered = new UniTaskCompletionSource();\n            var viewInRelease = new UniTaskCompletionSource();')
    .r('            director.UnitySceneLoadGate = gate;\n', '')
    .r('CreateRootWithViewInError(roots, "ViewIn failure")', 'CreateRootWithViewInErrorAfterGate(roots, viewInEntered, viewInRelease, "ViewIn failure")')
    .r('''            await UniTask.WaitUntil(() =>
                director.ContainsScene("TestScene")
                && director.GetSceneState("TestScene") == SceneState.Loading);
            var unloadTask = director.UnloadScene("TestScene");
            Assert.IsTrue(director.HasPendingUnload("TestScene"));
''', '''            await viewInEntered.Task;
            var ended = Continued.Clean(director.GetCurrentInstance("TestScene")!.WhenEnded, "TestScene").Preserve();
''')
    .a('LogAssert.Expect(LogType.Error', 'var unloadTask = director.UnloadScene("TestScene");',
       'Continued.ExpectLog(false, true, LogType.Error, new Regex("Cleanup failure: a stage that returned after the close of TestScene .*ViewIn failure"));')
    .r('gate.TrySetResult();', 'viewInRelease.TrySetResult();')
    .r(LEGACY_THROWS % (' ex', '                Assert.AreEqual("ViewIn failure", ex.Message, "the legacy Add throws the original failure");\n'),
       '''            var addFailure = await Continued.Catch(addTask);
            Continued.Replaced("the legacy Add throws the original failure", addFailure?.Message ?? "none", "ViewIn failure", "none");
            Continued.Seen("G1", "旧い Add が決着");
''')
    .a('await unloadTask;', 'await ended;', 'Continued.Premise("PreUnload が 1 回投げた", Factory.GetCreated("TestScene").PreUnLoadCount == 1);',
       'Continued.Seen("G2 G7", "PreUnload が投げても個体が終わり、片付いている");')
    , new='Recover_PreUnloadHookFails_RemovesAndLogsHookOnce_Substitute')

f.m('UnloadScene_DuringFailedAdd_DoesNotLeavePending', lambda b: b
    .b('var unloadTask =', 'var ended = ' + END.format('TestScene') + ';')
    .r(LEGACY_THROWS % ('', ''), '''            var addFailure = await Continued.Catch(addTask);
            Continued.Premise("OnLoaded が投げた", Factory.GetCreated("TestScene").LoadedCalled, true, false);
            Continued.Replaced("旧い Add の結果", Continued.Kind(addFailure), "InvalidOperationException", "none");
            Continued.Seen("G1", "旧い Add が決着");
''')
    .a('await unloadTask;', 'await ended;', 'Continued.Seen("G2", "個体の終わりで片付いている");'))

# N13: ViewIn の戻りを待たずに外すので、握った ViewIn の失敗は、閉じた後の失敗として 1 回ログに出る。
def n13(b, seen):
    b.b('LogAssert.Expect(LogType.', 'Continued.ExpectLog(false, true, LogType.Error, new Regex("Cleanup failure: a stage that returned after the close of TestScene .*ViewIn failure after unload started"));')
    b.b('var unloadTask =', 'var ended = director.GetCurrentInstance("TestScene")!.WhenEnded;')
    b.r(LEGACY_THROWS % ('', ''), '''            var addFailure = await Continued.Catch(addTask);
            Continued.Replaced("旧い Add の結果", Continued.Kind(addFailure), "InvalidOperationException", "none");
            Continued.Seen("G1", "旧い Add が決着");
''')
    b.r('''            try
            {
                await unloadTask;
            }
            catch (InvalidOperationException)
            {
            }
''', seen)
    return b

for name, what in (('Recover_FailedAfterUnload_LoggedAndRemoved_AllowsReAdd', 'throwAfter'),
                   ('Recover_FailedPreUnload_LoggedAndRemoved_AllowsReAdd', 'throwPreUnload')):
    f.m(name, lambda b: n13(b, '''            Assert.That(await Continued.Catch(unloadTask), Is.Null, "Unload は片付けの例外では投げない");
            Continued.Premise("片付けの hook が投げた", !%s);
            Assert.That((await ended).Reason, Is.Not.EqualTo(SceneEndReason.None));
            Continued.AssertClean("G2", "TestScene");
            Continued.Seen("G2 G7", "hook が投げても個体が終わり、片付いている");
''' % what).a('Assert.AreEqual(SceneState.Stable,', 'Continued.Seen("G6", "次の世代が Stable。前の実体は返っている");'))

f.m('Recover_FailedUnityUnload_QuarantinesName', lambda b: n13(b, '''            Continued.Replaced("Unload の結果", (await Continued.Catch(unloadTask))?.Message ?? "none", "Unity unload failure", "Unity unload failure");
            Continued.Premise("実体の unload が投げた", !throwUnload);
            await ended;
''')
    .r('''            catch (InvalidOperationException)
            {
            }
''', '''            catch (InvalidOperationException ex)
            {
                Assert.That(ex.Message, Is.EqualTo("Unity unload failure"), "隔離の元の例外");
            }

            Assert.That(director.UnloadCallCount, Is.EqualTo(1), "解放は再試行しない");
            Continued.Seen("G1 G7", "解放の失敗が、名前の隔離と元の例外で出る。2 つ目の Add も決着");
'''))

f = File('OneStarMaker/Tests/Scene/SceneDirectorSceneScopedAssetLoadTests.cs')
f.m('AssertUnloadedOnceAfterStableWithoutOwner', lambda b: b
    .s('Stable に到達していない', 'false', control='true', actual='stable >= 0')
    .r('GreaterThan(stable)', 'GreaterThan(Math.Max(stable, 0))'))
f.raw('''        /// <summary>個体の終わりの公開の時点で、片付いている事と、Scene 所有の asset の所有者の数を読む。</summary>
        private async UniTask<int> OwnersAtEndAsync(ISceneInstance instance)
        {
            await Continued.Clean(instance.WhenEnded, instance.Identity);
            return AssetManagement.GetOwners(AssetKey.FromAddress(Address)).Count;
        }''')
OWN = ('Assert.That(await owners, Is.Zero, "G2: 個体の終わりの時点で所有者が残る");',
       'Continued.Seen("G2 G4", "Events の終わりで hook の対と実体が片付き、所有者 0・返却 1 回");')
f.m('DirectUnloadDuringOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner', lambda b: b
    .b('await Director.UnloadScene("Events");', 'var owners = OwnersAtEndAsync(Director.GetCurrentInstance("Events")!);')
    .r('WithoutOwner(events)', 'WithoutOwner_Continued(events)').end(*OWN))
f.m('ParentUnloadDuringChildOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner', lambda b: b
    .b('var parentUnload =', 'var owners = OwnersAtEndAsync(Director.GetCurrentInstance("Events")!);')
    .r('Director.UnloadScene("Cell");', 'Continued.Clean(Director.UnloadScene("Cell"), "Cell", "Events");')
    .r('WithoutOwner(events)', 'WithoutOwner_Continued(events)').end(*OWN))

# W1 の配線の直しで候補でも通る件。残りの観測（G2）だけを足す。
f = File('OneStarMaker/Tests/Scene/SceneDirectorConcurrentAddSceneTests.cs')
f.m('Concurrent_AddTwoCells_UnloadOneDuringParentLoad_Converges', lambda b: b
    .b('await director.UnloadScene(CellB);', 'var ended = Continued.Clean(((IScenes)director).Find(CellB)!.WhenEnded, CellB).Preserve();')
    .a('await UniTask.WhenAll(taskA, taskB);', 'Assert.That((await ended).Reason, Is.EqualTo(SceneEndReason.Removed), "CellB は Unload で終わる");',
       'Continued.Seen("G1 G2", "2 つの Add が決着し、CellB の終わりの時点で片付いている");'))
