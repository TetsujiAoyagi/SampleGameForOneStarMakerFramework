f = File('OneStarMaker/Tests/Scene/SceneDemandTests.cs')

# Δ1: 締切の後の Remove は、Ready を待たずに閉じる（ReachedReady は偽、要求は NotReady:Removed）。
f.m('PendingUnload_ConsumedAtReady_AutoCreatedAncestor', lambda b: b
    .r('Scenes.Remove(ancestor);', 'Continued.Clean(Scenes.Remove(ancestor), "S", "C");')
    .a('Is.EqualTo(SceneEndReason.Removed)', 'Continued.Seen("G2", "S の Remove の決着で S・C が片付いている");')
    .s('AC6-c: removed at its Ready', 'false')
    .a('AC6-c: the descendant is ParentRemoved', 'Continued.Seen("G1", "C の要求が ParentRemoved で決着");'))

f.m('PendingUnload_ConsumedAtReady_IncrementalChild', lambda b: b
    .r('Scenes.Remove(child);', 'Continued.Clean(Scenes.Remove(child), "I");')
    .a('Is.EqualTo(SceneEndReason.Removed)', 'Continued.Seen("G2", "I の Remove の決着で I が片付いている");')
    .s('AC6-a: removed at its Ready', 'false'))

f.m('RemoveLoading_AfterPoNR_WaitsEnded', lambda b: b
    .r('var removal = Scenes.Remove(request.Instance!);', 'var removal = Continued.Clean(Scenes.Remove(request.Instance!), "Solo").Preserve();')
    .r('removal.AsUniTask()', 'removal')
    .a('Is.EqualTo(SceneEndReason.Removed)', 'Continued.Seen("G2", "Solo の Remove の決着で Solo が片付いている");')
    .s('end.ReachedReady', 'false')
    .s('AC10-b: the request is Ready (T9)', '"NotReady:Removed"', control='"none"', actual='Continued.Kind(await CaptureAsync(request.AsUniTask()))')
    .a('AC10-b: the request is Ready (T9)', 'Continued.Seen("G1", "要求が決着");'))

# 予約の解除は無い（Δ1）: 取り下げで閉じた P の下への名前だけの Add は ParentLeaving。
f.m('ReservedAncestor_NameOnlyChildAdd_LiftsReservation', lambda b: b
    .b('var child = Scenes.Add("C");', 'string? leftAtEnd = null;', 'async UniTaskVoid ReadAtEnd()', '{', '    await parent.Instance!.WhenEnded;', '    leftAtEnd = Continued.Left("P");', '}', '', 'ReadAtEnd().Forget();')
    .r('''            var c = await Within(child);
            var p = c.Parent!;
            Assert.That(p, Is.SameAs(parent.Instance), "T4: C is under the reserved P");
            Assert.That(p.HasReachedReady, Is.True);
            await HoldAsync("T4 P and C stay", () => p.IsAvailable && c.IsAvailable && p.WhenEnded.Status == UniTaskStatus.Pending);
            Assert.That(CountEvents("Removed:P") + CountEvents("Removed:C"), Is.EqualTo(0), "T4: the new child's demand lifts P's reservation");
''', '''            var (c, rejected) = await Continued.Catch(Within(child));
            var p = parent.Instance!;
            Continued.Replaced("T4: C の Add の決着", Continued.Kind(rejected), "none", "Rejected:ParentLeaving");
            Continued.Seen("G1", "P と C の要求が決着（取り下げ／受理して Ready か、理由つきの拒否）");
            Continued.Replaced("T4: C is under the reserved P", c != null && ReferenceEquals(c.Parent, p), true, false);
            await WaitAsync("T4 P is ready or ended", () => (p.HasReachedReady && c != null && c.IsAvailable) || Continued.IsEnded(p));
            Continued.Replaced("T4: P reached Ready", p.HasReachedReady, true, false);
            await HoldAsync("T4 stays", () => (p.IsAvailable && c != null && c.IsAvailable) != Continued.IsEnded(p));
            Continued.Replaced("T4: P の終わり", Continued.EndOf(p), "alive", "Withdrawn");
            Continued.Replaced("T4: the new child's demand lifts P's reservation", CountEvents("Removed:P") + CountEvents("Removed:C") + CountEvents("CancelCleanedUp:P"), 0, 1);
            Continued.Replaced("G2: P の終わりの時点で片付いていない個体", leftAtEnd ?? "P は終わっていない", "P は終わっていない", "");
            Continued.Seen("G2", "候補: 閉じた P が終わり、片付いている（対照は P が生きている）");
'''))

