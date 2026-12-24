f = File('OneStarMaker/Tests/Scene/SceneOperationTests.cs')
# N9: PreUnloading を書いてから通知するので、通知の中の 2 つ目の Unload は「もう外している途中」で、すぐ戻る。
f.m('ParentOwnsChild_DuplicateUnloadJoins', lambda b: b
    .r('var parentUnload = Director.UnloadScene("P");', 'var parentUnload = Continued.Clean(Director.UnloadScene("P"), "P", "C").Preserve();')
    .r('() => late!.Value.Request.Status == UniTaskStatus.Pending && parentUnload.Status == UniTaskStatus.Pending', '() => parentUnload.Status == UniTaskStatus.Pending')
    .a('await HoldAsync(', 'Continued.Replaced("AC2 late joins the leader", late!.Value.Request.Status == UniTaskStatus.Pending, true, false);')
    .a('AC2: Ended once', 'Continued.Seen("G2 G4", "P の Unload の戻りの時点で、C・P の hook の対と実体が 1 回ずつ片付いている");'))

# Δ1: 保留中の次の世代は、始まる前に閉じる。相手は個体（名前の引き直し）で読む。
f.m('ReentrantRemoval_KeepsSuccessorPendingUnload', lambda b: b
    .b('SceneOperation? successor = null;', 'ISceneInstance? successorInstance = null;')
    .r('EventName(sceneEvent) != terminal)', '(EventName(sceneEvent) != terminal && EventName(sceneEvent) != "CancelCleanedUp:Solo"))')
    .a('successor = Ops.BeginAdd("Solo");', 'successorInstance = ((IScenes)Director).Find("Solo");')
    .a('var old = Ops.BeginAdd("Solo");', 'var oldInstance = ((IScenes)Director).Find("Solo")!;')
    .s(': old deferred', 'false')
    .a(': old result', 'Continued.Seen("G1", scene + ": 前の Add が決着");')
    .r('''                await HoldAsync(
                    scene + " successor keeps its pending unload",
                    () => StateIs("Solo", SceneState.Loading) && Director.HasPendingUnload("Solo"));
''', '''                Assert.That(successorInstance, Is.Not.Null.And.Not.SameAs(oldInstance), scene + ": 次の個体は別の個体");
                Assert.That(Continued.IsEnded(oldInstance), Is.True, scene + ": 前の個体は終わっている");
                Continued.Replaced(scene + " successor keeps its pending unload", StateIs("Solo", SceneState.Loading) && Director.HasPendingUnload("Solo"), true, false);
''')
    .r('var successorLifetime = await successor.Value.Target;', 'Continued.Replaced(scene + ": 次の世代が登録された", await successor.Value.Target != null, true, false);\n                Continued.Seen("G1", scene + ": 次の Add と Unload が決着");')
    .r('Assert.That(await successorLifetime!.Ended, Is.EqualTo(SceneLifetimeEnd.Removed), scene + ": successor removed");',
       '''Assert.That((await Within(successorInstance!.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.Removed), scene + ": successor removed");
                Continued.AssertClean(scene, "Solo");
                Continued.AssertNoOverlap();
                Continued.Seen("G2 G6", scene + ": 前と次の個体が終わり、片付いている。重なりなし");'''))

