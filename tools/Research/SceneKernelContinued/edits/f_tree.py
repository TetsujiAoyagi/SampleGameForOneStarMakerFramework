f = File('OneStarMaker/Tests/Scene/SceneTreeClosureTests.cs')
f.m('ParentRemove_ChildFailsAfterDeadline_ReclaimEndsChild', lambda b: b
    .a('var removal = Scenes.Remove(p);', 'var clean = Continued.Clean(removal, "P", "C", "N").Preserve();',
       'Continued.ExpectLog(false, true, LogType.Error, new Regex("a stage that returned after the close of C .*ss2 p1-1 loaded fault"));')
    .a('": the child request fails"', 'await Within(clean);',
       'Continued.Premise(label + ": C の OnLoaded が、P の撤去の後に投げた", loadedGate.Task.Status == UniTaskStatus.Succeeded);',
       'Continued.Seen("G1 G2 G4 G5", label + ": 要求が決着し、C が P より先に終わり、P の決着の時点で全部片付いている");'))

f.m('ParentRemove_ConsumesChildPendingUnloadOnce', lambda b: b
    .s('the legacy pending unload is set', 'false')
    .r('await Within(removal);', 'await Within(Continued.Clean(removal, "P", "C"));')
    .s('Assert.That(CountEvents("Removed:C")', '0')
    .end('Assert.That(CountEvents("Removed:C") + CountEvents("CancelCleanedUp:C"), Is.EqualTo(1), "G4: C の終わりは 1 回");',
         'Continued.Seen("G2 G4 G5", "C が P より先に終わり、P の決着の時点で片付いている");'))

# 閉じかけの親の代わりの検査（計画 §3）
f.raw('''
        [UnityTest]
        public IEnumerator ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent_Substitute() => Continued.Test(async () =>
        {
            Build(
                ("C", null, LoadType.OnDemand),
                ("N", "C", LoadType.NecessaryAlways),
                ("Y", "N", LoadType.OnDemand));
            var gate = Gate("C");
            var cUnload = new UniTaskCompletionSource();
            UnloadGates["C"] = cUnload;
            var nExit = new UniTaskCompletionSource();
            var nExitEntered = false;
            OnCreate("N", scene => scene.AfterUnLoadAction = () =>
            {
                nExitEntered = true;
                return nExit.Task;
            });
            using var cts = new CancellationTokenSource();
            var addC = Scenes.Add("C", cts.Token);
            await WaitAsync("F1 C loading", () => StateIs("C", SceneState.Loading));
            var c = addC.Instance!;
            var n = Director.GetCurrentInstance("N")!;
            cts.Cancel();
            Continued.Replaced("取り下げの直後の N.IsClosing（合否に入れない記録）", n.IsClosing, false, true);
            Assert.That(await CaptureAsync(addC.AsUniTask()), Is.InstanceOf<OperationCanceledException>(), "G1: C の要求が取り下げで決着");
            var ended = Continued.Clean(c.WhenEnded, "C", "N").Preserve();

            // (A) N の OnAfterUnLoaded の途中。C も N も閉じていて、まだ終わっていない。
            gate.TrySetResult();
            await WaitAsync("(A) N の OnAfterUnLoaded", () => nExitEntered);
            Continued.Premise("(A) C も N も閉じていて、終わっていない",
                c.IsClosing && n.IsClosing && !Continued.IsEnded(c) && !Continued.IsEnded(n));
            Assert.That(Continued.Kind(await CaptureAsync(Scenes.AddChild(n, "Y").AsUniTask())), Is.EqualTo("Rejected:ParentLeaving"), "G8 (A): AddChild(N, Y)");
            Assert.That(Continued.Kind(await CaptureAsync(Scenes.Add("Y").AsUniTask())), Is.EqualTo("Rejected:ParentLeaving"), "G8 (A): Add(Y)");
            Continued.Seen("G1 G8", "(A) 2 つの入口がどちらも ParentLeaving で拒む");

            // (B) N が終わり、C の実体の unload の途中。
            nExit.TrySetResult();
            await WaitAsync("(B) C の unload", () => UnloadCount("C") == 1);
            Continued.Premise("(B) C は閉じていて終わっていない。N は終わっている", c.IsClosing && !Continued.IsEnded(c) && Continued.IsEnded(n));
            Assert.That(Continued.Kind(await CaptureAsync(Scenes.AddChild(n, "Y").AsUniTask())), Is.EqualTo("Rejected:ParentEnded"), "G8 (B): AddChild(N, Y)");
            Assert.That(Continued.Kind(await CaptureAsync(Scenes.Add("Y").AsUniTask())), Is.EqualTo("Rejected:ParentLeaving"), "G8 (B): Add(Y)");
            Continued.Seen("G8", "(B) 2 つの入口がどちらも拒む");

            cUnload.TrySetResult();
            Assert.That((await Within(ended)).Reason, Is.EqualTo(SceneEndReason.Withdrawn), "C は取り下げで終わる");
            await HoldAsync("最後", () => !Director.ContainsScene("C") && !Director.ContainsScene("N") && !Director.ContainsScene("Y"));
            Assert.That(Created("Y"), Is.EqualTo(0), "G8: Y は 1 度も作られない");
            Continued.Seen("G2 G8", "C の終わりの時点で C・N が片付き、Y は作られない");
        });
''')

