#nullable enable

using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.InputSystem;
using OneStarMaker.Runtime.SceneSystem;
using SampleGame.InGame.Menu;
using SampleGame.InGame.Player;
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
            Assert.That(Focused, Is.SameAs(Element(InGameMenuView.StatusName)));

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

        private VisualElement? Focused => _modal.panel.focusController.focusedElement as VisualElement;

        private VisualElement Element(string name) => View.Root.Q(name);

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
            var target = Element(name);
            while (Focused != target) await UniTask.Yield();
        }

        private void AssertRootIsCovered()
        {
            AssertInputIsHeld();
            Assert.That(Element(InGameMenuView.StatusBackdropName).style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(Element(InGameMenuView.StatusName).canGrabFocus, Is.False);
            Assert.That(Element(InGameMenuView.CloseName).canGrabFocus, Is.False);
            Assert.That(Element(InGameMenuView.BackdropName).canGrabFocus, Is.False);
        }

        private void AssertReturnedToStatusItem(ISceneInstance menu)
        {
            AssertInputIsHeld();
            Assert.That(menu.IsClosing, Is.False);
            Assert.That(Focused, Is.SameAs(Element(InGameMenuView.StatusName)));
            Assert.That(Element(InGameMenuView.CloseName).canGrabFocus, Is.True);
            Assert.That(Element(InGameMenuView.StatusBackdropName).style.display.value, Is.EqualTo(DisplayStyle.None));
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
