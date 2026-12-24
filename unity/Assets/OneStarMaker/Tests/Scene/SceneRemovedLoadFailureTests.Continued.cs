#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine.TestTools;
using OneStarMaker.Tests.SceneSystem.KernelWiring;

namespace OneStarMaker.Tests.SceneSystem
{
    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。
    public sealed partial class SceneRemovedLoadFailureTests
    {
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
            if (childEnds > 0)
            {
                Continued.Seen("G3", "OnPreUnLoaded を始めた子の数 = " + childEnds);
            }
        }

        private UniTaskCompletionSource BuildHeldTree_Continued(string point, string? fault)
        {
            // 回収・解放の二次例外は記録されうる。終わり方は WhenEnded と要求の結果で見る。
            LogAssert.ignoreFailingMessages = true;
            _trace.Clear();
            _counts.Clear();
            _thrown = null;
            _childrenOfP.Clear();
            _atParentRelease = "";
            BuildTree(
                ("R", null, LoadType.OnDemand),
                ("P", "R", LoadType.OnDemand),
                ("N", "P", LoadType.NecessaryAlways),
                ("M", "P", LoadType.NecessaryAlways));
            var gate = new UniTaskCompletionSource();
            if (point is "PLoad" or "NLoad")
            {
                Director.SceneLoadGates[point.Substring(0, 1)] = gate;
            }

            async UniTask Hook(string key)
            {
                Mark("begin:" + key);
                if (key == point)
                {
                    await gate.Task;
                }

                if (key == fault)
                {
                    var thrown = new InvalidOperationException("removed load failure " + key);
                    _thrown = thrown;
                    throw thrown;
                }

                Mark("end:" + key);
            }

            Factory.OnCreated = created => Configure(created, Hook);
            Director.UnitySceneUnloadAction = id =>
            {
                Mark("release:" + id);
                if (id == "P")
                {
                    _atParentRelease = ReadChildrenOfP();
                }
                
                return UniTask.CompletedTask;
            };
            return gate;
        }

        private async UniTask<Run> RunAsync_Continued(string operation, string point, string? fault)
        {
            var scenario = operation + "/" + point + "/" + (fault ?? "None");
            var gate = BuildHeldTree_Continued(point, fault);
            var root = await Within(Scenes.Add("R"));
            var request = Scenes.AddChild(root, "P");
            var p = request.Instance!;
            await WaitAsync(scenario + " held", () => IsHeldAt(point));
            var run = new Run(scenario, root, request, p, Director.GetCurrentInstance("N")!, Director.GetCurrentInstance("M")!);
            _childrenOfP.Add(run.N);
            _childrenOfP.Add(run.M);
            _leftAtLegacyReturn = "旧い Unload は正常に戻っていない";
            _cleanRemoval = null;

            async UniTaskVoid RunLegacy()
            {
                try
                {
                    await Director.UnloadScene("P");
                    _leftAtLegacyReturn = Continued.LeftOf(p, run.N, run.M);
                }
                catch (Exception)
                {
                    // 旧い Unload の正常か例外かは問わない（戻る事だけを見る）。
                }

                run.LegacyReturned = true;
            }

            switch (operation)
            {
                case "Remove":
                    run.Removal = Scenes.Remove(p);
                    _cleanRemoval = Continued.CleanOf(run.Removal, p, run.N, run.M).Preserve();
                    break;
                case "RemoveThenRoot":
                    run.Removal = Scenes.Remove(p);
                    run.RootRemoval = Scenes.Remove(root);
                    break;
                case "Legacy":
                    run.LegacyReturned = false;
                    RunLegacy().Forget();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(operation), operation, null);
            }

            await UniTask.Yield(PlayerLoopTiming.Update);
            await UniTask.Yield(PlayerLoopTiming.Update);
            gate.TrySetResult();