# Δ1・Δ7: ロード中に閉じた L は OnStabled に入らないので、相互の待ちは起きえない。
f.m('LateActiveChild_StabledAwaitsParentRemoval_Converges', lambda b: b
    .a('var removal = Scenes.Remove(p);', 'var clean = Continued.Clean(removal, "P", "L").Preserve();')
    .r('() => hookEntered);', 'Continued.Or(() => hookEntered, () => Continued.IsEnded(l)));')
    .b('await HoldAsync(label + " hook awaiting"', 'Continued.Premise(label + ": L の OnStabled に入った", hookEntered, true, false);')
    .r('() => hookReturned);', 'Continued.Or(() => hookReturned, () => Continued.IsEnded(l)));')
    .a('await WaitAsync(label + " hook returned"', 'Continued.Replaced(label + ": hook の待ちが戻った", hookReturned, true, false);', 'await Within(clean);')
    .a('lEnd.Reason', 'Assert.That(await CaptureAsync(addL.AsUniTask()), Is.InstanceOf<SceneNotReadyException>(), label + ": L の要求が決着");',
       'Continued.Seen("G1 G2", label + ": 要求と撤去が決着し、L・P が片付いている");'))

f.m('StuckDrain_SnapshotShowsSubtreeAndReservations', lambda b: b
    .r('            Scenes.AddChild(p, "C");\n', '            var addC = Scenes.AddChild(p, "C");\n')
    .s('AC13: C is reserved by the parent removal', 'false')
    .r('await Within(removal);', 'await Within(Continued.Clean(removal, "P", "C"));\n            Assert.That(await CaptureAsync(addC.AsUniTask()), Is.InstanceOf<SceneNotReadyException>(), "C の要求が決着");\n            Continued.Seen("G2", "P の決着の時点で C・P が片付いている");')
    .r('await CaptureAsync(Scenes.Remove(p2).AsUniTask());', 'Assert.That(await CaptureAsync(Scenes.Remove(p2).AsUniTask()), Is.InstanceOf<SceneReleaseFailedException>(), "G7: 子の解放の失敗が、親の Remove で出る");')
    .end('Continued.Seen("G7", "解放の失敗が、Remove の例外・ReleaseFailed の終わり・隔離の行で出る");'))