f.m('SoleWithdraw_AfterPoNR_ReadyThenRemoved', lambda b: b
    .b('gate.TrySetResult();', 'var ended = Continued.Clean(request.Instance!.WhenEnded, "Solo").Preserve();')
    .a('Is.InstanceOf<OperationCanceledException>()', 'Continued.Seen("G1", "取り下げた要求が決着");')
    .r('Within(request.Instance!.WhenEnded)', 'Within(ended)')
    .a('Is.EqualTo(SceneEndReason.Withdrawn)', 'Continued.Seen("G2 G4", "Solo の終わりで hook の対と実体が片付いている");')
    .s('end.ReachedReady', 'false')
    .s('AC5-b: OnStabled once', '0')
    .s('AC5-b: legacy Removed', 'SceneLifetimeEnd.CancelCleanedUp'))

f.m('WithdrawAfterPoNR_NewAddBeforeReady_KeepsInstance', lambda b: b
    .s('AC5-c: the reservation is undone (same instance)', 'false', control='true', actual='ReferenceEquals(renewed.Instance, withdrawn.Instance)')
    .a('var instance = await Within(renewed);', 'Continued.Seen("G1", "2 つ目の要求が Ready");')
    .r(' && UnloadCount("Solo") == 0', '')
    .end('Continued.Replaced("AC5-c: unload の回数", UnloadCount("Solo"), 0, 1);',
         'Continued.Replaced("AC5-c: 1 つ目の個体の終わり", ReferenceEquals(renewed.Instance, withdrawn.Instance) ? "same" : Continued.EndOf(withdrawn.Instance), "same", "Withdrawn");',
         'Continued.AssertNoOverlap();',
         'Continued.Seen("G6", "次の個体の PreLoad の時点で、前の個体の実体と hook の対が返っている");'))

# Δ7: 子は、祖先が Active になってから始まる。
f.m('SharedAncestor_WithdrawOneCell_KeepsAncestorAndOther', lambda b: b
    .r('() => StateIs("Season", SceneState.Loading) && StateIs("Cell_B", SceneState.PreLoaded)',
       'Continued.Or(() => StateIs("Season", SceneState.Loading) && StateIs("Cell_B", SceneState.PreLoaded),\n                () => StateIs("Season", SceneState.Loading) && Continued.NotStarted(a.Instance) && Continued.NotStarted(b.Instance))')
    .b('ctsA.Cancel();', 'Continued.Premise("AC4: 祖先のロード中に Cell_B が PreLoaded", StateIs("Cell_B", SceneState.PreLoaded), true, false);',
       'var aEnded = Continued.Clean(a.Instance!.WhenEnded, "Cell_A").Preserve();')
    .a('AC4: Cell_B is Ready', 'Continued.Seen("G1", "残りの要求 B が Ready、A は取り下げで決着");')
    .r('Within(a.Instance!.WhenEnded)', 'Within(aEnded)')
    .end('Continued.Seen("G2", "Cell_A の終わりで Cell_A が片付いている");'))

f.m('SharedAncestorLoadStartedByOther_NotCanceled', lambda b: b
    .r('() => StateIs("CellA", SceneState.PreLoading)', 'Continued.Or(() => StateIs("CellA", SceneState.PreLoading), () => Continued.NotStarted(a.Instance))')
    .b('ctsA.Cancel();', 'Continued.Premise("AC5-d: 祖先のロード中に CellA が PreLoading", StateIs("CellA", SceneState.PreLoading), true, false);',
       'var aEnded = Continued.Clean(a.Instance!.WhenEnded, "CellA").Preserve();')
    .a('await Within(b);', 'Continued.Seen("G1", "B の要求が Ready");')
    .end('Assert.That((await Within(aEnded)).Reason, Is.EqualTo(SceneEndReason.Withdrawn));',
         'Continued.Seen("G1 G2", "A の要求が決着し、CellA の終わりで片付いている");'))

# N2: 子の終わりの理由は、群の根が閉じた理由（ParentRemoved）。
f.m('MutualDemand_BothWithdrawnBeforePoNR_BothCleaned', lambda b: b
    .b('ctsParent.Cancel();', 'var pEnded = Continued.Clean(p.WhenEnded, "P", "N").Preserve();', 'var nEnded = Continued.Clean(n.WhenEnded, "N").Preserve();')
    .b('var parentEnd =', 'Continued.Seen("G1", "2 つの要求が取り下げで決着");')
    .r('Within(p.WhenEnded)', 'Within(pEnded)').r('Within(n.WhenEnded)', 'Within(nEnded)')
    .s('AC18-a: N ends Withdrawn', 'SceneEndReason.ParentRemoved')
    .end('Continued.Seen("G2 G4", "N と P の終わりの時点で、N・P の hook の対と実体が片付いている");'))
