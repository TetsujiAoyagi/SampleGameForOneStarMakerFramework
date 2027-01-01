#nullable enable

using System;
using System.Collections;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.InputSystem;
using OneStarMaker.Runtime.SceneSystem;
using SampleGame.InGame.Menu;
using SampleGame.InGame.Player;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OneStarMaker.Tests.SampleGame
{
    /// <summary>
    /// 根のメニューから子の画面へ進み、戻り、全体を閉じる道と、遷移の途中の操作の最終状態を固定する。
    /// 操作は、製品と同じく要素への決定と取り消しの event で与える。
    /// </summary>
    [TestFixture]
    public sealed class InGameMenuNavigationTests : InGameMenuTestBase
    {
        public enum Back
        {
            Button,
            Cancel,
            CancelFromBackdrop,
        }

        /// <summary>戻った時、飛行の入力はまだ止まっていて、開いた項目に focus が在る。次の取り消しで根が閉じる。</summary>
        [UnityTest]
        public IEnumerator Status_OpenThenBack_ReturnsToTheItem_AndTheNextCancelClosesTheMenu([Values] Back back)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();
            Assert.That(Focused, Is.SameAs(Element(InGameMenuView.EquipmentName)));

            await OpenStatusAsync();
            AssertRootIsCovered();

            if (back == Back.Button) Submit(InGameMenuView.StatusBackName);
            else Cancel(back == Back.Cancel ? InGameMenuView.StatusBackName : InGameMenuView.StatusBackdropName);
            await WaitForRootAsync();

            AssertReturnedToStatusItem(menu);

            Cancel(InGameMenuView.StatusName);
            Assert.That(menu.IsClosing, Is.True);
            await menu.WhenEnded;
            await AssertClosedAsync();
            Assert.That(_rig.Flight.Resumes, Is.EqualTo(new[] { true }));
        });

        /// <summary>子から全体を閉じる間、根は一度も操作できる状態に戻らない。</summary>
        [UnityTest]
        public IEnumerator Status_CloseMenu_EndsTheChildThenTheRoot_WithoutUncoveringTheRoot()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();
            await OpenStatusAsync();
            var backdrop = Element(InGameMenuView.BackdropName);

            Submit(InGameMenuView.StatusCloseMenuName);
            Assert.That(menu.IsClosing, Is.False, "the child leaves first");
            while (menu.WhenEnded.Status == UniTaskStatus.Pending)
            {
                Assert.That(backdrop.enabledSelf, Is.False);
                Assert.That(_rig.Flight.Resumes, Is.Empty);
                await UniTask.Yield();
            }

            await AssertClosedAsync();
            Assert.That(_rig.Flight.Resumes, Is.EqualTo(new[] { true }));
            await OpenAsync();
        });

        /// <summary>子の入場の途中の取り消しは、余白が focus を持っていても、子にも根にも効かない。</summary>
        [UnityTest]
        public IEnumerator CancelWhileStatusIsEntering_IsIgnored()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();

            Submit(InGameMenuView.StatusName);
            Assert.That(Focused, Is.Null, "nothing receives the cancel");
            Cancel(InGameMenuView.StatusName);
            Cancel(InGameMenuView.StatusBackdropName);
            await WaitForStatusAsync();

            Assert.That(menu.IsClosing, Is.False);
            AssertRootIsCovered();
            Cancel(InGameMenuView.StatusBackName);
            await WaitForRootAsync();
            AssertReturnedToStatusItem(menu);
        });

        /// <summary>場面 3。子の入場の途中に「戻る」を押す。</summary>
        [UnityTest]
        public IEnumerator BackWhileStatusIsEntering_ReturnsToTheItem()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();

            Submit(InGameMenuView.StatusName);
            await UniTask.Yield();
            Assert.That(Focused, Is.Null, "still entering");
            Submit(InGameMenuView.StatusBackName);
            await WaitForRootAsync();

            AssertReturnedToStatusItem(menu);
        });

        /// <summary>「戻る」の後の操作は、全体を閉じる物も含めて捨てる。</summary>
        [UnityTest]
        public IEnumerator InputWhileStatusIsLeaving_IsDropped()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();
            await OpenStatusAsync();

            Submit(InGameMenuView.StatusBackName);
            Submit(InGameMenuView.StatusBackName);
            Submit(InGameMenuView.StatusCloseMenuName);
            Submit(InGameMenuView.StatusNextName);
            Cancel(InGameMenuView.StatusBackName);
            Submit(InGameMenuView.CloseName);
            await WaitForRootAsync();

            Assert.That(menu.IsClosing, Is.False);
            AssertReturnedToStatusItem(menu);
            await OpenStatusAsync();
        });

        /// <summary>子が開いている間に InGame が終わる。根を操作できる状態にも、飛行の入力も戻さない。</summary>
        [UnityTest]
        public IEnumerator SessionLeavingWhileStatusIsOpen_EndsEverything_WithoutRestoring([Values] bool childIsLeaving)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();
            await OpenStatusAsync();
            var backdrop = Element(InGameMenuView.BackdropName);
            if (childIsLeaving) Submit(InGameMenuView.StatusBackName);

            await ((IScenes)Director).Remove(_rig.Session);

            Assert.That(menu.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(backdrop.enabledSelf, Is.False);
            Assert.That(_modal.childCount, Is.Zero);
            Assert.That(_rig.Flight.Resumes, Is.Empty);
        });

        /// <summary>Scene の形の子。根の子の個体として現れ、戻ると View も Blocker も残らず、開いた項目に focus が在る。</summary>
        [UnityTest]
        public IEnumerator Equipment_OpenThenBack_ReturnsToTheItem([Values] Back back)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();
            var equipment = await OpenEquipmentAsync();

            Assert.That(equipment.Parent, Is.SameAs(menu));
            Assert.That(_modal.childCount, Is.EqualTo(4), "two blockers and two roots");
            AssertRootCannotBeOperated();

            if (back == Back.Button) Submit(InGameMenuChildView.BackName);
            else Cancel(back == Back.Cancel ? InGameMenuChildView.BackName : InGameMenuChildView.BackdropName);
            var end = await equipment.WhenEnded;
            await WaitForFocusAsync(InGameMenuView.EquipmentName);

            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Removed));
            AssertReturnedTo(menu, InGameMenuView.EquipmentName);
            Assert.That(_modal.childCount, Is.EqualTo(2));
        });

        [UnityTest]
        public IEnumerator Equipment_CloseMenu_EndsTheChildThenTheRoot_WithoutUncoveringTheRoot()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();
            var equipment = await OpenEquipmentAsync();
            var backdrop = Element(InGameMenuView.BackdropName);

            Submit(InGameMenuChildView.CloseMenuName);
            Submit(InGameMenuChildView.BackName);
            Assert.That(menu.IsClosing, Is.False, "the child leaves first");
            while (menu.WhenEnded.Status == UniTaskStatus.Pending)
            {
                Assert.That(backdrop.enabledSelf, Is.False);
                Assert.That(menu.IsClosing, Is.EqualTo(equipment.WhenEnded.Status == UniTaskStatus.Succeeded));
                await UniTask.Yield();
            }

            await AssertClosedAsync();
            Assert.That(_rig.Flight.Resumes, Is.EqualTo(new[] { true }));
        });

        /// <summary>子の入場の途中の取り消しは無視し、「戻る」は通す。</summary>
        [UnityTest]
        public IEnumerator EquipmentIsEntering_CancelIsIgnored_AndBackReturns([Values] bool cancelOnly)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();
            Submit(InGameMenuView.EquipmentName);
            Submit(InGameMenuView.StatusName);
            await InGameMenuInputTests.WaitUntilAsync(() => UICommon.GetUIView(EquipmentIdentity) != null);
            var equipment = Equipment!;
            Assert.That(equipment.HasReachedReady, Is.False, "still entering");
            AssertRootCannotBeOperated();

            Cancel(InGameMenuView.EquipmentName);
            Cancel(InGameMenuChildView.BackdropName);
            Assert.That(equipment.IsClosing, Is.False);
            Assert.That(menu.IsClosing, Is.False);
            if (cancelOnly)
            {
                await WaitForFocusAsync(InGameMenuChildView.BackName);
                AssertRootCannotBeOperated();
                return;
            }

            Submit(InGameMenuChildView.BackName);
            await equipment.WhenEnded;
            await WaitForFocusAsync(InGameMenuView.EquipmentName);
            AssertReturnedTo(menu, InGameMenuView.EquipmentName);
            await OpenEquipmentAsync();
        });

        /// <summary>Scene の形の子の「戻る」の後の操作は、切り替えも、全体を閉じる物も捨てる。</summary>
        [UnityTest]
        public IEnumerator InputWhileEquipmentIsLeaving_IsDropped()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();
            await OpenEquipmentAsync();

            Submit(InGameMenuChildView.BackName);
            Submit(InGameMenuChildView.NextName);
            Submit(InGameMenuChildView.CloseMenuName);
            Cancel(InGameMenuChildView.BackName);
            await WaitForFocusAsync(InGameMenuView.EquipmentName);

            Assert.That(Find(ItemIdentity), Is.Null);
            AssertReturnedTo(menu, InGameMenuView.EquipmentName);
        });

        /// <summary>子のロードの失敗。根は操作でき、もう一度開ける。</summary>
        [UnityTest]
        public IEnumerator EquipmentFailsToLoad_ReturnsToTheItem_AndCanBeOpenedAgain()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();
            LogAssert.Expect(LogType.Exception, new Regex("load failed by the test"));
            _failingIdentity = EquipmentIdentity;
            Submit(InGameMenuView.EquipmentName);
            await WaitForFocusAsync(InGameMenuView.EquipmentName);
            AssertReturnedTo(menu, InGameMenuView.EquipmentName);

            _failingIdentity = null;
            await OpenEquipmentAsync();
        });

        /// <summary>子を開く要求の拒否と例外。覆いを外し、開いた項目へ focus を戻す。</summary>
        [UnityTest]
        public IEnumerator EquipmentRejectedOrThrown_ReturnsToTheItem([Values] bool throws)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();
            var ended = await OpenEquipmentAsync();
            Submit(InGameMenuChildView.BackName);
            await WaitForFocusAsync(InGameMenuView.EquipmentName);
            var calls = 0;
            OverrideMenuAddChild(() =>
            {
                calls++;
                Assert.That(Element(InGameMenuView.BackdropName).enabledSelf, Is.False, "covered before the request");
                if (throws) throw new InvalidOperationException("add child failure");
                return Director.AddChild(ended, EquipmentIdentity);
            });
            Element(InGameMenuView.CloseName).Focus();

            Submit(InGameMenuView.EquipmentName);

            Assert.That(calls, Is.EqualTo(1));
            Assert.That(Equipment, Is.Null);
            AssertReturnedTo(menu, InGameMenuView.EquipmentName);
        });

        /// <summary>子が開いている間に根だけが終わる。全部が終わり、飛行の入力は 1 回だけ戻る。</summary>
        [UnityTest]
        public IEnumerator RootRemovedWhileEquipmentIsOpen_EndsBoth_AndRestoresTheInputOnce()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();
            var equipment = await OpenEquipmentAsync();
            var backdrop = Element(InGameMenuView.BackdropName);

            await ((IScenes)Director).Remove(menu);

            Assert.That(equipment.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(backdrop.enabledSelf, Is.False);
            await AssertClosedAsync();
            Assert.That(_rig.Flight.Resumes, Is.EqualTo(new[] { true }));
        });

        /// <summary>前の子が終わった後に次が開く。その間、根は操作できず、戻ると最後に開いた項目に focus が在る。</summary>
        [UnityTest]
        public IEnumerator Switching_NeverShowsTwoChildren_NorUncoversTheRoot()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();
            var equipment = await OpenEquipmentAsync();

            Submit(InGameMenuChildView.NextName);
            Submit(InGameMenuChildView.CloseMenuName);
            await WaitWhileSwitchingAsync(() => Find(ItemIdentity)?.HasReachedReady == true);
            Assert.That(equipment.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));

            Submit(InGameMenuChildView.NextName);
            await WaitWhileSwitchingAsync(() => Focused == Element(InGameMenuView.StatusBackName));

            Submit(InGameMenuView.StatusNextName);
            Cancel(InGameMenuView.StatusBackName);
            await WaitWhileSwitchingAsync(() => UICommon.GetUIView(EquipmentIdentity) != null);

            // 消えたステータスのボタンに残った決定が、入場中の装備を閉じない。
            var second = Equipment!;
            Assert.That(second.HasReachedReady, Is.False, "still entering");
            Submit(InGameMenuView.StatusNextName);
            Submit(InGameMenuView.StatusBackName);
            Assert.That(second.IsClosing, Is.False);
            await WaitWhileSwitchingAsync(() => second.HasReachedReady);

            Assert.That(Equipment, Is.SameAs(second));
            Assert.That(second.Sequence, Is.GreaterThan(equipment.Sequence));
            Submit(InGameMenuChildView.BackName);
            await WaitForFocusAsync(InGameMenuView.EquipmentName);
            AssertReturnedTo(menu, InGameMenuView.EquipmentName);
        });

        public enum EquipmentPhase
        {
            Entering,
            Open,
            Leaving,
            Switching,
        }

        [UnityTest]
        public IEnumerator SessionLeavingWhileEquipmentIsPresent_EndsEverything_WithoutRestoring([Values] EquipmentPhase phase)
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            var menu = await OpenAsync();
            Submit(InGameMenuView.EquipmentName);
            var equipment = Equipment!;
            await InGameMenuInputTests.WaitUntilAsync(() => UICommon.GetUIView(EquipmentIdentity) != null);
            if (phase != EquipmentPhase.Entering) await WaitForFocusAsync(InGameMenuChildView.BackName);
            if (phase == EquipmentPhase.Leaving) Submit(InGameMenuChildView.BackName);
            if (phase == EquipmentPhase.Switching) Submit(InGameMenuChildView.NextName);
            Assert.That(equipment.HasReachedReady, Is.EqualTo(phase != EquipmentPhase.Entering));
            var backdrop = Element(InGameMenuView.BackdropName);

            await ((IScenes)Director).Remove(_rig.Session);

            Assert.That(Find(ItemIdentity), Is.Null);
            Assert.That(equipment.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(menu.WhenEnded.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(backdrop.enabledSelf, Is.False);
            Assert.That(_modal.childCount, Is.Zero);
            Assert.That(_rig.Flight.Resumes, Is.Empty);
        });

        /// <summary>根の入場の途中に項目を押す。</summary>
        [UnityTest]
        public IEnumerator EquipmentOpenedWhileTheRootIsEntering_Opens_AndReturns()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            _rig.Press();
            var menu = Menu!;
            await InGameMenuInputTests.WaitUntilAsync(() => UICommon.GetUIView(InGameMenuInput.MenuIdentity) != null);
            Assert.That(menu.HasReachedReady, Is.False, "still entering");

            Submit(InGameMenuView.EquipmentName);
            await WaitForFocusAsync(InGameMenuChildView.BackName);
            AssertRootCannotBeOperated();
            Submit(InGameMenuChildView.BackName);
            await WaitForFocusAsync(InGameMenuView.EquipmentName);
            AssertReturnedTo(menu, InGameMenuView.EquipmentName);
        });

        /// <summary>根の初期 focus は、まだ見えていないステータスのボタンへ落ちない。</summary>
        [UnityTest]
        public IEnumerator StatusOpenedWhileTheRootIsEntering_TakesFocusOnlyAfterItEntered()
            => UniTask.ToCoroutine(async () =>
        {
            await StartAsync();
            _rig.Press();
            var menu = Menu!;
            await InGameMenuInputTests.WaitUntilAsync(() => UICommon.GetUIView(InGameMenuInput.MenuIdentity) != null);
            Assert.That(menu.HasReachedReady, Is.False, "still entering");

            Submit(InGameMenuView.StatusName);
            Assert.That(Element(InGameMenuView.StatusBackName).canGrabFocus, Is.False);
            Assert.That(Element(InGameMenuView.StatusNextName).canGrabFocus, Is.False);
            Assert.That(Element(InGameMenuView.StatusCloseMenuName).canGrabFocus, Is.False);
            await WaitForStatusAsync();

            AssertRootIsCovered();
            Submit(InGameMenuView.StatusBackName);
            await WaitForRootAsync();
            AssertReturnedToStatusItem(menu);
        });

        private async UniTask WaitWhileSwitchingAsync(Func<bool> arrived)
        {
            while (!arrived())
            {
                var shown = (Equipment != null ? 1 : 0) + (Find(ItemIdentity) != null ? 1 : 0) + (StatusIsShown ? 1 : 0);
                Assert.That(shown, Is.LessThanOrEqualTo(1));
                Assert.That(Element(InGameMenuView.BackdropName).enabledSelf, Is.False);
                await UniTask.Yield();
            }
        }

        private ISceneInstance? Find(string identity) => ((IScenes)Director).Find(identity);

        private ISceneInstance? Equipment => Find(EquipmentIdentity);

        private bool StatusIsShown
            => Element(InGameMenuView.StatusBackdropName).style.display == DisplayStyle.Flex;

        private VisualElement? Focused => _modal.panel.focusController.focusedElement as VisualElement;

        // 名前は画面ごとに違うので、Modal の層の全体から引く。
        private VisualElement Element(string name) => _modal.Q(name);

        private void Submit(string name)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            Send(evt, name);
        }

        private void Cancel(string name)
        {
            using var evt = NavigationCancelEvent.GetPooled();
            Send(evt, name);
        }

        private void Send(EventBase evt, string name)
        {
            var target = Element(name);
            evt.target = target;
            target.SendEvent(evt);
        }

        private async UniTask<ISceneInstance> OpenEquipmentAsync()
        {
            Submit(InGameMenuView.EquipmentName);
            var equipment = Equipment!;
            await WaitForFocusAsync(InGameMenuChildView.BackName);
            return equipment;
        }

        private async UniTask OpenStatusAsync()
        {
            Submit(InGameMenuView.StatusName);
            await WaitForStatusAsync();
        }

        private UniTask WaitForStatusAsync()
            => WaitForFocusAsync(InGameMenuView.StatusBackName);

        private UniTask WaitForRootAsync()
            => WaitForFocusAsync(InGameMenuView.StatusName);

        // 演出は実時間で進むので、frame の数ではなく届くべき focus を待つ。届かなければ test の timeout で落ちる。
        private async UniTask WaitForFocusAsync(string name)
        {
            while (Element(name) == null || Focused != Element(name)) await UniTask.Yield();
        }

        private void AssertRootIsCovered()
        {
            AssertRootCannotBeOperated();
            Assert.That(StatusIsShown, Is.True);
        }

        private void AssertRootCannotBeOperated()
        {
            AssertInputIsHeld();
            Assert.That(Element(InGameMenuView.EquipmentName).canGrabFocus, Is.False);
            Assert.That(Element(InGameMenuView.StatusName).canGrabFocus, Is.False);
            Assert.That(Element(InGameMenuView.CloseName).canGrabFocus, Is.False);
            Assert.That(Element(InGameMenuView.BackdropName).canGrabFocus, Is.False);
        }

        private void AssertReturnedToStatusItem(ISceneInstance menu) => AssertReturnedTo(menu, InGameMenuView.StatusName);

        private void AssertReturnedTo(ISceneInstance menu, string item)
        {
            AssertInputIsHeld();
            Assert.That(menu.IsClosing, Is.False);
            Assert.That(Focused, Is.SameAs(Element(item)));
            Assert.That(Element(InGameMenuView.CloseName).canGrabFocus, Is.True);
            Assert.That(StatusIsShown, Is.False);
        }

        private void AssertInputIsHeld()
        {
            Assert.That(_rig.Input.IsHolding, Is.True);
            Assert.That(_rig.Manager.ActiveMap, Is.EqualTo(InputControlMap.UI));
            Assert.That(_rig.Flight.InputEnabled, Is.False);
            Assert.That(_rig.Flight.Resumes, Is.Empty);
        }
    }
}