# N11: 受理の時に親へ結ばれ、親の Ready で始まる（表示の待ちの中）。表示を終えるまで C は終わらないので、P の決着の待ちを、表示を終えた後へ移す（S5）。
f.m('ParentRemove_WaitsChild_LineageOnlyAdmission', lambda b: b
    .s('admitted with Lineage only', '"P"', control='"null"', actual='c!.Parent == null ? "null" : c.Parent.Identity')
    .a('var removal = Scenes.Remove(p);', 'var clean = Continued.Clean(removal, "P", "C").Preserve();')
    .s('the admitted generation ends in the synchronous closing section', 'false')
    .r('''            var end = await Within(removal);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(0));

''', '')
    .a('display.ShowGate.TrySetResult();', 'var end = await Within(clean);', 'Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));',
       'Assert.That(Ended(c), Is.True, "G2: P の決着の時点で C が終わっている");', 'Assert.That(Director.LiveGenerationCount, Is.EqualTo(0));')
    .s('the legacy OnDemand request ends with the legacy type', '"none"', control='"Canceled"', actual='Continued.Kind(legacyFailure)')
    .s('no factory for C', '1')
    .end('Continued.Seen("G1 G2 G8", "旧い Add が決着し、P の決着の時点で片付き、閉じた後に何も作り直さない");'))

f = File('OneStarMaker/Tests/Scene/SceneUpdateActivationGateTests.cs')
f.m('Removal_ViewOutInProgress_KeepsGateClosed', lambda b: b
    .s('the lifecycle state is still Stable during ViewOut', 'false')
    .r('var removal = Scenes.Remove(a);', 'var removal = Continued.Clean(Scenes.Remove(a), "A").Preserve();')
    .a('AC3: A is removed', 'Continued.Seen("G2", "A の決着の時点で片付いている");'))
# 代わりの検査: 候補は、ロードしていない A の unload を呼ばない。両側の取消の掃除が通る ReleaseScene で失敗させる。
f.m('ReleaseFailed_OnCancelCleanup_DoesNotBlockOtherScenesActivation', lambda b: b
    .r('            BuildTree(("A", null, LoadType.OnDemand), ("B", null, LoadType.OnDemand));\n', '')
    .r('            FailUnityUnload("A", fault);\n', '')
    .b('using var host = new UpdateSystemHost();',
       'var fault = new InvalidOperationException("gate test: A cancel cleanup unload fault");', 'var assets = new ReleaseSceneFault(AssetManagement, "A", fault);',
       'DirectorAssets = assets;', 'BuildTree(("A", null, LoadType.OnDemand), ("B", null, LoadType.OnDemand));', 'DirectorAssets = null;')
    .r('            host.BindSceneDirector(Director);\n            var fault = new InvalidOperationException("gate test: A cancel cleanup unload fault");\n', '            host.BindSceneDirector(Director);\n')
    .r('await CaptureAsync(Scenes.Remove(a).AsUniTask().AsUniTask());', '''var removeFailure = await CaptureAsync(Scenes.Remove(a).AsUniTask().AsUniTask());
            Assert.That(removeFailure, Is.InstanceOf<SceneReleaseFailedException>(), "G7: Remove(A)");
            Assert.That(removeFailure!.InnerException, Is.SameAs(fault), "G7: 中の例外");''')
    .r('await CaptureAsync(addA.AsUniTask().AsUniTask());', 'Assert.That(await CaptureAsync(addA.AsUniTask().AsUniTask()), Is.InstanceOf<SceneNotReadyException>(), "A の要求が決着");')
    .a('AC1b: A ends ReleaseFailed', 'Assert.That(Continued.Kind(await CaptureAsync(Scenes.Add("A").AsUniTask().AsUniTask())), Is.EqualTo("Rejected:ReleaseFailed"), "G7: 次の Add(A) は拒む");')
    .a('AC1b: A did not go through the removal', 'Continued.Premise("A の ReleaseScene が 1 回投げた", assets.Thrown == 1);',
       'Continued.Premise("A は LoadCanceled を通り、PreUnloading を通っていない", CountEvents("LoadCanceled:A") > 0 && CountEvents("PreUnloading:A") == 0);')
    .end('Continued.Seen("G7", "解放の失敗が、Remove の例外・終わりの理由・次の Add の拒否で出て、B の Element は動き始める");')
    , new='ReleaseFailed_OnCancelCleanup_DoesNotBlockOtherScenesActivation_Substitute')

