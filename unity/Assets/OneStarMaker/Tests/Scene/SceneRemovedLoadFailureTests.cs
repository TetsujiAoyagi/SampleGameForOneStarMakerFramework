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

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// ロード中（OnStabled の途中を含む）に IScenes.Remove で外した個体の OnStabled が投げても、撤去が有限の時間で終わり、
    /// 元の要求と Remove の結果が決着する（05-scene.md §5.14 の「有限性」）。寿命の契約の結果（Failed・ParentRemoved・
    /// SceneNotReadyException、投げなければ Ready の後に外す）は変えない。
    /// 木は Ready の R の下に P、P の NecessaryAlways の子 N・M。外す時点（point）で止め、外した後に 2 frame 待ってから開く。
    /// Remove の保留が P の閉じで N・M に立てた印を、失敗した群の回収が「別の撤去の印」と読み、来ない撤去を待ち続けた順を見張る。
    /// </summary>
    [TestFixture]
    public sealed partial class SceneRemovedLoadFailureTests : SceneOperationTestBase
    {
        /// <summary>収束を待つ上限。打ち切りではなく、止まった順を赤にするための test の待ち。</summary>
        private const int SettleFrames = 600;

        private const string Fault = "PStabled";

        // 手順が通る順。PLoad・NLoad は締切の後の Unity のロード、他は hook の中で止める。
        private static readonly string[] Points = { "PLoad", "NLoad", "NLoaded", "NStabled", "PLoaded", "PStabled" };

        private IScenes Scenes => Director;

        private readonly List<string> _trace = new();
        private readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);
        private Exception? _thrown;

        private int Count(string key) => _counts.TryGetValue(key, out var count) ? count : 0;

        private void Mark(string key)
        {
            _counts[key] = Count(key) + 1;
            _trace.Add(key);
        }

        /// <summary>R（Ready）の下に P、P の NecessaryAlways の子 N・M。point で止め、fault の hook で投げる。</summary>
        private UniTaskCompletionSource BuildHeldTree(string point, string? fault)
        {
            // 回収・解放の二次例外は記録されうる。終わり方は WhenEnded と要求の結果で見る。
            LogAssert.ignoreFailingMessages = true;
            _trace.Clear();
            _counts.Clear();
            _thrown = null;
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
                return UniTask.CompletedTask;
            };
            return gate;
        }

        private static void Configure(TestSceneBase created, Func<string, UniTask> hook)
        {
            var id = created.SceneResource.Identity;
            created.LoadedAction = _ => hook(id + "Loaded");
            created.StabledAction = () => hook(id + "Stabled");
            created.PreUnLoadAction = () => hook(id + "PreUnload");
        }

        private bool IsHeldAt(string point)
            => point is "PLoad" or "NLoad"
                ? StateIs(point.Substring(0, 1), SceneState.Loading)
                : Count("begin:" + point) == 1;

        private static async UniTask<bool> SettlesAsync(Func<bool> condition)
        {
            for (var frame = 0; frame < SettleFrames; frame++)
            {
                if (condition())
                {
                    return true;
                }

                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            return condition();
        }

        private string Snapshot(string label)
        {
            string State(string id) => Director.ContainsScene(id) ? Director.GetSceneState(id).ToString() : "(gone)";
            return label + ": P=" + State("P") + " N=" + State("N") + " M=" + State("M") + " | " + string.Join(" ", _trace) + " | " + Describe();
        }

        private static bool Ended(ISceneInstance x) => x.WhenEnded.Status == UniTaskStatus.Succeeded;

        private int FirstOf(string a, string b)
        {
            var x = _trace.IndexOf(a);
            var y = _trace.IndexOf(b);
            return x < 0 ? y : y < 0 ? x : Math.Min(x, y);
        }

        /// <summary>1 つの組の実行の結果。言明は各 test が選ぶ。</summary>
        private sealed class Run
        {
            public Run(string scenario, ISceneInstance root, SceneRequest request, ISceneInstance p, ISceneInstance n, ISceneInstance m)
            {
                Scenario = scenario;
                Root = root;
                Request = request;
                P = p;
                N = n;
                M = m;
            }

            public string Scenario { get; }
            public ISceneInstance Root { get; }
            public SceneRequest Request { get; }
            public ISceneInstance P { get; }
            public ISceneInstance N { get; }
            public ISceneInstance M { get; }
            public SceneRemoval? Removal { get; set; }
            public SceneRemoval? RootRemoval { get; set; }
            public bool LegacyReturned { get; set; } = true;
        }

        /// <summary>
        /// point で止め、operation で外し、2 frame 待ってから開き、P・N・M の終わりと要求・撤去の決着を待つ。
        /// 決着しなければ赤（待ちの上限）。
        /// </summary>
        private async UniTask<Run> RunAsync(string operation, string point, string? fault)
        {
            var scenario = operation + "/" + point + "/" + (fault ?? "None");
            var gate = BuildHeldTree(point, fault);
            var root = await Within(Scenes.Add("R"));
            var request = Scenes.AddChild(root, "P");
            var p = request.Instance!;
            await WaitAsync(scenario + " held", () => IsHeldAt(point));
            var run = new Run(scenario, root, request, p, Director.GetCurrentInstance("N")!, Director.GetCurrentInstance("M")!);

            async UniTaskVoid RunLegacy()
            {
                try
                {
                    await Director.UnloadScene("P");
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

        /// <summary>一回性: OnLoaded を正常に終えた世代は OnPreUnLoaded がちょうど 1 回、PreUnload と解放は高々 1 回。</summary>
        private void AssertOnce(Run run)
        {
            foreach (var id in new[] { "P", "N", "M" })
            {
                Assert.That(Count("begin:" + id + "PreUnload"), Is.LessThanOrEqualTo(1), Snapshot(run.Scenario + " PreUnload twice: " + id));
                if (Count("end:" + id + "Loaded") == 1)
                {
                    Assert.That(Count("begin:" + id + "PreUnload"), Is.EqualTo(1), Snapshot(run.Scenario + " OnLoaded without OnPreUnLoaded: " + id));
                }

                Assert.That(Count("release:" + id), Is.LessThanOrEqualTo(1), Snapshot(run.Scenario + " released twice: " + id));
            }
        }

        /// <summary>3 相の順: N・M の PreUnload は最初の子の解放より前。P の PreUnload は子の解放の途中に入らない。</summary>
        private void AssertOrder(Run run, bool withRoot)
        {
            var firstChildRelease = FirstOf("release:N", "release:M");
            foreach (var id in new[] { "N", "M" })
            {
                var preUnload = _trace.IndexOf("begin:" + id + "PreUnload");
                if (preUnload >= 0 && firstChildRelease >= 0)
                {
                    Assert.That(preUnload, Is.LessThan(firstChildRelease), Snapshot(run.Scenario + " a sibling was released before PreUnload of " + id));
                }
            }

            // P だけを外す時、P の終いは子孫の解放の後。R も外す時は、R の撤去が P・N・M を 1 回の 3 相で引き取る事があり、
            // その時の P の OnPreUnLoaded は最初の解放より前。どちらでも、子の解放の途中には入らない。
            var ownPreUnload = _trace.IndexOf("begin:PPreUnload");
            var lastChildRelease = Math.Max(_trace.IndexOf("release:N"), _trace.IndexOf("release:M"));
            if (ownPreUnload >= 0)
            {
                var withChildren = withRoot && ownPreUnload < firstChildRelease;
                Assert.That(withChildren || ownPreUnload > lastChildRelease, Is.True, Snapshot(run.Scenario + " P out of order"));
            }

            if (withRoot)
            {
                Assert.That(_trace.IndexOf("begin:RPreUnload"), Is.GreaterThan(Math.Max(lastChildRelease, _trace.IndexOf("release:P"))), Snapshot(run.Scenario + " R before its subtree"));
            }
        }

        /// <summary>残りが 0: 進行中の操作と撤去の所有が 0、生きている世代の数。</summary>
        private async UniTask AssertNothingLeftAsync(Run run, int liveGenerations)
        {
            await WaitAsync(run.Scenario + " nothing in flight", () => Director.InFlightOperationCount == 0 && Director.UnloadClaimCount == 0);
            Assert.That(Director.LiveGenerationCount, Is.EqualTo(liveGenerations), Snapshot(run.Scenario + " live generations"));
        }

        /// <summary>同じ名前をもう一度作れ、次の世代が Ready に達する（残りが無い）。</summary>
        private async UniTask AssertNextGenerationReadyAsync(Run run)
        {
            Factory.OnCreated = null;
            Director.SceneLoadGates.Clear();
            var next = await Within(Scenes.AddChild(run.Root, "P"));
            Assert.That(next, Is.Not.SameAs(run.P), run.Scenario + ": next generation");
            Assert.That(next.HasReachedReady, Is.True, run.Scenario + ": next generation is Ready");
        }

        /// <summary>
        /// AC1: ロード中に Remove(P) し、P の OnStabled が投げる。P・N・M が終わり、要求と Remove が決着する。
        /// P は Failed（投げた例外）で Ready に達せず、N・M は ParentRemoved、要求は SceneNotReadyException（Failed）、
        /// Remove の await は例外なく Failed の SceneEnd を返す。
        /// </summary>
        [UnityTest]
        public IEnumerator Remove_DuringLoad_ThenOwnOnStabledThrows_Converges([ValueSource(nameof(Points))] string point)
            => UniTask.ToCoroutine(async () =>
        {
            var run = await RunAsync("Remove", point, Fault);
            AssertOnce(run);
            AssertOrder(run, withRoot: false);
            await AssertNothingLeftAsync(run, liveGenerations: 1);

            // この木では外す時点のどれでも P・N・M の Unity のロードは終わり、解放の失敗も入れないので、
            // 何も残さずに終えた実装は各世代をちょうど 1 回解放する。AssertOnce の「高々 1 回」だけでは、
            // 解放を飛ばして終端を公開する誤り（解放の記録が無いと AssertOrder も順を見ない）を見逃す。
            foreach (var id in new[] { "P", "N", "M" })
            {
                Assert.That(Count("release:" + id), Is.EqualTo(1), Snapshot(run.Scenario + " released exactly once: " + id));
            }

            Assert.That(_thrown, Is.Not.Null, run.Scenario + ": OnStabled of P threw");
            var pEnd = await run.P.WhenEnded;
            Assert.That(pEnd.Reason, Is.EqualTo(SceneEndReason.Failed), Snapshot(run.Scenario + " P reason"));
            Assert.That(pEnd.Failure, Is.SameAs(_thrown), Snapshot(run.Scenario + " P failure"));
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
            Assert.That(notReady!.End.Reason, Is.EqualTo(SceneEndReason.Failed), Snapshot(run.Scenario + " request end"));

            // 決着済みなので例外なく戻る（例外ならここで test が落ちる）。
            var removed = await run.Removal!;
            Assert.That(removed.Reason, Is.EqualTo(SceneEndReason.Failed), Snapshot(run.Scenario + " removal end"));

            await AssertNextGenerationReadyAsync(run);
        });

        /// <summary>
        /// AC2: ロード中に Remove(P) し、何も投げない。P は Ready に達してから外れる（保留の消費は個体の Ready）。
        /// 要求は P を返し、Remove は Removed・ReachedReady の SceneEnd を返す。
        /// </summary>
        [UnityTest]
        public IEnumerator Remove_DuringLoad_NoFault_ReachesReadyThenRemoved([ValueSource(nameof(Points))] string point)
            => UniTask.ToCoroutine(async () =>
        {
            var run = await RunAsync("Remove", point, null);
            AssertOnce(run);
            AssertOrder(run, withRoot: false);
            await AssertNothingLeftAsync(run, liveGenerations: 1);

            Assert.That(run.P.HasReachedReady, Is.True, Snapshot(run.Scenario + " P reached Ready"));
            Assert.That(await run.Request, Is.SameAs(run.P), Snapshot(run.Scenario + " request returns P"));
            var removed = await run.Removal!;
            Assert.That(removed.Reason, Is.EqualTo(SceneEndReason.Removed), Snapshot(run.Scenario + " removal end"));
            Assert.That(removed.ReachedReady, Is.True, Snapshot(run.Scenario + " removal reached Ready"));

            await AssertNextGenerationReadyAsync(run);
        });

        /// <summary>
        /// AC3: ロード中に Remove(P) の直後に Remove(R)、P の OnStabled が投げる。外の祖先の撤去が持つ世代を回収が奪わず、
        /// 二度外さない。R も終わり、R の PreUnload は部分木の最後の解放より後、生きている世代は 0。
        /// </summary>
        [UnityTest]
        public IEnumerator RemoveThenRoot_DuringLoad_ThenOwnOnStabledThrows_Converges([ValueSource(nameof(Points))] string point)
            => UniTask.ToCoroutine(async () =>
        {
            var run = await RunAsync("RemoveThenRoot", point, Fault);
            AssertOnce(run);
            AssertOrder(run, withRoot: true);
            await AssertNothingLeftAsync(run, liveGenerations: 0);
        });

        /// <summary>
        /// AC4: P の OnStabled の途中に旧い UnloadScene("P")、その OnStabled が投げる。撤去の所有を持つ群の中の撤去が持つ世代を、
        /// 回収が奪わず二度外さない。旧い Unload の撤去は OnStabled の戻りを待たないので、P の終わりの理由は Removed にも
        /// Failed にもなる。理由・要求の状態・例外は言明しない。
        /// </summary>
        [UnityTest]
        public IEnumerator LegacyUnload_InOnStabled_ThenOwnOnStabledThrows_Converges()
            => UniTask.ToCoroutine(async () =>
        {
            var run = await RunAsync("Legacy", "PStabled", Fault);
            AssertOnce(run);
            await AssertNothingLeftAsync(run, liveGenerations: 1);
        });
    }
}