# N10: 終わりの継続の中の Add と Unload。次の世代は、始まる前に閉じるので登録されない（Target は null）。
f.m('Reentry_DoesNotAdoptOldTarget', lambda b: b
    .r('            await Ops.BeginUnload("Solo").Request;\n            OnEvent = null;', '            await Continued.CleanOf(Ops.BeginUnload("Solo").Request, (ISceneInstance)oldLifetime);\n            OnEvent = null;')
    .a('AC2 new instance alive', 'Continued.AssertNoOverlap();', 'Continued.Seen("G1 G2 G6", "外す途中の Add が決着し、前の個体の返却の後に、別の個体が Stable になる");')
    .b('SceneOperation? addFromEnded = null;', 'ISceneInstance? third = null;')
    .a('addFromEnded = Ops.BeginAdd("Solo");', 'third = ((IScenes)Director).Find("Solo");')
    .r('var third = await addFromEnded.Value.Target;', 'Continued.Replaced("AC2: 3 つ目の世代が登録された", await addFromEnded.Value.Target != null, true, false);')
    .r('Is.Not.Null.And.Not.SameAs(newLifetime), "AC2: Add from Ended', 'Is.Not.Null.And.Not.SameAs((ISceneInstance)newLifetime!), "AC2: Add from Ended')
    .r('Assert.That(third!.Ended.Status, Is.EqualTo(UniTaskStatus.Succeeded)', 'Assert.That(third!.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded)')
    .end('Continued.AssertClean("最後", "Solo");', 'Continued.Seen("G1 G2", "終わりの継続の中の Add と Unload が決着し、3 つの個体が全部片付いている");'))

f.m('StabledFault_RetainsTargetUntilRemoval', lambda b: b
    .a('AC3: original exception', 'Continued.Seen("G1", "要求が元の例外で決着");')
    .a('var loadingLifetime =', 'var loadingEnded = Continued.Clean(((ISceneInstance)loadingLifetime).WhenEnded, "Solo").Preserve();')
    .s('AC3: removed once after Stable', 'SceneLifetimeEnd.CancelCleanedUp')
    .a('AC3: removed once after Stable', 'await Within(loadingEnded);')
    .s('AC3: one removal per instance', '1')
    .a('AC3: one removal per instance', 'Assert.That(CountEvents("Removed:Solo") + CountEvents("CancelCleanedUp:Solo"), Is.EqualTo(2), "G4: 終わりの通知は個体ごとに 1 回");',
       'Continued.Seen("G2 G4", "2 つの個体が終わりの時点で片付き、終わりの通知は 1 回ずつ");')
    .s('AC3: no Removed on disposal', '1')
    .end('Assert.That(CountEvents("Removed:Solo") + CountEvents("CancelCleanedUp:Solo"), Is.EqualTo(2), "G10: 閉鎖では終わりを通知しない");',
         'Continued.Seen("G10", "閉鎖で DirectorClosed に決着");'))

f = File('OneStarMaker/Tests/Scene/SceneInstanceContractTests.cs')
# N1: 撤去が同じ呼び出しの中で終わるので、旧い Add の時点では Root がもう無く、新しい世代を作って正常に戻る。
f.m('StabledRemovesOwnAncestor_NotReady', lambda b: b
    .a('var request = Scenes.Add("Child");', 'var root = request.Instance!.Parent!;', 'var rootEnded = Continued.EndOf(root) != "alive";')
    .a('label + ": new request is not ready"', 'Continued.Seen("G1", label + ": 新しい要求が決着");')
    .s('": legacy Add after the closing started (T13)"', '"none"', control='"InvalidOperationException"', actual='Continued.Kind(legacyFailure)')
    .b('var legacyFailure =', 'Continued.Premise(label + ": 旧い Add の時点で Root が閉じる途中", !rootEnded, true, false);')
    .a('": no Ready notification"', 'Continued.AssertClean(label, "Root", "Child");', 'Continued.Seen("G2", label + ": Root・Child が片付いている");'))
