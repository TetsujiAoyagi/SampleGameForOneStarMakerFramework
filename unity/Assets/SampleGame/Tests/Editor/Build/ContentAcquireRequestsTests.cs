#nullable enable

using OneStarMaker.Editor.Play;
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
        // 処理中の file の削除を失敗させる回数。
        private int _failDeletes;
        // 依頼の待ちの対応の保存先の偽物（reload をまたいで残る SessionState の代わり。作り直した処理にも同じ物を渡す）。
        private ContentAcquireRequestWait? _wait;
        private bool _failWaitWrite;
        private bool _failWaitRemove;
        private ContentAcquireRequestPorts _ports = null!;
        private ContentAcquireRequestProcessor _processor = null!;

        [Test]
        public void ReloadOrphanWaitsForReadyAndOwnedRequestSettlesOnce()
        {
            var ready = false;
            _ports.CanClaim = () => (ready, null);
            _files[Processing] = Valid;
            _processor.Tick();
            Assert.That(_files[Processing], Is.EqualTo(Valid));
            Assert.That(_files.ContainsKey(Request), Is.False);
            Assert.That(_startCalls, Is.Zero);

            _wait = new ContentAcquireRequestWait { requestId = "r1", operationId = "owned" };
            _outcomes.Add("owned", new ContentAcquireOutcome { operationId = "owned", state = "Acquired" });
            _processor = new ContentAcquireRequestProcessor(_ports);
            _processor.Tick();
            Assert.That(_files.ContainsKey(Processing), Is.False);
            Assert.That(_wait, Is.Null);
            Assert.That(_startCalls, Is.Zero);

            _files[Processing] = Valid;
            ready = true;
            _now += ContentAcquireRequestProcessor.PollInterval;
            _processor.Tick();
            Assert.That(_files[Request], Is.EqualTo(Valid));
            Assert.That(_files.ContainsKey(Processing), Is.False);
        }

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
            _failDeletes = 0;
            _wait = null;
            _failWaitWrite = false;
            _failWaitRemove = false;
            _ports = new ContentAcquireRequestPorts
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
                Delete = path =>
                {
                    if (_failDeletes > 0)
                    {
                        _failDeletes--;
                        throw new System.IO.IOException("fixture delete failure");
                    }
                    _files.Remove(path);
                },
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
                // 必ず偽物を設定する（設定し忘れても ports の既定は無害だが、ここで明示して実の SessionState に触れない）。
                ReadWait = () => _wait == null ? null : new ContentAcquireRequestWait { requestId = _wait.requestId, operationId = _wait.operationId },
                WriteWait = wait =>
                {
                    if (wait == null ? _failWaitRemove : _failWaitWrite) throw new InvalidOperationException("fixture wait store failure");
                    _wait = wait;
                },
                Warn = _warnings.Add,
            };
            _processor = new ContentAcquireRequestProcessor(_ports);
        }

        /// <summary>
        /// script の reload を表す: 同じ結果の保存先・同じ対応の保存先・同じ file で依頼の処理を作り直す。新しい domain に旧世代の操作は
        /// 走っていないので、走っている id を空にする。呼び手は結果を保存してから作り直すまで古い処理を tick しない。
        /// </summary>
        private void Reload()
        {
            _running = "";
            _processor = new ContentAcquireRequestProcessor(_ports);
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

        // ---- revision 3: reload をまたぐ待ち（依頼の待ちの対応。AC10 の (r1)〜(r10)） ----

        private readonly struct AfterReload
        {
            internal AfterReload(bool request, bool processing, int warnings, int starts, bool wait)
            {
                Request = request;
                Processing = processing;
                Warnings = warnings;
                Starts = starts;
                Wait = wait;
            }

            internal bool Request { get; }
            internal bool Processing { get; }
            internal int Warnings { get; }
            internal int Starts { get; }
            internal bool Wait { get; }
        }

        /// <summary>
        /// (r1)〜(r3) の共通の手順: 依頼が Started → launcher が結果を保存（古い処理は結果の保存の後に tick しない）→ reload で作り直す →
        /// poll の間隔を 3 回過ぎるまで回す。最初の poll の後の file と Warning、作り直してからの Start の回数、終わりの対応の有無を返す。
        /// </summary>
        private (AfterReload FirstPoll, AfterReload End) StartThenReloadAfter(string state, string interruption)
        {
            _files[Request] = Valid;
            _starts.Enqueue(Started("op-1"));
            Poll();
            Assert.That((_wait?.requestId, _wait?.operationId), Is.EqualTo(("r1", "op-1")), "Started と同じ tick に対応を書く");
            Finish("op-1", state);
            _outcomes["op-1"].interruption = interruption;
            Reload();
            var startsBefore = _startCalls;
            _starts.Enqueue(Started("op-2")); // 取得し直した時だけ使われる
            Poll();
            var first = new AfterReload(HasRequest, HasProcessing, _warnings.Count, _startCalls - startsBefore, _wait != null);
            Poll();
            Poll();
            return (first, new AfterReload(HasRequest, HasProcessing, _warnings.Count, _startCalls - startsBefore, _wait != null));
        }

        [Test]
        public void R1_CanceledByTheUser_ThenReload_RemovesTheFile_WarnsOnce_AndDoesNotAcquireAgain()
        {
            var (_, end) = StartThenReloadAfter("Canceled", "");
            Assert.That((end.Request, end.Processing, end.Starts, end.Warnings, end.Wait), Is.EqualTo((false, false, 0, 1, false)),
                "利用者の取消の後の reload は、待っていた結果を読んで消す（取得し直さない）");
            StringAssert.Contains("Canceled", _warnings[0]);
        }

        [Test]
        public void R2_CanceledByTheScriptReload_ThenReload_PutsTheFileBack_WithoutAWarning_AndAcquiresAgain()
        {
            var (first, end) = StartThenReloadAfter("Canceled", ContentAcquireInterruptions.CodeUnload);
            Assert.That((first.Request, first.Processing, first.Warnings, first.Starts, first.Wait), Is.EqualTo((true, false, 0, 0, false)),
                "reload で取り消した 1 回は数えず、元の名前へ戻し、対応を消す");
            Assert.That((end.Starts, end.Warnings, _processor.WaitingFor), Is.EqualTo((1, 0, "op-2")), "次の poll で取得し直す");
        }

        [Test]
        public void R3_SucceededOrFailed_ThenReload_RemovesTheFile_AndDoesNotAcquireAgain([Values("Acquired", "Failed")] string state)
        {
            var (_, end) = StartThenReloadAfter(state, "");
            Assert.That((end.Request, end.Processing, end.Starts, end.Warnings, end.Wait),
                Is.EqualTo((false, false, 0, state == "Acquired" ? 0 : 1, false)));
        }

        [Test]
        public void R4_NoWait_AcrossTheProcess_PutsTheFileBack_AndProcessesItAgain()
        {
            _files[Request] = Valid;
            _starts.Enqueue(Started("op-1"));
            Poll();
            Finish("op-1", "Canceled");
            _wait = null; // process をまたいだ（SessionState が消えた）
            Reload();
            _starts.Enqueue(Started("op-2"));
            Poll();
            Assert.That((HasRequest, HasProcessing, _warnings.Count), Is.EqualTo((true, false, 0)));
            Poll();
            Assert.That((_startCalls, _processor.WaitingFor), Is.EqualTo((2, "op-2")));
        }

        [Test]
        public void R5_AWaitThatDoesNotMatchOrHasAnEmptyField_IsReadAsNoWait_AndTheFileIsPutBack(
            [Values("other-request", "empty-request", "empty-operation")] string mismatch)
        {
            _files[Processing] = Valid;
            _outcomes["op-1"] = new ContentAcquireOutcome { operation = 5, operationId = "op-1", state = "Canceled" };
            _wait = mismatch switch
            {
                "other-request" => new ContentAcquireRequestWait { requestId = "r0", operationId = "op-1" },
                "empty-request" => new ContentAcquireRequestWait { requestId = "", operationId = "op-1" },
                _ => new ContentAcquireRequestWait { requestId = "r1", operationId = "" },
            };
            Poll();
            Assert.That((HasRequest, HasProcessing, _warnings.Count, _processor.WaitingFor), Is.EqualTo((true, false, 0, "")));
        }

        [Test]
        public void R6_AWaitWhoseOutcomeIsMissingAndNotRunning_WarnsAndPutsTheFileBack()
        {
            _files[Request] = Valid;
            _starts.Enqueue(Started("op-1"));
            Poll();
            Reload(); // 結果が無いまま操作は消えた
            Poll();
            Assert.That((HasRequest, HasProcessing, _warnings.Count, _wait), Is.EqualTo((true, false, 1, (ContentAcquireRequestWait?)null)));
            StringAssert.Contains("not available", _warnings[0]);
        }

        [Test]
        public void R6_AWaitWhoseOperationIsStillRunning_IsWaited()
        {
            _files[Processing] = Valid;
            _wait = new ContentAcquireRequestWait { requestId = "r1", operationId = "op-1" };
            _running = "op-1";
            Poll();
            Assert.That((HasProcessing, _warnings.Count, _processor.WaitingFor), Is.EqualTo((true, 0, "op-1")));
            Finish("op-1", "Acquired");
            _processor.Tick();
            Assert.That((HasRequest, HasProcessing, _wait), Is.EqualTo((false, false, (ContentAcquireRequestWait?)null)));
        }

        [Test]
        public void R7_WritingTheWaitThrows_WarnsOnce_TheWaitContinuesInMemory_AndTheResultRemovesTheFile()
        {
            _files[Request] = Valid;
            _failWaitWrite = true;
            _starts.Enqueue(Started("op-1"));
            Assert.DoesNotThrow(Poll);
            Assert.That((_warnings.Count, _processor.WaitingFor, _wait), Is.EqualTo((1, "op-1", (ContentAcquireRequestWait?)null)));
            Finish("op-1", "Acquired");
            _processor.Tick();
            Assert.That((HasRequest, HasProcessing, _warnings.Count), Is.EqualTo((false, false, 1)));
        }

        [Test]
        public void R7_WritingTheWaitThrows_ThenReload_PutsTheFileBack()
        {
            _files[Request] = Valid;
            _failWaitWrite = true;
            _starts.Enqueue(Started("op-1"));
            Poll();
            Finish("op-1", "Canceled");
            Reload();
            Poll();
            Assert.That((HasRequest, HasProcessing), Is.EqualTo((true, false)), "対応が無いので at-least-once の側で戻す");
        }

        [Test]
        public void R8_TheWaitIsRemovedOnceTheProcessingFileIsSettled([Values("removed", "code-unload", "unavailable")] string ending)
        {
            _files[Request] = Valid;
            _starts.Enqueue(Started("op-1"));
            Poll();
            Assert.That(_wait, Is.Not.Null);
            if (ending == "unavailable") _running = "";
            else Finish("op-1", "Canceled");
            if (ending == "code-unload") _outcomes["op-1"].interruption = ContentAcquireInterruptions.CodeUnload;
            _processor.Tick();
            Assert.That((HasProcessing, _wait), Is.EqualTo((false, (ContentAcquireRequestWait?)null)));
        }

        [Test]
        public void R8_RemovingTheWaitThrows_DoesNotThrow_AndWarns()
        {
            _files[Request] = Valid;
            _starts.Enqueue(Started("op-1"));
            Poll();
            _failWaitRemove = true;
            Finish("op-1", "Acquired");
            Assert.DoesNotThrow(() => _processor.Tick());
            Assert.That((HasProcessing, _warnings.Count), Is.EqualTo((false, 1)));
            StringAssert.Contains("remove", _warnings[0]);
        }

        [Test]
        public void R9_TheSessionStore_ReadsWhatWasWritten_AndRemovingMakesItUnreadable()
        {
            // 実の SessionState を使う。窓のある Editor の Test Runner で走らせた時に本物の対応を消さないよう、値を退避して後で書き戻す。
            var saved = UnityEditor.SessionState.GetString(ContentAcquireRequests.SessionWait.SessionKey, string.Empty);
            try
            {
                ContentAcquireRequests.SessionWait.Write(new ContentAcquireRequestWait { requestId = "r9", operationId = "op-9" });
                var read = ContentAcquireRequests.SessionWait.Read();
                Assert.That((read?.requestId, read?.operationId), Is.EqualTo(("r9", "op-9")));
                ContentAcquireRequests.SessionWait.Write(null);
                Assert.That(ContentAcquireRequests.SessionWait.Read(), Is.Null);
            }
            finally
            {
                if (saved.Length == 0) UnityEditor.SessionState.EraseString(ContentAcquireRequests.SessionWait.SessionKey);
                else UnityEditor.SessionState.SetString(ContentAcquireRequests.SessionWait.SessionKey, saved);
            }
        }

        [Test]
        public void R9_ThePortsDefaults_ReadNothing_AndWriteNothing()
        {
            var ports = new ContentAcquireRequestPorts();
            Assert.That(ports.ReadWait(), Is.Null);
            Assert.DoesNotThrow(() => ports.WriteWait(new ContentAcquireRequestWait { requestId = "r", operationId = "op" }));
            Assert.That(ports.ReadWait(), Is.Null);
        }

        [Test]
        public void R10_RemovingTheProcessingFileFails_KeepsTheWait_AndTheNextPollRemovesItAgainWithoutAcquiring()
        {
            _files[Request] = Valid;
            _starts.Enqueue(Started("op-1"));
            Poll();
            Finish("op-1", "Canceled");
            _failDeletes = 2;
            _processor.Tick();
            Assert.That((HasProcessing, _wait?.operationId, _warnings.Count), Is.EqualTo((true, "op-1", 2)),
                "結果の Warning と削除の失敗の Warning。対応は残す");
            Poll();
            Assert.That((HasRequest, HasProcessing, _wait?.operationId, _warnings.Count), Is.EqualTo((false, true, "op-1", 2)),
                "消し直しの間は Warning を繰り返さず、戻さない");
            Poll();
            Assert.That((HasRequest, HasProcessing, _wait, _warnings.Count, _startCalls), Is.EqualTo((false, false, (ContentAcquireRequestWait?)null, 2, 1)),
                "消せた後は対応が読めず、取得し直さない");
        }

        [Test]
        public void R10_AcrossAReload_TheKeptWaitStillRemovesTheFileWithoutAcquiring()
        {
            _files[Request] = Valid;
            _starts.Enqueue(Started("op-1"));
            Poll();
            Finish("op-1", "Canceled");
            _failDeletes = 1;
            _processor.Tick();
            Reload();
            Poll();
            Assert.That((HasRequest, HasProcessing, _wait, _startCalls), Is.EqualTo((false, false, (ContentAcquireRequestWait?)null, 1)));
        }
    }
}