            var settled = await SettlesAsync(() =>
                Ended(p) && Ended(run.N) && Ended(run.M)
                && request.Status != SceneRequestStatus.Pending
                && run.LegacyReturned
                && (run.Removal == null || run.Removal.IsSettled)
                && (run.RootRemoval == null || (run.RootRemoval.IsSettled && Ended(root))));
            TestContext.WriteLine(Snapshot(scenario + " settled=" + settled + " ready=" + p.HasReachedReady));
            Assert.That(settled, Is.True, Snapshot(scenario + " did not settle"));
            return run;
        }

        [UnityTest]
        public IEnumerator Remove_DuringLoad_ThenOwnOnStabledThrows_Converges_Continued([ValueSource(nameof(Points))] string point)
            => Continued.Test(async () =>
        {
            var run = await RunAsync_Continued("Remove", point, Fault);
            await _cleanRemoval!.Value;
            AssertContinued(run, point);
            await AssertNothingLeftAsync(run, liveGenerations: 1);

            // この木では外す時点のどれでも P・N・M の Unity のロードは終わり、解放の失敗も入れないので、
            // 何も残さずに終えた実装は各世代をちょうど 1 回解放する。AssertOnce の「高々 1 回」だけでは、
            // 解放を飛ばして終端を公開する誤り（解放の記録が無いと AssertOrder も順を見ない）を見逃す。
            Continued.Premise("P の OnStabled が投げた", _thrown != null, true, point == "PStabled");
            var pEnd = await run.P.WhenEnded;
            Continued.Replaced(run.Scenario + " P reason", pEnd.Reason, SceneEndReason.Failed, SceneEndReason.Removed);
            Continued.Replaced(run.Scenario + " P failure", pEnd.Failure == null ? "null" : ReferenceEquals(pEnd.Failure, _thrown) ? "thrown" : "other", "thrown", "null");
            Assert.That(run.P.HasReachedReady, Is.False, Snapshot(run.Scenario + " P reached Ready"));
            Assert.That((await run.N.WhenEnded).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), Snapshot(run.Scenario + " N reason"));
            Assert.That((await run.M.WhenEnded).Reason, Is.EqualTo(SceneEndReason.ParentRemoved), Snapshot(run.Scenario + " M reason"));

            Assert.That(run.Request.Status, Is.EqualTo(SceneRequestStatus.NotReady), Snapshot(run.Scenario + " request status"));
            SceneNotReadyException? notReady = null;
            try
            {
                await run.Request;
            }
            catch (SceneNotReadyException ex)
            {
                notReady = ex;
            }

            Assert.That(notReady, Is.Not.Null, Snapshot(run.Scenario + " request throws SceneNotReadyException"));
            Continued.Replaced(run.Scenario + " request end", notReady!.End.Reason, SceneEndReason.Failed, SceneEndReason.Removed);

            // 決着済みなので例外なく戻る（例外ならここで test が落ちる）。
            var removed = await run.Removal!;
            Continued.Replaced(run.Scenario + " removal end", removed.Reason, SceneEndReason.Failed, SceneEndReason.Removed);

            await AssertNextGenerationReadyAsync(run);
            Continued.AssertNoOverlap();
            Continued.Seen("G1 G6", "要求と Remove が決着し、次の世代が Ready に達する");
        });

        [UnityTest]
        public IEnumerator Remove_DuringLoad_NoFault_ReachesReadyThenRemoved_Continued([ValueSource(nameof(Points))] string point)
            => Continued.Test(async () =>
        {
            var run = await RunAsync_Continued("Remove", point, null);
            await _cleanRemoval!.Value;
            AssertContinued(run, point);
            await AssertNothingLeftAsync(run, liveGenerations: 1);

            Continued.Replaced(run.Scenario + " P reached Ready", run.P.HasReachedReady, true, false);
            Continued.Replaced("要求の結果", Continued.Kind(await CaptureAsync(run.Request.AsUniTask())), "none", "NotReady:Removed");
            Assert.That(run.Request.Instance, Is.SameAs(run.P), Snapshot(run.Scenario + " request returns P"));
            var removed = await run.Removal!;
            Assert.That(removed.Reason, Is.EqualTo(SceneEndReason.Removed), Snapshot(run.Scenario + " removal end"));
            Continued.Replaced(run.Scenario + " removal reached Ready", removed.ReachedReady, true, false);

            await AssertNextGenerationReadyAsync(run);
            Continued.AssertNoOverlap();
            Continued.Seen("G1 G6", "要求と Remove が決着し、次の世代が Ready に達する");
        });

        [UnityTest]
        public IEnumerator LegacyUnload_InOnStabled_ThenOwnOnStabledThrows_Converges_Continued()
            => Continued.Test(async () =>
        {
            var run = await RunAsync_Continued("Legacy", "PStabled", Fault);
            AssertOnce(run);
            Continued.Premise("P の OnStabled が投げた", _thrown != null);
            Assert.That(Continued.LeftOf(run.P, run.N, run.M), Is.Empty, Snapshot(run.Scenario + " hook の対と実体"));
            Assert.That(_leftAtLegacyReturn, Is.Empty, Snapshot(run.Scenario + " G2: 旧い Unload の戻りの時点で片付いていない個体"));
            Assert.That(run.Request.Status, Is.Not.EqualTo(SceneRequestStatus.Pending), Snapshot(run.Scenario + " 要求の決着"));
            Continued.Seen("G1 G2 G4", "要求と旧い Unload が決着し、P・N・M が片付いている");
            await AssertNothingLeftAsync(run, liveGenerations: 1);
            await AssertNextGenerationReadyAsync(run);
            Continued.AssertNoOverlap();
            Continued.Seen("G6", "次の世代が Ready に達する");
        });
    }
}
