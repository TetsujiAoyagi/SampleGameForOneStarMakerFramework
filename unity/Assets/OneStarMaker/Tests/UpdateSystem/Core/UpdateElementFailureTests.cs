#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using OneStarMaker.Foundation.Logging;
using OneStarMaker.Foundation.UpdateSystem;
using OneStarMaker.Foundation.UpdateSystem.World;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.UpdateSystem
{
    /// <summary>
    /// managed Element の Update / LateUpdate の例外が、その Element の中に留まり、識別できる記録を残す事を検証する。
    /// 同じ layer の後続と後の layer が続く事は <see cref="UpdateCoordinatorTests"/> が持つ。ここは、
    /// フレーム末尾の処理、記録の中身と件数、記録そのものの失敗、例外が無い時の費用を持つ。
    /// </summary>
    [TestFixture]
    public sealed class UpdateElementFailureTests
    {
        private static readonly string ThrowingTypeName = typeof(ThrowingElement).FullName!;

        private readonly List<string> _unityErrors = new();
        private UpdateCoordinator _coordinator = null!;

        [SetUp]
        public void SetUp()
        {
            _coordinator = new UpdateCoordinator();
            _unityErrors.Clear();
            Application.logMessageReceived += CaptureUnityError;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= CaptureUnityError;
        }

        [Test]
        public void RunLateUpdate_解除を要求してから投げても同じフレームで反映と解除が済む()
        {
            var command = new CountingCommand();
            var enqueued = false;
            var leading = new ActionElement
            {
                OnLateUpdate = () =>
                {
                    if (enqueued)
                        return;
                    enqueued = true;
                    _coordinator.EnqueueMainThreadApply(command);
                }
            };
            ActionElement? failing = null;
            failing = new ActionElement
            {
                OnLateUpdate = () =>
                {
                    _coordinator.TryGetHandle(failing!, out var handle);
                    _coordinator.RequestUnregister(handle);
                    throw new InvalidOperationException("failed after unregister request");
                }
            };
            _coordinator.RegisterElement("Gameplay", leading, executionOrder: 10);
            _coordinator.RegisterElement("Gameplay", failing, executionOrder: 20);

            LogAssert.Expect(LogType.Error, new Regex("failed after unregister request"));
            RunFrameUntilLateUpdate();

            Assert.That(command.ApplyCount, Is.Zero, "反映はフレーム末尾まで遅れる");
            Assert.That(_coordinator.ApplyMainThreadChanges(), Is.EqualTo(1));
            Assert.That(command.ApplyCount, Is.EqualTo(1));
            Assert.That(_coordinator.ApplyStructuralChanges(), Is.EqualTo(1));
            Assert.That(_coordinator.TryGetHandle(failing, out _), Is.False);

            RunFrameUntilLateUpdate();
            _coordinator.ApplyMainThreadChanges();

            Assert.That(leading.LateUpdateCount, Is.EqualTo(2));
            Assert.That(failing.UpdateCount, Is.EqualTo(1));
            Assert.That(failing.LateUpdateCount, Is.EqualTo(1));
            Assert.That(command.ApplyCount, Is.EqualTo(1));
        }

        [Test]
        public void 投げ続けるElementは毎フレーム呼ばれ例外1回につき識別できる記録が1件ずつ出る()
        {
            var logger = new RecordingLogger();
            _coordinator.SetLogger(logger);
            var first = new ThrowingElement("first");
            var second = new ThrowingElement("second");
            _coordinator.RegisterElement("Gameplay", first, executionOrder: 10);
            _coordinator.RegisterElement("Gameplay", second, executionOrder: 20);
            var firstHandle = HandleText(first);
            var secondHandle = HandleText(second);
            Assert.That(firstHandle, Is.Not.EqualTo(secondHandle));

            var expected = new List<(string Handle, string Phase, uint Frame, string Message)>();
            for (var frame = 1u; frame <= 2u; frame++)
            {
                foreach (var phase in new[] { "Update", "LateUpdate" })
                {
                    expected.Add((firstHandle, phase, frame, "first failed in " + phase));
                    expected.Add((secondHandle, phase, frame, "second failed in " + phase));
                }
            }

            foreach (var record in expected)
                LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(record.Message)));

            for (var frame = 0; frame < 2; frame++)
            {
                RunFrameUntilLateUpdate();
                _coordinator.ApplyMainThreadChanges();
                _coordinator.ApplyStructuralChanges();
            }

            Assert.That(_unityErrors, Has.Count.EqualTo(expected.Count));
            Assert.That(logger.Records, Has.Count.EqualTo(expected.Count));
            for (var i = 0; i < expected.Count; i++)
            {
                var (handle, phase, frame, message) = expected[i];
                var lines = _unityErrors[i].Split('\n');
                Assert.That(lines[0].TrimEnd('\r'), Is.EqualTo(
                    IdentityLine(ThrowingTypeName, handle, phase, "Gameplay", frame)));
                Assert.That(_unityErrors[i], Does.Contain("InvalidOperationException: " + message));

                var record = logger.Records[i];
                Assert.That(record.Level, Is.EqualTo(LogLevel.Error));
                Assert.That(record.Exception, Is.TypeOf<InvalidOperationException>());
                Assert.That(record.Exception!.Message, Is.EqualTo(message));
                Assert.That(record.Values["ElementType"], Is.EqualTo(ThrowingTypeName));
                Assert.That(record.Values["Handle"], Is.EqualTo(handle));
                Assert.That(record.Values["Phase"], Is.EqualTo(phase));
                Assert.That(record.Values["Layer"], Is.EqualTo("Gameplay"));
                Assert.That(record.Values["Frame"], Is.EqualTo(frame));
            }
        }

        [Test]
        public void RunUpdate_loggerが投げても後続が走りUnityログは残る()
        {
            var logger = new RecordingLogger { ThrowOnLog = true };
            _coordinator.SetLogger(logger);
            var failing = new ThrowingElement("target");
            var following = new ActionElement();
            _coordinator.RegisterElement("Gameplay", failing, executionOrder: 10);
            _coordinator.RegisterElement("Gameplay", following, executionOrder: 20);
            _coordinator.ActivatePendingRegistrations();

            LogAssert.Expect(LogType.Error, new Regex("target failed in Update"));
            _coordinator.RunUpdate(1f, 1f);

            Assert.That(logger.Records, Has.Count.EqualTo(1), "logger まで届いて、そこで投げている");
            Assert.That(following.UpdateCount, Is.EqualTo(1));
            Assert.That(_unityErrors, Has.Count.EqualTo(1));
            Assert.That(_unityErrors[0], Does.StartWith(
                IdentityLine(ThrowingTypeName, HandleText(failing), "Update", "Gameplay", 1)));
        }

        [Test]
        public void RunUpdate_例外のToStringが投げても後続が走り識別行は残る()
        {
            var failing = new ActionElement { OnUpdate = () => throw new UnprintableException() };
            var following = new ActionElement();
            _coordinator.RegisterElement("Gameplay", failing, executionOrder: 10);
            _coordinator.RegisterElement("Gameplay", following, executionOrder: 20);
            _coordinator.ActivatePendingRegistrations();

            LogAssert.Expect(LogType.Error, new Regex(nameof(UnprintableException)));
            RunUpdateWithoutLeakingException();

            Assert.That(following.UpdateCount, Is.EqualTo(1));
            Assert.That(_unityErrors, Has.Count.EqualTo(1));
            Assert.That(_unityErrors[0], Does.StartWith(
                IdentityLine(typeof(ActionElement).FullName!, HandleText(failing), "Update", "Gameplay", 1)));
            Assert.That(_unityErrors[0], Does.Contain(typeof(UnprintableException).FullName!));
        }

        [Test]
        public void RunUpdate_例外の記録が実物のrollingJSONに残る()
        {
            var root = Directory.CreateDirectory(
                Path.Combine(Path.GetTempPath(), "osm-element-failure-" + Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                var failing = new ThrowingElement("target");
                _coordinator.RegisterElement("Gameplay", failing);
                _coordinator.ActivatePendingRegistrations();
                using (var factory = new AppLoggerFactory(root))
                {
                    _coordinator.SetLogger(factory.CreateLogger<UpdateCoordinator>());
                    LogAssert.Expect(LogType.Error, new Regex("target failed in Update"));
                    _coordinator.RunUpdate(1f, 1f);
                }

                // factory の Dispose が書き込みを終えるので、待たずに読める。
                var rows = Directory.GetFiles(root, "*.log")
                    .SelectMany(path => File.ReadAllLines(path, Encoding.UTF8))
                    .Where(line => line.Length > 0)
                    .ToArray();
                Assert.That(rows, Has.Length.EqualTo(1));
                using var document = JsonDocument.Parse(rows[0]);
                var row = document.RootElement;
                Assert.That(row.GetProperty("LogLevel").GetString(), Is.EqualTo("Error"));
                Assert.That(row.GetProperty("Category").GetString(), Is.EqualTo(typeof(UpdateCoordinator).FullName));
                Assert.That(row.GetProperty("ElementType").GetString(), Is.EqualTo(ThrowingTypeName));
                Assert.That(row.GetProperty("Handle").GetString(), Is.EqualTo(HandleText(failing)));
                Assert.That(row.GetProperty("Phase").GetString(), Is.EqualTo("Update"));
                Assert.That(row.GetProperty("Layer").GetString(), Is.EqualTo("Gameplay"));
                Assert.That(row.GetProperty("Frame").GetUInt32(), Is.EqualTo(1u));
                Assert.That(row.GetProperty("Exception").GetProperty("Message").GetString(),
                    Does.Contain("target failed in Update"));
                Assert.That(Directory.GetFiles(root, "logging-errors_*.txt").SelectMany(File.ReadAllLines), Is.Empty);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        // JSON への変換は logger の worker で例外の Message・StackTrace・InnerException を読む。
        // そこで投げると、呼び出し側の try では守れず、行が丸ごと消える。
        [TestCase("Message が投げる")]
        [TestCase("ToString が投げる")]
        [TestCase("InnerException の Message が投げる")]
        [TestCase("AggregateException の 2 件目の Message が投げる")]
        [TestCase("InnerException が深すぎる")]
        [TestCase("InnerException が 30000 段ある")]
        [TestCase("AggregateException が 30000 段ある")]
        [TestCase("AggregateException の 2 件目が 30000 段ある")]
        [TestCase("Message が別の thread で投げる")]
        [TestCase("InnerException の Message が別の thread で投げる")]
        [TestCase("ActualValue の ToString が別の thread で投げる")]
        public void RunUpdate_読めない例外でも記録が実物のrollingJSONに残る(string condition)
        {
            var (thrown, expectedTexts) = CreateUnreadable(condition);
            var root = Directory.CreateDirectory(
                Path.Combine(Path.GetTempPath(), "osm-element-failure-" + Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                var failing = new ActionElement { OnUpdate = () => throw thrown };
                var following = new ActionElement();
                _coordinator.RegisterElement("Gameplay", failing, executionOrder: 10);
                _coordinator.RegisterElement("Gameplay", following, executionOrder: 20);
                _coordinator.ActivatePendingRegistrations();
                using (var factory = new AppLoggerFactory(root))
                {
                    _coordinator.SetLogger(factory.CreateLogger<UpdateCoordinator>());
                    LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(thrown.GetType().FullName!)));
                    RunUpdateWithoutLeakingException();
                }

                Assert.That(following.UpdateCount, Is.EqualTo(1));
                Assert.That(_unityErrors, Has.Count.EqualTo(1));
                Assert.That(_unityErrors[0], Does.StartWith(
                    IdentityLine(typeof(ActionElement).FullName!, HandleText(failing), "Update", "Gameplay", 1)));

                var rows = Directory.GetFiles(root, "*.log")
                    .SelectMany(path => File.ReadAllLines(path, Encoding.UTF8))
                    .Where(line => line.Length > 0)
                    .ToArray();
                Assert.That(rows, Has.Length.EqualTo(1), "変換に失敗した行は丸ごと捨てられる");
                using var document = JsonDocument.Parse(rows[0]);
                var row = document.RootElement;
                Assert.That(row.GetProperty("LogLevel").GetString(), Is.EqualTo("Error"));
                Assert.That(row.GetProperty("ElementType").GetString(), Is.EqualTo(typeof(ActionElement).FullName));
                Assert.That(row.GetProperty("Handle").GetString(), Is.EqualTo(HandleText(failing)));
                Assert.That(row.GetProperty("Phase").GetString(), Is.EqualTo("Update"));
                Assert.That(row.GetProperty("Layer").GetString(), Is.EqualTo("Gameplay"));
                Assert.That(row.GetProperty("Frame").GetUInt32(), Is.EqualTo(1u));
                var exceptionText = ExceptionText(row.GetProperty("Exception"));
                Assert.That(exceptionText, Does.Contain(thrown.GetType().FullName!));
                foreach (var expected in expectedTexts)
                {
                    Assert.That(exceptionText, Does.Contain(expected));
                    Assert.That(_unityErrors[0], Does.Contain(expected));
                }

                Assert.That(Directory.GetFiles(root, "logging-errors_*.txt").SelectMany(File.ReadAllLines), Is.Empty);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RunUpdate_代わりの例外を渡しても元の全文がUnityログとToStringに残る(bool deep)
        {
            Exception thrown = new MessageOnlyUnreadableException();
            if (deep)
            {
                thrown = CreateNested(40);
            }

            var logger = new RecordingLogger();
            _coordinator.SetLogger(logger);
            _coordinator.RegisterElement("Gameplay", new ActionElement { OnUpdate = () => throw thrown });
            _coordinator.ActivatePendingRegistrations();
            LogAssert.Expect(LogType.Error, new Regex("Element の例外を捕まえました"));
            RunUpdateWithoutLeakingException();

            var fullText = thrown.ToString();
            Assert.That(fullText, Does.Contain(deep ? "innermost" : "readable text"));
            Assert.That(_unityErrors, Has.Count.EqualTo(1));
            Assert.That(_unityErrors[0], Does.Contain(fullText));
            Assert.That(logger.Records, Has.Count.EqualTo(1));
            var logged = logger.Records[0].Exception!;
            Assert.That(logged, Is.Not.SameAs(thrown));
            Assert.That(logged.ToString(), Is.EqualTo(fullText));
            Assert.That(logged.Message, Does.StartWith(thrown.GetType().FullName!));

            var last = logged;
            while (last.InnerException != null)
                last = last.InnerException;
            // 途中で切った事が、JSON だけを読む人にも分かる。
            Assert.That(last.Message.Contains("省略"), Is.EqualTo(deep));
        }

        [TestCase(UpdateExecutionPhase.Update)]
        [TestCase(UpdateExecutionPhase.LateUpdate)]
        public void ExecuteManaged_Elementの取得の例外は記録せずに伝播する(UpdateExecutionPhase phase)
        {
            var context = new UpdateFrameContext(1, 1f, 1f, 1f, isPaused: false);

            var thrown = Assert.Throws<InvalidOperationException>(() =>
            {
                var batch = new ManagedExecutionBatch(
                    phase,
                    new[] { new UpdateHandle(0, 1) },
                    new UnreadableElementList(),
                    in context);
                SequentialUpdateExecutionBackend.Instance.ExecuteManaged(in batch);
            });

            Assert.That(thrown!.Message, Is.EqualTo("indexer failed"));
            Assert.That(_unityErrors, Is.Empty);
        }

        [TestCase(UpdateExecutionPhase.Update)]
        [TestCase(UpdateExecutionPhase.LateUpdate)]
        public void ExecuteManaged_nullの要素の例外は記録せずに伝播する(UpdateExecutionPhase phase)
        {
            var following = new ActionElement();
            var context = new UpdateFrameContext(1, 1f, 1f, 1f, isPaused: false);

            Assert.Throws<NullReferenceException>(() =>
            {
                var batch = new ManagedExecutionBatch(
                    phase,
                    new[] { new UpdateHandle(0, 1), new UpdateHandle(1, 1) },
                    new IUpdateElement[] { null!, following },
                    in context);
                SequentialUpdateExecutionBackend.Instance.ExecuteManaged(in batch);
            });

            Assert.That(following.UpdateCount + following.LateUpdateCount, Is.Zero);
            Assert.That(_unityErrors, Is.Empty);
        }

        [Test]
        public void ExecuteManaged_handleを取れない例外でも後続が走りindexつきの記録が残る()
        {
            var following = new ActionElement();
            var context = new UpdateFrameContext(7, 1f, 1f, 1f, isPaused: false);
            var batch = new ManagedExecutionBatch(
                UpdateExecutionPhase.Update,
                Array.Empty<UpdateHandle>(),
                new IUpdateElement[] { new ThrowingElement("target"), following },
                in context);

            LogAssert.Expect(LogType.Error, new Regex("target failed in Update"));
            SequentialUpdateExecutionBackend.Instance.ExecuteManaged(in batch);

            Assert.That(following.UpdateCount, Is.EqualTo(1));
            Assert.That(_unityErrors, Has.Count.EqualTo(1));
            Assert.That(_unityErrors[0], Does.StartWith(
                IdentityLine(ThrowingTypeName, "unknown index=0", "Update", "unknown", 7)));
        }

        [Test]
        public void ExecuteManaged_不正なphaseは記録せずに投げる()
        {
            var logger = new RecordingLogger();
            var failureLog = new ManagedElementFailureLog();
            failureLog.SetLogger(logger);
            var element = new ActionElement();
            var context = new UpdateFrameContext(1, 1f, 1f, 1f, isPaused: false);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                var batch = new ManagedExecutionBatch(
                    (UpdateExecutionPhase)99,
                    new[] { new UpdateHandle(0, 1) },
                    new IUpdateElement[] { element },
                    in context,
                    "Gameplay",
                    failureLog);
                SequentialUpdateExecutionBackend.Instance.ExecuteManaged(in batch);
            });

            Assert.That(element.UpdateCount, Is.Zero);
            Assert.That(element.LateUpdateCount, Is.Zero);
            Assert.That(logger.Records, Is.Empty);
            Assert.That(_unityErrors, Is.Empty);
        }

        [Test]
        public void 例外が無いフレームのUpdateとLateUpdateはGCAllocしない()
        {
            _coordinator.SetLogger(new RecordingLogger());
            var elements = new[] { new ActionElement(), new ActionElement(), new ActionElement() };
            _coordinator.RegisterElement("Early", elements[0], layerOrder: 10);
            _coordinator.RegisterElement("Early", elements[1], layerOrder: 10);
            _coordinator.RegisterElement("Late", elements[2], layerOrder: 20);
            // 初回だけの確保（buffer の拡張、JIT）を計測の前に済ませる。
            RunFrameUntilLateUpdate();

            const ProfilerRecorderOptions options =
                ProfilerRecorderOptions.SumAllSamplesInFrame |
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread;
            using var recorder = new ProfilerRecorder(ProfilerCategory.Internal, "GC.Alloc", 1, options);
            Assert.That(recorder.Valid, Is.True);

            // 陽性対照。recorder が確保を検出できなければ、下の 0 件は何も示さない。
            recorder.Start();
            try
            {
                var positiveControl = new byte[4096];
                GC.KeepAlive(positiveControl);
            }
            finally
            {
                recorder.Stop();
            }

            var positiveEvents = recorder.Count == 0 ? 0L : recorder.GetSample(0).Count;
            Assert.That(positiveEvents, Is.GreaterThan(0L));
            recorder.Reset();
            Assert.That(recorder.Count, Is.Zero);

            const int frames = 1000;
            recorder.Start();
            try
            {
                for (var i = 0; i < frames; i++)
                {
                    _coordinator.RunUpdate(1f, 1f);
                    _coordinator.RunLateUpdate(1f, 1f);
                }
            }
            finally
            {
                recorder.Stop();
            }

            var targetEvents = recorder.Count == 0 ? 0L : recorder.GetSample(0).Count;
            TestContext.WriteLine($"GC.Alloc positiveEvents={positiveEvents}, targetEvents={targetEvents}, frames={frames}");
            Assert.That(targetEvents, Is.Zero);
            foreach (var element in elements)
            {
                Assert.That(element.UpdateCount, Is.EqualTo(frames + 1));
                Assert.That(element.LateUpdateCount, Is.EqualTo(frames + 1));
            }
        }

        private void RunFrameUntilLateUpdate()
        {
            _coordinator.ActivatePendingRegistrations();
            _coordinator.RunUpdate(1f, 1f);
            _coordinator.RunLateUpdate(1f, 1f);
        }

        // 隔離が壊れると、例外は test まで抜ける。NUnit は記録のために例外の Message や InnerException を読むので、
        // 読むと投げる・溢れる例外を渡すと、test の失敗にならずに Editor ごと落ちる。型名だけで失敗させる。
        private void RunUpdateWithoutLeakingException()
        {
            string? escapedType = null;
            try
            {
                _coordinator.RunUpdate(1f, 1f);
            }
            catch (Exception exception)
            {
                escapedType = exception.GetType().FullName;
            }

            if (escapedType != null)
                Assert.Fail("Element の例外が RunUpdate から抜けました: " + escapedType);
        }

        private string HandleText(IUpdateElement element)
        {
            Assert.That(_coordinator.TryGetHandle(element, out var handle), Is.True);
            return $"{handle.Slot}:{handle.Generation}";
        }

        private static string IdentityLine(string type, string handle, string phase, string layer, uint frame)
            => $"[UpdateSystem] Element の例外を捕まえました。type={type} handle={handle} phase={phase} layer={layer} frame={frame}";

        // 期待する文字列は、読める部分が Unity のログと JSON の両方に残る事を見る。
        private static (Exception Thrown, string[] ExpectedTexts) CreateUnreadable(string condition)
        {
            switch (condition)
            {
                case "Message が投げる":
                    return (new UnreadableMessageException(), Array.Empty<string>());
                case "ToString が投げる":
                    return (new UnprintableException("readable message"), new[] { "readable message" });
                case "InnerException の Message が投げる":
                    return (
                        new InvalidOperationException("outer message", new UnreadableMessageException()),
                        new[] { "outer message", typeof(UnreadableMessageException).FullName! });
                case "AggregateException の 2 件目の Message が投げる":
                    return (
                        new AggregateException(
                            new InvalidOperationException("first message"),
                            new UnreadableMessageException()),
                        new[] { "first message" });
                case "InnerException が深すぎる":
                    // Utf8JsonWriter の既定の上限は 1000 段。
                    return (CreateNested(1500), new[] { "level 1499", "省略" });
                case "InnerException が 30000 段ある":
                    // 再帰で全文を作ると stack が溢れ、process ごと落ちる深さ。
                    return (CreateNested(30000), new[] { "level 29999", "省略" });
                case "AggregateException が 30000 段ある":
                    // こちらは Message も子を再帰で読む。
                    Exception aggregate = new InvalidOperationException("innermost");
                    for (var i = 0; i < 30000; i++)
                        aggregate = new AggregateException(aggregate);
                    return (aggregate, new[] { "省略" });
                case "AggregateException の 2 件目が 30000 段ある":
                    // InnerException の連なりだけを数えると 2 段に見える。
                    return (
                        new AggregateException(new InvalidOperationException("first message"), CreateNested(30000)),
                        new[] { "first message", "省略" });
                case "Message が別の thread で投げる":
                    return (new ThreadBoundException("bound message"), new[] { "bound message" });
                case "InnerException の Message が別の thread で投げる":
                    return (
                        new InvalidOperationException("outer message", new ThreadBoundException("bound message")),
                        new[] { "outer message", typeof(ThreadBoundException).FullName!, "bound message" });
                case "ActualValue の ToString が別の thread で投げる":
                    // BCL の例外でも、Message の中で利用者の code を呼ぶ物が在る。
                    return (
                        new ArgumentOutOfRangeException("speed", new ThreadBoundValue("bound value"), "out of range"),
                        new[] { "out of range", "bound value" });
                default:
                    throw new ArgumentOutOfRangeException(nameof(condition), condition, null);
            }
        }

        private static Exception CreateNested(int depth)
        {
            Exception nested = new InvalidOperationException("innermost");
            for (var i = 0; i < depth; i++)
                nested = new InvalidOperationException("level " + i, nested);
            return nested;
        }

        private static string ExceptionText(JsonElement exception)
        {
            var text = new StringBuilder();
            while (exception.ValueKind == JsonValueKind.Object)
            {
                text.AppendLine(exception.GetProperty("Name").GetString());
                text.AppendLine(exception.GetProperty("Message").GetString());
                exception = exception.GetProperty("InnerException");
            }

            return text.ToString();
        }

        private void CaptureUnityError(string message, string stackTrace, LogType type)
        {
            if (type != LogType.Log && type != LogType.Warning)
                _unityErrors.Add(message);
        }

        private sealed class ActionElement : IUpdateElement
        {
            public Action? OnUpdate { get; set; }
            public Action? OnLateUpdate { get; set; }
            public int UpdateCount { get; private set; }
            public int LateUpdateCount { get; private set; }

            public void OnElementStart()
            {
            }

            public void OnElementUpdate(in UpdateFrameContext context)
            {
                UpdateCount++;
                OnUpdate?.Invoke();
            }

            public void OnElementLateUpdate(in UpdateFrameContext context)
            {
                LateUpdateCount++;
                OnLateUpdate?.Invoke();
            }
        }

        private sealed class ThrowingElement : IUpdateElement
        {
            private readonly string _name;

            public ThrowingElement(string name) => _name = name;

            public void OnElementStart()
            {
            }

            public void OnElementUpdate(in UpdateFrameContext context)
                => throw new InvalidOperationException(_name + " failed in Update");

            public void OnElementLateUpdate(in UpdateFrameContext context)
                => throw new InvalidOperationException(_name + " failed in LateUpdate");
        }

        private sealed class UnprintableException : Exception
        {
            public UnprintableException()
            {
            }

            public UnprintableException(string message)
                : base(message)
            {
            }

            public override string ToString() => throw new InvalidOperationException("ToString failed");
        }

        private sealed class UnreadableMessageException : Exception
        {
            public override string Message => throw new InvalidOperationException("Message failed");
        }

        private sealed class MessageOnlyUnreadableException : Exception
        {
            public override string Message => throw new InvalidOperationException("Message failed");

            public override string ToString() => "readable text";
        }

        // Unity の API に触る getter の代わり。作られた thread でだけ読める。
        private sealed class ThreadBoundException : Exception
        {
            private readonly ThreadBoundValue _message;

            public ThreadBoundException(string message) => _message = new ThreadBoundValue(message);

            public override string Message => _message.ToString();
        }

        private sealed class ThreadBoundValue
        {
            private readonly int _threadId = Thread.CurrentThread.ManagedThreadId;
            private readonly string _text;

            public ThreadBoundValue(string text) => _text = text;

            public override string ToString()
                => Thread.CurrentThread.ManagedThreadId == _threadId
                    ? _text
                    : throw new InvalidOperationException("read from another thread");
        }

        private sealed class UnreadableElementList : IReadOnlyList<IUpdateElement>
        {
            public int Count => 1;

            public IUpdateElement this[int index] => throw new InvalidOperationException("indexer failed");

            public IEnumerator<IUpdateElement> GetEnumerator() => throw new NotSupportedException();

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        private sealed class CountingCommand : IMainThreadApplyCommand
        {
            public int ApplyCount { get; private set; }

            public void Apply() => ApplyCount++;
        }

        private sealed class RecordingLogger : ILogger<UpdateCoordinator>
        {
            public List<(LogLevel Level, Exception? Exception, Dictionary<string, object?> Values)> Records { get; } = new();

            public bool ThrowOnLog { get; set; }

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                var values = ((IEnumerable<KeyValuePair<string, object?>>)state!)
                    .ToDictionary(pair => pair.Key, pair => pair.Value);
                Records.Add((logLevel, exception, values));
                if (ThrowOnLog)
                    throw new InvalidOperationException("logger failed");
            }

            public bool IsEnabled(LogLevel logLevel) => true;

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        }
    }
}
