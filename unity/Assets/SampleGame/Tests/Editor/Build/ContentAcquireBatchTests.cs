#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Editor.Play;
using UnityEditor;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 取得の batch 入口の判断（終了コードと、終了の要求が 1 回だけな事）。口は全て偽物で、時計は test が進める。
    /// 実際の Unity の update と reload の通知が届く事は、ここでは見ない。
    /// </summary>
    public sealed class ContentAcquireBatchTests
    {
        private const string Id = "operation-1";

        private readonly List<int> _exits = new();
        private readonly List<string> _logs = new();
        private readonly List<string> _order = new();
        private EditorApplication.CallbackFunction? _update;
        private AssemblyReloadEvents.AssemblyReloadCallback? _reload;
        private DateTime _now;
        private Func<ContentAcquireStart> _start = null!;
        private ContentAcquireOutcome? _outcome;
        private string _running = "";
        private int _starts;

        [SetUp]
        public void SetUp()
        {
            _exits.Clear();
            _logs.Clear();
            _order.Clear();
            _update = null;
            _reload = null;
            _now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            _start = () => { _running = Id; return Start(ContentAcquireStartKind.Started, Id); };
            _outcome = null;
            _running = "";
            _starts = 0;
        }

        private static ContentAcquireStart Start(ContentAcquireStartKind kind, string id, string reason = "") =>
            new(kind, id.Length == 0 ? 0 : 1, id, "", reason, ContentAcquireTriggers.Batch);

        private static ContentAcquireOutcome Outcome(string state, string revision = "rev-1", string playRevision = "rev-1") => new()
        {
            operation = 1, operationId = Id, trigger = ContentAcquireTriggers.Batch, state = state, revision = revision, playRevision = playRevision,
            manifestSha256 = "digest-1", reason = "fixture " + state,
        };

        private void Begin(params string[] arguments) => new ContentAcquireBatch.Operation(new ContentAcquireBatch.Ports
        {
            Arguments = arguments,
            UtcNow = () => _now,
            Start = () => { _starts++; _order.Add("start"); return _start(); },
            FindOutcome = id => _outcome != null && _outcome.operationId == id ? _outcome : null,
            RunningOperationId = () => _running,
            Exit = _exits.Add,
            Log = _logs.Add,
            LogError = _logs.Add,
            AddUpdate = callback => _update += callback,
            RemoveUpdate = callback => _update -= callback,
            AddReload = callback => { _order.Add("reload"); _reload += callback; },
            RemoveReload = callback => _reload -= callback,
        }).Begin();

        private void Finish(ContentAcquireOutcome outcome)
        {
            _outcome = outcome;
            _running = "";
        }

        private void AssertExit(int code)
        {
            Assert.That(_exits, Is.EqualTo(new[] { code }), string.Join("\n", _logs));
            Assert.That(_logs, Has.Count.EqualTo(1), "最後の行は 1 つ");
            Assert.That(_logs[0], Does.Contain(" exitCode=" + code + " "));
            Assert.That(_update, Is.Null, "update の購読を残さない");
            Assert.That(_reload, Is.Null, "reload の購読を残さない");
        }

        [TestCase("Acquired")]
        [TestCase("AlreadyInstalled")]
        public void Success_WaitsForTheEnd_AndExitsZeroOnce_WithOneLine(string state)
        {
            Begin("Unity.exe", "-batchmode");
            _update!();
            _update!();
            Assert.That((_starts, _exits.Count), Is.EqualTo((1, 0)), "走っている間は終わらせない");
            Finish(Outcome(state));
            _update!();
            AssertExit(ContentAcquireBatch.ExitSuccess);
            Assert.That(_logs[0], Does.Contain("operationId=" + Id).And.Contain("trigger=Batch").And.Contain("state=" + state)
                .And.Contain("revision=rev-1").And.Contain("manifestSha256=digest-1").And.Contain("playRevision=rev-1"));
        }

        [Test]
        public void ReloadIsSubscribed_BeforeTheStart()
        {
            Begin();
            _update!();
            Assert.That(_order, Is.EqualTo(new[] { "reload", "start" }));
        }

        [TestCase("NotFound")]
        [TestCase("Canceled")]
        [TestCase("Failed")]
        public void AcquisitionFailure_IsNonZero_WithTheReason(string state)
        {
            Begin();
            _update!();
            Finish(Outcome(state));
            _update!();
            AssertExit(ContentAcquireBatch.ExitAcquireFailed);
            Assert.That(_logs[0], Does.Contain("fixture " + state));
        }

        [TestCase("rev-1", "rev-2")]
        [TestCase("rev-1", "")]
        [TestCase("", "")]
        public void PlayUsingAnotherRevision_IsNonZero(string revision, string playRevision)
        {
            Begin();
            _update!();
            Finish(Outcome("Acquired", revision, playRevision));
            _update!();
            AssertExit(ContentAcquireBatch.ExitPlayUsesAnotherRevision);
        }

        [Test]
        public void Refused_IsNonZero_WithTheReason()
        {
            _start = () => Start(ContentAcquireStartKind.Refused, "", "the pin is unresolved");
            Begin();
            _update!();
            AssertExit(ContentAcquireBatch.ExitRefused);
            Assert.That(_logs[0], Does.Contain("the pin is unresolved"));
        }

        [TestCase("-quit")]
        [TestCase("-QUIT")]
        public void QuitArgument_IsNonZero_AndNothingStarts(string argument)
        {
            Begin("Unity.exe", argument);
            AssertExit(ContentAcquireBatch.ExitQuitArgument);
            Assert.That(_starts, Is.Zero);
            Assert.That(_logs[0], Does.Contain("Remove -quit"));
        }

        [Test]
        public void Busy_IsRetriedAtAnInterval_ThenStarts()
        {
            var busy = true;
            var started = _start;
            _start = () => busy ? Start(ContentAcquireStartKind.Deferred, "", "compiling") : started();
            Begin();
            _update!();
            _update!();
            Assert.That(_starts, Is.EqualTo(1), "間隔が過ぎるまで呼び直さない");
            _now += ContentAcquireBatch.RetryInterval;
            busy = false;
            _update!();
            Finish(Outcome("Acquired"));
            _update!();
            Assert.That(_starts, Is.EqualTo(2));
            AssertExit(ContentAcquireBatch.ExitSuccess);
        }

        [Test]
        public void BusyForTenMinutes_IsNonZero_WithTheReason()
        {
            _start = () => Start(ContentAcquireStartKind.Deferred, "", "compiling");
            Begin();
            _update!();
            _now += TimeSpan.FromMinutes(10) - TimeSpan.FromTicks(1);
            _update!();
            Assert.That(_exits, Is.Empty, "10 分までは待つ");
            _now += ContentAcquireBatch.RetryInterval;
            _update!();
            AssertExit(ContentAcquireBatch.ExitBusyTimeout);
            Assert.That(_logs[0], Does.Contain("compiling"));
        }

        [Test]
        public void MissingResult_IsNonZero()
        {
            Begin();
            _update!();
            _running = "";
            _update!();
            AssertExit(ContentAcquireBatch.ExitUnexpected);
        }

        [Test]
        public void Exception_IsNonZero()
        {
            _start = () => throw new InvalidOperationException("boom");
            Begin();
            _update!();
            AssertExit(ContentAcquireBatch.ExitUnexpected);
            Assert.That(_logs[0], Does.Contain("boom"));
        }

        [Test]
        public void ReloadBeforeTheStart_IsNonZeroOnce()
        {
            Begin();
            _reload!();
            AssertExit(ContentAcquireBatch.ExitReload);
            Assert.That(_starts, Is.Zero);
        }

        [Test]
        public void ReloadDuringTheAcquisition_IsNonZeroOnce_AndALateCompletionDoesNotExitAgain()
        {
            Begin();
            _update!();
            var update = _update!;
            var reload = _reload!;
            Finish(Outcome("Canceled"));
            reload();
            Assert.That(_exits, Is.EqualTo(new[] { ContentAcquireBatch.ExitReload }));
            Assert.That(_logs.Single(), Does.Contain("state=Canceled"));

            // 購読を外した後にも、配られ途中の通知は届きうる。
            Finish(Outcome("Acquired"));
            update();
            reload();
            AssertExit(ContentAcquireBatch.ExitReload);
        }

        [Test]
        public void ReloadAfterTheCompletion_DoesNotExitAgain()
        {
            Begin();
            _update!();
            var update = _update!;
            var reload = _reload!;
            Finish(Outcome("Acquired"));
            update();
            reload();
            update();
            AssertExit(ContentAcquireBatch.ExitSuccess);
        }
    }
}
