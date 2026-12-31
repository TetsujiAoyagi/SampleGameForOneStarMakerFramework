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
    /// <summary>メニューの画面に共通の、panel の出入りの演出（Fade + Scale）。</summary>
    internal static class InGameMenuTransition
    {
        private const float Duration = 0.25f;
        private const float HiddenScale = 0.9f;

        /// <summary>panel を見えない状態にし、出入りを走らせる Runner を作る。</summary>
        internal static BehaviorRunner CreateHidden(VisualElement panel)
        {
            panel.style.opacity = 0f;
            panel.style.scale = new Scale(new Vector3(HiddenScale, HiddenScale, 1f));
            return new BehaviorRunner(panel, InterruptPolicy.FromCurrent);
        }

        internal static UniTask EnterAsync(BehaviorRunner runner, CancellationToken ct)
            => runner.Run(
                new ParallelBehavior(
                    new FadeBehavior(0f, 1f, Duration),
                    new ScaleBehavior(HiddenScale, 1f, Duration)),
                new TransitionPayload(false, true),
                ct);

        /// <summary>入場の途中で閉じた時に見た目が跳ばないよう、今の値から始める。</summary>
        internal static UniTask LeaveAsync(BehaviorRunner runner)
            => runner.Run(
                new ParallelBehavior(
                    new FadeBehavior(1f, 0f, Duration, startFromCurrent: true),
                    new ScaleBehavior(1f, HiddenScale, Duration, startFromCurrent: true)),
                new TransitionPayload(true, false),
                CancellationToken.None);

        /// <summary>UXML に在るはずの要素を引く。無ければ、名前を添えて失敗させる。</summary>
        internal static T Require<T>(this VisualElement root, string name)
            where T : VisualElement
            => root.Q<T>(name) ?? throw new InvalidOperationException($"{name} が見つかりません。");
    }
}
