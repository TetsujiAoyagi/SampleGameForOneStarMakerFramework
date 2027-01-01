#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using OneStarMaker.Runtime.UISystem.Behaviors;
using R3;
using SampleGame.InGame.Menu;
using SampleGame.InGame.Player;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OneStarMaker.Tests.SampleGame
{
    /// <summary>
    /// メニューの 3 つの階層（根・アイテム・詳細）の異常系。画面の生成の失敗、外した後に終わる古いロード、繰り返しの残留。
    /// Scene のロードの失敗は、階層ごとの test（Input・Navigation・Detail）が持つ。
    /// </summary>
    [TestFixture]
    public sealed class InGameMenuFailureTests : InGameMenuTestBase
    {
        private const int Rounds = 20;
        private const float ArriveSeconds = 20f;

        // 終わった後に、遅れて動く物が無い事を見る長さ。どの演出の 1 段よりも長い。
        private const float QuietSeconds = 0.5f;

        private readonly List<UIToolkitView> _created = new();
        private bool _tracking;

        public enum Failure
        {
            /// <summary>UXML が無い。Root を作る前に失敗する。</summary>
            RootWithoutUxml,
            ItemWithoutUxml,
            DetailWithoutUxml,

            /// <summary>違う画面の UXML。部品を探す途中で失敗する。</summary>
            RootWithWrongUxml,
            ItemWithWrongUxml,
            DetailWithWrongUxml,

            /// <summary>行の演出の欄が空。</summary>
            ItemWithoutEffect,

            /// <summary>「大事な物」の行の template が空。4 つの行を作った後に失敗する。</summary>
            ItemRowsHalfway,
        }

        [SetUp]
        public void TrackSubscriptions()
        {
            _created.Clear();
            _tracking = ObservableTracker.EnableTracking;
            ObservableTracker.EnableTracking = true;
        }

        [TearDown]
        public void StopTracking() => ObservableTracker.EnableTracking = _tracking;

        /// <summary>
        /// 場面 10。失敗した画面だけが無くなり、1 つ前の画面が操作できる。直せば同じ画面をもう一度開け、失敗の後に閉じても何も残らない。
        /// </summary>
        [UnityTest]
        public IEnumerator BuildFailure_ReturnsOneStep_AndCanBeOpenedAgain([Values] Failure failure)
            => UniTask.ToCoroutine(async () =>
        {
            await StartRecordedAsync();
            await OpenDetailFromTheGameAsync();
            await CloseMenuAsync(DetailIdentity);
            var closed = Count();

            await OpenParentAsync(failure);
            await FailAsync(failure);

            Repair();
            await OpenFailedScreenAsync(failure);
            if (TargetOf(failure) != InGameMenuInput.MenuIdentity)
            {
                Submit(Element(TargetOf(failure), InGameMenuChildView.BackName));
                await WaitForParentAsync(failure);
                await FailAsync(failure);
                await CloseMenuAsync(TargetOf(failure) == ItemIdentity ? InGameMenuInput.MenuIdentity : ItemIdentity);
            }
            else
            {
                await CloseMenuAsync(InGameMenuInput.MenuIdentity);
                await FailAsync(failure);
            }

            await AssertNothingMovesAsync();
            Assert.That(Count(), Is.EqualTo(closed));
            AssertCreatedViewsAreGone();
        });

        /// <summary>
        /// 場面 11。詳細のロードの途中で、上の階層が外から外される。ロードは後から終わるが、詳細は一度も見えず、片付けは 1 回だけ進む。
        /// </summary>
        [UnityTest]
        public IEnumerator RemovedWhileTheDetailLoads_TheLateLoadChangesNothing(
            [Values(ItemIdentity, InGameMenuInput.MenuIdentity, "InGameSession")] string removed, [Values] bool fails)
            => UniTask.ToCoroutine(async () =>
        {
            await StartRecordedAsync();
            await OpenDetailFromTheGameAsync();
            await CloseMenuAsync(DetailIdentity);
            var closed = Count();
            var resumes = _rig.Flight.Resumes.Count;

            await OpenAsync();
            await OpenItemAsync();
            var item = ItemView;
            var runners = ItemDetailTests.Runners(item);
            var returned = 0;
            RootViewModel.Returned += _ => returned++;
            var gate = new UniTaskCompletionSource();
            Director.SceneLoadGates[DetailIdentity] = gate;
            Submit(List);
            await WaitUntilAsync(() => Find(DetailIdentity) != null);

            // 一覧は覆われ、詳細はまだ無い。focus はどこにも無く、取り消しもボタンも届かない。
            Assert.That(Focused, Is.Null);
            Cancel(_modal.panel.visualTree);
            Submit(Element(ItemIdentity, InGameMenuChildView.BackName));
            Submit(Element(ItemIdentity, InGameMenuChildView.CloseMenuName));
            await StayAsync(() => Find(DetailIdentity) is { IsClosing: false } && Find(ItemIdentity) is { IsClosing: false });

            var target = Find(removed)!;
            var cover = Element(ItemIdentity, InGameMenuChildView.BackdropName);
            var expected = EndOrder.TakeWhile(identity => identity != removed).Append(removed).Intersect(EndOrder).ToList();
            var ends = RecordEnds(expected);
            var unloaded = new List<string>();
            var unload = Director.UnitySceneUnloadAction!;
            Director.UnitySceneUnloadAction = identity =>
            {
                unloaded.Add(identity);
                return unload(identity);
            };
            _ = ((IScenes)Director).Remove(target);
            await StayAsync(() => ends.Count == 0 && UICommon.GetUIView(DetailIdentity) == null);

            if (fails)
            {
                // 閉じた後の失敗は、どの結果も変えず、警告として 1 回だけ残る。
                _failingIdentity = DetailIdentity;
                LogAssert.Expect(LogType.Warning, new Regex("Late failure: the scene load of ItemDetail.*load failed by the test", RegexOptions.Singleline));
            }

            gate.TrySetResult();
            await WaitUntilAsync(() =>
            {
                Assert.That(UICommon.GetUIView(DetailIdentity), Is.Null);
                Assert.That(cover.enabledSelf, Is.False, "the leaving list is not given back");
                return target.WhenEnded.Status != UniTaskStatus.Pending;
            });

            // 内側から順に、どれも 1 回だけ終わって片付く。ロードに失敗した詳細には、片付ける中身が無い。
            Assert.That(ends, Is.EqualTo(expected));
            Assert.That(unloaded.Intersect(EndOrder), Is.EquivalentTo(fails ? expected.Skip(1) : expected));

            switch (removed)
            {
                case ItemIdentity:
                    await WaitUntilAsync(() => IsFocused(Element(InGameMenuInput.MenuIdentity, InGameMenuView.ItemName)));
                    await AssertNothingMovesAsync();
                    Assert.That(returned, Is.EqualTo(1));
                    Assert.That(Menu!.IsClosing, Is.False);
                    Assert.That(_rig.Flight.Resumes.Count, Is.EqualTo(resumes));
                    await CloseMenuAsync(InGameMenuInput.MenuIdentity);
                    Assert.That(Count(), Is.EqualTo(closed));
                    break;
                case InGameMenuInput.MenuIdentity:
                    await WaitUntilAsync(() => !_rig.Input.IsHolding);
                    await AssertClosedAsync();
                    await AssertNothingMovesAsync();
                    Assert.That(returned, Is.Zero);
                    Assert.That(_rig.Flight.Resumes.Count, Is.EqualTo(resumes + 1));
                    Assert.That(Count(), Is.EqualTo(closed));
                    break;
                default:
                    await AssertNothingMovesAsync();
                    Assert.That(returned, Is.Zero);
                    Assert.That(_rig.Flight.Resumes.Count, Is.EqualTo(resumes));
                    Assert.That(_rig.Flight.InputEnabled, Is.False);
                    Assert.That(Count(), Is.EqualTo(closed));
                    break;
            }

            Assert.That(unloaded, Is.Unique);
            Assert.That(item.Rows, Is.Empty);
            ItemDetailTests.AssertDisposed(runners);
            AssertCreatedViewsAreGone();
        });

        /// <summary>根から詳細まで開いて、全体を閉じる。20 回の後も、開く前と同じ。</summary>
        [UnityTest]
        public IEnumerator WholeTrip_Repeated_LeavesNothing() => UniTask.ToCoroutine(async () =>
        {
            await StartRecordedAsync();
            await OpenDetailFromTheGameAsync();
            await CloseMenuAsync(DetailIdentity);
            var closed = Count();
            for (var i = 0; i < Rounds; i++)
            {
                await OpenDetailFromTheGameAsync();
                var runners = ItemDetailTests.Runners(ItemView);
                await CloseMenuAsync(DetailIdentity);
                Assert.That(Count(), Is.EqualTo(closed), $"round {i}");
                ItemDetailTests.AssertDisposed(runners);
                AssertCreatedViewsAreGone();
            }

            await AssertNothingMovesAsync();
        });

        private static readonly string[] EndOrder = { DetailIdentity, ItemIdentity, InGameMenuInput.MenuIdentity };

        private async UniTask StartRecordedAsync()
        {
            _viewCreated = _created.Add;
            await StartAsync();
        }

        private static string TargetOf(Failure failure) => failure switch
        {
            Failure.RootWithoutUxml or Failure.RootWithWrongUxml => InGameMenuInput.MenuIdentity,
            Failure.DetailWithoutUxml or Failure.DetailWithWrongUxml => DetailIdentity,
            _ => ItemIdentity,
        };

        private static string MessageOf(Failure failure) => failure switch
        {
            Failure.RootWithoutUxml or Failure.ItemWithoutUxml or Failure.DetailWithoutUxml => "VisualTreeAsset が割り当てられていません",
            Failure.ItemWithoutEffect => "行の演出 emphasize が割り当てられていません",
            Failure.ItemRowsHalfway => "KeyItem の行の template が割り当てられていません",
            _ => "が見つかりません",
        };

        /// <summary>部品を外し、失敗させ、1 つ前の画面が操作できる所まで待つ。</summary>
        private async UniTask FailAsync(Failure failure)
        {
            switch (failure)
            {
                case Failure.RootWithoutUxml:
                case Failure.ItemWithoutUxml:
                case Failure.DetailWithoutUxml:
                    _wrongUxml = (TargetOf(failure), "");
                    break;
                case Failure.RootWithWrongUxml:
                case Failure.ItemWithWrongUxml:
                case Failure.DetailWithWrongUxml:
                    _wrongUxml = (TargetOf(failure), "EquipmentMenu/EquipmentMenu.uxml");
                    break;
                default:
                    _viewCreated = view =>
                    {
                        _created.Add(view);
                        if (view is ItemMenuView)
                        {
                            AssignRowField(view, failure == Failure.ItemRowsHalfway ? "_keyItemRowTemplate" : "_emphasizeEffect", null);
                        }
                    };
                    break;
            }

            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException.*" + MessageOf(failure)));
            var views = _created.Count;
            Request(failure);
            await WaitUntilAsync(() => _created.Count > views);
            await WaitForParentAsync(failure);
            await AssertNothingMovesAsync();

            // 1 つ前の画面と、その上は残っている。
            Assert.That(Find(TargetOf(failure)), Is.Null);
            foreach (var above in EndOrder.SkipWhile(identity => identity != TargetOf(failure)).Skip(1))
            {
                Assert.That(Find(above) is { HasReachedReady: true, IsClosing: false }, Is.True, above);
            }

            Assert.That(_modal.Q("Blocker_" + TargetOf(failure)), Is.Null);
        }

        private void Repair()
        {
            _wrongUxml = null;
            _viewCreated = _created.Add;
        }

        private void Request(Failure failure)
        {
            switch (TargetOf(failure))
            {
                case InGameMenuInput.MenuIdentity:
                    _rig.Press();
                    break;
                case ItemIdentity:
                    Submit(Element(InGameMenuInput.MenuIdentity, InGameMenuView.ItemName));
                    break;
                default:
                    List.Focus();
                    Submit(List);
                    break;
            }
        }

        private async UniTask OpenParentAsync(Failure failure)
        {
            if (TargetOf(failure) == InGameMenuInput.MenuIdentity) return;
            await OpenAsync();
            if (TargetOf(failure) == DetailIdentity) await OpenItemAsync();
        }

        private UniTask OpenFailedScreenAsync(Failure failure) => TargetOf(failure) switch
        {
            InGameMenuInput.MenuIdentity => OpenAsync(),
            ItemIdentity => OpenItemAsync(),
            _ => OpenDetailAsync(),
        };

        private async UniTask WaitForParentAsync(Failure failure)
        {
            switch (TargetOf(failure))
            {
                case InGameMenuInput.MenuIdentity:
                    await WaitUntilAsync(() => !_rig.Input.IsHolding);
                    await AssertClosedAsync();
                    break;
                case ItemIdentity:
                    await WaitUntilAsync(() => Find(ItemIdentity) == null
                        && Element(InGameMenuInput.MenuIdentity, InGameMenuView.BackdropName).enabledSelf
                        && IsFocused(Element(InGameMenuInput.MenuIdentity, InGameMenuView.ItemName)));
                    break;
                default:
                    await WaitUntilAsync(() => Find(DetailIdentity) == null
                        && Element(ItemIdentity, InGameMenuChildView.BackdropName).enabledSelf && IsFocused(List));
                    await ItemDetailTests.WaitForRestAsync(ItemView);
                    break;
            }
        }

        private async UniTask OpenDetailFromTheGameAsync()
        {
            await OpenAsync();
            await OpenItemAsync();
            await OpenDetailAsync();
        }

        private async UniTask OpenItemAsync()
        {
            Submit(Element(InGameMenuInput.MenuIdentity, InGameMenuView.ItemName));
            await WaitForScreenAsync(ItemIdentity);
        }

        private async UniTask OpenDetailAsync()
        {
            List.Focus();
            Submit(List);
            await WaitForScreenAsync(DetailIdentity);
        }

        private UniTask WaitForScreenAsync(string identity)
            => WaitUntilAsync(() => Find(identity) is { HasReachedReady: true } && IsFocused(Element(identity, InGameMenuChildView.BackName)));

        /// <summary>今いちばん手前の画面のボタンで、全体を閉じる。</summary>
        private async UniTask CloseMenuAsync(string from)
        {
            Submit(Element(from, from == InGameMenuInput.MenuIdentity ? InGameMenuView.CloseName : InGameMenuChildView.CloseMenuName));
            await WaitUntilAsync(() => !_rig.Input.IsHolding);
            await AssertClosedAsync();
        }

        private List<string> RecordEnds(IEnumerable<string> identities)
        {
            var ends = new List<string>();
            foreach (var identity in identities)
            {
                RecordAsync(Find(identity)!).Forget();
            }

            return ends;

            async UniTaskVoid RecordAsync(ISceneInstance instance)
            {
                await instance.WhenEnded;
                ends.Add(instance.Identity);
            }
        }

        private (int Subscriptions, int Elements, int Registered) Count()
        {
            var entries = (ICollection)typeof(UICommon).GetField("_entries", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(UICommon);
            return (Subscriptions(), _modal.Query<VisualElement>().ToList().Count, entries.Count);
        }

        /// <summary>しばらく待っても、画面も focus も変わらない。例外が出れば、log の検査で落ちる。</summary>
        private UniTask AssertNothingMovesAsync()
        {
            var focused = Focused;
            var layers = _modal.childCount;
            return StayAsync(() => _modal.childCount == layers && Focused == focused);
        }

        private static async UniTask StayAsync(Func<bool> condition)
        {
            var limit = Time.realtimeSinceStartup + QuietSeconds;
            while (Time.realtimeSinceStartup < limit)
            {
                Assert.That(condition(), Is.True);
                await UniTask.Yield();
            }
        }

        /// <summary>失敗した物も含めて、作った View は全部壊れ、画面の演出の Runner は破棄済み。</summary>
        private void AssertCreatedViewsAreGone()
        {
            Assert.That(_created, Is.Not.Empty);
            foreach (var view in _created)
            {
                Assert.That(view == null, Is.True);
                if (view is ItemMenuView item) Assert.That(item.Rows, Is.Empty);
            }

            ItemDetailTests.AssertDisposed(_created.SelectMany(PanelRunners));
        }

        // Root を作る前に失敗した View は、Runner を持たない。
        private static IEnumerable<BehaviorRunner> PanelRunners(UIToolkitView view)
        {
            for (var type = view.GetType(); type != typeof(UIToolkitView); type = type.BaseType!)
            {
                foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (field.FieldType == typeof(BehaviorRunner) && field.GetValue(view) is BehaviorRunner runner) yield return runner;
                }
            }
        }

        private InGameMenuViewModel RootViewModel
            => (InGameMenuViewModel)typeof(InGameMenuView).GetField("_viewModel", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(View);

        private ISceneInstance? Find(string identity) => ((IScenes)Director).Find(identity);

        private ItemMenuView ItemView => (ItemMenuView)UICommon.GetUIView(ItemIdentity)!;

        private VisualElement List => Element(ItemIdentity, ItemMenuView.ListName);

        private VisualElement? Focused => _modal.panel.focusController.focusedElement as VisualElement;

        private bool IsFocused(VisualElement element) => Focused == element;

        // 子の画面の部品の名前は共通なので、画面ごとの Root から引く。
        private VisualElement Element(string identity, string name) => ((UIToolkitView)UICommon.GetUIView(identity)!).Root.Q(name);

        // 演出は実時間で進むので、frame の数ではなく時間で打ち切る。
        private static async UniTask WaitUntilAsync(Func<bool> condition)
        {
            var limit = Time.realtimeSinceStartup + ArriveSeconds;
            while (!condition())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit), "not reached in time");
                await UniTask.Yield();
            }
        }

        private static void Submit(VisualElement target)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = target;
            target.SendEvent(evt);
        }

        private static void Cancel(VisualElement target)
        {
            using var evt = NavigationCancelEvent.GetPooled();
            evt.target = target;
            target.SendEvent(evt);
        }
    }
}
