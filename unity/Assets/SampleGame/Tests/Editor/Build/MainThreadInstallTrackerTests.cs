#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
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
        /// <summary>
        /// 取消は数を減らさない（AC10 の取消の項）。取消を数え手に結び付ける誤りは、数え手の口（token・取消の登録・数を手で減らす口）を足すか、
        /// token を持つ製品の呼び手でつなぐ形にしかならない。そこで 3 つを確かめる: (1) 数え手を直接使った操作、(2) token を持つ製品の呼び手
        /// <see cref="VerifyPlaySequence.RunAsync"/>（From published directory もこの列を通る）の token を取り消した時、(3) 数え手の口が
        /// token も取消も受け取らず、数を減らす口を外に出さないこと。Delivery の窓の Prepare は token（<c>_cts</c>）を数え手に渡した後で作るので、
        /// 窓が取消を結び付けるには (3) の口が要る。
        /// </summary>
        [Test]
        public void UnfinishedOperation_StaysCounted_AfterItsTokenIsCancelled()
        {
            // test の thread の同期 context（Editor の物）が在ると、ConfigureAwait(false) の継続も inline されず thread pool へ送られ、
            // SetResult の直後に操作の終わりを読めない。この test の間だけ外す。
            var original = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);
            try
            {
                UnfinishedOperationBody();
                UnfinishedVerifyPlaySequenceBody();
            }
            finally { SynchronizationContext.SetSynchronizationContext(original); }
            AssertTheTrackerTakesNoCancellation();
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

        private static void UnfinishedVerifyPlaySequenceBody()
        {
            var baseline = MainThreadInstallTracker.Count;
            using var window = new CancellationTokenSource();
            var stages = new CleanupAfterCancelStages();
            var operation = new VerifyPlaySequence().RunAsync(stages, window.Token);
            try
            {
                Assert.That(stages.InstallStarted, Is.True, "列は install の段で待っている");
                Assert.That(MainThreadInstallTracker.Count, Is.EqualTo(baseline + 1));

                window.Cancel(); // 窓を閉じた時の Cancel に当たる（列に渡した token）
                Assert.That(operation.IsCompleted, Is.False);
                Assert.That(MainThreadInstallTracker.Count, Is.EqualTo(baseline + 1), "列の token の取消の時点では減らさない");

                stages.Cleanup.SetResult(true);
                Assert.That(operation.IsCompleted, Is.True);
                Assert.That(operation.Result.Kind, Is.EqualTo(VerifyPlayOutcomeKind.Cancelled));
                Assert.That(MainThreadInstallTracker.Count, Is.EqualTo(baseline));
            }
            finally
            {
                // 途中の assert で落ちても、操作を終わらせて数を残さない（後の test の基準を乱さない）。
                window.Cancel();
                stages.Cleanup.TrySetResult(true);
            }
        }

        /// <summary>
        /// 数え手の口の形。数を減らすのは操作の Task の終わりだけで、取消に結び付ける口を持てないようにする: どの member も token・token の source を
        /// 受け取らず持たず（型引数の中も含む）、private でない member は <c>Count</c>・<c>IsBusy</c>・<c>Track</c> の 2 つの overload だけ。
        /// </summary>
        private static void AssertTheTrackerTakesNoCancellation()
        {
            const BindingFlags all = BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var type = typeof(MainThreadInstallTracker);
            foreach (var method in type.GetMethods(all))
                foreach (var parameter in method.GetParameters())
                    Assert.That(MentionsCancellation(parameter.ParameterType), Is.False,
                        $"{method.Name} の引数 {parameter.Name} が取消を受け取る（{parameter.ParameterType}）");
            foreach (var field in type.GetFields(all))
                Assert.That(MentionsCancellation(field.FieldType), Is.False, $"field {field.Name} が取消を持つ（{field.FieldType}）");

            var exposed = type.GetMembers(all)
                .Where(member => !member.IsDefined(typeof(CompilerGeneratedAttribute), false))
                .Where(member => member switch
                {
                    MethodBase method => !method.IsPrivate,
                    FieldInfo field => !field.IsPrivate,
                    PropertyInfo property => property.GetAccessors(true).Any(accessor => !accessor.IsPrivate),
                    EventInfo => true,
                    Type nested => !nested.IsNestedPrivate,
                    _ => true,
                })
                .Select(member => member is MethodInfo { IsGenericMethodDefinition: true } generic
                    ? generic.Name + "`" + generic.GetGenericArguments().Length
                    : member.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
            Assert.That(exposed, Is.EqualTo(new[] { "Count", "IsBusy", "Track", "Track`1", "get_Count" }),
                "数え手が外に出す口は数・印・Track だけ（数を減らす口や取消を登録する口を足さない）");
        }

        private static bool MentionsCancellation(Type type)
        {
            if (type.HasElementType) return MentionsCancellation(type.GetElementType()!);
            if (type == typeof(CancellationToken) || typeof(CancellationTokenSource).IsAssignableFrom(type)) return true;
            return type.IsGenericType && type.GetGenericArguments().Any(MentionsCancellation);
        }

        /// <summary>
        /// install の段で、列の token の取消を受けても、取り消された installer の後片付け（<see cref="Cleanup"/>）が終わるまで終わらない段。
        /// 終わる時は installer と同じく取消の例外を投げる。他の段は通すだけ。
        /// </summary>
        private sealed class CleanupAfterCancelStages : IVerifyPlayStages
        {
            internal readonly TaskCompletionSource<bool> Cleanup = new();
            internal bool InstallStarted;

            public PlayRefusal? CheckBeforeStart() => null;

            public PublishedContent Produce() => new("published", "abc", "rev", "set", "spring-full", "Full",
                Array.Empty<KeyValuePair<string, string>>());

            public async Task<InstalledContent> InstallAsync(PublishedContent published, CancellationToken token)
            {
                InstallStarted = true;
                await WhenCancelled(token).ConfigureAwait(false);
                await Cleanup.Task.ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                throw new AssertionException("install の段は取消の後にだけ終わる");
            }

            public PlayRefusal? CheckBeforePlay() => throw new AssertionException("取り消した列が再検査へ進んだ");
            public void Bridge(PublishedContent published, InstalledContent installed) => throw new AssertionException("取り消した列が bridge へ進んだ");
            public void EnterPlaymode() => throw new AssertionException("取り消した列が Play へ進んだ");
            public void ResetBridge() { }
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