f = File('OneStarMaker/Tests/Scene/SceneRemovedLoadFailureTests.cs')
f.raw('''
        private readonly List<ISceneInstance> _childrenOfP = new();
        private string _atParentRelease = "";
        private string _leftAtLegacyReturn = "";
        private UniTask<SceneEnd>? _cleanRemoval;

        /// <summary>P の解放に入った時に、まだ終わっていないか片付いていない N・M（無ければ "|"）。</summary>
        private string ReadChildrenOfP()
            => string.Join(",", _childrenOfP.FindAll(x => !Continued.IsEnded(x)).ConvertAll(x => x.Identity)) + "|" + Continued.LeftOf(_childrenOfP.ToArray());

        /// <summary>
        /// (1) 到達した段から決まる保証と、(2) どの段に到達するかの予測（計画 §3）。対照は、どの時点でも N・M・P が全部到達する。
        /// 候補は、閉じた後に次の段を始めない。
        /// </summary>
        private void AssertContinued(Run run, string point)
        {
            // (1)
            Assert.That(Continued.LeftOf(run.P, run.N, run.M), Is.Empty, Snapshot(run.Scenario + " G2 G4: hook の対と実体"));
            var firstChildRelease = FirstOf("release:N", "release:M");
            var childEnds = 0;
            foreach (var id in new[] { "P", "N", "M" })
            {
                var loaded = SceneLedger.LoadedCount(id);
                Assert.That(loaded, Is.LessThanOrEqualTo(1), Snapshot(run.Scenario + " loaded twice: " + id));
                Assert.That(Count("release:" + id), Is.InRange(loaded, 1), Snapshot(run.Scenario + " G2: ロードに成功した個体の解放はちょうど 1 回: " + id));
                var ends = Count("end:" + id + "Loaded");
                Assert.That(Count("begin:" + id + "PreUnload"), Is.InRange(ends, 1), Snapshot(run.Scenario + " OnLoaded を終えた個体の OnPreUnLoaded はちょうど 1 回: " + id));
            }

            foreach (var id in new[] { "N", "M" })
            {
                if (Count("begin:" + id + "PreUnload") == 0)
                {
                    continue; // 到達しなかった事は、下の (2) が言明する。
                }

                childEnds++;
                Assert.That(firstChildRelease, Is.GreaterThanOrEqualTo(0), Snapshot(run.Scenario + " G3: 子の解放の記録が無い"));
                Assert.That(_trace.IndexOf("begin:" + id + "PreUnload"), Is.LessThan(firstChildRelease), Snapshot(run.Scenario + " G3: 兄弟の解放が、OnPreUnLoaded より先: " + id));
            }

            Assert.That(Count("release:P"), Is.EqualTo(1), Snapshot(run.Scenario + " P の解放"));
            Assert.That(_atParentRelease, Is.EqualTo("|"), Snapshot(run.Scenario + " G5: P の解放に入った時に、子が残っている"));
            if (Count("begin:PPreUnload") == 1)
            {
                Assert.That(_trace.IndexOf("begin:PPreUnload"), Is.GreaterThan(Math.Max(_trace.IndexOf("release:N"), _trace.IndexOf("release:M"))),
                    Snapshot(run.Scenario + " P の OnPreUnLoaded は、子の最後の解放より後"));
            }

            Continued.Seen("G2 G4 G5", "ロードに成功した個体の解放と、hook の対がちょうど 1 回。P の解放の時に N・M が終わっている");

            // (2)
            string Of(Func<string, int> read) => read("N") + "/" + read("M") + "/" + read("P");
            Continued.Replaced("実体のロードの成功 N/M/P", Of(SceneLedger.LoadedCount), "1/1/1", point == "PLoad" ? "0/0/1" : "1/1/1");
            Continued.Replaced("OnLoaded の終わり N/M/P", Of(id => Count("end:" + id + "Loaded")), "1/1/1",
                point switch { "PLoad" => "0/0/0", "NLoad" => "0/1/0", "NLoaded" => "1/1/0", "NStabled" => "1/1/0", _ => "1/1/1" });
            Continued.Premise("G3 を見られる（N か M の OnPreUnLoaded が在る）", childEnds > 0, true, point != "PLoad");
            Continued.Seen("G3", "OnPreUnLoaded を始めた子の数 = " + childEnds);
        }
''')
f.m('BuildHeldTree', lambda b: b
    .a('_thrown = null;', '_childrenOfP.Clear();', '_atParentRelease = "";')
    .a('Mark("release:" + id);', 'if (id == "P")', '{', '    _atParentRelease = ReadChildrenOfP();', '}', ''))
