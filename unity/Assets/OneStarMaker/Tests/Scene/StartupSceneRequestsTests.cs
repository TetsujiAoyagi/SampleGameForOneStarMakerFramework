#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 起動処理が出す Scene の要求（<see cref="StartupSceneRequests"/>）と、起動の失敗の後始末の打ち切り。
    /// 実物の Director（Unity の I/O だけ差し替え）で、投げる例外の object・戻る時点・残る Scene を見る。
    /// </summary>
    /// <remarks>
    /// 場面は結果を短い文字列で返す。"held" は片付けを gate で止めた間は戻らない事、"early" は先に戻った事、
    /// "original"・"release" は場面が投げさせた例外と同じ object を受けた事、最後の [] は戻った後に残る Scene。
    /// </remarks>
    [TestFixture]
    public sealed class StartupSceneRequestsTests : SceneOperationTestBase
    {
        private readonly List<GameObject> _roots = new();
        private readonly Dictionary<string, Exception> _unloadFaults = new(StringComparer.Ordinal);

        private IScenes Scenes => Director;

        [TearDown]
        public void DestroyRoots()
        {
            foreach (var root in _roots)
            {
                if (root != null)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            _roots.Clear();
        }

        // ─── 入口 ───

        private UniTask<ISceneInstance> StartupAdd(string id) => StartupSceneRequests.Add(Director, id, CancellationToken.None);

        private UniTask StartupRemove(ISceneInstance scene) => StartupSceneRequests.Remove(Director, scene, CancellationToken.None);

        private static async UniTask Check(string label, Func<UniTask<string>> scene, string expected)
            => Assert.That(await scene(), Is.EqualTo(expected), label);

        // ─── 場面の道具 ───

        private void Build(params (string Id, string? Parent, LoadType LoadType)[] nodes)
        {
            Director?.Dispose();
            _unloadFaults.Clear();
            BuildTree(nodes);
            var gated = Director.UnitySceneUnloadAction!;
            Director.UnitySceneUnloadAction = async id =>
            {
                await gated(id);
                if (_unloadFaults.TryGetValue(id, out var fault))
                {
                    throw fault;
                }
            };
        }

        private void OnScene(string id, Action<TestSceneBase> setup)
        {
            var previous = Factory.OnCreated;
            Factory.OnCreated = created =>
            {
                previous?.Invoke(created);
                if (created.SceneResource.Identity == id)
                {
                    setup(created);
                }
            };
        }

        private static void ExpectException(Exception failure)
        {
            // UniTask は同期に投げられた取消の例外を作り直すので、取消だけは型で見る。
            LogAssert.Expect(
                LogType.Exception,
                new Regex(failure is OperationCanceledException ? nameof(OperationCanceledException) : Regex.Escape(failure.Message)));
        }

        /// <summary>
        /// 片付けの最後の hook（OnAfterUnLoaded）で止める。Unity の Scene の unload では止められない: 読めなかった Scene では呼ばれない。
        /// 要求を出す前に呼ぶ。
        /// </summary>
        private CleanupHold HoldCleanup(string id)
        {
            var hold = new CleanupHold();
            OnScene(id, scene => scene.AfterUnLoadAction = () =>
            {
                hold.Reached = true;
                return hold.Gate.Task;
            });
            return hold;
        }

        private sealed class CleanupHold
        {
            public readonly UniTaskCompletionSource Gate = new();

            public bool Reached;
        }

        private static async UniTask<string> HeldOrEarly(UniTask task)
        {
            for (var frame = 0; frame < 3; frame++)
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            return task.Status == UniTaskStatus.Pending ? "held " : "early ";
        }

        private async UniTask<string> Result(UniTask task, Exception? original = null, Exception? release = null)
        {
            var caught = await CaptureAsync(task);
            if (caught == null)
            {
                return "returns ";
            }

            return ReferenceEquals(caught, original) ? "original "
                : ReferenceEquals(caught, release) ? "release "
                : caught.GetType().Name + " ";
        }

        private string Left(params string[] ids)
        {
            var left = new List<string>();
            foreach (var id in ids)
            {
                if (Director.ContainsScene(id))
                {
                    left.Add(id);
                }
            }

            return "[" + string.Join(",", left) + "]";
        }

        // ─── Add: 元の例外 ───

        /// <summary>hook が投げた例外は、包まれずに同じ object で届く。</summary>
        [UnityTest]
        public IEnumerator Add_HookThrows_ReturnsOriginalException() => UniTask.ToCoroutine(async () =>
        {
            foreach (var hook in new[] { "PreLoad", "OnLoaded", "OnStabled" })
            {
                await Check(hook, async () =>
                {
                    Build(("Solo", null, LoadType.OnDemand));
                    var fault = new InvalidOperationException("startup hook fault in " + hook);
                    OnScene("Solo", scene => Throw(scene, hook, fault));
                    ExpectException(fault);
                    return await Result(StartupAdd("Solo"), fault) + Left("Solo");
                }, "original []");
            }
        });

        private static void Throw(TestSceneBase scene, string hook, Exception fault)
        {
            switch (hook)
            {
                case "PreLoad":
                    scene.PreLoadAction = _ => UniTask.FromException(fault);
                    break;
                case "OnLoaded":
                    scene.LoadedAction = _ => UniTask.FromException(fault);
                    break;
                default:
                    scene.StabledAction = () => UniTask.FromException(fault);
                    break;
            }
        }

        /// <summary>
        /// 必須の子を求めた時、親か兄弟の失敗で群が片付いても、元の例外が同じ object で届く。片付けを止めている間は戻らない。
        /// </summary>
        [UnityTest]
        public IEnumerator Add_GroupFailure_ReturnsOriginalAfterCleanup() => UniTask.ToCoroutine(async () =>
        {
            await Check("(b) the parent fails before the child is Ready", async () =>
            {
                Build(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
                return await FailLoadOf("P", "P", "N");
            }, "held original []");

            await Check("(c) the parent fails after the child is Ready", async () =>
            {
                Build(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
                var fault = new InvalidOperationException("startup parent fault after the child is Ready");
                OnScene("P", scene => scene.LoadedAction = _ => UniTask.FromException(fault));
                ExpectException(fault);
                return await HoldCleanupOf("P", () => StartupAdd("N").AsUniTask(), fault) + Left("P", "N");
            }, "held original []");

            await Check("(d) the root of three levels fails", async () =>
            {
                Build(("G", null, LoadType.OnDemand), ("P", "G", LoadType.NecessaryAlways), ("N", "P", LoadType.NecessaryAlways));
                return await FailLoadOf("G", "G", "P", "N");
            }, "held original []");

            await Check("(e) a sibling fails", async () =>
            {
                Build(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways), ("S", "P", LoadType.NecessaryAlways));
                var fault = new InvalidOperationException("startup sibling fault");
                OnScene("S", scene => scene.PreLoadAction = _ => UniTask.FromException(fault));
                ExpectException(fault);
                return await HoldCleanupOf("P", () => StartupAdd("N").AsUniTask(), fault) + Left("P", "N", "S");
            }, "held original []");
        });

        /// <summary>必須の子 N を求め、root の Unity のロードを失敗させる（N はまだ Ready でない）。root の片付けを止めて見る。</summary>
        private async UniTask<string> FailLoadOf(string root, params string[] ids)
        {
            var fault = new InvalidOperationException("startup root load fault of " + root);
            var loadGate = new UniTaskCompletionSource();
            Director.SceneLoadGates[root] = loadGate;
            ExpectException(fault);
            var cleanup = HoldCleanup(root);
            var add = StartupAdd("N").AsUniTask().Preserve();
            await WaitAsync(root + " loading", () => StateIs(root, SceneState.Loading));
            loadGate.TrySetException(fault);
            await WaitAsync(root + " cleanup", () => cleanup.Reached);
            var held = await HeldOrEarly(add);
            cleanup.Gate.TrySetResult();
            return held + await Result(add, fault) + Left(ids);
        }

        /// <summary>片付けの gate を先に置いてから要求を出す（同期に失敗する場面では、要求の中で片付けまで進む）。</summary>
        private async UniTask<string> HoldCleanupOf(string id, Func<UniTask> request, Exception fault)
        {
            var cleanup = HoldCleanup(id);
            var add = request().Preserve();
            await WaitAsync(id + " cleanup", () => cleanup.Reached);
            var held = await HeldOrEarly(add);
            cleanup.Gate.TrySetResult();
            return held + await Result(add, fault);
        }

        /// <summary>
        /// (f) 別の要求が出した親が、OnDemand の子を始める前（OnLoaded）か、子の PreLoad の途中（OnStabled）に失敗した。元の例外を持つのは祖先だけである。
        /// 親の片付けが終わる前に戻らない。
        /// </summary>
        [UnityTest]
        public IEnumerator Add_AncestorOfOtherRequestFails_ReturnsAncestorException() => UniTask.ToCoroutine(async () =>
        {
            foreach (var childStarted in new[] { false, true })
            await Check("(f) child started=" + childStarted, async () =>
            {
                Build(("P", null, LoadType.OnDemand), ("D", "P", LoadType.OnDemand));
                var fault = new InvalidOperationException("startup parent fault of another request");
                var failGate = new UniTaskCompletionSource();
                async UniTask FailLater()
                {
                    await failGate.Task;
                    throw fault;
                }

                OnScene("P", scene =>
                {
                    if (childStarted)
                    {
                        scene.StabledAction = FailLater;
                    }
                    else
                    {
                        scene.LoadedAction = _ => FailLater();
                    }
                });
                OnScene("D", scene => scene.PreLoadAction = UntilCanceled);
                LogAssert.Expect(LogType.Exception, new Regex(fault.Message));
                var loadGate = new UniTaskCompletionSource();
                Director.SceneLoadGates["P"] = loadGate;
                var cleanup = UnloadGates["P"] = new UniTaskCompletionSource();
                var other = Scenes.Add("P");
                await WaitAsync("P loading", () => StateIs("P", SceneState.Loading));
                var add = StartupAdd("D").AsUniTask().Preserve();
                loadGate.TrySetResult();
                await WaitAsync("P in the hook that fails", () => childStarted ? StateIs("D", SceneState.PreLoading) : StateIs("P", SceneState.WaitLoadChildScene));
                Assert.That(Factory.WasCreated("D"), Is.EqualTo(childStarted));
                failGate.TrySetResult();
                await WaitAsync("P cleanup", () => UnloadCount("P") == 1);
                var held = await HeldOrEarly(add);
                cleanup.TrySetResult();
                var result = held + await Result(add, fault);
                await CaptureAsync(other.AsUniTask());
                await WaitAsync("P reclaimed", () => !Director.ContainsScene("P"));
                return result + Left("P", "D");
            }, "held original []");
        });

        /// <summary>
        /// 別の要求が出した親の PreLoad に合流している間に、その PreLoad が失敗した。失敗は親の回収が始まるより先に起動の Scene へ届くが、
        /// 親の片付けが終わる前に戻らない。親の hook が自分で投げた取消の例外でも、正常に戻るのは片付けの後である。
        /// </summary>
        [UnityTest]
        public IEnumerator Add_JoinedAncestorPreLoadFails_WaitsAncestorCleanup(
            [Values(LoadType.NecessaryAlways, LoadType.OnDemand)] LoadType childLoadType,
            [Values(false, true)] bool parentCancelsItself) => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", childLoadType));
            Exception fault = parentCancelsItself
                ? new OperationCanceledException("startup joined parent canceled itself")
                : new InvalidOperationException("startup joined parent fault");
            ExpectException(fault);

            await Check("the parent fails", async () => await FailJoinedPreLoad(fault, parentThrows: true),
                parentCancelsItself ? "held returns []" : "held original []");
        });

        /// <summary>
        /// 合流した親の hook は投げず、親の PreLoad が待つ兄弟が投げた時も同じである（親自身には失敗の例外が残らない）。
        /// </summary>
        [UnityTest]
        public IEnumerator Add_SiblingFailsUnderJoinedAncestor_WaitsAncestorCleanup() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.IncrementalAlways), ("S", "P", LoadType.NecessaryAlways));
            var fault = new InvalidOperationException("startup sibling fault under the joined parent");
            OnScene("S", scene => scene.PreLoadAction = _ => UniTask.FromException(fault));
            ExpectException(fault);
            await Check("the sibling fails", async () => await FailJoinedPreLoad(fault, parentThrows: false), "held original []");
        });

        /// <summary>
        /// 合流した親を作った要求 D が取り下げられ、親には別の要求が残っている間に、親の PreLoad が失敗した。
        /// どちらの例外でも親は失敗で閉じるので、片付けの終わりまで待つ。親の hook が自分で投げた取消なら、その後に正常に戻る。
        /// </summary>
        [UnityTest]
        public IEnumerator Add_JoinedAncestorOfWithdrawnRequestFails_WaitsAncestorCleanup(
            [Values(false, true)] bool parentCancelsItself) => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand), ("D", "P", LoadType.OnDemand));
            Exception fault = parentCancelsItself
                ? new OperationCanceledException("startup abandoned parent canceled itself")
                : new InvalidOperationException("startup parent fault after its creator is withdrawn");
            ExpectException(fault);
            var gate = new UniTaskCompletionSource();
            OnScene("P", scene => scene.PreLoadAction = async _ =>
            {
                await gate.Task;
                throw fault;
            });
            var cleanup = HoldCleanup("P");
            using var withdraw = new CancellationTokenSource();
            var creator = Scenes.Add("D", withdraw.Token);
            await WaitAsync("P preloading", () => StateIs("P", SceneState.PreLoading));
            var other = Scenes.Add("P");
            var add = StartupAdd("C").AsUniTask().Preserve();
            withdraw.Cancel();
            Assert.That((await creator.Outcome).Status, Is.EqualTo(SceneRequestStatus.Withdrawn));
            gate.TrySetResult();
            await WaitAsync("P cleanup", () => cleanup.Reached);
            var held = await HeldOrEarly(add);
            cleanup.Gate.TrySetResult();
            Assert.That(held + await Result(add, fault) + Left("P", "C", "D"),
                Is.EqualTo(parentCancelsItself ? "held returns []" : "held original []"));
            Assert.That((await NotReadyAsync(other)).End.Failure, Is.SameAs(fault), "the request that kept P gets the hook's own exception");
        });

        /// <summary>
        /// P を別の要求で出し、P の hook の途中で C を起動の要求で出してから、hook を進めて P の PreLoad を失敗させる。P の片付けを止めて見る。
        /// </summary>
        private async UniTask<string> FailJoinedPreLoad(Exception fault, bool parentThrows)
        {
            var gate = new UniTaskCompletionSource();
            OnScene("P", scene => scene.PreLoadAction = async _ =>
            {
                await gate.Task;
                if (parentThrows)
                {
                    throw fault;
                }
            });
            var cleanup = HoldCleanup("P");
            var other = Scenes.Add("P");
            await WaitAsync("P preloading", () => StateIs("P", SceneState.PreLoading));
            var add = StartupAdd("C").AsUniTask().Preserve();
            gate.TrySetResult();
            await WaitAsync("P cleanup", () => cleanup.Reached);
            var held = await HeldOrEarly(add);
            cleanup.Gate.TrySetResult();
            var result = held + await Result(add, fault) + Left("P", "C", "S");
            await CaptureAsync(other.AsUniTask());
            return result;
        }

        /// <summary>
        /// 起動の要求が祖先を作り、求めた Scene の PreLoad が失敗した。まだ Ready でない祖先は、誰も求めなくなって片付くので、その片付けが
        /// 終わるまで戻らない。もう Ready の祖先は残る。
        /// </summary>
        [UnityTest]
        public IEnumerator Add_ScenePreLoadFails_WaitsForTheAncestorItCreated() => UniTask.ToCoroutine(async () =>
        {
            Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
            var fault = new InvalidOperationException("startup child fault under an ancestor it created");
            var stabled = new UniTaskCompletionSource();
            OnScene("P", scene => scene.StabledAction = () => stabled.Task);
            OnScene("C", scene => scene.PreLoadAction = _ => UniTask.FromException(fault));
            ExpectException(fault);
            Assert.That(await HoldCleanupOf("P", () => StartupAdd("C").AsUniTask(), fault) + Left("P", "C"), Is.EqualTo("held original []"));
            stabled.TrySetResult();

            await Check("the ancestor is already Ready", async () =>
            {
                Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand));
                var late = new InvalidOperationException("startup child fault under a ready ancestor");
                var gate = new UniTaskCompletionSource();
                OnScene("C", scene => scene.PreLoadAction = async _ =>
                {
                    await gate.Task;
                    throw late;
                });
                ExpectException(late);
                var add = StartupAdd("C").AsUniTask().Preserve();
                await WaitAsync("P ready", () => Scenes.Find("P")?.HasReachedReady == true && StateIs("C", SceneState.PreLoading));
                gate.TrySetResult();
                return await Result(add, late) + Left("P", "C");
            }, "original [P]");
        });

        private static async UniTask UntilCanceled(CancellationToken ct)
        {
            await UniTask.WaitUntilCanceled(ct);
            ct.ThrowIfCancellationRequested();
        }

        /// <summary>片付けで解放も失敗した時は、元の例外が勝つ。隔離された名前への次の要求は、保存された解放の例外を受ける。</summary>
        [UnityTest]
        public IEnumerator Add_ReleaseFails_ReturnsOriginalReleaseException() => UniTask.ToCoroutine(async () =>
        {
            await Check("reclaim, then the quarantined name", async () =>
            {
                Build(("Solo", null, LoadType.OnDemand));
                var fault = new InvalidOperationException("startup fault before a failed release");
                var release = new InvalidOperationException("startup release fault in the reclaim");
                OnScene("Solo", scene => scene.StabledAction = () => UniTask.FromException(fault));
                _unloadFaults["Solo"] = release;
                ExpectException(release);
                ExpectException(fault);
                var first = await Result(StartupAdd("Solo"), fault, release);
                return first + await Result(StartupAdd("Solo"), fault, release) + Left("Solo");
            }, "original release [Solo]");

            await Check("removed while loading, the scene fails to release", async () =>
                await RemovedWhileLoading("Solo"), "release [Solo]");

            await Check("removed while loading, a child fails to release", async () =>
                await RemovedWhileLoading("N"), "release [N]");

            await Check("the previous generation fails to release", async () =>
            {
                Build(("Solo", null, LoadType.OnDemand));
                var release = new InvalidOperationException("startup release fault of the previous generation");
                var previous = await Within(Scenes.Add("Solo"));
                var gate = UnloadGates["Solo"] = new UniTaskCompletionSource();
                _unloadFaults["Solo"] = release;
                LogAssert.Expect(LogType.Exception, new Regex(release.Message));
                var removal = Scenes.Remove(previous);
                await WaitAsync("Solo unloading", () => UnloadCount("Solo") == 1);
                var add = StartupAdd("Solo").AsUniTask().Preserve();
                gate.TrySetResult();
                await CaptureAsync(removal.AsUniTask());
                return await Result(add, null, release) + Left("Solo");
            }, "release [Solo]");
        });

        private async UniTask<string> RemovedWhileLoading(string failing)
        {
            Build(("Solo", null, LoadType.OnDemand), ("N", "Solo", LoadType.NecessaryAlways));
            var release = new InvalidOperationException("startup release fault of " + failing);
            _unloadFaults[failing] = release;
            var loadedGate = new UniTaskCompletionSource();
            OnScene("Solo", scene => scene.LoadedAction = _ => loadedGate.Task);
            LogAssert.Expect(LogType.Exception, new Regex(release.Message));
            var add = StartupAdd("Solo").AsUniTask().Preserve();
            // 子 N の実体も読み終えた所（Solo の OnLoaded の途中）で外す。
            await WaitAsync("Solo in OnLoaded", () => StateIs("Solo", SceneState.WaitLoadChildScene) && StateIs("N", SceneState.Stable));
            Scenes.Remove("Solo");
            loadedGate.TrySetResult();
            return await Result(add, null, release) + Left("Solo", "N");
        }

        // ─── Add: 正常に戻る・祖先が外れた ───

        /// <summary>hook が自分で投げた取消の例外と、途中で外された時は、起動の失敗にしない。</summary>
        [UnityTest]
        public IEnumerator Add_HookCancelsOrSceneRemoved_ReturnsNormally() => UniTask.ToCoroutine(async () =>
        {
            foreach (var hook in new[] { "PreLoad", "OnLoaded", "OnStabled" })
            {
                await Check("own cancellation in " + hook, async () =>
                {
                    Build(("Solo", null, LoadType.OnDemand));
                    var cancel = new OperationCanceledException("startup hook canceled itself in " + hook);
                    OnScene("Solo", scene => Throw(scene, hook, cancel));
                    ExpectException(cancel);
                    return await Result(StartupAdd("Solo")) + Left("Solo");
                }, "returns []");
            }

            await Check("own cancellation of the parent after the child is Ready", async () =>
            {
                Build(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
                var cancel = new OperationCanceledException("startup parent hook canceled itself");
                OnScene("P", scene => scene.LoadedAction = _ => UniTask.FromException(cancel));
                ExpectException(cancel);
                return await Result(StartupAdd("N")) + Left("P", "N");
            }, "returns []");

            await Check("removed before the deadline", async () =>
                await RemovedInPreLoad(UntilCanceled), "returns []");

            await Check("removed before the deadline, and the hook then throws", async () =>
                await RemovedInPreLoad(async ct =>
                {
                    await UniTask.WaitUntilCanceled(ct);
                    throw new InvalidOperationException("startup hook fault after its cancellation");
                }), "returns []");

            await Check("removed while loading, returns after the removal", async () =>
            {
                Build(("Solo", null, LoadType.OnDemand));
                var gate = Director.SceneLoadGates["Solo"] = new UniTaskCompletionSource();
                var unload = UnloadGates["Solo"] = new UniTaskCompletionSource();
                var add = StartupAdd("Solo").AsUniTask().Preserve();
                await WaitAsync("Solo loading", () => StateIs("Solo", SceneState.Loading));
                Scenes.Remove("Solo");
                gate.TrySetResult();
                await WaitAsync("Solo unloading", () => UnloadCount("Solo") == 1);
                var held = await HeldOrEarly(add);
                unload.TrySetResult();
                return held + await Result(add) + Left("Solo");
            }, "held returns []");
        });

        private async UniTask<string> RemovedInPreLoad(Func<CancellationToken, UniTask> preLoad)
        {
            Build(("Solo", null, LoadType.OnDemand));
            OnScene("Solo", scene => scene.PreLoadAction = preLoad);
            var add = StartupAdd("Solo").AsUniTask().Preserve();
            await WaitAsync("Solo preloading", () => StateIs("Solo", SceneState.PreLoading));
            Scenes.Remove("Solo");
            return await Result(add) + Left("Solo");
        }

        /// <summary>失敗していない祖先が外されて出せなかった時は、Scene が出ていないので起動の失敗にする。</summary>
        [UnityTest]
        public IEnumerator Add_AncestorRemoved_ThrowsInvalidOperation() => UniTask.ToCoroutine(async () =>
        {
            await Check("the parent is removed", async () =>
            {
                Build(("P", null, LoadType.OnDemand), ("D", "P", LoadType.OnDemand));
                var parent = await Within(Scenes.Add("P"));
                OnScene("D", scene => scene.PreLoadAction = UntilCanceled);
                var add = StartupAdd("D").AsUniTask().Preserve();
                await WaitAsync("D preloading", () => StateIs("D", SceneState.PreLoading));
                await Within(Scenes.Remove(parent));
                return await Result(add) + Left("P", "D");
            }, "InvalidOperationException []");

            await Check("the parent is already leaving", async () =>
            {
                Build(("P", null, LoadType.OnDemand), ("D", "P", LoadType.OnDemand));
                var parent = await Within(Scenes.Add("P"));
                var gate = UnloadGates["P"] = new UniTaskCompletionSource();
                var removal = Scenes.Remove(parent);
                await WaitAsync("P unloading", () => UnloadCount("P") == 1);
                var result = await Result(StartupAdd("D"));
                gate.TrySetResult();
                await Within(removal);
                return result + Left("P", "D");
            }, "InvalidOperationException []");
        });

        [UnityTest]
        public IEnumerator Add_UndefinedName_ThrowsWithTheName() => UniTask.ToCoroutine(async () =>
        {
            await Check("undefined", async () =>
            {
                Build(("Solo", null, LoadType.OnDemand));
                LogAssert.ignoreFailingMessages = true;
                var caught = await CaptureAsync(StartupAdd("Missing"));
                LogAssert.ignoreFailingMessages = false;
                Assert.That(caught?.Message, Does.Contain("Missing"));
                return caught!.GetType().Name + " " + Left("Solo", "Missing");
            }, "ArgumentException []");
        });

        // ─── Add: 待つ時点と戻り値 ───

        /// <summary>(a) 必須の子が先に Ready になっても、祖先の Ready まで戻らない。戻り値は、この要求の個体。</summary>
        [UnityTest]
        public IEnumerator Add_NecessaryChild_WaitsAncestorReady() => UniTask.ToCoroutine(async () =>
        {
            await Check("(a)", async () =>
            {
                Build(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
                var gate = new UniTaskCompletionSource();
                OnScene("P", scene => scene.LoadedAction = _ => gate.Task);
                ISceneInstance? returned = null;
                async UniTask Run() => returned = await StartupAdd("N");
                var add = Run().Preserve();
                await WaitAsync("N Ready", () => Scenes.Find("N") is { HasReachedReady: true });
                var held = await HeldOrEarly(add);
                gate.TrySetResult();
                var result = await Result(add);
                Assert.That(returned, Is.SameAs(Scenes.Find("N")), "the instance of this request");
                Assert.That(returned!.IsAvailable, Is.True);
                return held + result + Left("P", "N");
            }, "held returns [P,N]");
        });

        /// <summary>既に Active でも Ready の前なら、Ready まで待つ。その後の失敗も起動の失敗にする。</summary>
        [UnityTest]
        public IEnumerator Add_ActiveBeforeReady_WaitsReady() => UniTask.ToCoroutine(async () =>
        {
            foreach (var fails in new[] { false, true })
            {
                await Check("fails=" + fails, async () =>
                {
                    Build(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
                    var fault = new InvalidOperationException("startup OnStabled fault after joining");
                    var gate = new UniTaskCompletionSource();
                    OnScene("N", scene => scene.StabledAction = async () =>
                    {
                        await gate.Task;
                        if (fails)
                        {
                            throw fault;
                        }
                    });
                    if (fails)
                    {
                        LogAssert.Expect(LogType.Exception, new Regex(fault.Message));
                    }

                    var parent = Scenes.Add("P");
                    await WaitAsync("N Stable", () => StateIs("N", SceneState.Stable));
                    var add = StartupAdd("N").AsUniTask().Preserve();
                    var held = await HeldOrEarly(add);
                    gate.TrySetResult();
                    var result = await Result(add, fault);
                    await CaptureAsync(parent.AsUniTask());
                    await WaitAsync("settled", () => Director.ContainsScene("P") != fails);
                    return held + result + Left("P", "N");
                }, fails ? "held original []" : "held returns [P,N]");
            }
        });

        // ─── 閉鎖 ───

        /// <summary>ロードの途中の閉鎖。token が取消済みなら取消、でなければ閉鎖の例外になる。</summary>
        [UnityTest]
        public IEnumerator Add_ClosedWhileLoading_ReportsClosure() => UniTask.ToCoroutine(async () =>
        {
            foreach (var canceled in new[] { true, false })
            {
                Build(("Solo", null, LoadType.OnDemand));
                Director.SceneLoadGates["Solo"] = new UniTaskCompletionSource();
                using var cts = new CancellationTokenSource();
                var add = StartupSceneRequests.Add(Director, "Solo", cts.Token).AsUniTask().Preserve();
                await WaitAsync("Solo loading", () => StateIs("Solo", SceneState.Loading));
                Close(cts, canceled);
                AssertClosure(await CaptureAsync(add), canceled);
            }
        });

        /// <summary>Ready の後の撤去を待つ間の閉鎖を、正常と読まない。</summary>
        [UnityTest]
        public IEnumerator Add_ClosedWhileWaitingRemoval_ReportsClosure() => UniTask.ToCoroutine(async () =>
        {
            foreach (var canceled in new[] { true, false })
            {
                Build(("Solo", null, LoadType.OnDemand));
                var gate = Director.SceneLoadGates["Solo"] = new UniTaskCompletionSource();
                UnloadGates["Solo"] = new UniTaskCompletionSource();
                using var cts = new CancellationTokenSource();
                var add = StartupSceneRequests.Add(Director, "Solo", cts.Token).AsUniTask().Preserve();
                await WaitAsync("Solo loading", () => StateIs("Solo", SceneState.Loading));
                Scenes.Remove("Solo");
                gate.TrySetResult();
                await WaitAsync("Solo unloading", () => UnloadCount("Solo") == 1);
                Assert.That(add.Status, Is.EqualTo(UniTaskStatus.Pending));
                Close(cts, canceled);
                AssertClosure(await CaptureAsync(add), canceled);
            }

            // 失敗の片付けを待つ間の閉鎖も、元の失敗ではなく閉鎖になる。
            Build(("Solo", null, LoadType.OnDemand));
            var fault = new InvalidOperationException("startup fault before the closure");
            OnScene("Solo", scene => scene.LoadedAction = _ => UniTask.FromException(fault));
            var cleanup = UnloadGates["Solo"] = new UniTaskCompletionSource();
            using var failureCts = new CancellationTokenSource();
            LogAssert.ignoreFailingMessages = true;
            var failed = StartupSceneRequests.Add(Director, "Solo", failureCts.Token).AsUniTask().Preserve();
            await WaitAsync("Solo cleanup", () => UnloadCount("Solo") == 1);
            Close(failureCts, true);
            cleanup.TrySetResult();
            AssertClosure(await CaptureAsync(failed), true);
        });

        private void Close(CancellationTokenSource cts, bool canceled)
        {
            // 起動処理の解放と同じ順（token の取消 → Director の閉鎖）。
            if (canceled)
            {
                cts.Cancel();
            }

            Director.Dispose();
        }

        private static void AssertClosure(Exception? caught, bool canceled)
            => Assert.That(caught, canceled ? Is.InstanceOf<OperationCanceledException>() : Is.InstanceOf<ObjectDisposedException>(), "canceled=" + canceled);

        // ─── Remove ───

        [UnityTest]
        public IEnumerator Remove_Available_WaitsAndReturnsReleaseFailure() => UniTask.ToCoroutine(async () =>
        {
            foreach (var fails in new[] { false, true })
            {
                await Check("fails=" + fails, async () =>
                {
                    Build(("Solo", null, LoadType.OnDemand));
                    var release = new InvalidOperationException("startup removal release fault");
                    var scene = await Within(Scenes.Add("Solo"));
                    var gate = UnloadGates["Solo"] = new UniTaskCompletionSource();
                    if (fails)
                    {
                        _unloadFaults["Solo"] = release;
                        LogAssert.Expect(LogType.Exception, new Regex(release.Message));
                    }

                    var remove = StartupRemove(scene).Preserve();
                    var held = await HeldOrEarly(remove);
                    gate.TrySetResult();
                    return held + await Result(remove, null, release) + Left("Solo");
                }, fails ? "held release [Solo]" : "held returns []");
            }
        });

        /// <summary>外され始めた個体でも、撤去が終わるまで戻らない。</summary>
        [UnityTest]
        public IEnumerator Remove_AlreadyLeaving_WaitsUntilRemoved() => UniTask.ToCoroutine(async () =>
        {
            foreach (var reserved in new[] { false, true })
            {
                await Check("(a) in the continuation of Add, reserved=" + reserved, async () =>
                {
                    Build(("Solo", null, LoadType.OnDemand));
                    var loadGate = Director.SceneLoadGates["Solo"] = new UniTaskCompletionSource();
                    var gate = UnloadGates["Solo"] = new UniTaskCompletionSource();
                    var returnedInReady = false;
                    var publishingReady = false;
                    async UniTask AddThenRemove()
                    {
                        var scene = await StartupSceneRequests.Add(Director, "Solo", CancellationToken.None);
                        Assert.That(publishingReady, Is.True, "still publishing Ready");
                        if (reserved)
                        {
                            Scenes.Remove(scene);
                        }

                        await StartupRemove(scene);
                        returnedInReady = publishingReady;
                    }

                    // 要求の決着の継続として走らせる（gate が無いと Add が同期に終わり、Ready の公開の外で続く）。
                    var flow = AddThenRemove().Preserve();
                    publishingReady = true;
                    loadGate.TrySetResult();
                    publishingReady = false;
                    await WaitAsync("Solo unloading", () => UnloadCount("Solo") == 1);
                    var held = await HeldOrEarly(flow);
                    gate.TrySetResult();
                    var result = await Result(flow);
                    Assert.That(returnedInReady, Is.False);
                    await WaitAsync("Solo removed", () => !Director.ContainsScene("Solo"));
                    return held + result + Left("Solo");
                }, "held returns []");
            }

            await Check("(c) closed by an ancestor while a sibling still loads", async () =>
            {
                Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand), ("S", "P", LoadType.OnDemand));
                var parent = await Within(Scenes.Add("P"));
                var scene = await Within(Scenes.Add("C"));
                var gate = Director.SceneLoadGates["S"] = new UniTaskCompletionSource();
                var ownUnload = UnloadGates["C"] = new UniTaskCompletionSource();
                var sibling = Scenes.Add("S");
                await WaitAsync("S loading", () => StateIs("S", SceneState.Loading));
                var removal = Scenes.Remove(parent);
                Assert.That(StateIs("C", SceneState.Stable), Is.False, "C starts leaving without waiting for S");
                var remove = StartupRemove(scene).Preserve();
                var held = await HeldOrEarly(remove);
                gate.TrySetResult();
                ownUnload.TrySetResult();
                var result = await Result(remove);
                Assert.That(!Director.ContainsScene("C"), Is.True, "C is gone when the startup removal returns");
                await Within(removal);
                await CaptureAsync(sibling.AsUniTask());
                return held + result + Left("P", "C", "S");
            }, "held returns []");

            await Check("(d) the removal has started", async () =>
            {
                Build(("Solo", null, LoadType.OnDemand));
                var scene = await Within(Scenes.Add("Solo"));
                var gate = UnloadGates["Solo"] = new UniTaskCompletionSource();
                var removal = Scenes.Remove(scene);
                await WaitAsync("Solo unloading", () => StateIs("Solo", SceneState.Unloading));
                var remove = StartupRemove(scene).Preserve();
                var held = await HeldOrEarly(remove);
                gate.TrySetResult();
                var result = await Result(remove);
                Assert.That(!Director.ContainsScene("Solo"), Is.True, "Solo is gone when the startup removal returns");
                await Within(removal);
                return held + result + Left("Solo");
            }, "held returns []");
        });

        /// <summary>
        /// 祖先の撤去が始まった後（ViewOut の間）に合流する。個体が終わっても、
        /// 同じ束のほかの Scene の片付けが済むまで待つ。
        /// </summary>
        [UnityTest]
        public IEnumerator Remove_OwnedByAncestorRemoval_WaitsForTheWholeSubtreeResult() => UniTask.ToCoroutine(async () =>
        {
            await Check("owned by the removal of P", async () =>
            {
                Build(("P", null, LoadType.OnDemand), ("C", "P", LoadType.OnDemand), ("S", "P", LoadType.OnDemand));
                var viewOut = new UniTaskCompletionSource();
                var afterUnload = new UniTaskCompletionSource();
                Director.RootObjectsFactory = id => id == "C" ? new[] { CreateRoot(viewOut) } : Array.Empty<GameObject>();
                OnScene("S", scene => scene.AfterUnLoadAction = () => afterUnload.Task);
                var parent = await Within(Scenes.Add("P"));
                var scene = await Within(Scenes.Add("C"));
                await Within(Scenes.Add("S"));
                var removal = Scenes.Remove(parent);
                await WaitAsync("C view out", () => CountEvents("PreUnloading:C") == 1);
                Assert.That(StateIs("C", SceneState.PreUnloading), Is.True, "leaving with P");
                var remove = StartupRemove(scene).Preserve();
                var beforeEnd = await HeldOrEarly(remove);
                viewOut.TrySetResult();
                await WaitAsync("C ended", () => !Director.ContainsScene("C"));
                var afterEnd = await HeldOrEarly(remove);
                afterUnload.TrySetResult();
                var result = await Result(remove);
                await Within(removal);
                return beforeEnd + afterEnd + result + Left("P", "C", "S");
            }, "held held returns []");
        });

        /// <summary>
        /// 終わった個体（(e) 解放の失敗で隔離、(g) 正常に外れた）の撤去は、部分木の結果が確定していればその場で、
        /// していなければ確定の後に決着する。解放の失敗は、自分の物でも子の物でも元の例外で届く。
        /// </summary>
        [UnityTest]
        public IEnumerator Remove_Quarantined_ReturnsReleaseFailureWhenSettled() => UniTask.ToCoroutine(async () =>
        {
            await Check("(e) settled", async () =>
            {
                Build(("Solo", null, LoadType.OnDemand));
                var release = FailRelease("Solo");
                var scene = await Within(Scenes.Add("Solo"));
                await CaptureAsync(Scenes.Remove(scene).AsUniTask());
                return await SettledAtOnce(StartupRemove(scene), release) + Left("Solo");
            }, "at-once release [Solo]");

            await Check("(e) unsettled", async () =>
            {
                Build(("G", null, LoadType.OnDemand), ("T", "G", LoadType.OnDemand), ("C", "T", LoadType.OnDemand));
                var release = FailRelease("T");
                var root = await Within(Scenes.Add("G"));
                var scene = await Within(Scenes.Add("T"));
                await Within(Scenes.Add("C"));
                var gate = UnloadGates["C"] = new UniTaskCompletionSource();
                var removal = Scenes.Remove(root);
                await WaitAsync("C unloading", () => UnloadCount("C") == 1);
                Assert.That(((SceneInstance)scene).IsEnded, Is.False, "T ends after its child is released");
                var remove = StartupRemove(scene).Preserve();
                var held = await HeldOrEarly(remove);
                gate.TrySetResult();
                var result = await Result(remove, null, release);
                await CaptureAsync(removal.AsUniTask());
                return held + result + Left("G", "T", "C");
            }, "held release [T]");

            foreach (var fails in new[] { true, false })
            {
                await Check("(g) settled, child fails=" + fails, async () =>
                {
                    Build(("T", null, LoadType.OnDemand), ("C", "T", LoadType.OnDemand));
                    var release = fails ? FailRelease("C") : null;
                    var scene = await Within(Scenes.Add("T"));
                    await Within(Scenes.Add("C"));
                    await CaptureAsync(Scenes.Remove(scene).AsUniTask());
                    return await SettledAtOnce(StartupRemove(scene), release) + Left("T", "C");
                }, fails ? "at-once release [C]" : "at-once returns []");

                await Check("(g) in the Removed notification, child fails=" + fails, async () =>
                {
                    Build(("T", null, LoadType.OnDemand), ("C", "T", LoadType.OnDemand));
                    var release = fails ? FailRelease("C") : null;
                    var scene = await Within(Scenes.Add("T"));
                    await Within(Scenes.Add("C"));
                    UniTask? remove = null;
                    var pendingInNotification = false;
                    OnEvent = sceneEvent =>
                    {
                        if (sceneEvent.Type == SceneEventType.Removed && sceneEvent.SceneIdentify == "T")
                        {
                            remove = StartupRemove(scene).Preserve();
                            pendingInNotification = remove.Value.Status == UniTaskStatus.Pending;
                        }
                    };
                    await CaptureAsync(Scenes.Remove(scene).AsUniTask());
                    Assert.That(remove.HasValue, Is.True);
                    return (pendingInNotification ? "held " : "early ") + await Result(remove!.Value, null, release) + Left("T", "C");
                }, fails ? "held release [C]" : "held returns []");
            }
        });

        private Exception FailRelease(string id)
        {
            var release = new InvalidOperationException("startup release fault of " + id);
            _unloadFaults[id] = release;
            LogAssert.Expect(LogType.Exception, new Regex(release.Message));
            return release;
        }

        private async UniTask<string> SettledAtOnce(UniTask remove, Exception? release)
        {
            remove = remove.Preserve();
            var atOnce = remove.Status != UniTaskStatus.Pending;
            return (atOnce ? "at-once " : "later ") + await Result(remove, null, release);
        }

        private GameObject CreateRoot(UniTaskCompletionSource viewOut)
        {
            var root = new GameObject("StartupSceneRequestsRoot");
            root.AddComponent<GatedViewOutUIView>().Gate = viewOut;
            _roots.Add(root);
            return root;
        }

        private sealed class GatedViewOutUIView : UIView
        {
            public UniTaskCompletionSource? Gate;

            public override UniTask ViewOut() => Gate?.Task ?? UniTask.CompletedTask;
        }

        // ─── 起動の失敗の後始末 ───

        /// <summary>起動処理の後始末を、実物の Director の閉鎖と組んで走らせる道具。段の名前を順に記録する。</summary>
        private sealed class FailureFlow
        {
            public readonly List<string> Steps = new();
            public readonly List<string> Logged = new();
            public readonly CancellationTokenSource Cts = new();
            public Func<UniTask> Remove = () => UniTask.CompletedTask;
            public Func<UniTask> Close = () => UniTask.CompletedTask;
            public Action DerivedCleanup = () => { };
            public Func<UniTask> NotifyPlayer = () => UniTask.CompletedTask;
            public TestableSceneDirector Director = null!;

            public int Releases { get; private set; }

            /// <summary>起動処理の解放と同じ順: token の取消 → Director の閉鎖 → 資産の解放。</summary>
            public void ReleaseAll()
            {
                Releases++;
                Steps.Add("release");
                Cts.Cancel();
                Director.Dispose();
                Steps.Add("director closed");
                Steps.Add("assets released");
            }

            public UniTask Run() => AbstractApplicationInitializer.RunStartupFailureStepsAsync(
                () => Record("remove", Remove),
                () => Record("close", Close),
                () => AbstractApplicationInitializer.RunStartupFailureHooksAsync(
                    () =>
                    {
                        Steps.Add("derived");
                        DerivedCleanup();
                    },
                    () => Record("notify", NotifyPlayer),
                    (hook, ex) => Logged.Add(hook + ": " + ex.Message),
                    Cts.Token),
                ReleaseAll,
                Cts.Token,
                (step, ex) => Logged.Add(step + ": " + ex.Message));

            private UniTask Record(string step, Func<UniTask> body)
            {
                Steps.Add(step);
                return body();
            }
        }

        private async UniTask<(FailureFlow Flow, ISceneInstance Scene)> BuildFailureFlow()
        {
            Build(("Solo", null, LoadType.OnDemand));
            var scene = await Within(Scenes.Add("Solo"));
            var flow = new FailureFlow { Director = Director };
            flow.Remove = () => StartupSceneRequests.Remove(flow.Director, scene, flow.Cts.Token);
            return (flow, scene);
        }

        /// <summary>撤去を待つ間に外側の解放が始まった。解放を重ねず、Director が閉じ終わってから資産を解放する。</summary>
        [UnityTest]
        public IEnumerator StartupFailure_ClosedDuringRemove_DoesNotReenterRelease() => UniTask.ToCoroutine(async () =>
        {
            var (flow, _) = await BuildFailureFlow();
            UnloadGates["Solo"] = new UniTaskCompletionSource();
            var run = flow.Run().Preserve();
            await WaitAsync("Solo unloading", () => UnloadCount("Solo") == 1);
            flow.ReleaseAll();
            await Within(run);

            Assert.That(flow.Releases, Is.EqualTo(1));
            Assert.That(flow.Steps, Is.EqualTo(new[] { "remove", "release", "director closed", "assets released" }));
            Assert.That(flow.Logged, Is.Empty, "the exception made by the closure is not logged");
        });

        /// <summary>どの段を待つ間に閉じても、残りの段を走らせない。</summary>
        [UnityTest]
        public IEnumerator StartupFailure_ClosedDuringStep_SkipsRemainingSteps() => UniTask.ToCoroutine(async () =>
        {
            var expected = new Dictionary<string, string[]>
            {
                ["remove"] = new[] { "remove" },
                ["close"] = new[] { "remove", "close" },
                ["notify"] = new[] { "remove", "close", "derived", "notify" },
            };
            foreach (var step in expected.Keys)
            {
                foreach (var throws in new[] { false, true })
                {
                    var (flow, _) = await BuildFailureFlow();
                    var gate = new UniTaskCompletionSource();
                    switch (step)
                    {
                        case "remove":
                            flow.Remove = () => gate.Task;
                            break;
                        case "close":
                            flow.Close = () => gate.Task;
                            break;
                        default:
                            flow.NotifyPlayer = () => gate.Task;
                            break;
                    }

                    var run = flow.Run().Preserve();
                    await WaitAsync(step + " reached", () => flow.Steps.Contains(step));
                    flow.ReleaseAll();
                    if (throws)
                    {
                        gate.TrySetException(new ObjectDisposedException(step));
                    }
                    else
                    {
                        gate.TrySetResult();
                    }

                    await Within(run);
                    var label = step + ", throws=" + throws;
                    var all = new List<string>(expected[step]) { "release", "director closed", "assets released" };
                    Assert.That(flow.Steps, Is.EqualTo(all), label);
                    Assert.That(flow.Releases, Is.EqualTo(1), label);
                }
            }
        });

        /// <summary>派生の後始末が解放を同期に走らせた時は、Player への失敗の通知も解放もしない。派生の例外は残す。</summary>
        [UnityTest]
        public IEnumerator StartupFailure_ClosedInDerivedCleanup_DoesNotNotifyPlayer() => UniTask.ToCoroutine(async () =>
        {
            foreach (var throws in new[] { false, true })
            {
                var (flow, _) = await BuildFailureFlow();
                flow.DerivedCleanup = () =>
                {
                    flow.ReleaseAll();
                    if (throws)
                    {
                        throw new InvalidOperationException("derived fault");
                    }
                };
                await Within(flow.Run());

                Assert.That(
                    flow.Steps,
                    Is.EqualTo(new[] { "remove", "close", "derived", "release", "director closed", "assets released" }),
                    "throws=" + throws);
                Assert.That(flow.Releases, Is.EqualTo(1));
                Assert.That(flow.Logged, Is.EqualTo(throws ? new[] { "derived cleanup: derived fault" } : Array.Empty<string>()));
            }
        });

        /// <summary>閉鎖が無ければ、どの段が失敗しても残りへ進み、最後に 1 回だけ解放する。</summary>
        [UnityTest]
        public IEnumerator StartupFailure_NotClosed_RunsEveryStepAndReleasesOnce() => UniTask.ToCoroutine(async () =>
        {
            var steps = new[] { "remove", "close", "derived", "notify", "release", "director closed", "assets released" };
            var (clean, _) = await BuildFailureFlow();
            await Within(clean.Run());
            Assert.That(clean.Steps, Is.EqualTo(steps));
            Assert.That(clean.Logged, Is.Empty);

            var (failing, _) = await BuildFailureFlow();
            FailRelease("Solo");
            failing.Close = () => UniTask.FromException(new InvalidOperationException("close fault"));
            failing.DerivedCleanup = () => throw new InvalidOperationException("derived fault");
            failing.NotifyPlayer = () => UniTask.FromException(new InvalidOperationException("notify fault"));
            await Within(failing.Run());
            Assert.That(failing.Steps, Is.EqualTo(steps));
            Assert.That(failing.Releases, Is.EqualTo(1));
            Assert.That(failing.Logged, Is.EqualTo(new[]
            {
                "Player first scene cleanup also failed: startup release fault of Solo",
                "Content directory cleanup after startup failure also failed: close fault",
                "derived cleanup: derived fault",
                "player content failure notification: notify fault",
            }));
        });
    }
}
