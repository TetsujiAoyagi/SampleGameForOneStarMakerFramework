#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using LitMotion;
using UnityEngine;
using UnityEngine.UIElements;

namespace OneStarMaker.Runtime.UISystem.Behaviors.Library
{
    /// <summary>
    /// <see cref="VisualElement.style"/> の translate を from→to（px）へ補間する Behavior。
    /// UI-SP-2 の試作。develop には入れない。
    /// </summary>
    [Serializable]
    public sealed class SlideBehavior : IUIBehavior, ISnapBehavior, IRewindableBehavior
    {
        [SerializeField] private Vector2 _from = new(320f, 0f);
        [SerializeField] private Vector2 _to;
        [SerializeField] private float _duration = 0.25f;
        [SerializeField] private bool _startFromCurrent;

        public SlideBehavior()
        {
        }

        public SlideBehavior(Vector2 from, Vector2 to, float duration, bool startFromCurrent = false)
        {
            _from = from;
            _to = to;
            _duration = duration;
            _startFromCurrent = startFromCurrent;
        }

        /// <inheritdoc/>
        public async UniTask ExecuteAsync(UIBehaviorContext context, CancellationToken ct)
        {
            context.VisualState.Set(VisualStateStore.EstimatedDurationKey, _duration);
            var element = context.Target;
            await LMotion.Create(_startFromCurrent ? Current(element) : _from, _to, _duration)
                .Bind(value => Apply(element, value))
                .ToUniTask(ct);
        }

        /// <inheritdoc/>
        public async UniTask RewindAsync(UIBehaviorContext context, float progress, CancellationToken ct)
        {
            var element = context.Target;
            var duration = _duration * progress;
            if (duration <= 0f)
            {
                Apply(element, _from);
                return;
            }

            await LMotion.Create(Current(element), _from, duration)
                .Bind(value => Apply(element, value))
                .ToUniTask(ct);
        }

        /// <inheritdoc/>
        public void SnapToEnd(UIBehaviorContext context) => Apply(context.Target, _to);

        private static Vector2 Current(VisualElement element) => element.resolvedStyle.translate;

        private static void Apply(VisualElement element, Vector2 value)
            => element.style.translate = new Translate(value.x, value.y);
    }
}
