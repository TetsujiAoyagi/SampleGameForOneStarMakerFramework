#nullable enable

using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using SampleGame.InGame.Menu;

namespace OneStarMaker.Tests.SampleGame
{
    /// <summary>詳細の開閉に使う段の組。前の段が終わってから次へ進み、動いた段だけを逆の順に戻す。</summary>
    [TestFixture]
    public sealed class ItemDetailTransitionTests
    {
        private readonly List<string> _log = new();
        private UniTaskCompletionSource _gate = new();

        [SetUp]
        public void ResetLog()
        {
            _log.Clear();
            _gate = new UniTaskCompletionSource();
        }

        [Test]
        public void ForwardThenBackward_WaitsForEachStage_AndReversesTheOrder()
        {
            using var transition = Create();
            var forward = transition.ForwardAsync();
            Assert.That(_log, Is.EqualTo(new[] { "+1" }));
            Finish();
            Assert.That(_log, Is.EqualTo(new[] { "+1", "+2" }));
            Finish();
            Assert.That(Result(forward), Is.True);

            _log.Clear();
            var backward = transition.BackwardAsync();
            Assert.That(_log, Is.EqualTo(new[] { "-2" }));
            Finish();
            Assert.That(_log, Is.EqualTo(new[] { "-2", "-1" }));
            Finish();
            Assert.That(Result(backward), Is.True);

            _log.Clear();
            Assert.That(Result(transition.BackwardAsync()), Is.True, "nothing is left to return");
            Assert.That(_log, Is.Empty);
        }

        /// <summary>着いていない段も動いた段として戻し、まだ動いていない段には触らない。</summary>
        [TestCase(0, new[] { "-1" })]
        [TestCase(1, new[] { "-2", "-1" })]
        public void TurningBackMidway_ReturnsOnlyTheTouchedStages(int arrived, string[] expected)
        {
            using var transition = Create();
            var forward = transition.ForwardAsync();
            for (var i = 0; i < arrived; i++) Finish();

            _log.Clear();
            var interrupted = _gate;
            var backward = transition.BackwardAsync();
            interrupted.TrySetResult();
            Assert.That(Result(forward), Is.False);
            for (var i = 0; i < expected.Length; i++) Finish();
            Assert.That(Result(backward), Is.True);
            Assert.That(_log, Is.EqualTo(expected));
        }

        [Test]
        public void GoingForwardAgainWhileReturning_StartsFromTheFirstStage_AndCanReturnFully()
        {
            using var transition = Create();
            transition.ForwardAsync().Forget();
            Finish();
            Finish();
            var backward = transition.BackwardAsync();

            _log.Clear();
            var interrupted = _gate;
            var forward = transition.ForwardAsync();
            interrupted.TrySetResult();
            Assert.That(Result(backward), Is.False);
            Finish();
            Finish();
            Assert.That(Result(forward), Is.True);
            Assert.That(_log, Is.EqualTo(new[] { "+1", "+2" }));

            _log.Clear();
            transition.BackwardAsync().Forget();
            Finish();
            Finish();
            Assert.That(_log, Is.EqualTo(new[] { "-2", "-1" }));
        }

        [Test]
        public void StopOrDispose_StartsNoLaterStage([Values] bool dispose, [Values] bool backward)
        {
            using var transition = Create();
            var running = transition.ForwardAsync();
            if (backward)
            {
                Finish();
                Finish();
                running = transition.BackwardAsync();
            }

            _log.Clear();
            if (dispose) transition.Dispose();
            else transition.Stop();
            Finish();
            Assert.That(Result(running), Is.False);
            Assert.That(_log, Is.Empty);
            if (!dispose) return;

            Assert.That(Result(transition.ForwardAsync()), Is.False);
            Assert.That(Result(transition.BackwardAsync()), Is.False);
            Assert.That(_log, Is.Empty);
        }

        private StagedTransition Create()
            => new((() => Begin("+1"), () => Begin("-1")), (() => Begin("+2"), () => Begin("-2")));

        private UniTask Begin(string stage)
        {
            _log.Add(stage);
            _gate = new UniTaskCompletionSource();
            return _gate.Task;
        }

        private void Finish() => _gate.TrySetResult();

        private static bool Result(UniTask<bool> task)
        {
            Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            return task.GetAwaiter().GetResult();
        }
    }
}
