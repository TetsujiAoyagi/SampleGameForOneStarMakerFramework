#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 取得の依頼の規則（AC10）。file の口（記憶の上の file）・時刻・idle・launcher の口を差し替え、競合は rename の口の直前に注入する。
    /// </summary>
    public sealed class ContentAcquireRequestsTests
    {
        private const string Request = "req.json";
        private const string Processing = "req.processing.json";
        private const string Valid = "{\"version\":1,\"requestId\":\"r1\",\"requestedUtc\":\"2026-11-30T00:00:00Z\",\"source\":\"script\"}";

        private readonly Dictionary<string, string> _files = new();
        private readonly List<string> _warnings = new();
        private readonly Queue<ContentAcquireStart> _starts = new();
        private readonly Dictionary<string, ContentAcquireOutcome> _outcomes = new();
        private int _startCalls;
        private string _running = "";
        private bool _idle;
        private DateTime _now;
        // 次の rename の直前に 1 回だけ走らせる（競合の注入）。
        private Action? _beforeMove;
        // 次の rename を宛先以外の理由で失敗させる回数。
        private int _failMoves;
        private ContentAcquireRequestProcessor _processor = null!;

        [SetUp]
        public void SetUp()
        {
            _files.Clear();
            _warnings.Clear();
            _starts.Clear();
            _outcomes.Clear();
            _startCalls = 0;
            _running = "";
            _idle = true;
            _now = new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc);
            _beforeMove = null;
            _failMoves = 0;
            _processor = new ContentAcquireRequestProcessor(new ContentAcquireRequestPorts
            {
                RequestPath = Request,
                ProcessingPath = Processing,
                Exists = path => _files.ContainsKey(path),
                ReadAllText = path => _files[path],
                Move = (source, destination) =>
                {
                    var before = _beforeMove;
                    _beforeMove = null;
                    before?.Invoke();
                    if (_failMoves > 0)
                    {
                        _failMoves--;
                        return (ContentAcquireRequestMove.Failed, "fixture sharing violation");
                    }
                    if (_files.ContainsKey(destination)) return (ContentAcquireRequestMove.DestinationExists, "exists");
                    _files[destination] = _files[source];
                    _files.Remove(source);
                    return (ContentAcquireRequestMove.Moved, "");
                },
                Delete = path => _files.Remove(path),
                UtcNow = () => _now,
                IsIdle = () => _idle,
                Start = () =>
                {
                    _startCalls++;
                    var start = _starts.Dequeue();
                    if (start.Kind == ContentAcquireStartKind.Started) _running = start.OperationId;
                    return start;
                },
                RunningId = () => _running,
                FindOutcome = id => _outcomes.TryGetValue(id, out var outcome) ? outcome : null,
                Warn = _warnings.Add,
            });
        }

        /// <summary>poll の間隔を過ぎてから 1 tick。</summary>
        private void Poll()
        {
            _now += ContentAcquireRequestProcessor.PollInterval;
            _processor.Tick();
        }

        private void Finish(string id, string state)
        {
            _outcomes[id] = new ContentAcquireOutcome { operation = 5, operationId = id, state = state, reason = state == "Acquired" ? "" : "fixture" };
            _running = "";
        }

        private static ContentAcquireStart Started(string id) => new(ContentAcquireStartKind.Started, 5, id, "", "");

        private bool HasRequest => _files.ContainsKey(Request);
        private bool HasProcessing => _files.ContainsKey(Processing);

        [Test]
        public void NoFile_DoesNothing()
        {
            Poll();
            Poll();
            Assert.That((_startCalls, _warnings.Count), Is.EqualTo((0, 0)));
        }

        [Test]
        public void NotIdle_DoesNotTouchTheFile()
        {
            _files[Request] = Valid;
            _idle = false;
            Poll();
            Assert.That((HasRequest, HasProcessing, _startCalls), Is.EqualTo((true, false, 0)));
        }

        [Test]
        public void Idle_TakesTheFileUnderTheProcessingName_StartsOnce_AndRemovesItWhenDone()
        {
            _files[Request] = Valid;
            _starts.Enqueue(Started("op-1"));
            Poll();
            Assert.That((HasRequest, HasProcessing, _startCalls, _processor.WaitingFor), Is.EqualTo((false, true, 1, "op-1")));
            Poll();
            Assert.That(_startCalls, Is.EqualTo(1));
            Finish("op-1", "Acquired");
            _processor.Tick();
            Assert.That((HasRequest, HasProcessing, _warnings.Count, _processor.WaitingFor), Is.EqualTo((false, false, 0, "")));
        }

        [Test]
        public void TheWaitedOutcome_IsReadOnTheNextTick_RegardlessOfThePollInterval()
        {
            _files[Request] = Valid;
            _starts.Enqueue(Started("op-1"));
            Poll();
            Finish("op-1", "Acquired");
            _processor.Tick(); // 時刻を進めない
            Assert.That(HasProcessing, Is.False);
        }

        [Test]
        public void Deferred_PutsTheFileBack_AndProcessesItLater()
        {
            _files[Request] = Valid;
            _starts.Enqueue(new ContentAcquireStart(ContentAcquireStartKind.Deferred, 0, "", "", "busy"));
            Poll();
            Assert.That((HasRequest, HasProcessing, _warnings.Count), Is.EqualTo((true, false, 0)));
            _starts.Enqueue(Started("op-1"));
            Poll();
            Assert.That((_startCalls, HasProcessing), Is.EqualTo((2, true)));
        }

        [Test]
        public void Deferred_WhenANewRequestAppearsJustBeforeThePutBack_KeepsTheNewOne_AndRemovesTheProcessingFile()
        {
            _files[Request] = Valid;
            _starts.Enqueue(new ContentAcquireStart(ContentAcquireStartKind.Deferred, 0, "", "", "busy"));
            var newer = Valid.Replace("r1", "r2");
            // 取る rename では次の注入を仕掛けるだけで、戻す rename の直前に元の名前へ新しい依頼を置く。
            _beforeMove = () => _beforeMove = () => _files[Request] = newer;
            Poll();
            Assert.That((_files[Request], HasProcessing, _warnings.Count), Is.EqualTo((newer, false, 0)), "新しい依頼が残り、処理中の file は消える");
            _starts.Enqueue(Started("op-2"));
            Poll();
            Assert.That(_processor.WaitingFor, Is.EqualTo("op-2"), "新しい依頼が次に処理される");
        }

        [Test]
        public void PutBackFailingForAnotherReason_KeepsTheProcessingFile_WarnsOnce_AndRetries()
        {
            _files[Request] = Valid;
            _starts.Enqueue(new ContentAcquireStart(ContentAcquireStartKind.Deferred, 0, "", "", "busy"));
            _beforeMove = () => _beforeMove = () => _failMoves = 2; // 戻す rename から 2 回、宛先以外の理由で失敗する
            Poll();
            Assert.That((HasRequest, HasProcessing, _warnings.Count), Is.EqualTo((false, true, 1)));
            Poll();
            Assert.That((HasProcessing, _warnings.Count), Is.EqualTo((true, 1)), "続いている失敗の Warning は 1 回");
            Poll();
            Assert.That((HasRequest, HasProcessing, _startCalls), Is.EqualTo((true, false, 1)));
        }

        [Test]
        public void Refused_WarnsOnce_RemovesTheFile_AndDoesNotRestart()
        {
            _files[Request] = Valid;
            _starts.Enqueue(new ContentAcquireStart(ContentAcquireStartKind.Refused, 0, "", "", "fixture settings failure"));
            Poll();
            Poll();
            Poll();
            Assert.That((HasRequest, HasProcessing, _startCalls, _warnings.Count), Is.EqualTo((false, false, 1, 1)));
            StringAssert.Contains("fixture settings failure", _warnings[0]);
        }

        [Test]
        public void StartedButNotSucceeded_RemovesTheFile_WarnsAndDoesNotRestart([Values("Rejected", "Failed", "NotFound")] string state)
        {
            _files[Request] = Valid;
            _starts.Enqueue(Started("op-1"));
            Poll();
            Finish("op-1", state);
            _processor.Tick();
            Poll();
            Poll();
            Assert.That((HasRequest, HasProcessing, _startCalls, _warnings.Count), Is.EqualTo((false, false, 1, 1)));
            StringAssert.Contains(state, _warnings[0]);
        }

        [Test]
        public void CanceledByTheScriptReload_PutsTheFileBack_WithoutAWarning_AndProcessesItAgain()
        {
            _files[Request] = Valid;
            _starts.Enqueue(Started("op-1"));
            Poll();
            Finish("op-1", "Canceled");
            _outcomes["op-1"].interruption = ContentAcquireInterruptions.CodeUnload;
            _processor.Tick();
            Assert.That((HasRequest, HasProcessing, _warnings.Count, _processor.WaitingFor), Is.EqualTo((true, false, 0, "")),
                "reload で取り消した 1 回は数えず、元の名前へ戻す");
            _starts.Enqueue(Started("op-2"));
            Poll();
            Assert.That((_startCalls, _processor.WaitingFor), Is.EqualTo((2, "op-2")), "次の機会に処理し直す");
        }

        [Test]
        public void CanceledByTheUser_RemovesTheFile_WithAWarning()
        {
            _files[Request] = Valid;
            _starts.Enqueue(Started("op-1"));
            Poll();
            Finish("op-1", "Canceled");
            _processor.Tick();
            Poll();
            Assert.That((HasRequest, HasProcessing, _startCalls, _warnings.Count), Is.EqualTo((false, false, 1, 1)),
                "interruption が空の取消（利用者の取消。その後の reload を含む）は今のまま消す");
        }

        [Test]
        public void DeferredBecauseAdmissionIsClosedForTheReload_PutsTheFileBack()
        {
            _files[Request] = Valid;
            _starts.Enqueue(new ContentAcquireStart(ContentAcquireStartKind.Deferred, 0, "", "", ContentAcquireLauncher.ReloadAdmissionClosedReason));
            Poll();
            Assert.That((HasRequest, HasProcessing, _warnings.Count), Is.EqualTo((true, false, 0)));
        }

        [Test]
        public void Joined_IsWaitedLikeStarted()
        {
            _files[Request] = Valid;
            _running = "op-manual";
            _starts.Enqueue(new ContentAcquireStart(ContentAcquireStartKind.Joined, 5, "op-manual", "", ""));
            Poll();
            Assert.That(_processor.WaitingFor, Is.EqualTo("op-manual"));
            Finish("op-manual", "AlreadyInstalled");
            _processor.Tick();
            Assert.That((HasProcessing, _warnings.Count), Is.EqualTo((false, 0)));
        }

        [Test]
        public void OutcomeUnavailable_WarnsAndPutsTheFileBack()
        {
            _files[Request] = Valid;
            _starts.Enqueue(Started("op-1"));
            Poll();
            _running = "";
            _processor.Tick();
            Assert.That((HasRequest, HasProcessing, _warnings.Count, _processor.WaitingFor), Is.EqualTo((true, false, 1, "")));
            _starts.Enqueue(Started("op-2"));
            Poll();
            Assert.That(_processor.WaitingFor, Is.EqualTo("op-2"));
        }

        [Test]
        public void ANewRequestWrittenWhileProcessing_StaysAndIsProcessedNext()
        {
            _files[Request] = Valid;
            _starts.Enqueue(Started("op-1"));
            Poll();
            var newer = Valid.Replace("r1", "r2");
            _files[Request] = newer;
            Finish("op-1", "Acquired");
            _processor.Tick();
            Assert.That((_files[Request], HasProcessing), Is.EqualTo((newer, false)));
            _starts.Enqueue(Started("op-2"));
            Poll();
            Assert.That((_startCalls, _processor.WaitingFor), Is.EqualTo((2, "op-2")));
        }

        [Test]
        public void AProcessingFileLeftByAnEarlierDomain_IsPutBackAndProcessedAgain()
        {
            _files[Processing] = Valid;
            Poll();
            Assert.That((HasRequest, HasProcessing, _startCalls), Is.EqualTo((true, false, 0)));
            _starts.Enqueue(Started("op-1"));
            Poll();
            Assert.That(_processor.WaitingFor, Is.EqualTo("op-1"));
        }

        [Test]
        public void AProcessingFileLeftWithANewerRequest_IsRemoved()
        {
            _files[Processing] = Valid;
            _files[Request] = Valid.Replace("r1", "r2");
            Poll();
            Assert.That((HasRequest, HasProcessing, _files[Request].Contains("r2")), Is.EqualTo((true, false, true)));
        }

        [Test]
        public void UnreadableOrOtherVersions_AreRemovedWithAWarning(
            [Values("{ not json", "{\"version\":2,\"requestId\":\"r1\"}", "{\"version\":1,\"requestId\":\"\"}")] string content)
        {
            _files[Request] = content;
            Poll();
            Poll();
            Assert.That((HasRequest, HasProcessing, _startCalls, _warnings.Count), Is.EqualTo((false, false, 0, 1)));
        }

        [Test]
        public void ThePollInterval_IsRespected()
        {
            _processor.Tick();
            _files[Request] = Valid;
            _starts.Enqueue(Started("op-1"));
            _now += TimeSpan.FromMilliseconds(500);
            _processor.Tick();
            Assert.That(_startCalls, Is.Zero);
            _now += TimeSpan.FromMilliseconds(500);
            _processor.Tick();
            Assert.That(_startCalls, Is.EqualTo(1));
        }
    }
}
