#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem.Behaviors;
using R3;
using SampleGame.InGame.Menu;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OneStarMaker.Tests.SampleGame
{
    /// <summary>
    /// アイテムの詳細を、実物の Scene・View・UXML で固定する。一覧への復元、途中で向きを変えた時の揃い、残留。
    /// 演出の値の跳びと時間は、frame の間隔が揃わない EditMode では見ない。
    /// </summary>
    [TestFixture]
    public sealed class ItemDetailTests : InGameMenuTestBase
    {
        private const int Rounds = 20;
        private const float SettleSeconds = 3f;
        private const float ArriveSeconds = 20f;

        public enum Stage
        {
            Retreating,
            Emphasizing,
        }

        public enum Phase
        {
            Retreating,
            Emphasizing,
            Loading,
            Entering,
            Open,
            Leaving,
            Returning,
        }

        [UnityTest]
        public IEnumerator Open_ShowsTheSelectedItem_AndBackKeepsSelectionScrollAndFocus([Values] bool cancel)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            foreach (var (id, kind) in new[] { (1, "消耗品"), (5, "大事な物"), (25, "大事な物"), (50, "素材") })
            {
                view.Items.Select(id);
                await WaitForRestAsync(view);
                var scroll = Scroll.scrollOffset.y;
                await OpenDetailAsync();
                var item = view.Items.SelectedItem!;
                Assert.That(DetailElement<Label>(ItemDetailView.NameLabelName).text, Is.EqualTo(item.Name));
                Assert.That(DetailElement<Label>(ItemDetailView.DescriptionLabelName).text, Is.EqualTo(item.Description));
                Assert.That(DetailElement<Label>(ItemDetailView.KindLabelName).text, Is.EqualTo(kind));
                Assert.That(DetailElementOrNull(InGameMenuChildView.NextName), Is.Null, "nothing to switch to");
                Assert.That(Element(InGameMenuChildView.BackdropName).enabledSelf, Is.False, "the list is covered");
                AssertRetreated(view);

                if (cancel) Cancel(DetailElement(InGameMenuChildView.BackName));
                else Submit(DetailElement(InGameMenuChildView.BackName));
                await WaitForListAsync();
                await WaitForRestAsync(view);
                Assert.That(Selected(view), Is.EqualTo(id));
                Assert.That(Scroll.scrollOffset.y, Is.EqualTo(scroll).Within(1f));
                Move(NavigationMoveEvent.Direction.Down);
                Assert.That(Selected(view), Is.EqualTo(Mathf.Min(id + 1, 50)));
            }
        });

        [UnityTest]
        public IEnumerator MashingDecide_OpensOneDetail() => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            view.Items.Select(7);
            var opened = new HashSet<long>();
            await WaitUntilAsync(() =>
            {
                Submit(List);
                view.Items.Decide();
                if (Detail is { } detail) opened.Add(detail.Sequence);
                return IsFocused(DetailElementOrNull(InGameMenuChildView.BackName));
            });

            Assert.That(opened.Count, Is.EqualTo(1));
            Submit(DetailElement(InGameMenuChildView.BackName));
            await WaitForListAsync();
            await WaitForRestAsync(view);
        });

        [UnityTest]
        public IEnumerator CloseMenuFromTheDetail_EndsInnermostFirst_WithoutUncoveringAnything()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            await OpenDetailAsync();
            var ends = RecordEnds();
            var menu = Menu!;
            var root = Element(InGameMenuView.BackdropName);
            var list = Element(InGameMenuChildView.BackdropName);

            Submit(DetailElement(InGameMenuChildView.CloseMenuName));
            await WaitUntilAsync(() =>
            {
                if (menu.WhenEnded.Status != UniTaskStatus.Pending) return true;
                Assert.That(root.enabledSelf || list.enabledSelf, Is.False);
                Assert.That(_rig.Flight.Resumes, Is.Empty);
                return false;
            });

            await AssertClosedAsync();
            Assert.That(ends, Is.EqualTo(EndOrder));
            Assert.That(_rig.Flight.Resumes, Is.EqualTo(new[] { true }));
            Assert.That(view.Rows, Is.Empty);
        });

        [UnityTest]
        public IEnumerator Position_IsKeptWhileTheMenuIsOpen_AndForgottenWhenItCloses() => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            view.Items.Select(25);
            await WaitForRestAsync(view);

            // 末尾ちょうどは避ける。この test の大きな拡大率では、開いた直後だけ見える高さが違い、末尾の値が動く。
            var far = new Vector2(0f, Scroll.verticalScroller.highValue * 0.9f);
            foreach (var throughRoot in new[] { true, false })
            {
                // 選んだ行が見えない所まで送った位置も、そのまま戻る。
                Scroll.scrollOffset = far;
                await UniTask.Yield();
                var y = Scroll.scrollOffset.y;
                Assert.That(y, Is.GreaterThan(0f));
                if (throughRoot)
                {
                    Submit(Element(InGameMenuChildView.BackName));
                    view.Items.Select(3);
                    await WaitForFocusAsync(InGameMenuView.ItemName);
                    view = await OpenItemFromRootAsync();
                }
                else
                {
                    Submit(Element(InGameMenuChildView.NextName));
                    await WaitForFocusAsync(InGameMenuView.StatusBackName);
                    Submit(Element(InGameMenuView.StatusNextName));
                    await WaitForFocusAsync(InGameMenuChildView.BackName);
                    Submit(Element(InGameMenuChildView.NextName));
                    await WaitUntilAsync(() => Find(ItemIdentity) is { HasReachedReady: true } && IsFocused(Element(InGameMenuChildView.BackName)));
                    view = ItemView;
                }

                Assert.That(Selected(view), Is.EqualTo(25));
                Assert.That(Scroll.scrollOffset.y, Is.EqualTo(y).Within(1f));
            }

            // 足した Item は、作り直した並びには居ない。
            view.Items.AddAfterSelected();
            view.Items.Select(view.Items.Items.Max(item => item.Id));
            Submit(Element(InGameMenuChildView.BackName));
            await WaitForFocusAsync(InGameMenuView.ItemName);
            view = await OpenItemFromRootAsync();
            Assert.That(Selected(view), Is.EqualTo(1));
            Assert.That(Scroll.scrollOffset.y, Is.Zero);

            view.Items.Select(25);
            Submit(Element(InGameMenuChildView.CloseMenuName));
            await WaitUntilAsync(() => !_rig.Input.IsHolding);
            await AssertClosedAsync();
            view = await OpenItemAsync();
            Assert.That(Selected(view), Is.EqualTo(1));
        });

        [UnityTest]
        public IEnumerator RepeatedOpening_LeavesNothing() => UniTask.ToCoroutine(async () =>
        {
            var tracking = ObservableTracker.EnableTracking;
            ObservableTracker.EnableTracking = true;
            try
            {
                await StartAsync();
                await OpenAsync();
                await OpenItemFromRootAsync();
                Submit(Element(InGameMenuChildView.BackName));
                await WaitForFocusAsync(InGameMenuView.ItemName);
                var closed = Subscriptions();
                var view = await OpenItemFromRootAsync();
                var subscriptions = Subscriptions();
                var layers = _modal.childCount;
                var elements = _modal.Query<VisualElement>().ToList().Count;
                var rows = view.Rows.Values.ToArray();
                for (var i = 0; i < Rounds; i++)
                {
                    await OpenDetailAsync();
                    var ended = DetailView!;
                    Submit(DetailElement(InGameMenuChildView.BackName));
                    await WaitForListAsync();
                    await WaitForRestAsync(view);
                    Assert.That(ended == null, Is.True);
                    Assert.That(Subscriptions(), Is.EqualTo(subscriptions));
                    Assert.That(_modal.childCount, Is.EqualTo(layers));
                    Assert.That(_modal.Query<VisualElement>().ToList().Count, Is.EqualTo(elements));
                    Assert.That(view.Rows.Values, Is.EqualTo(rows));
                }

                var runners = Runners(view);
                Submit(Element(InGameMenuChildView.BackName));
                await WaitForFocusAsync(InGameMenuView.ItemName);
                Assert.That(Subscriptions(), Is.EqualTo(closed));
                AssertDisposed(runners);
            }
            finally
            {
                ObservableTracker.EnableTracking = tracking;
            }
        });

        /// <summary>場面 1。開きかけを取り消すと一覧に残り、全部が元へ戻る。「ステータスへ」は、その間捨てる。</summary>
        [UnityTest]
        public IEnumerator CancelWhileOpening_StaysOnTheList([Values] Stage stage) => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            await DecideUntilAsync(view, 25, stage);
            Submit(Element(InGameMenuChildView.NextName));
            Cancel(List);
            await WaitForRestAsync(view);
            Assert.That(Detail, Is.Null);
            Assert.That(Find(ItemIdentity)!.IsClosing, Is.False);
            Assert.That(Selected(view), Is.EqualTo(25));
            Assert.That(Focused, Is.SameAs(List));
            await OpenDetailAsync();
        });

        /// <summary>場面 2・3。開きかけのまま画面を離れると、詳細は後から出てこない。</summary>
        [UnityTest]
        public IEnumerator LeavingWhileOpening_NeverOpensTheDetail([Values] Stage stage, [Values] bool closeMenu)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            await DecideUntilAsync(view, 4, stage);
            Submit(Element(closeMenu ? InGameMenuChildView.CloseMenuName : InGameMenuChildView.BackName));
            await WaitUntilAsync(() =>
            {
                Assert.That(Detail, Is.Null);
                return closeMenu ? !_rig.Input.IsHolding : IsFocused(Element(InGameMenuView.ItemName));
            });

            if (closeMenu) await AssertClosedAsync();
            Assert.That(Detail, Is.Null);
            Assert.That(view.Rows, Is.Empty);
        });

        /// <summary>場面 4〜6。ロードと入場の途中。取り消しは捨て、「戻る」「閉じる」は通す。</summary>
        [UnityTest]
        public IEnumerator WhileTheDetailArrives_RemovalAndButtonsWork_AndCancelIsIgnored(
            [Values("remove", "back", "close", "cancel")] string action)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            await ReachAsync(view, action == "remove" ? Phase.Loading : Phase.Entering);
            var detail = Detail!;
            switch (action)
            {
                case "remove":
                    await ((IScenes)Director).Remove(detail);
                    break;
                case "close":
                    Submit(DetailElement(InGameMenuChildView.CloseMenuName));
                    await WaitUntilAsync(() => !_rig.Input.IsHolding);
                    await AssertClosedAsync();
                    return;
                case "cancel":
                    Cancel(DetailElement(InGameMenuChildView.BackName));
                    await WaitUntilAsync(() => detail.HasReachedReady && IsFocused(DetailElementOrNull(InGameMenuChildView.BackName)));
                    Assert.That(detail.IsClosing, Is.False);
                    Cancel(DetailElement(InGameMenuChildView.BackName));
                    break;
                default:
                    Submit(DetailElement(InGameMenuChildView.BackName));
                    break;
            }

            await WaitForListAsync();
            await WaitForRestAsync(view);
        });

        /// <summary>場面 7。退場の途中の操作は捨て、1 段だけ戻る。</summary>
        [UnityTest]
        public IEnumerator InputWhileTheDetailLeaves_IsDropped() => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            await ReachAsync(view, Phase.Leaving);
            await WaitUntilAsync(() =>
            {
                if (DetailView == null) return true;
                Cancel(DetailElement(InGameMenuChildView.BackName));
                Submit(DetailElement(InGameMenuChildView.CloseMenuName));
                return false;
            });

            await WaitForListAsync();
            await WaitForRestAsync(view);
            Assert.That(Menu!.IsClosing || Find(ItemIdentity)!.IsClosing, Is.False);
        });

        /// <summary>場面 8〜10。戻りの演出の途中から、もう操作できる。</summary>
        [UnityTest]
        public IEnumerator InputWhileTheListReturns_IsAccepted(
            [Values] Stage stage, [Values("decide", "move", "moveAndDecide", "back", "close")] string action)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            await ReachAsync(view, Phase.Returning);
            await WaitForStageAsync(view, stage);
            var id = Selected(view)!.Value;
            if (action.StartsWith("move"))
            {
                Move(NavigationMoveEvent.Direction.Down);
                id++;
            }

            switch (action)
            {
                case "back":
                    Cancel(List);
                    await WaitForFocusAsync(InGameMenuView.ItemName);
                    Assert.That(Menu!.IsClosing, Is.False);
                    return;
                case "close":
                    Submit(Element(InGameMenuChildView.CloseMenuName));
                    await WaitUntilAsync(() => !_rig.Input.IsHolding);
                    await AssertClosedAsync();
                    return;
                case "decide":
                case "moveAndDecide":
                    await OpenDetailAsync();
                    Assert.That(DetailElement<Label>(ItemDetailView.NameLabelName).text, Is.EqualTo(view.Items.SelectedItem!.Name));
                    AssertRetreated(view);
                    Submit(DetailElement(InGameMenuChildView.BackName));
                    await WaitForListAsync();
                    break;
            }

            await WaitForRestAsync(view);
            Assert.That(Selected(view), Is.EqualTo(id));
        });

        /// <summary>戻りの演出の途中で、選んだ行か全部の行が無くなる。例外が出れば、log の検査で落ちる。</summary>
        [UnityTest]
        public IEnumerator EditingWhileTheListReturns_SettlesTheRemainingRows([Values] Stage stage, [Values] bool rebuild)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            await ReachAsync(view, Phase.Returning);
            await WaitForStageAsync(view, stage);
            if (rebuild) view.Items.Rebuild();
            else view.Items.RemoveSelected();
            await WaitForRestAsync(view);
            await OpenDetailAsync();
            AssertRetreated(view);
        });

        /// <summary>場面 11。どの途中で InGame が終わっても、内側から全部が終わり、終わる player の入力は戻さない。</summary>
        [UnityTest]
        public IEnumerator SessionLeaving_EndsInnermostFirst_WithoutRestoring([Values] Phase phase)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            await ReachAsync(view, phase);
            var hasDetail = Detail != null;
            var ends = RecordEnds();
            var runners = Runners(view);

            await ((IScenes)Director).Remove(_rig.Session);

            Assert.That(ends, Is.EqualTo(hasDetail ? EndOrder : EndOrder.Skip(1)));
            Assert.That(Detail, Is.Null);
            Assert.That(_modal.childCount, Is.Zero);
            Assert.That(_rig.Flight.Resumes, Is.Empty);
            AssertDisposed(runners);
        });

        /// <summary>場面 12。アイテムの入場の途中で決定する。</summary>
        [UnityTest]
        public IEnumerator DecideWhileTheListIsEntering_OpensTheDetail_AndReturns() => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            await OpenAsync();
            Submit(Element(InGameMenuView.ItemName));
            await WaitUntilAsync(() => UICommon.GetUIView(ItemIdentity) != null);
            Assert.That(Find(ItemIdentity)!.HasReachedReady, Is.False);
            ItemView.Items.Decide();
            await WaitUntilAsync(() => IsFocused(DetailElementOrNull(InGameMenuChildView.BackName)));
            Submit(DetailElement(InGameMenuChildView.BackName));
            await WaitForListAsync();
            await WaitForRestAsync(ItemView);
        });

        [UnityTest]
        public IEnumerator DetailFailsToLoad_ReturnsToTheList_AndCanBeOpenedAgain() => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var view = await OpenItemAsync();
            LogAssert.Expect(LogType.Exception, new Regex("load failed by the test"));
            _failingIdentity = DetailIdentity;

            // 失敗した個体は、頼んだ更新の中で消える事が在る。個体ではなく、頼んだ事を待つ。
            var requested = false;
            view.DetailRequested += _ => requested = true;
            List.Focus();
            Submit(List);
            await WaitUntilAsync(() => requested);
            await WaitForListAsync();
            await WaitForRestAsync(view);

            _failingIdentity = null;
            await OpenDetailAsync();
        });

        private static readonly string[] EndOrder = { DetailIdentity, ItemIdentity, "InGameMenu" };

        private List<string> RecordEnds()
        {
            var ends = new List<string>();
            foreach (var instance in new[] { Detail, Find(ItemIdentity), Menu })
            {
                if (instance != null) RecordAsync(instance).Forget();
            }

            return ends;

            async UniTaskVoid RecordAsync(ISceneInstance instance)
            {
                await instance.WhenEnded;
                ends.Add(instance.Identity);
            }
        }

        private async UniTask ReachAsync(ItemMenuView view, Phase phase)
        {
            if (phase <= Phase.Emphasizing)
            {
                await DecideUntilAsync(view, 6, (Stage)phase);
                return;
            }

            view.Items.Select(6);
            await WaitForRestAsync(view);
            if (phase <= Phase.Entering)
            {
                Submit(List);
                await WaitUntilAsync(() => Detail != null && (phase == Phase.Loading || DetailView != null));
                Assert.That(Detail!.HasReachedReady, Is.False);
                return;
            }

            await OpenDetailAsync();
            if (phase == Phase.Open) return;
            var detail = Detail!;
            Submit(DetailElement(InGameMenuChildView.BackName));
            await WaitUntilAsync(() => phase == Phase.Leaving ? detail.IsClosing : Detail == null);
        }

        private async UniTask DecideUntilAsync(ItemMenuView view, int id, Stage stage)
        {
            List.Focus();
            view.Items.Select(id);
            await WaitForRestAsync(view);
            Submit(List);
            await WaitForStageAsync(view, stage);
            Assert.That(Detail, Is.Null);
        }

        // 途中の値が見えるのは短い間だけなので、通り過ぎたら待ち続けずに落とす。
        private static async UniTask WaitForStageAsync(ItemMenuView view, Stage stage)
        {
            var limit = Time.realtimeSinceStartup + SettleSeconds;
            while (!IsIn(view, stage))
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit), $"{stage} was not observed");
                await UniTask.Yield();
            }
        }

        private async UniTask OpenDetailAsync()
        {
            List.Focus();
            Submit(List);
            await WaitUntilAsync(() => Detail is { HasReachedReady: true } && IsFocused(DetailElementOrNull(InGameMenuChildView.BackName)));
        }

        private static bool IsIn(ItemMenuView view, Stage stage)
        {
            var opacity = Opacity(view.Buttons);
            var scale = Scale(view.Rows[Selected(view)!.Value]);
            return stage == Stage.Retreating
                ? opacity is > RetreatedOpacity + 0.001f and < 1f
                : opacity < RetreatedOpacity + 0.001f && scale is > SelectedScale and < EmphasizedScale;
        }

        private static void AssertRetreated(ItemMenuView view)
        {
            Assert.That(Opacity(view.Buttons), Is.EqualTo(RetreatedOpacity).Within(0.001f));
            foreach (var (id, row) in view.Rows)
            {
                var selected = id == Selected(view);
                Assert.That(Opacity(row.Retreating), Is.EqualTo(selected ? 1f : RetreatedOpacity).Within(0.001f), $"row {id}");
                Assert.That(Scale(row), Is.EqualTo(selected ? EmphasizedScale : DeselectedScale).Within(0.001f), $"row {id}");
            }
        }

        /// <summary>全部の要素が元の値に揃うのを待つ。揃わなければ、外れている要素を名指しして落とす。</summary>
        internal static async UniTask WaitForRestAsync(ItemMenuView view)
        {
            var limit = Time.realtimeSinceStartup + SettleSeconds;
            while (Unsettled(view) != null && Time.realtimeSinceStartup < limit) await UniTask.Yield();
            Assert.That(Unsettled(view), Is.Null);
        }

        private static string? Unsettled(ItemMenuView view)
        {
            if (Runners(view).Any(runner => runner.IsTransitioning.CurrentValue)) return "still moving";
            if (Mathf.Abs(Opacity(view.Buttons) - 1f) > 0.001f) return "buttons " + Opacity(view.Buttons);
            foreach (var (id, row) in view.Rows)
            {
                var scale = id == Selected(view) ? SelectedScale : DeselectedScale;
                if (Mathf.Abs(Opacity(row.Retreating) - 1f) > 0.001f || Mathf.Abs(Scale(row) - scale) > 0.001f)
                {
                    return $"row {id}: opacity {Opacity(row.Retreating)}, scale {Scale(row)}";
                }
            }

            return null;
        }

        private static float Scale(ItemRow row) => row.SelectionRunner.Target.style.scale.value.value.x;

        // まだ一度も動いていない要素には、値が書かれていない。
        private static float Opacity(RetreatingElement element)
        {
            var opacity = element.Runner.Target.style.opacity;
            return opacity.keyword == StyleKeyword.Null ? 1f : opacity.value;
        }

        internal static List<BehaviorRunner> Runners(ItemMenuView view)
            => view.Rows.Values.SelectMany(row => new[] { row.SelectionRunner, row.DecisionRunner, row.Retreating.Runner })
                .Append(view.Buttons.Runner).ToList();

        internal static void AssertDisposed(IEnumerable<BehaviorRunner> runners)
        {
            var probe = new ParallelBehavior();
            foreach (var runner in runners)
            {
                Assert.Throws<ObjectDisposedException>(() => runner.Run(probe, new TransitionPayload(null, null), default));
            }
        }

        private static int? Selected(ItemMenuView view) => view.Items.SelectedId.CurrentValue;

        private ISceneInstance? Find(string identity) => ((IScenes)Director).Find(identity);

        private ISceneInstance? Detail => Find(DetailIdentity);

        private ItemMenuView ItemView => (ItemMenuView)UICommon.GetUIView(ItemIdentity)!;

        private ItemDetailView? DetailView => UICommon.GetUIView(DetailIdentity) as ItemDetailView;

        private VisualElement List => Element(ItemMenuView.ListName);

        private ScrollView Scroll => (ScrollView)Element(ItemMenuView.ScrollName);

        private VisualElement? Focused => _modal.panel.focusController.focusedElement as VisualElement;

        private bool IsFocused(VisualElement? element) => element != null && Focused == element;

        // 子の画面の部品の名前は共通なので、アイテムの物は先に在る方として、詳細の物は詳細の Root から引く。
        private VisualElement Element(string name) => _modal.Q(name);

        private VisualElement? DetailElementOrNull(string name)
        {
            var view = DetailView;
            return view == null ? null : view.Root.Q(name);
        }

        private VisualElement DetailElement(string name) => DetailElementOrNull(name)!;

        private T DetailElement<T>(string name)
            where T : VisualElement
            => (T)DetailElement(name);

        private async UniTask<ItemMenuView> OpenItemAsync()
        {
            await OpenAsync();
            return await OpenItemFromRootAsync();
        }

        private async UniTask<ItemMenuView> OpenItemFromRootAsync()
        {
            Submit(Element(InGameMenuView.ItemName));
            await WaitForFocusAsync(InGameMenuChildView.BackName);
            return ItemView;
        }

        private UniTask WaitForListAsync()
            => WaitUntilAsync(() => Detail == null && Element(InGameMenuChildView.BackdropName).enabledSelf && IsFocused(List));

        private UniTask WaitForFocusAsync(string name) => WaitUntilAsync(() => IsFocused(Element(name)));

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

        private void Submit(VisualElement target)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            Send(evt, target);
        }

        private void Cancel(VisualElement target)
        {
            using var evt = NavigationCancelEvent.GetPooled();
            Send(evt, target);
        }

        private void Move(NavigationMoveEvent.Direction direction)
        {
            using var evt = NavigationMoveEvent.GetPooled(direction);
            Send(evt, Focused!);
        }

        private static void Send(EventBase evt, VisualElement target)
        {
            evt.target = target;
            target.SendEvent(evt);
        }
    }
}
