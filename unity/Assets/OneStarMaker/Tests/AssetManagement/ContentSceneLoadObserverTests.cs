#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.AssetTelemetry;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.Telemetry;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using Unity.Loading;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Assets = OneStarMaker.Runtime.AssetManagement.AssetManagement;

namespace OneStarMaker.Tests.AssetManagement
{
    /// <summary>
    /// content の Scene の load を外へ知らせる口が、load の結果と資源の寿命を変えない事と、知らせる順を確かめる。
    /// token の漏れは close の失敗として出るので、directory の session は実物を使い、native の側だけを fake にする。
    /// 通知の中の assert の失敗は、観測の例外を止める包みが飲み込む。通知の中では値を記録するだけにし、外で確かめる。
    /// </summary>
    public sealed class ContentSceneLoadObserverTests
    {
        public enum Notice { None, Begin, GateAcquired, NativeStarted, NativeEnded, Ended, Completed }

        public enum End { Success, Canceled, Failed }

        [Test]
        public async Task UnobservedLoadsMatchObservedLoads()
        {
            var previous = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            var logs = new List<string>();
            void Capture(string message, string stack, LogType type) => logs.Add(type + ": " + message);
            AppTelemetry.AddSink(sink);
            Application.logMessageReceived += Capture;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                var observed = await Run(new ContentSceneLoadObserver());
                Assert.That(sink.Records.Count(row => row.Name == TelemetryStartType.ContentSceneLoad), Is.EqualTo(6), "対照: 接続すれば出る");

                sink.ClearRecords();
                logs.Clear();
                var unobserved = await Run(null);
                Assert.That(unobserved, Is.EqualTo(observed));
                Assert.That(sink.Records, Is.Empty);
                Assert.That(logs, Is.Empty, "接続しないのは正常な形なので、何も言わない");
            }
            finally
            {
                Application.logMessageReceived -= Capture;
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
            }

            static async Task<List<string>> Run(IContentSceneLoadObserver? observer)
            {
                using var f = new Fixture(observer);
                var results = new List<string>();

                var first = f.Load("A");
                using var waitCancellation = new CancellationTokenSource();
                var waiting = f.Load("B", waitCancellation.Token);
                waitCancellation.Cancel();
                results.Add("取消（gate の待ち） " + await Describe(waiting));
                f.Native.Finish(1);
                results.Add("成功 " + await Describe(first));
                results.Add("再取得 " + await Describe(f.Load("A")));

                using var nativeCancellation = new CancellationTokenSource();
                var canceled = f.Load("B", nativeCancellation.Token);
                nativeCancellation.Cancel();
                results.Add("取消（native の途中） " + await Describe(canceled));
                f.Native.Finish(2);

                var failed = f.Load("B");
                f.Native.Fail(3, new InvalidOperationException("native failure"));
                results.Add("失敗 " + await Describe(failed));
                results.Add("不明な Scene " + await Describe(f.Load("missing")));

                results.AddRange(await f.CloseAndDescribe());
                return results;
            }
        }

        [TestCase(false)]
        [TestCase(true)] // 測定用の gate（幅 1）。同 gate を消す時に、この場合も消す。
        public async Task EndIsObservedBeforeGateRelease(bool measuredGate)
        {
            var startedInside = await CountNativeStartsInside(Notice.Ended, measuredGate);
            Assert.That(startedInside, Is.EqualTo(1), "終わりを知らせる前に gate を返し、次の load が始まった");
        }

        [TestCase(false)]
        [TestCase(true)] // 測定用の gate（幅 1）。同 gate を消す時に、この場合も消す。
        public async Task CompletionIsObservedAfterGateRelease(bool measuredGate)
        {
            var startedInside = await CountNativeStartsInside(Notice.Completed, measuredGate);
            Assert.That(startedInside, Is.EqualTo(2), "結果を知らせている間、次の load が gate を待っている");
        }

