#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using ILogger = Microsoft.Extensions.Logging.ILogger;
using NUnit.Framework;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.ContentResolution;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using SampleGame.OutGame.Title;
using UnityEngine;
using UnityEngine.UIElements;
using Kind = OneStarMaker.Runtime.ContentResolution.ContentReadiness.FailureKind;
using Result = OneStarMaker.Runtime.ContentResolution.ContentReadiness.Result;
using Status = OneStarMaker.Runtime.ContentResolution.ContentReadiness.Status;

namespace SampleGame.Tests.Editor.OutGame
{
    public sealed class TitleStartReadinessTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string Requested = "Start requested.";
        private const string TimedOut = "Start blocked: content is not ready (status=Canceled kind=None)";
        private static readonly Result Ready = new(Status.Ready);
        private static readonly Result Failed = new(Status.Failed, Kind.Unreachable);

        [Test]
        public async Task Timeout_BlocksWithoutSwitching_AndAllowsRetry()
        {
            using var f = new Fixture();
            var initial = f.Subtitle.text;
            var first = f.Start();
            var preparing = f.Subtitle.text;
            Assert.That(preparing, Is.Not.EqualTo(initial));
            Assert.That(f.Deadlines, Is.EqualTo(new[] { TimeSpan.FromSeconds(120) }));

            var source = f.AttemptSource;
            source.Cancel();
            Assert.That(f.WaitToken.IsCancellationRequested, Is.True);
            f.Complete(new Result(Status.Canceled));
            await first;
            Assert.That(f.Log.Entries.Count(x => x == (LogLevel.Warning, TimedOut)), Is.EqualTo(1));
            Assert.That(f.Subtitle.text, Is.Not.EqualTo(preparing).And.Not.EqualTo(initial));
            Assert.That(f.Scenes.Switches, Is.Zero);
            AssertDisposed(source);

            var retry = f.Start();
            Assert.That(f.Waits, Is.EqualTo(2));
            Assert.That(f.WaitToken.IsCancellationRequested, Is.False);
            Assert.That(f.Deadlines, Has.Count.EqualTo(2));
            f.Complete(Failed);
            await retry;
            Assert.That(f.Subtitle.text, Is.Not.EqualTo(initial));

            f.ReturnReadySynchronously = true;
            var readyRetry = f.Start();
            Assert.That(readyRetry.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            await readyRetry;
            Assert.That(f.Waits, Is.EqualTo(3));
            Assert.That(f.Subtitle.text, Is.EqualTo(initial));
            Assert.That(f.Scenes.Switches, Is.Zero);
        }

        [Test]
        public async Task DuplicateStart_DoesNotStartAnotherWait()
        {
            using var f = new Fixture();
            var pending = f.Start();
            await f.Start();
            Assert.That(f.Waits, Is.EqualTo(1));
            Assert.That(f.Deadlines, Has.Count.EqualTo(1));
            Assert.That(f.Log.Entries.Count(x => x.Message == Requested), Is.EqualTo(1));
            Assert.That(f.Scenes.Switches, Is.Zero);
            f.Complete(Failed);
            await pending;
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public async Task UnloadOrDispose_CancelsWait_AndIgnoresLateResult(bool disposeDirectly, bool ready)
        {
            using var f = new Fixture();
            var titleSource = (CancellationTokenSource)Field(typeof(TitleScene), "_startLifetime").GetValue(f.Title)!;
            var titleToken = titleSource.Token;
            var pending = f.Start();
            var linked = f.AttemptSource;
            var subtitle = f.Subtitle.text;
            var before = f.Log.Entries.ToArray();

            if (disposeDirectly) f.Title.Dispose();
            else await f.PreUnload();

            Assert.That(titleToken.IsCancellationRequested, Is.True);
            Assert.That(f.WaitToken.IsCancellationRequested, Is.True);
            AssertDisposed(titleSource);
            Assert.That(linked.Token.IsCancellationRequested, Is.True, "The waiting operation still owns its linked source.");

            await f.PreUnload();
            f.Title.Dispose();
            f.Complete(ready ? Ready : Failed);
            await pending;
            AssertDisposed(linked);
            Assert.That(f.Log.Entries, Is.EqualTo(before));
            Assert.That(f.Subtitle.text, Is.EqualTo(subtitle));
            Assert.That(f.Scenes.Switches, Is.Zero);
        }

        [Test]
        public async Task ClosingBeforePreUnload_IgnoresLateFailure()
        {
            using var f = new Fixture();
            var pending = f.Start();
            var subtitle = f.Subtitle.text;
            var before = f.Log.Entries.ToArray();
            f.Instance.IsAvailable = false;
            Assert.That(f.WaitToken.IsCancellationRequested, Is.False);

            f.Complete(Failed);
            await pending;
            Assert.That(f.Subtitle.text, Is.EqualTo(subtitle));
            Assert.That(f.Log.Entries, Is.EqualTo(before));
            Assert.That(f.Scenes.Switches, Is.Zero);
            AssertDisposed(f.AttemptSource);
        }

        private static void AssertDisposed(CancellationTokenSource source)
            => Assert.Throws<ObjectDisposedException>(() => { _ = source.Token; });

        private static FieldInfo Field(Type type, string name) => type.GetField(name, Private)
            ?? throw new MissingFieldException(type.FullName, name);

        private static object? Call(object target, string method, params object[] args)
            => (target.GetType().GetMethod(method, Private)
                ?? throw new MissingMethodException(target.GetType().FullName, method)).Invoke(target, args);

        private sealed class Fixture : IDisposable
        {
            private readonly SceneResource _resource = ScriptableObject.CreateInstance<SceneResource>();
            private readonly GameObject _viewObject = new("Title readiness fixture");
            private UniTaskCompletionSource<Result>? _completion;

            internal Fixture()
            {
                Title = new TitleScene(_resource, Scenes, Scenes, Log, Wait, SetDeadline);
                var view = _viewObject.AddComponent<TitleView>();
                var root = new VisualElement { name = "title-panel" };
                root.Add(new Label { name = "title-label" });
                root.Add(Subtitle);
                root.Add(new Button { name = "start-button" });
                root.Add(new Button { name = "pulse-button" });
                Call(view, "OnRootCreated", root);
                Field(typeof(SceneBase), "_uiView").SetValue(Title, view);
                Field(typeof(SceneBase), "_transitions").SetValue(Title, Scenes);
                Field(typeof(SceneBase), "_self").SetValue(Title, Instance);
            }

            internal TitleScene Title { get; }
            internal FakeScenes Scenes { get; } = new();
            internal FakeInstance Instance { get; } = new();
            internal LogCapture Log { get; } = new();
            internal Label Subtitle { get; } = new() { name = "subtitle-label" };
            internal List<TimeSpan> Deadlines { get; } = new();
            internal CancellationTokenSource AttemptSource { get; private set; } = null!;
            internal CancellationToken WaitToken { get; private set; }
            internal int Waits { get; private set; }
            internal bool ReturnReadySynchronously { get; set; }

            internal UniTask Start() => (UniTask)Call(Title, "StartAsync")!;
            internal UniTask PreUnload() => (UniTask)Call(Title, "OnPreUnLoadedImpl")!;
            internal void Complete(Result result) => _completion!.TrySetResult(result);

            private UniTask<Result> Wait(CancellationToken token)
            {
                Waits++;
                WaitToken = token;
                if (ReturnReadySynchronously)
                {
                    // Keep Title visible when readiness completes after the first transition check.
                    Scenes.IsBusy = true;
                    return UniTask.FromResult(Ready);
                }

                _completion = new UniTaskCompletionSource<Result>();
                return _completion.Task;
            }

            private void SetDeadline(CancellationTokenSource source, TimeSpan timeout)
            {
                AttemptSource = source;
                Deadlines.Add(timeout);
            }

            public void Dispose()
            {
                Title.Dispose();
                _completion?.TrySetResult(Failed);
                UnityEngine.Object.DestroyImmediate(_viewObject);
                UnityEngine.Object.DestroyImmediate(_resource);
                Log.Dispose();
            }
        }

        private sealed class LogCapture : ILoggerFactory, ILogger
        {
            internal List<(LogLevel Level, string Message)> Entries { get; } = new();
            public ILogger CreateLogger(string categoryName) => this;
            public void AddProvider(ILoggerProvider provider) => throw new NotSupportedException();
            public void Dispose() { }
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter) => Entries.Add((logLevel, formatter(state, exception)));
        }

        private sealed class FakeInstance : ISceneInstance
        {
            public string Identity => "Title";
            public ISceneInstance? Parent => null;
            public long Sequence => 0;
            public bool HasReachedReady => true;
            public bool IsClosing => !IsAvailable;
            public bool IsAvailable { get; set; } = true;
            public bool IsServicePublished => IsAvailable;
            public bool IsEnded => false;
            public UniTask<bool> WhenReady => UniTask.FromResult(true);
            public UniTask<SceneEnd> WhenEnded => throw new NotSupportedException();
            public UniTask<SceneLifetimeEnd> Ended => throw new NotSupportedException();
            public bool TryGetService<T>(out T service) where T : class { service = null!; return false; }
            public UniTask<T> WaitService<T>(CancellationToken ct = default) where T : class => throw new NotSupportedException();
        }

        private sealed class FakeScenes : ISceneQuery, ISceneController, ISceneTransitions
        {
            internal int Switches { get; private set; }
            public bool CanGoBack => false;
            public bool IsBusy { get; set; }
            public SceneTransition? Current => null;
            public IReadOnlyList<SceneHistoryEntry> History => Array.Empty<SceneHistoryEntry>();
            public SceneBase? GetLoadedScene(string identity) => null;
            public bool IsSceneLoaded(string identity) => false;
            public bool IsSceneStable(string identity) => false;
            public void ClearHistory() { }

            public SceneTransition Switch(ISceneInstance? from, string to, CancellationToken ct, SceneTransitionOptions? options)
            {
                Switches++;
                throw new InvalidOperationException("The Title must stay active in this test.");
            }

            public SceneTransition GoBack(CancellationToken ct, SceneTransitionOptions? options) => throw new NotSupportedException();
            public UniTask GoBack(CancellationToken ct, SceneContext? context, LoadingDisplayType loadingDisplay,
                IReadOnlyDictionary<string, string>? telemetryTags) => throw new NotSupportedException();
            public UniTask AddScene(string sceneIdentify, Func<UniTask>? afterOnLoadedTask, CancellationToken ct, SceneContext? context,
                IProgress<SceneLoadProgress>? progress, LoadingDisplayType loadingDisplay, IReadOnlyDictionary<string, string>? telemetryTags,
                int priority, TelemetryLevel telemetryLevel) => throw new NotSupportedException();
            public UniTask SwitchScene(string? fromSceneIdentify, string toSceneIdentify, CancellationToken ct, SceneContext? context,
                LoadingDisplayType loadingDisplay, IReadOnlyDictionary<string, string>? telemetryTags) => throw new NotSupportedException();
            public UniTask UnloadScene(string sceneIdentify, LoadingDisplayType loadingDisplay,
                IReadOnlyDictionary<string, string>? telemetryTags, TelemetryLevel telemetryLevel) => throw new NotSupportedException();
        }
    }
}
