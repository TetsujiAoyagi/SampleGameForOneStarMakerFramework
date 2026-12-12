#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// main thread を要する install の操作の数え手（D-9）の寿命。操作は <see cref="TaskCompletionSource{TResult}"/> で表し、終わらせるのは test が
    /// 明示に行う（時間の待ちを置かない）。数え手は static なので、test の前の数を基準にして増減だけを見る（他の test の残りに左右されない）。
    /// </summary>
    public sealed class MainThreadInstallTrackerTests
    {
        [Test]
        public void UnfinishedOperation_StaysCounted_AfterItsTokenIsCancelled()
        {
            // test の thread の同期 context（Editor の物）が在ると、ConfigureAwait(false) の継続も inline されず thread pool へ送られ、
            // SetResult の直後に操作の終わりを読めない。この test の間だけ外す。
            var original = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);
            try { UnfinishedOperationBody(); }
            finally { SynchronizationContext.SetSynchronizationContext(original); }
        }

        private static void UnfinishedOperationBody()
        {
            var baseline = MainThreadInstallTracker.Count;
            using var window = new CancellationTokenSource();
            var cleanup = new TaskCompletionSource<bool>();
            // 窓の操作: token の取消を受けても、取り消された installer の継続（予約を返す後片付け）が終わるまで操作の Task は終わらない。
            // ConfigureAwait(false): 継続を Editor の同期 context へ送らず、取消・SetResult の中で同期に走らせる（test は update を回さない）。
            var operation = MainThreadInstallTracker.Track(async () =>
            {
                await WhenCancelled(window.Token).ConfigureAwait(false);
                await cleanup.Task.ConfigureAwait(false);
            });
            Assert.That(MainThreadInstallTracker.Count, Is.EqualTo(baseline + 1));
            Assert.That(MainThreadInstallTracker.IsBusy(), Is.True);

            window.Cancel(); // 窓を閉じた時の Cancel に当たる
            Assert.That(operation.IsCompleted, Is.False);
            Assert.That(MainThreadInstallTracker.Count, Is.EqualTo(baseline + 1), "取消の時点では減らさない");

            cleanup.SetResult(true);
            Assert.That(operation.IsCompleted, Is.True);
            Assert.That(MainThreadInstallTracker.Count, Is.EqualTo(baseline));
        }

        [Test]
        public void OverlappingOperations_CountUntilBothEnd()
        {
            var baseline = MainThreadInstallTracker.Count;
            var first = new TaskCompletionSource<bool>();
            var second = new TaskCompletionSource<int>();
            MainThreadInstallTracker.Track(() => (Task)first.Task);
            var counted = MainThreadInstallTracker.Track(() => second.Task);
            Assert.That(MainThreadInstallTracker.Count, Is.EqualTo(baseline + 2));

            first.SetResult(true);
            Assert.That(MainThreadInstallTracker.Count, Is.EqualTo(baseline + 1), "片方が終わってもまだ数える");
            Assert.That(MainThreadInstallTracker.IsBusy(), Is.True);

            second.SetResult(7);
            Assert.That(MainThreadInstallTracker.Count, Is.EqualTo(baseline));
            Assert.That(counted.Result, Is.EqualTo(7), "返り値は操作の Task そのもの");
        }

        [Test]
        public void FailedOrCancelledOperation_IsUncountedOnce()
        {
            var baseline = MainThreadInstallTracker.Count;
            var failing = new TaskCompletionSource<bool>();
            var cancelling = new TaskCompletionSource<bool>();
            var failed = MainThreadInstallTracker.Track(() => (Task)failing.Task);
            var cancelled = MainThreadInstallTracker.Track(() => (Task)cancelling.Task);
            // 減らす数を見分けるため、終わらない操作を 1 つ残しておく（2 回減らすと baseline + 1 を下回る）。
            var pending = new TaskCompletionSource<bool>();
            MainThreadInstallTracker.Track(() => (Task)pending.Task);
            Assert.That(MainThreadInstallTracker.Count, Is.EqualTo(baseline + 3));

            failing.SetException(new InvalidOperationException("install failed"));
            Assert.That(failed.IsFaulted, Is.True);
            Assert.That(MainThreadInstallTracker.Count, Is.EqualTo(baseline + 2));
            cancelling.SetCanceled();
            Assert.That(cancelled.IsCanceled, Is.True);
            Assert.That(MainThreadInstallTracker.Count, Is.EqualTo(baseline + 1), "失敗・取消で終わった操作は 1 回だけ減る");

            // 起動の同期の部分で投げた操作も、その場で 1 回だけ減る。
            Assert.Throws<InvalidOperationException>(() => MainThreadInstallTracker.Track(() => throw new InvalidOperationException("sync")));
            Assert.That(MainThreadInstallTracker.Count, Is.EqualTo(baseline + 1));

            pending.SetResult(true);
            Assert.That(MainThreadInstallTracker.Count, Is.EqualTo(baseline));
        }

        /// <summary>token の取消で終わる Task（時間の待ちを使わない）。</summary>
        private static Task WhenCancelled(CancellationToken token)
        {
            var source = new TaskCompletionSource<bool>();
            token.Register(() => source.TrySetResult(true));
            return source.Task;
        }
    }
}