# 代わりの検査: Root の実体の unload を握り、閉じる途中の Root の下へ旧い Add を出す。
f.m('StabledRemovesOwnAncestor_NotReady', lambda b: b
    .b('var childReady = 0;', 'var rootUnload = new UniTaskCompletionSource();', 'UnloadGates["Root"] = rootUnload;')
    .a('var request = Scenes.Add("Child");', 'var root = request.Instance!.Parent!;')
    .b('var legacy =', 'Continued.Premise(label + ": 旧い Add の時点で Root が閉じる途中", root.IsClosing && !Continued.IsEnded(root));')
    .a('label + ": new request is not ready"', 'Continued.Seen("G1", label + ": 新しい要求が決着");')
    .a('": legacy Add after the closing started (T13)"', 'Continued.Seen("G1 G8", label + ": 閉じる途中の親の下への旧い Add は、例外で決着し、個体を作らない");',
       'var ended = Continued.Clean(root.WhenEnded, "Root", "Child").Preserve();', 'rootUnload.TrySetResult();')
    .a('": no Ready notification"', 'await Within(ended);', 'Continued.Seen("G2", label + ": Root の終わりの時点で、Root・Child が片付いている");')
    , new='StabledRemovesOwnAncestor_NotReady_Substitute')

f.m('ReadyNotification_Reentry', lambda b: b
    .a('AC20 (a): the instance stays', 'Continued.Seen("G11", "(a) Ready の通知の中の取り下げが、確定した Ready を変えない");')
    .r('if (sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "B" && reissued == null)',
       'if ((sceneEvent.Type == SceneEventType.Ready || sceneEvent.Type == SceneEventType.CancelCleanedUp) && sceneEvent.SceneIdentify == "B" && reissued == null)')
    .b('Assert.That(reissued!.Instance, Is.Not.SameAs(withdrawn.Instance)', 'Continued.Replaced("AC20 (b): 出し直しの節目", withdrawn.Instance!.HasReachedReady ? "Ready" : "CancelCleanedUp", "Ready", "CancelCleanedUp");')
    .a('AC20 (b): loaded again after the old one ended', 'Assert.That(SceneLedger_Left(withdrawn.Instance!), Is.Empty);'.replace('SceneLedger_Left', 'Continued.LeftOf'),
       'Continued.AssertNoOverlap();', 'Continued.Seen("G1 G2 G6", "(b) 取り下げと出し直しが決着し、前の個体が片付いた後に次が Ready");')
    .r('SceneRemoval? removal = null;', 'UniTask<SceneEnd>? removal = null;')
    .r('removal = Scenes.Remove("C");', 'removal = Continued.Clean(Scenes.Remove("C"), "C").Preserve();')
    .r('Within(removal!)', 'Within(removal!.Value)')
    .a('AC20 (c): the removal starts after the request is published', 'Continued.Seen("G11", "(c) 撤去は、通知の中でも要求の公開の中でも始まらない");')
    .a('AC20 (c): Remove waits Ended', 'Continued.Seen("G2", "(c) Remove の決着で C が片付いている");')
    .a('AC20 (d): Ready is not revoked', 'Continued.Seen("G10 G11", "(d) Ready の通知の中の閉鎖が、確定した Ready を変えない");'))

f.m('Dispose_ClosesSupersededUnregisteredGeneration', lambda b: b
    .s('AC9: X0, X1 and X2 are alive', '"alive/Removed/alive"', control='"alive/alive/alive"',
       actual='Continued.EndOf(x0) + "/" + Continued.EndOf(x1) + "/" + Continued.EndOf(x2Request.Instance)')
    .s('AC9: X1 ends DirectorClosed', 'SceneEndReason.Removed')
    .r('Assert.That(await CaptureAsync(x1Removal.AsUniTask()), Is.InstanceOf<ObjectDisposedException>(), "AC9: Remove(X1) settles");',
       'Continued.Replaced("AC9: Remove(X1) settles", Continued.Kind(await CaptureAsync(x1Removal.AsUniTask())), "ObjectDisposedException", "none");')
    .end('Assert.That((await Within(x0.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.DirectorClosed), "G10: X0 も DirectorClosed で終わる");',
         'Assert.That((await Within(x2Request.Instance!.WhenEnded)).Reason, Is.EqualTo(SceneEndReason.DirectorClosed), "G10: X2 も DirectorClosed で終わる");',
         'Continued.Seen("G10", "閉鎖で、3 つの世代と、残りの要求・撤去が全部決着");'))
