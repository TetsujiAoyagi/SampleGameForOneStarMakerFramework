#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 閉鎖の順: 寿命を閉じる → hook の取消を頼む → 残った SceneBase を破棄する → 決着を渡す。<c>Dispose()</c> から戻った時には全部済んでいて、
    /// 閉鎖の後に始まる段は無い。閉鎖が通知・継続・factory・<c>Dispose(bool)</c> の中から来ても同じである。
    /// </summary>
    [TestFixture]
    public sealed class SceneDirectorCloseOrderTests : SceneOperationTestBase
    {
        /// <summary>作った SceneBase ごとの、Dispose(bool) に入った回数と、終わった回数。</summary>
        private readonly Dictionary<TestSceneBase, (int Entered, int Left)> _disposals = new();
        private readonly List<string> _startedAfterClose = new();
        private bool _closed;

        private IScenes Scenes => Director;

        /// <summary>閉鎖の token で同期に戻る hook が在り、それが戻れば自分や兄弟の次の段が始まる形。閉鎖の後に始まる段は 0。</summary>
        [UnityTest]
        public IEnumerator HooksReturningOnClosure_StartNothing([Values(false, true)] bool whileLeaving) => UniTask.ToCoroutine(async () =>
        {
            BuildTracked(("P", null, LoadType.OnDemand), ("A", "P", LoadType.NecessaryAlways), ("B", "P", LoadType.NecessaryAlways));
            Func<UniTask> untilClosed = () => UniTask.WaitUntilCanceled(Scenes.Closed, completeImmediately: true);
            OnScene("A", scene =>
            {
                if (whileLeaving)
                {
                    scene.PreUnLoadAction = untilClosed;
                }
                else
                {
                    scene.PreLoadAction = _ => untilClosed();
                }
            });
            var add = Scenes.Add("P");
            SceneRemoval? removal = null;
            if (whileLeaving)
            {
                removal = Scenes.Remove(await Within(add));
                await WaitAsync("B waits for A's hook", () => Factory.GetCreated("A").PreUnLoadCalled && Factory.GetCreated("B").PreUnLoadCalled);
                Assert.That(UnloadCount("B"), Is.Zero);
            }
            else
            {
                await WaitAsync("A holds the tree", () => StateIs("A", SceneState.PreLoading) && StateIs("B", SceneState.PreLoaded));
            }

            Close();
            AssertAllClosed();
            Assert.That(add.Status, Is.Not.EqualTo(SceneRequestStatus.Pending));
            Assert.That(removal == null || removal.IsSettled, Is.True);
            await HoldAsync("nothing starts later", () => _startedAfterClose.Count == 0 && Director.OpenStageCount == 0);
        });

        public enum CloseFrom
        {
            Notice,
            WhenEnded,
            Factory,
        }

        [UnityTest]
        public IEnumerator CloseFromInside_FinishesBeforeItReturns([Values] CloseFrom from) => UniTask.ToCoroutine(async () =>
        {
            BuildTracked(("Stay", null, LoadType.OnDemand), ("Loading", null, LoadType.OnDemand), ("Leaving", null, LoadType.OnDemand),
                ("Trigger", null, LoadType.OnDemand));
            await Within(Scenes.Add("Stay"));
            var trigger = from == CloseFrom.WhenEnded ? await Within(Scenes.Add("Trigger")) : null;
            var leaving = await Within(Scenes.Add("Leaving"));
            var unload = UnloadGates["Leaving"] = new UniTaskCompletionSource();
            var removal = Scenes.Remove(leaving);
            var load = Director.SceneLoadGates["Loading"] = new UniTaskCompletionSource();
            var loading = Scenes.Add("Loading");
            await WaitAsync("both are held", () => StateIs("Loading", SceneState.Loading) && StateIs("Leaving", SceneState.Unloading));

            var settledAtReturn = false;
            var closes = 0;
            void CloseInside()
            {
                closes++;
                Close();
                settledAtReturn = removal.IsSettled && loading.Status != SceneRequestStatus.Pending && leaving.WhenEnded.Status != UniTaskStatus.Pending;
                if (from != CloseFrom.Factory)
                {
                    AssertAllClosed();
                }
            }

            SceneRequest? last = null;
            switch (from)
            {
                case CloseFrom.Notice:
                    OnEvent = sceneEvent =>
                    {
                        if (closes == 0 && IsState(sceneEvent, SceneState.PreLoaded, "Trigger"))
                        {
                            CloseInside();
                        }
                    };
                    last = Scenes.Add("Trigger");
                    break;
                case CloseFrom.WhenEnded:
                    async UniTaskVoid AfterEnd()
                    {
                        await trigger!.WhenEnded;
                        CloseInside();
                    }

                    AfterEnd().Forget();
                    Scenes.Remove(trigger!);
                    break;
                default:
                    OnScene("Trigger", _ => CloseInside());
                    last = Scenes.Add("Trigger");
                    break;
            }

            await WaitAsync("closed", () => closes == 1);
            Assert.That(settledAtReturn, Is.True, "every request and removal settled before Dispose returned");
            Assert.That(last == null || last.Status != SceneRequestStatus.Pending, Is.True);
            unload.TrySetResult();
            load.TrySetResult();
            await WaitAsync("the held stages return", () => Director.OpenStageCount == 0);
            AssertAllClosed();
            Assert.That(_startedAfterClose, Is.Empty);
        });

        public enum Inside
        {
            /// <summary>factory の中で別の要求の token を取り消し、その待ち手が閉じる。</summary>
            FactoryCancelsAnother,

            /// <summary>撤去の Dispose(bool) の中で別の要求の token を取り消し、その待ち手が閉じる。</summary>
            DisposeCancelsAnother,

            /// <summary>撤去の Dispose(bool) の中で直接閉じる。</summary>
            DisposeCloses,
        }

        [UnityTest]
        public IEnumerator CloseInsideUserCode_DisposesEverySceneOnce([Values] Inside inside) => UniTask.ToCoroutine(async () =>
        {
            BuildTracked(("A", null, LoadType.OnDemand), ("B", null, LoadType.OnDemand), ("Waiting", null, LoadType.OnDemand));
            OnScene("Waiting", scene => scene.PreLoadAction = _ => UniTask.Never(CancellationToken.None));
            using var cts = new CancellationTokenSource();
            var waiting = Scenes.Add("Waiting", cts.Token);
            async UniTaskVoid CloseWhenWithdrawn()
            {
                await waiting.Outcome;
                if (!_closed)
                {
                    Close();
                }
            }

            CloseWhenWithdrawn().Forget();
            await Within(Scenes.Add("B"));
            var b = Factory.GetCreated("B");
            Action act = inside == Inside.DisposeCloses ? Close : cts.Cancel;
            if (inside == Inside.FactoryCancelsAnother)
            {
                OnScene("A", _ => act());
                var add = Scenes.Add("A");
                await WaitAsync("closed", () => _closed && add.Status != SceneRequestStatus.Pending);
                AssertAllClosed();
                await HoldAsync("nothing starts later", () => _startedAfterClose.Count == 0);
                return;
            }

            var instance = await Within(Scenes.Add("A"));
            var a = Factory.GetCreated("A");
            var insideDispose = a.DisposeAction!;
            a.DisposeAction = () =>
            {
                _disposals[a] = (_disposals[a].Entered + 1, _disposals[a].Left);
                act();
                _disposals[a] = (_disposals[a].Entered, _disposals[a].Left + 1);
            };
            Assert.That(insideDispose, Is.Not.Null);

            // 1 つ目の時点: A の Remove の継続。B の破棄は済み、A の Dispose(bool) は 1 回入って、まだ終わっていない。
            (int Entered, int Left)? aAtSettle = null;
            (int Entered, int Left)? bAtSettle = null;
            var removal = Scenes.Remove(instance);
            async UniTaskVoid OnSettled()
            {
                try { await removal; }
                catch (ObjectDisposedException) { }
                aAtSettle = _disposals[a];
                bAtSettle = _disposals[b];
            }

            if (removal.IsSettled)
            {
                Assert.Fail("the removal must be observed while it settles; hold it before Dispose(bool)");
            }

            OnSettled().Forget();
            _hold!.TrySetResult();
            await WaitAsync("the removal settles", () => aAtSettle != null);
            Assert.That(bAtSettle, Is.EqualTo((1, 1)), "the other scene was disposed before the settlement");
            Assert.That(aAtSettle!.Value.Entered, Is.EqualTo(1));
            if (inside == Inside.DisposeCloses)
            {
                Assert.That(aAtSettle.Value.Left, Is.Zero, "the scene that closes is inside its own Dispose(bool)");
            }

            // 2 つ目の時点: 外側の Dispose(bool) が戻った後。
            await WaitAsync("the outer Dispose(bool) returned", () => _disposals[a].Left == 1);
            AssertAllClosed();
            await HoldAsync("nothing starts later", () => _startedAfterClose.Count == 0);
        });

        private UniTaskCompletionSource? _hold;

        /// <summary>
        /// 実体のロードを止めて同じ個体を待つ Add を 2 本作り、Ready の通知の中から閉じる。どちらの継続に入った時にも、破棄は 1 回済んでいる。
        /// 閉鎖の token で戻った hook が、破棄の前に Add・Remove を呼んでも同じである。
        /// </summary>
        [UnityTest]
        public IEnumerator CloseInReadyNotice_DisposesBeforeTheWaitersContinue([Values(false, true)] bool hookCallsBack) => UniTask.ToCoroutine(async () =>
        {
            BuildTracked(("A", null, LoadType.OnDemand), ("Hooked", null, LoadType.OnDemand), ("Other", null, LoadType.OnDemand));
            SceneRequest? fromHook = null;
            if (hookCallsBack)
            {
                OnScene("Hooked", scene => scene.PreLoadAction = async _ =>
                {
                    await UniTask.WaitUntilCanceled(Scenes.Closed, completeImmediately: true);
                    fromHook = Scenes.Add("Other");
                    Scenes.Remove("A");
                });
                Scenes.Add("Hooked");
                await WaitAsync("the hook waits for the closure", () => StateIs("Hooked", SceneState.PreLoading));
            }

            var load = Director.SceneLoadGates["A"] = new UniTaskCompletionSource();
            var seen = new List<(SceneRequestStatus Status, int Disposed)>();
            for (var i = 0; i < 2; i++)
            {
                var request = Scenes.Add("A");
                async UniTaskVoid Wait()
                {
                    var outcome = await request.Outcome;
                    seen.Add((outcome.Status, _disposals[Factory.GetCreated("A")].Left));
                }

                Wait().Forget();
            }

            OnEvent = sceneEvent =>
            {
                if (sceneEvent.Type == SceneEventType.Ready && sceneEvent.SceneIdentify == "A")
                {
                    Close();
                }
            };
            await WaitAsync("A loads", () => StateIs("A", SceneState.Loading));
            load.TrySetResult();
            await WaitAsync("both continue", () => seen.Count == 2);
            Assert.That(seen, Is.All.EqualTo((SceneRequestStatus.Ready, 1)));
            if (hookCallsBack)
            {
                Assert.That(fromHook!.Status, Is.EqualTo(SceneRequestStatus.Rejected));
                Assert.That(fromHook.Rejection, Is.EqualTo(SceneRejectReason.DirectorClosed));
            }

            AssertAllClosed();
            await HoldAsync("nothing starts later", () => _startedAfterClose.Count == 0 && seen.Count == 2);
        });

        /// <summary>実体のロードを止めたまま閉じ、「読めた後の失敗」で戻す。実体は、直後の AssetManagement の一括の返却が返す。unload は始まらない。</summary>
        [UnityTest]
        public IEnumerator LoadReturningAfterClosure_StartsNoUnload([Values(false, true)] bool failsAfterLoading) => UniTask.ToCoroutine(async () =>
        {
            BuildTracked(("A", null, LoadType.OnDemand));
            var load = Director.SceneLoadGates["A"] = new UniTaskCompletionSource();
            if (failsAfterLoading)
            {
                Director.RootObjectsFactory = _ => throw new SceneFailedAfterLoadException(true, new InvalidOperationException("late root failure"));
            }

            var add = Scenes.Add("A");
            await WaitAsync("A loads", () => StateIs("A", SceneState.Loading));
            Close();
            AssertAllClosed();
            Assert.That(await CaptureAsync(add.AsUniTask()), Is.InstanceOf<ObjectDisposedException>());
            Assert.That(Director.OpenStageCount, Is.EqualTo(1), "the load is still running");
            load.TrySetResult();
            await WaitAsync("the load returns", () => Director.OpenStageCount == 0);
            await HoldAsync("no unload", () => UnloadCount("A") == 0 && _startedAfterClose.Count == 0);
            LogAssert.NoUnexpectedReceived();
        });

        public enum CloseDuring
        {
            PreLoadStartedReport,
            PreLoadCompletedReport,
            UnitySceneLoadingReport,
            SearchUIView,
        }

        /// <summary>段の途中で同期に呼ぶ利用者の code（進捗の通知、View の検索）の中から閉じる。その段の残りの hook も通知も来ない。</summary>
        [UnityTest]
        public IEnumerator CloseInsideAStage_CallsNothingMoreInIt([Values] CloseDuring during) => UniTask.ToCoroutine(async () =>
        {
            BuildTracked(("A", null, LoadType.OnDemand));
            OnScene("A", scene =>
            {
                scene.PreLoadAction = _ => Mark("OnPreLoaded");
                scene.InitializeAction = () => Started("OnInitialize");
                if (during == CloseDuring.SearchUIView)
                {
                    scene.SearchUIViewAction = Close;
                }
            });
            var progress = new CallbackProgress(phase =>
            {
                Started("Report:" + phase);
                if ((during == CloseDuring.PreLoadStartedReport && phase == SceneLoadPhase.PreLoadStarted)
                    || (during == CloseDuring.PreLoadCompletedReport && phase == SceneLoadPhase.PreLoadCompleted)
                    || (during == CloseDuring.UnitySceneLoadingReport && phase == SceneLoadPhase.UnitySceneLoading))
                {
                    Close();
                }
            });

            var settled = 0;
            var add = Scenes.Add("A", options: new SceneAddOptions { Progress = progress });
            async UniTaskVoid CountSettlement()
            {
                await add.Outcome;
                settled++;
            }

            CountSettlement().Forget();
            await WaitAsync("closed", () => _closed && Director.OpenStageCount == 0);
            AssertAllClosed();
            Assert.That(await CaptureAsync(add.AsUniTask()), Is.InstanceOf<ObjectDisposedException>());
            Assert.That(Factory.GetCreated("A").PreLoadCalled, Is.EqualTo(during != CloseDuring.PreLoadStartedReport));
            Assert.That(Director.UnitySceneLoadCallCounts.ContainsKey("A"), Is.EqualTo(during == CloseDuring.SearchUIView),
                "closing before the scene load starts none");
            await HoldAsync("nothing starts later", () => _startedAfterClose.Count == 0 && settled == 1);
        });

        // ─── 組み立て ───

        private sealed class CallbackProgress : IProgress<SceneLoadProgress>
        {
            private readonly Action<SceneLoadPhase> _report;

            internal CallbackProgress(Action<SceneLoadPhase> report) => _report = report;

            public void Report(SceneLoadProgress value) => _report(value.Phase);
        }

        /// <summary>作った SceneBase の破棄の回数と、閉鎖の後に始まった hook・I/O を記録する木。A の撤去は _hold を開けるまで最後の hook で待つ。</summary>
        private void BuildTracked(params (string Id, string? Parent, LoadType LoadType)[] nodes)
        {
            _disposals.Clear();
            _startedAfterClose.Clear();
            _closed = false;
            _hold = null;
            BuildTree(nodes);
            Factory.OnCreated = Track;
            var unload = Director.UnitySceneUnloadAction!;
            Director.UnitySceneUnloadAction = id =>
            {
                Started("Unload:" + id);
                if (id == "A" && !_closed)
                {
                    _hold = new UniTaskCompletionSource();
                    return _hold.Task;
                }

                return unload(id);
            };
        }

        private void Track(TestSceneBase scene)
        {
            _disposals[scene] = (0, 0);
            scene.DisposeAction = () => _disposals[scene] = (_disposals[scene].Entered + 1, _disposals[scene].Left + 1);
            var id = scene.SceneResource.Identity;
            scene.LoadedAction = _ => Mark("OnLoaded:" + id);
            scene.StabledAction = () => Mark("OnStabled:" + id);
            scene.AfterUnLoadAction = () => Mark("OnAfterUnLoaded:" + id);
        }

        private UniTask Mark(string stage)
        {
            Started(stage);
            return UniTask.CompletedTask;
        }

        private void Started(string stage)
        {
            if (_closed)
            {
                _startedAfterClose.Add(stage);
            }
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

        private void Close()
        {
            _closed = true;
            Director.Dispose();
        }

        private void AssertAllClosed()
        {
            Assert.That(_disposals.Select(entry => entry.Key.SceneResource.Identity + ":" + entry.Value.Entered + "/" + entry.Value.Left),
                Is.EqualTo(_disposals.Select(entry => entry.Key.SceneResource.Identity + ":1/1")), "every scene was disposed once");
            Assert.That(Director.OpenRequestCount + Director.OpenRemovalCount, Is.Zero, "every request and removal settled");
            Assert.That(_startedAfterClose, Is.Empty);
        }
    }
}