        /// <summary>
        /// 1 本目の通知の中から別の Scene の load を呼び、戻る前に始まっている native の数を返す。
        /// 1 本目が終わった後に数えると、gate を返す前か後かに関わらず 2 本目は始まっているので、区別できない。
        /// </summary>
        private static async Task<int> CountNativeStartsInside(Notice at, bool measuredGate)
        {
            var observer = new ScriptedObserver();
            using var f = new Fixture(observer, measuredGate);
            var startedInside = new List<int>();
            Task<ISceneHandle>? other = null;
            observer.OnNotice = (load, notice) =>
            {
                if (load != 1 || notice != at) return;
                other = f.Load("B");
                startedInside.Add(f.Native.Starts);
            };

            var first = f.Load("A");
            f.Native.Finish(1);
            Assert.That((await Ends(first)).IsLoaded, Is.True);
            Assert.That(startedInside, Has.Count.EqualTo(1), "通知が 1 回来ていない");
            await Until(() => f.Native.Starts == 2);
            f.Native.Finish(2);
            Assert.That((await Ends(other!)).IsLoaded, Is.True);
            await f.CloseAndDescribe();
            return startedInside[0];
        }

        [Test]
        public void DurationIsFixedAtEnd()
        {
            var previous = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            AppTelemetry.AddSink(sink);
            try
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                long now = 100;
                var start = new LoadProbeTelemetry.Point(UnitySessionCorrelationContext.SessionId, now, DateTime.UtcNow.Ticks, null);
                IContentSceneLoadObservation probe = new ContentSceneLoadProbe(start, () => now);
                probe.GateAcquired();
                now = 400;
                probe.Ended();
                now = 9000;
                probe.Completed("A", ContentSceneLoadOutcome.Completed);

                Assert.That(sink.Records.Count, Is.EqualTo(1));
                Assert.That(sink.Records[0].ElapsedMs, Is.EqualTo(0.3));
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
            }
        }

        // native の途中の取消は native の終わりを知らせないので、その組は無い。
        [TestCase(End.Success, Notice.Begin)]
        [TestCase(End.Success, Notice.GateAcquired)]
        [TestCase(End.Success, Notice.NativeStarted)]
        [TestCase(End.Success, Notice.NativeEnded)]
        [TestCase(End.Success, Notice.Ended)]
        [TestCase(End.Success, Notice.Completed)]
        [TestCase(End.Canceled, Notice.Begin)]
        [TestCase(End.Canceled, Notice.GateAcquired)]
        [TestCase(End.Canceled, Notice.NativeStarted)]
        [TestCase(End.Canceled, Notice.Ended)]
        [TestCase(End.Canceled, Notice.Completed)]
        [TestCase(End.Failed, Notice.Begin)]
        [TestCase(End.Failed, Notice.GateAcquired)]
        [TestCase(End.Failed, Notice.NativeStarted)]
        [TestCase(End.Failed, Notice.NativeEnded)]
        [TestCase(End.Failed, Notice.Ended)]
        [TestCase(End.Failed, Notice.Completed)]
        public async Task ObserverFailureDoesNotChangeTheLoad(End end, Notice throwAt)
        {
            var expected = await Run(end, Notice.None);
            Assert.That(expected[0], Does.StartWith(end == End.Success ? "loaded" : end == End.Canceled ? "canceled" : "OperationFailed"));

            LogAssert.Expect(LogType.Exception, new Regex("observer failure"));
            var actual = await Run(end, throwAt);
            Assert.That(actual, Is.EqualTo(expected));
        }

        /// <summary>観測の例外を log に出す所も投げる場合。利用側は ILogHandler を差し替えられる。</summary>
        [TestCase(End.Success, Notice.Begin)]
        [TestCase(End.Success, Notice.Ended)]
        [TestCase(End.Success, Notice.Completed)]
        [TestCase(End.Canceled, Notice.Ended)]
        [TestCase(End.Failed, Notice.Ended)]
        public async Task LogFailureDoesNotChangeTheLoad(End end, Notice throwAt)
        {
            var expected = await Run(end, Notice.None);

            var previous = UnityEngine.Debug.unityLogger.logHandler;
            var throwing = new ThrowingLogHandler(previous);
            List<string> actual;
            UnityEngine.Debug.unityLogger.logHandler = throwing;
            try { actual = await Run(end, throwAt); }
            finally { UnityEngine.Debug.unityLogger.logHandler = previous; }

            Assert.That(actual, Is.EqualTo(expected));
            Assert.That(throwing.Reports, Is.EqualTo(1), "log を試みた回数");
        }

        private static async Task<List<string>> Run(End end, Notice throwAt)
        {
            var thrown = 0;
            var observer = new ScriptedObserver
            {
                OnNotice = (load, notice) =>
                {
                    if (load != 1 || notice != throwAt) return;
                    thrown++;
                    throw new InvalidOperationException("observer failure");
                },
            };
            using var f = new Fixture(observer);
            using var cancellation = new CancellationTokenSource();
            var first = f.Load("A", cancellation.Token);
            var second = f.Load("B");
            Assert.That(f.Native.Starts, Is.EqualTo(1));

            if (end == End.Canceled) cancellation.Cancel();
            else if (end == End.Failed) f.Native.Fail(1, new InvalidOperationException("native failure"));
            else f.Native.Finish(1);
            var results = new List<string> { await Describe(first) };
            results.Add("A は台帳に " + (f.Assets.FindLoadedSceneForTests("A") != null));
            if (end == End.Canceled) f.Native.Finish(1); // 取り消した後に届いた成功は session が片付ける。

            await Until(() => f.Native.Starts == 2);
            f.Native.Finish(2);
            results.Add(await Describe(second));
            results.AddRange(await f.CloseAndDescribe());
            Assert.That(thrown, Is.EqualTo(throwAt == Notice.None ? 0 : 1), "投げた回数");
            return results;
        }

        private static async Task<string> Describe(Task<ISceneHandle> load)
        {
            try { return "loaded " + (await Ends(load)).IsLoaded; }
            catch (OperationCanceledException) { return "canceled"; }
            catch (ContentDirectoryException ex) { return ex.Code + " <- " + ex.InnerException?.Message; }
            catch (InvalidOperationException ex) { return "leaked " + ex.Message; }
        }

        private static async Task<T> Ends<T>(Task<T> task)
        {
            await Until(() => task.IsCompleted);
            return await task;
        }

        private static async Task Until(Func<bool> condition)
        {
            for (var frame = 0; !condition() && frame < 600; frame++) await UniTask.Yield();
            Assert.That(condition(), Is.True, "条件が成り立たないまま終わった");
        }

        /// <summary>何本目の load の、どの通知かを渡す。</summary>
        private sealed class ScriptedObserver : IContentSceneLoadObserver
        {
            private int _loads;
            internal Action<int, Notice>? OnNotice { get; set; }

            public IContentSceneLoadObservation? Begin()
            {
                var load = ++_loads;
                OnNotice?.Invoke(load, Notice.Begin);
                return new Observation(this, load);
            }

            private sealed class Observation : IContentSceneLoadObservation
            {
                private readonly ScriptedObserver _owner;
                private readonly int _load;
                internal Observation(ScriptedObserver owner, int load) => (_owner, _load) = (owner, load);
                public void GateAcquired() => _owner.OnNotice?.Invoke(_load, Notice.GateAcquired);
                public void NativeStarted() => _owner.OnNotice?.Invoke(_load, Notice.NativeStarted);
                public void NativeEnded() => _owner.OnNotice?.Invoke(_load, Notice.NativeEnded);
                public void Ended() => _owner.OnNotice?.Invoke(_load, Notice.Ended);
                public void Completed(string sceneIdentity, ContentSceneLoadOutcome outcome) => _owner.OnNotice?.Invoke(_load, Notice.Completed);
            }
        }

        /// <summary>観測の例外の報告だけを失敗させ、ほかの log は元の出し先へ渡す。</summary>
        private sealed class ThrowingLogHandler : ILogHandler
        {
            private readonly ILogHandler _inner;
            internal ThrowingLogHandler(ILogHandler inner) => _inner = inner;
            internal int Reports { get; private set; }

            public void LogFormat(LogType logType, UnityEngine.Object context, string format, params object[] args)
                => _inner.LogFormat(logType, context, format, args);

            public void LogException(Exception exception, UnityEngine.Object context)
            {
                if (exception.Message != "observer failure")
                {
                    _inner.LogException(exception, context);
                    return;
                }
                Reports++;
                throw new InvalidOperationException("log failure");
            }
        }

        private sealed class Fixture : IDisposable
        {
            private readonly string _path = Path.Combine(Path.GetTempPath(), "osm-observer-" + Guid.NewGuid().ToString("N"));
            private readonly BuildContentRoot _root = ScriptableObject.CreateInstance<BuildContentRoot>();
            private readonly ContentDirectorySession _session;

            internal Fixture(IContentSceneLoadObserver? observer, bool measuredGate = false)
            {
                Directory.CreateDirectory(_path);
                _root.Initialize("build", "StandaloneWindows64", new[]
                {
                    Entry("A", "Assets/OneStarMaker/Scenes/UISystem/UIScene.unity"),
                    Entry("B", "Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.unity"),
                });
                Native = new FakeNative(_root);
                _session = ContentDirectorySession.Register(_path, "build", "StandaloneWindows64", Native);
                Assets = new Assets(new FakeAssetBackend(), null, observer);
                if (measuredGate) Assets.UseMeasuredSceneLoadGate(1);
                Assets.InstallContentDirectory(_session);
            }

            internal Assets Assets { get; }
            internal FakeNative Native { get; }

            internal Task<ISceneHandle> Load(string identity, CancellationToken ct = default)
                => Assets.LoadContentSceneAsync(identity, "Full", ct: ct).AsTask();

            /// <summary>close まで終わらせ、残った物を書き出す。返し漏れた token があれば close が投げる。</summary>
            internal async Task<List<string>> CloseAndDescribe()
            {
                await Ends(Close());
                var retention = new ContentDirectoryAssetBackend(_session).CaptureRetention()!.Value;
                return new List<string>
                {
                    "state " + retention.State,
                    "tokens " + retention.LiveTokens,
                    "pending " + retention.PendingOperations,
                    "native starts " + Native.Starts,
                    "native unloads " + Native.Unloads,
                };

                async Task<bool> Close()
                {
                    await Assets.CloseContentDirectoryAsync();
                    return true;
                }
            }

            public void Dispose()
            {
                // 途中で失敗した test でも session の登録を残さない。閉じ終えていれば何もしない。
                Assets.CompleteContentDirectoryPlayStop();
                UnityEngine.Object.DestroyImmediate(_root);
                Directory.Delete(_path, true);
            }

            private static BuildContentEntry Entry(string identity, string scenePath)
                => new(identity, "stable-" + identity, "Full", LoadableSceneIdEditorUtility.CreateLoadableSceneId(scenePath));
        }

        /// <summary>native の load の終わりを、始まった順の番号（1 から）で test が決める。</summary>
        private sealed class FakeNative : IContentNativeDirectory
        {
            private readonly BuildContentRoot _root;
            private readonly List<UniTaskCompletionSource<IContentSceneToken>> _loads = new();

            internal FakeNative(BuildContentRoot root) => _root = root;

            internal int Starts => _loads.Count;
            internal int Unloads { get; private set; }
            internal void Finish(int load) => _loads[load - 1].TrySetResult(new FakeScene());
            internal void Fail(int load, Exception failure) => _loads[load - 1].TrySetException(failure);

            public bool Register(string path) => true;
            public BuildContentRoot[] GetRoots() => new[] { _root };
            public void Unregister() { }

            public UniTask<IContentSceneToken> LoadSceneAsync(BuildContentEntry entry, LoadSceneMode mode)
            {
                var load = new UniTaskCompletionSource<IContentSceneToken>();
                _loads.Add(load);
                return load.Task;
            }

            public UniTask UnloadSceneAsync(IContentSceneToken scene)
            {
                Unloads++;
                return UniTask.CompletedTask;
            }

            public UniTask<IContentAssetToken> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object => throw new NotSupportedException();
            public UniTask<IContentInstanceToken> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace) => throw new NotSupportedException();
            public void Release(IContentAssetToken asset) { }
        }

        private sealed class FakeScene : IContentSceneToken
        {
            public bool IsLoaded => true;
            public string Name => "observed";
            public GameObject[] GetRootGameObjects() => Array.Empty<GameObject>();
        }
    }
}