f.m('RunAsync', lambda b: b
    .r('= BuildHeldTree(', '= BuildHeldTree_Continued(')
    .a('var run = new Run(', '_childrenOfP.Add(run.N);', '_childrenOfP.Add(run.M);', '_leftAtLegacyReturn = "旧い Unload は正常に戻っていない";', '_cleanRemoval = null;')
    .a('await Director.UnloadScene("P");', '_leftAtLegacyReturn = Continued.LeftOf(p, run.N, run.M);')
    .r('''                    run.Removal = Scenes.Remove(p);
                    break;''', '''                    run.Removal = Scenes.Remove(p);
                    _cleanRemoval = Continued.CleanOf(run.Removal, p, run.N, run.M).Preserve();
                    break;'''))

def removed(b):
    return (b.r('await RunAsync(', 'await RunAsync_Continued(')
            .r('            AssertOnce(run);\n            AssertOrder(run, withRoot: false);\n', '            await _cleanRemoval!.Value;\n            AssertContinued(run, point);\n')
            .end('Continued.AssertNoOverlap();', 'Continued.Seen("G1 G6", "要求と Remove が決着し、次の世代が Ready に達する");'))

f.m('Remove_DuringLoad_ThenOwnOnStabledThrows_Converges', lambda b: removed(b)
    .r('''            foreach (var id in new[] { "P", "N", "M" })
            {
                Assert.That(Count("release:" + id), Is.EqualTo(1), Snapshot(run.Scenario + " released exactly once: " + id));
            }

''', '')
    .r('Assert.That(_thrown, Is.Not.Null, run.Scenario + ": OnStabled of P threw");', 'Continued.Premise("P の OnStabled が投げた", _thrown != null, true, point == "PStabled");')
    .s('" P reason")', 'SceneEndReason.Removed')
    .s('" P failure")', '"null"', control='"thrown"', actual='pEnd.Failure == null ? "null" : ReferenceEquals(pEnd.Failure, _thrown) ? "thrown" : "other"')
    .s('" request end")', 'SceneEndReason.Removed')
    .s('" removal end")', 'SceneEndReason.Removed'))
f.m('Remove_DuringLoad_NoFault_ReachesReadyThenRemoved', lambda b: removed(b)
    .s('" P reached Ready")', 'false')
    .r('Assert.That(await run.Request, Is.SameAs(run.P), Snapshot(run.Scenario + " request returns P"));',
       'Continued.Replaced("要求の結果", Continued.Kind(await CaptureAsync(run.Request.AsUniTask())), "none", "NotReady:Removed");\n            Assert.That(run.Request.Instance, Is.SameAs(run.P), Snapshot(run.Scenario + " request returns P"));')
    .s('" removal reached Ready")', 'false'))
f.m('LegacyUnload_InOnStabled_ThenOwnOnStabledThrows_Converges', lambda b: b
    .r('await RunAsync(', 'await RunAsync_Continued(')
    .a('AssertOnce(run);', 'Continued.Premise("P の OnStabled が投げた", _thrown != null);',
       'Assert.That(Continued.LeftOf(run.P, run.N, run.M), Is.Empty, Snapshot(run.Scenario + " hook の対と実体"));',
       'Assert.That(_leftAtLegacyReturn, Is.Empty, Snapshot(run.Scenario + " G2: 旧い Unload の戻りの時点で片付いていない個体"));',
       'Assert.That(run.Request.Status, Is.Not.EqualTo(SceneRequestStatus.Pending), Snapshot(run.Scenario + " 要求の決着"));',
       'Continued.Seen("G1 G2 G4", "要求と旧い Unload が決着し、P・N・M が片付いている");')
    .end('await AssertNextGenerationReadyAsync(run);', 'Continued.AssertNoOverlap();', 'Continued.Seen("G6", "次の世代が Ready に達する");'))
