#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.UISystem.Behaviors;
using OneStarMaker.Runtime.UISystem.Behaviors.Library;
using UnityEngine;
using UnityEngine.UIElements;

namespace SampleGame.InGame.Menu
{
    /// <summary>UI-SP-2 の Slide の比較。根のメニューで 1・2・3 の key を押すと、次に開く装備・アイテムの演出が変わる。develop には入れない。</summary>
    internal static class InGameMenuSlideTrial
    {
        private const string UssClass = "slide-trial";
        private const string UssHiddenClass = "slide-trial--hidden";
        private const float Duration = 0.25f;
        private static readonly Vector2 Hidden = new(320f, 0f);

        /// <summary>1 = Fade + Scale、2 = USS の transition、3 = Library の SlideBehavior。</summary>
        internal static int Variant = 1;

        /// <summary>USS の案で、終わりの event が来ずに時間で打ち切った回数。</summary>
        internal static int UssTimeouts;

        internal static void BindKeys(VisualElement root, Label title)
            => root.RegisterCallback<KeyDownEvent>(evt =>
            {
                var variant = evt.keyCode - KeyCode.Alpha0;
                if (variant is < 1 or > 3) return;
                Variant = variant;
                title.text = "メニュー（演出 " + variant + ": " + (variant == 1 ? "Fade + Scale" : variant == 2 ? "USS" : "SlideBehavior") + "）";
            }, TrickleDown.TrickleDown);

        internal static BehaviorRunner CreateHidden(VisualElement panel)
        {
            if (Variant == 1) return InGameMenuTransition.CreateHidden(panel);
            if (Variant == 2)
            {
                panel.AddToClassList(UssClass);
                panel.AddToClassList(UssHiddenClass);
            }
            else
            {
                panel.style.translate = new Translate(Hidden.x, Hidden.y);
                panel.style.opacity = 0f;
            }

            return new BehaviorRunner(panel, InterruptPolicy.FromCurrent);
        }

        internal static UniTask EnterAsync(BehaviorRunner runner, CancellationToken ct) => Variant switch
        {
            2 => RunUssAsync(runner.Target, false, ct),
            3 => runner.Run(
                new ParallelBehavior(new FadeBehavior(0f, 1f, Duration), new SlideBehavior(Hidden, Vector2.zero, Duration)),
                new TransitionPayload(false, true), ct),
            _ => InGameMenuTransition.EnterAsync(runner, ct),
        };

        internal static UniTask LeaveAsync(BehaviorRunner runner) => Variant switch
        {
            2 => RunUssAsync(runner.Target, true, CancellationToken.None),
            3 => runner.Run(
                new ParallelBehavior(
                    new FadeBehavior(1f, 0f, Duration, startFromCurrent: true),
                    new SlideBehavior(Vector2.zero, Hidden, Duration, startFromCurrent: true)),
                new TransitionPayload(true, false), CancellationToken.None),
            _ => InGameMenuTransition.LeaveAsync(runner),
        };

        // class を変えても、style の計算が 1 度も済んでいない時と、値が変わらない時は、transition も終わりの event も起きない。
        // 取り消し・取り外しと、時間の打ち切りでも終わるようにしないと、ViewOut が戻らずメニューを撤去できない。
        private static async UniTask RunUssAsync(VisualElement panel, bool hidden, CancellationToken ct)
        {
            if (!hidden) await UniTask.DelayFrame(2, cancellationToken: ct);
            var done = new UniTaskCompletionSource();
            EventCallback<TransitionEndEvent> onEnd = _ => done.TrySetResult();
            EventCallback<TransitionCancelEvent> onCancel = _ => done.TrySetResult();
            EventCallback<DetachFromPanelEvent> onDetach = _ => done.TrySetResult();
            panel.RegisterCallback(onEnd);
            panel.RegisterCallback(onCancel);
            panel.RegisterCallback(onDetach);
            try
            {
                panel.EnableInClassList(UssHiddenClass, hidden);
                var first = await UniTask.WhenAny(
                    done.Task.AttachExternalCancellation(ct),
                    UniTask.Delay(TimeSpan.FromSeconds(Duration * 2f), DelayType.Realtime, cancellationToken: ct));
                if (first == 1) UssTimeouts++;
            }
            finally
            {
                panel.UnregisterCallback(onEnd);
                panel.UnregisterCallback(onCancel);
                panel.UnregisterCallback(onDetach);
            }
        }
    }
}
