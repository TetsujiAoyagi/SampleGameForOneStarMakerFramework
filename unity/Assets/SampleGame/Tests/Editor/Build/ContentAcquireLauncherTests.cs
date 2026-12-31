#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEngine;
using UnityEditor;
using UnityEngine.TestTools;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 取得の操作。Editor の状態・設定・時計・記録の保存・取得の実行の 5 つの口を差し替える。取得の本体は製品の調停を
    /// temp の取得元と cache で走らせ、Play が使う revision は入口と同じ選択で確かめる。合流・設定の snapshot・thread・進捗と、
    /// Play の入口の「取得が走っている間」の条件（Unity の API を呼ばない純粋な関数）もここで確かめる。
    /// </summary>
    public sealed class ContentAcquireLauncherTests
    {
        private string _root = "";
        private string _origin = "";
        private string _cache = "";
        private string _record = "";

        [SetUp]
        public void SetUp()
        {
            Assert.That(ContentAcquireLauncher.IsRunning, Is.False, "前の test の取得が残っている");
            _root = Path.Combine(Path.GetTempPath(), "osm-acq", Guid.NewGuid().ToString("N").Substring(0, 8));
            _origin = Path.Combine(_root, "transport");
            _cache = Path.Combine(_root, "cache");
            _record = Path.Combine(_root, "selection.json");
            Directory.CreateDirectory(_root);
            _logs.Clear();
            Application.logMessageReceived += Capture;
        }

        [TearDown]
        public void TearDown()
        {
            // 各 test は自分の取得の終わりを await する。失敗で残った取得は取り消すだけ（同期の待ちで main thread を塞がない）。
            ContentAcquireLauncher.Cancel();
            Application.logMessageReceived -= Capture;
            // reload の直前の処理を呼んだ test は、この test の domain の受け付けを閉じたままにしない（製品では新しい domain が開く）。
            ContentAcquireLauncher.ReopenAdmissionForTests();
            if (Directory.Exists(_root) && !ContentAcquireLauncher.IsRunning) Directory.Delete(_root, true);
        }

        private readonly List<string> _logs = new();

        private void Capture(string condition, string stackTrace, LogType type)
        {
            lock (_logs) _logs.Add(type + ":" + condition);
        }

        private int Lines(string contains)
        {
            lock (_logs) return _logs.Count(x => x.Contains(contains));
        }

        private ContentAcquireSettings Settings(string? cacheRoot = null, long budget = 1024 * 1024, string runPurpose = "spring-full",
            string? originRoot = null, string lanBaseUrl = "")
        {
            var root = originRoot ?? _origin;
            return new ContentAcquireSettings(cacheRoot ?? _cache, budget, runPurpose, root, lanBaseUrl,
                ContentOriginSettings.Origins(root, lanBaseUrl), _record, Array.Empty<string>());
        }

        private ContentAcquirePorts Ports(string? busy = null, Action<ContentBaseSelectionEntry>? save = null, Func<ContentAcquireSettings>? load = null,
            Func<ContentAcquisitionRequest, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore, IProgress<ContentAcquisitionProgress>,
                CancellationToken, Task<ContentAcquisitionResult>>? acquire = null, Func<Task, TimeSpan, bool>? wait = null,
            Func<DateTime>? clock = null) =>
            new(() => busy == null ? null : PlayRefusal.Create(PlayRefusalCode.CompilingOrImporting, busy),
                load ?? (() => Settings()),
                clock ?? (() => DateTime.UtcNow),
                save ?? (entry => ContentBaseSelection.Write(_record, entry)),
                acquire == null ? (request, origins, store, progress, token) => ContentAcquisition.AcquireHeldAsync(request, origins, store, token, progress)
                    : Unheld(acquire),
                wait);

        // 結果だけを返す差し替えの口を、何も持たない保持の口にする（保持の受け渡しを見る test は保持つきの口を直接渡す）。
        internal static Func<ContentAcquisitionRequest, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore, IProgress<ContentAcquisitionProgress>,
            CancellationToken, Task<ContentHeld<ContentAcquisitionResult>>> Unheld(Func<ContentAcquisitionRequest, IReadOnlyList<ContentAcquisitionOrigin>,
            ContentCacheStore, IProgress<ContentAcquisitionProgress>, CancellationToken, Task<ContentAcquisitionResult>> acquire)
            => async (request, origins, store, progress, token) =>
                new ContentHeld<ContentAcquisitionResult>(await acquire(request, origins, store, progress, token), Array.Empty<IDisposable>());

        private string Publish(string revision, string declaration = "spring-full")
        {
            var published = Path.Combine(_origin, revision);
            Directory.CreateDirectory(Path.Combine(published, "content"));
            var payload = Encoding.UTF8.GetBytes("acquire payload " + revision);
            File.WriteAllBytes(Path.Combine(published, "content", "payload.bin"), payload);
            using var sha = SHA256.Create();
            var manifest = new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = "spring-full", revision = revision, target = VerifyPlayLauncher.Target,
                unityVersion = Application.unityVersion, rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                files = new[] { new ContentTransportFile { path = "payload.bin", size = payload.Length, sha256 = Hex(sha.ComputeHash(payload)) } },
                declaration = new ContentManifestDeclaration
                {
                    name = declaration, representation = "Full",
                    runtimeDefaults = new[] { new ContentManifestDeclarationValue { key = "world:cellCompanionSet", value = "Full" } },
                },
            };
            File.WriteAllText(Path.Combine(published, "transport.json"), JsonUtility.ToJson(manifest));
            return ContentOriginHeadWriter.Write(published).Head.manifestSha256;
        }

        private static string Hex(byte[] bytes) => BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();

        private static ContentAcquisitionResult Result(ContentAcquisitionState state) =>
            new(state, "fixture", null, null, null, null, null, null, Array.Empty<ContentAcquisitionAttempt>(), Array.Empty<string>(), Array.Empty<string>());

        [TestCase("invalid-host", "{\"version\":1,\"requestId\":\"kept\"}")]
        [TestCase("unadopted", "{\"version\":1,\"requestId\":\"kept\"}")]
        [TestCase("broken-json", "{ not json")]
        [TestCase("unsupported-version", "{\"version\":2,\"requestId\":\"r1\"}")]
        [TestCase("missing-request-id", "{\"version\":1}")]
        public void RequestAdmissionRefusalDoesNotTouchManualHistory(string reason, string input)
        {
            ContentAcquireLauncher.Start(Ports(busy: "prior Manual refusal"));
            var manual = ContentAcquireLauncher.LastResult;
            var manualJson = ContentAcquireLauncher.LastResultJson;
            var access = reason switch
            {
                "invalid-host" => new PlayHostAccess(null),
                "unadopted" => new PlayHostAccess(() => PlayHostRegistration.NotAdopted),
                _ => PlayHostAccess.Default,
            };
            var now = DateTime.UtcNow;
            var ports = ContentAcquireRequests.ProductPorts(access: access);
            ports.IsIdle = () => true;
            ports.UtcNow = () => now;
            ports.Start = () => throw new AssertionException("Rejected request reached Start.");
            ports.WriteWait = _ => throw new AssertionException("Rejected request wrote a wait record.");
            ports.RequestPath = Path.Combine(_root, "request.json");
            ports.ProcessingPath = Path.Combine(_root, "processing.json");
            File.WriteAllText(ports.RequestPath, input);
            var processor = new ContentAcquireRequestProcessor(ports);

            if (reason == "unadopted")
            {
                Assert.That(processor.Tick(), Is.Null);
                Assert.That(Lines("[ContentAcquireRequest]"), Is.Zero);
            }
            else
            {
                var hostRejected = reason == "invalid-host";
                var code = hostRejected ? PlayRefusalCode.HostInvalid : PlayRefusalCode.AcquireRequestInvalid;
                var nextAction = PlayRefusal.NextActionFor(code);
                var warning = new Regex(@"(?s)^\[ContentAcquireRequest\].*" + code + ": .+\nNext: " + Regex.Escape(nextAction));
                LogAssert.Expect(LogType.Warning, warning);
                var result = processor.Tick()!;
                Assert.That(result.Kind, Is.EqualTo(hostRejected ? ContentAcquireStartKind.Deferred : ContentAcquireStartKind.Refused));
                Assert.That(result.Operation, Is.Zero);
                Assert.That(result.OperationId, Is.Empty);
                Assert.That(result.Refusal?.Code, Is.EqualTo(code));
                Assert.That(result.Refusal?.Reason, Is.Not.Empty);
                Assert.That(result.Refusal?.NextAction, Is.EqualTo(nextAction));
                Assert.That(Lines(result.Refusal!.ForDisplay()), Is.EqualTo(1));
                now += ContentAcquireRequestProcessor.PollInterval;
                processor.Tick();
                Assert.That(Lines(result.Refusal.ForDisplay()), Is.EqualTo(1));
            }

            var retained = reason is "invalid-host" or "unadopted";
            Assert.That(File.Exists(ports.RequestPath), Is.EqualTo(retained));
            if (retained) Assert.That(File.ReadAllText(ports.RequestPath), Is.EqualTo(input));
            Assert.That(File.Exists(ports.ProcessingPath), Is.False);
            Assert.That(processor.WaitingFor, Is.Empty);
            Assert.That(ContentAcquireLauncher.LastResult, Is.SameAs(manual));
            Assert.That(ContentAcquireLauncher.LastResultJson, Is.EqualTo(manualJson));
        }

        [Test]
        public void RefusalsReachTheManualPressAndRequestSurfaces()
        {
            var prior = PlayEntryRecord.LoadJson();
            var reason = "fixture broken acquisition settings";
            var ports = Ports(load: () => throw new IOException(reason));
            var expected = PlayRefusal.Create(PlayRefusalCode.AcquireSettingsUnknown, reason);
            PlayStateRow Row(string key) => PlayStateRows.Build(PlayStateReader.Read()).Single(row => row.Key == key);
            Regex EntryLog(string action) => new(@"(?s)^\[ContentAcquire\].*" + action + ".*"
                + Regex.Escape(reason) + ".*" + Regex.Escape(expected.NextAction));
            try
            {
                LogAssert.Expect(LogType.Log, EntryLog("Manual refused"));
                LogAssert.Expect(LogType.Log, EntryLog("end state=Failed"));
                var number = ContentAcquireLauncher.Start(ports);
                var manual = ContentAcquireLauncher.LastResult!;
                Assert.That((manual.operation, manual.trigger, manual.refusalCode),
                    Is.EqualTo((number, ContentAcquireTriggers.Manual, expected.Code.ToString())));
                Assert.That(Row("Operations.AcquisitionResult").Text, Does.Contain(reason));
                Assert.That(Row("Operations.AcquisitionCode").Text, Is.EqualTo(expected.Code.ToString()));
                Assert.That(Row("Operations.AcquisitionNextAction").Text, Is.EqualTo(expected.NextAction));

                LogAssert.Expect(LogType.Log, EntryLog("PlayEntry refused"));
                LogAssert.Expect(LogType.Warning, new Regex(@"^\[PlayEntry\].*" + Regex.Escape(reason) + ".*refusalCode=AcquisitionRefused"));
                var transaction = new PlayEntryTransaction(new PlayEntryPorts
                {
                    CollectFacts = _ => new PlayEntryFacts { Route = PlayEntryRoute.Built, RunPurpose = "spring-full" },
                    StartAcquisition = () => PlayEntryInterceptor.StartPlayAcquisition(ports),
                    PublishBlocked = (facts, plan) => PlayEntryRecord.MarkBlocked(facts, plan, plan.Refusal!),
                });
                transaction.OnExitingEditMode();
                transaction.OnTick();
                var press = PlayEntryRecord.Load()!.record;
                Assert.That(press.refusalCode, Is.EqualTo("AcquisitionRefused"));
                Assert.That(press.acquisition!.refusalCode, Is.EqualTo(expected.Code.ToString()));
                Assert.That(Row("Record.AcquisitionReason").Text, Is.EqualTo(reason));
                Assert.That(Row("Record.AcquisitionNextAction").Text, Is.EqualTo(expected.NextAction));

                var request = ContentAcquireRequests.ProductPorts(ports);
                request.RequestPath = Path.Combine(_root, "request.json");
                request.ProcessingPath = Path.Combine(_root, "processing.json");
                request.IsIdle = () => true;
                var json = JsonUtility.ToJson(new ContentAcquireRequestFile { version = 1, requestId = "r4-fixture", source = "test" });
                File.WriteAllText(request.RequestPath, json);
                LogAssert.Expect(LogType.Log, EntryLog("Request refused"));
                LogAssert.Expect(LogType.Warning, new Regex(@"^\[ContentAcquireRequest\].*r4-fixture.*" + Regex.Escape(reason)));
                new ContentAcquireRequestProcessor(request).Tick();
                Assert.That(File.Exists(request.RequestPath) || File.Exists(request.ProcessingPath), Is.False);
                Assert.That(ContentAcquireLauncher.LastResult, Is.SameAs(manual));
                Assert.That(Row("Operations.AcquisitionCode").Text, Is.EqualTo(expected.Code.ToString()));

                File.WriteAllText(request.RequestPath, json);
                var deferred = ContentAcquireRequests.ProductPorts(Ports(busy: "fixture import in progress"));
                deferred.RequestPath = request.RequestPath;
                deferred.ProcessingPath = request.ProcessingPath;
                deferred.IsIdle = () => true;
                LogAssert.Expect(LogType.Log, new Regex(@"^\[ContentAcquire\].*Request deferred: fixture import in progress", RegexOptions.Singleline));
                new ContentAcquireRequestProcessor(deferred).Tick();
                Assert.That(File.ReadAllText(request.RequestPath), Is.EqualTo(json));
                Assert.That(File.Exists(request.ProcessingPath), Is.False);
                Assert.That(ContentAcquireLauncher.LastResult, Is.SameAs(manual));

            }
            finally
            {
                if (prior.Length == 0) SessionState.EraseString(PlayEntryRecord.SessionKey);
                else SessionState.SetString(PlayEntryRecord.SessionKey, prior);
            }
        }

        [TestCase(ContentAcquisitionState.NotFound, "AcquireTargetNotFound")]
        [TestCase(ContentAcquisitionState.IntegrityFailure, "AcquireIntegrityFailure")]
        [TestCase(ContentAcquisitionState.TargetUnusable, "AcquireTargetUnusable")]
        [TestCase(ContentAcquisitionState.ArrivalDigestConflict, "AcquireArrivalDigestConflict")]
        [TestCase(ContentAcquisitionState.ArrivalFailure, "AcquireArrivalFailed")]
        [TestCase(ContentAcquisitionState.Canceled, "Cancelled")]
        public async Task WorkerResultReachesTheWindowAndTheConsole(ContentAcquisitionState state, string code)
        {
            var result = Result(state);
            var nextAction = PlayRefusal.NextActionFor(Enum.Parse<PlayRefusalCode>(code));
            LogAssert.Expect(LogType.Log, new Regex(@"^\[ContentAcquire\].*end state=" + state + ".* reason="
                + Regex.Escape(PlayEntryRecord.ConsoleToken(result.Reason, true)) + " next="
                + Regex.Escape(PlayEntryRecord.ConsoleToken(nextAction, true))));
            var number = ContentAcquireLauncher.Start(Ports(acquire: (_, _, _, _, _) => Task.FromResult(result)));
            await ContentAcquireLauncher.Running;
            var outcome = ContentAcquireLauncher.LastResult!;
            Assert.That((outcome.operation, outcome.refusalCode), Is.EqualTo((number, code)));
            Assert.That(outcome.nextAction, Is.EqualTo(nextAction));
            var rows = PlayStateRows.Build(PlayStateReader.Read()).ToDictionary(row => row.Key);
            Assert.That(rows["Operations.AcquisitionResult"].Text, Does.Contain(result.Reason));
            Assert.That(rows["Operations.AcquisitionCode"].Text, Is.EqualTo(code));
            Assert.That(rows["Operations.AcquisitionNextAction"].Text, Is.EqualTo(nextAction));
            Assert.That(Lines(EndLine(number)), Is.EqualTo(1));
        }

        [Test]
        public async Task Acquire_RecordsTheBase_AndPlayUsesIt()
        {
            var digest = Publish("rev-1");
            var operation = ContentAcquireLauncher.Start(Ports());
            await ContentAcquireLauncher.Running;

            var last = ContentAcquireLauncher.LastResult!;
            Assert.That(last.operation, Is.EqualTo(operation));
            Assert.That(ContentAcquireLauncher.LastOperation, Is.EqualTo(operation));
            Assert.That(last.state, Is.EqualTo("Acquired"), last.reason);
            Assert.That(last.revision, Is.EqualTo("rev-1"));
            Assert.That(last.manifestSha256, Is.EqualTo(digest));
            Assert.That(last.targetOrigin, Is.EqualTo(ContentOriginSettings.LocalPublishOriginId));
            Assert.That(last.bytesOrigin, Is.EqualTo(ContentOriginSettings.LocalPublishOriginId));
            Assert.That(last.digestAuthority, Is.EqualTo("Declared"));
            Assert.That(last.selectionSaved, Is.True);
            Assert.That(last.playRevision, Is.EqualTo("rev-1"));
            Assert.That(last.warnings, Is.Empty);
            var saved = ContentBaseSelection.Read(_record, _cache, "spring-full", VerifyPlayLauncher.Target).Entry!;
            Assert.That((saved.revision, saved.manifestSha256, saved.digestAuthority), Is.EqualTo(("rev-1", digest, "Declared")));
            StringAssert.Contains("\"operation\": " + operation, ContentAcquireLauncher.LastResultJson);
            StringAssert.Contains("Play (Built) uses rev-1", ContentAcquireLauncher.Describe(last));
        }

        [Test]
        public void Describe_AliasedSupply_CallsTheRevisionACandidate()
        {
            var outcome = new ContentAcquireOutcome { state = "Acquired", runPurpose = "narrow", contentSet = "wide", playRevision = "rev-1" };
            var text = ContentAcquireLauncher.Describe(outcome);
            StringAssert.Contains("Play candidate (Built + local edits, narrow on the shared build wide): rev-1", text);
            StringAssert.Contains("checked when you press Play", text);
            StringAssert.DoesNotContain("uses rev-1", text);
            outcome.playRevision = "";
            StringAssert.Contains("uses nothing", ContentAcquireLauncher.Describe(outcome));
            outcome.contentSet = "narrow";
            outcome.playRevision = "rev-1";
            StringAssert.Contains("Play (Built) uses rev-1", ContentAcquireLauncher.Describe(outcome));
        }

        // HANDOFF CONTENT_CACHE_LOCK の AC10（1 つの entry の形）: 取得が成功してから完了の処理で選択の根を宣言するまでの間、取得した entry は
        // 保持で守られ、宣言の呼び出しが返った後に、宣言の状態（書けた・記録が読めない・例外）に依らず保持を返す。
        [TestCase("Written", TestName = "AC10_AcquiredEntryHeldUntilTheSelectionIsDeclared_Written")]
        [TestCase("RecordUnreadable", TestName = "AC10_AcquiredEntryHeldUntilTheSelectionIsDeclared_RecordUnreadable")]
        [TestCase("Throws", TestName = "AC10_AcquiredEntryHeldUntilTheSelectionIsDeclared_Throws")]
        public async Task AC10_AcquiredEntryHeldUntilTheSelectionIsDeclared(string ends)
        {
            Publish("rev-1");
            var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var reached = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            ContentHeld<ContentAcquisitionResult>? held = null;
            var declares = 0;
            var heldAtDeclare = new List<bool>();
            var ports = new ContentAcquirePorts(() => null, () => Settings(), () => DateTime.UtcNow, entry => ContentBaseSelection.Write(_record, entry),
                async (request, origins, store, progress, token) =>
                {
                    held = await ContentAcquisition.AcquireHeldAsync(request, origins, store, token, progress);
                    // 完了の処理（選択の根の宣言）の前に止める。
                    reached.TrySetResult(true);
                    await gate.Task;
                    return held;
                },
                declareSelection: _ =>
                {
                    if (++declares == 1) return new ContentRetentionDeclaration("Skipped", Array.Empty<string>());
                    heldAtDeclare.Add(held!.IsHolding);
                    if (ends == "Throws") throw new IOException("fixture declaration failure");
                    return new ContentRetentionDeclaration(ends, Array.Empty<string>());
                });
            ContentAcquireLauncher.Start(ports);
            await reached.Task;
            var entry = Path.Combine(_cache, "installed", "spring-full", "rev-1");
            var during = EvictAll(new ContentCacheStore(_cache));
            Assert.That(Directory.Exists(entry), Is.True, "宣言の前は保持が entry を守る");
            Assert.That(during.Where(x => x.Key == "rev-1").Select(x => x.Status), Is.EqualTo(new[] { ContentDeleteStatus.DeferredBusy }));
            gate.TrySetResult(true);
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.LastResult!.state, Is.EqualTo("Acquired"), ContentAcquireLauncher.LastResult.reason);
            Assert.That(heldAtDeclare, Is.EqualTo(new[] { true }), "宣言の呼び出しの時はまだ保持している");
            Assert.That(held!.IsHolding, Is.False, "宣言の後に返す");
            EvictAll(new ContentCacheStore(_cache));
            Assert.That(Directory.Exists(entry), Is.False, "返した後の entry は根で守られない（今の保証のまま）");
        }

        // AC10 の失敗の case: 取得が失敗した時、保持は空で、host は前の選択の根を宣言し直さない（開始の時の宣言だけ）。
        [Test]
        public async Task AC10_FailedAcquisition_HoldsNothingAndDoesNotRedeclare()
        {
            var declares = 0;
            ContentHeld<ContentAcquisitionResult>? held = null;
            var ports = new ContentAcquirePorts(() => null, () => Settings(), () => DateTime.UtcNow, entry => ContentBaseSelection.Write(_record, entry),
                async (request, origins, store, progress, token) => held = await ContentAcquisition.AcquireHeldAsync(request, origins, store, token, progress),
                declareSelection: _ =>
                {
                    declares++;
                    return new ContentRetentionDeclaration("Skipped", Array.Empty<string>());
                });
            ContentAcquireLauncher.Start(ports);
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.LastResult!.state, Is.Not.EqualTo("Acquired"));
            Assert.That(held!.IsHolding, Is.False);
            Assert.That(declares, Is.EqualTo(1), "失敗の後に選択の根を書き換えない");
        }

        private static IReadOnlyList<ContentDeleteResult> EvictAll(ContentCacheStore store)
        {
            try { return store.Evict(0); }
            catch (ContentDeliveryException ex) when (ex.Code == ContentDeliveryFailureCode.BudgetUnsatisfied)
            {
                return (IReadOnlyList<ContentDeleteResult>)ex.Data["DeletionResults"]!;
            }
        }

        [Test]
        public void EditorBusy_IsRejectedWithoutTouchingTheCache()
        {
            Publish("rev-1");
            var loads = 0;
            var acquires = 0;
            var operation = ContentAcquireLauncher.Start(Ports(busy: "Stop Play first.", load: () => { loads++; return Settings(); },
                acquire: (_, _, _, _, _) => { Interlocked.Increment(ref acquires); return Task.FromResult(Result(ContentAcquisitionState.NotFound)); }));
            Assert.That(ContentAcquireLauncher.IsRunning, Is.False);
            Assert.That(ContentAcquireLauncher.LastResult!.operation, Is.EqualTo(operation));
            Assert.That(ContentAcquireLauncher.LastResult.state, Is.EqualTo("Rejected"));
            Assert.That(Directory.Exists(_cache), Is.False);
            Assert.That(loads, Is.Zero, "設定の読みの口を呼ばない");
            Assert.That(acquires, Is.Zero, "取得の口を呼ばない");
        }

        [Test]
        public async Task SecondStartWithAnotherDeclarationWhileRunning_IsRejected_AndTheFirstFinishesWithItsOwnNumber()
        {
            var gate = new TaskCompletionSource<ContentAcquisitionResult>();
            var first = ContentAcquireLauncher.Start(Ports(acquire: (_, _, _, _, _) => gate.Task));
            var second = ContentAcquireLauncher.Start(Ports(load: () => Settings(runPurpose: "spring-whitebox")));
            Assert.That(second, Is.EqualTo(first + 1));
            Assert.That(ContentAcquireLauncher.LastResult!.operation, Is.EqualTo(second));
            Assert.That(ContentAcquireLauncher.LastResult.state, Is.EqualTo("Rejected"));
            Assert.That(ContentAcquireLauncher.IsRunning, Is.True);
            gate.SetResult(Result(ContentAcquisitionState.NotFound));
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.LastResult!.operation, Is.EqualTo(first));
            Assert.That(ContentAcquireLauncher.LastResult.state, Is.EqualTo("NotFound"));
        }

        [Test]
        public async Task SecondStartWithTheSameInputs_JoinsTheRunningOperation()
        {
            var gate = new TaskCompletionSource<ContentAcquisitionResult>();
            var acquires = 0;
            var ports = Ports(acquire: (_, _, _, _, _) => { Interlocked.Increment(ref acquires); return gate.Task; });
            var first = ContentAcquireLauncher.Start(ports);
            // cache root の大小文字と末尾の区切りだけの違いは同じ入力。
            var second = ContentAcquireLauncher.Start(Ports(load: () => Settings(cacheRoot: _cache.ToUpperInvariant() + Path.DirectorySeparatorChar)));
            Assert.That(second, Is.EqualTo(first));
            gate.SetResult(Result(ContentAcquisitionState.NotFound));
            await ContentAcquireLauncher.Running;
            Assert.That(acquires, Is.EqualTo(1));
            Assert.That(ContentAcquireLauncher.LastResult!.operation, Is.EqualTo(first));
            Assert.That(ContentAcquireLauncher.LastResult.state, Is.EqualTo("NotFound"));
        }

        [Test]
        public async Task CancelAfterJoin_EndsTheOperationAsCanceled()
        {
            var first = ContentAcquireLauncher.Start(Ports(acquire: WaitForCancel));
            Assert.That(ContentAcquireLauncher.Start(Ports(acquire: WaitForCancel)), Is.EqualTo(first));
            ContentAcquireLauncher.Cancel();
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.LastResult!.operation, Is.EqualTo(first));
            Assert.That(ContentAcquireLauncher.LastResult.state, Is.EqualTo("Canceled"));
        }

        public enum InputChange { Budget, OriginRoot, LanBaseUrl, CacheRoot }

        [Test]
        public async Task SecondStartWithAnotherInputWhileRunning_IsRejected([Values] InputChange change)
        {
            var gate = new TaskCompletionSource<ContentAcquisitionResult>();
            var first = ContentAcquireLauncher.Start(Ports(acquire: (_, _, _, _, _) => gate.Task));
            var changed = change switch
            {
                InputChange.Budget => Settings(budget: 2 * 1024 * 1024),
                InputChange.OriginRoot => Settings(originRoot: _origin + "-other"),
                InputChange.LanBaseUrl => Settings(lanBaseUrl: "http://127.0.0.1:9/"),
                _ => Settings(cacheRoot: _cache + "-other"),
            };
            var second = ContentAcquireLauncher.Start(Ports(load: () => changed));
            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(ContentAcquireLauncher.LastResult!.state, Is.EqualTo("Rejected"));
            Assert.That(ContentAcquireLauncher.LastResult.reason, Does.Contain("different settings"));
            Assert.That(ContentAcquireLauncher.IsRunning, Is.True, "走っている操作は続く");
            gate.SetResult(Result(ContentAcquisitionState.NotFound));
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.LastResult!.operation, Is.EqualTo(first));
        }

        [Test]
        public void Admission_Table()
        {
            ContentAcquireKey Key(string purpose = "spring-full", string cache = @"C:\osm\cache", long budget = 100, string root = @"C:\osm\o",
                string lan = "") => new(purpose, cache, budget, root, lan);
            var running = Key();
            Assert.That(ContentAcquireLauncher.Admit(null, Key()), Is.EqualTo(ContentAcquireAdmission.Start));
            Assert.That(ContentAcquireLauncher.Admit(running, Key()), Is.EqualTo(ContentAcquireAdmission.Join));
            Assert.That(ContentAcquireLauncher.Admit(running, Key(cache: @"c:\OSM\CACHE\")), Is.EqualTo(ContentAcquireAdmission.Join),
                "cache root の大小文字と末尾の区切りだけの違い");
            Assert.That(ContentAcquireLauncher.Admit(running, Key(purpose: "spring-whitebox")), Is.EqualTo(ContentAcquireAdmission.Reject));
            Assert.That(ContentAcquireLauncher.Admit(running, Key(cache: @"C:\osm\cache2")), Is.EqualTo(ContentAcquireAdmission.Reject));
            Assert.That(ContentAcquireLauncher.Admit(running, Key(budget: 101)), Is.EqualTo(ContentAcquireAdmission.Reject));
            Assert.That(ContentAcquireLauncher.Admit(running, Key(root: @"C:\osm\o2")), Is.EqualTo(ContentAcquireAdmission.Reject));
            Assert.That(ContentAcquireLauncher.Admit(running, Key(lan: "http://127.0.0.1:1/")), Is.EqualTo(ContentAcquireAdmission.Reject));
        }

        [Test]
        public async Task Settings_AreReadOnceOnTheMainThread_AndLaterChangesDoNotReachTheRunningAcquisition()
        {
            var mainThread = Thread.CurrentThread.ManagedThreadId;
            var current = Settings();
            var loads = new List<int>();
            ContentAcquisitionRequest? seenRequest = null;
            IReadOnlyList<ContentAcquisitionOrigin>? seenOrigins = null;
            string? seenCache = null;
            var gate = new TaskCompletionSource<ContentAcquisitionResult>();
            var originalOrigins = current.Origins;
            ContentAcquireLauncher.Start(Ports(load: () => { loads.Add(Thread.CurrentThread.ManagedThreadId); return current; },
                acquire: (request, origins, store, _, _) =>
                {
                    seenRequest = request;
                    seenOrigins = origins;
                    seenCache = store.RootPath;
                    return gate.Task;
                }));
            current = Settings(cacheRoot: _cache + "-later", budget: 7, lanBaseUrl: "http://127.0.0.1:9/");
            gate.SetResult(Result(ContentAcquisitionState.NotFound));
            await ContentAcquireLauncher.Running;
            Assert.That(loads, Is.EqualTo(new[] { mainThread }), "読みの口は 1 回だけ、main thread で呼ぶ");
            Assert.That(seenRequest!.DiskBudgetBytes, Is.EqualTo(1024 * 1024));
            Assert.That(seenOrigins, Is.SameAs(originalOrigins));
            Assert.That(seenCache, Is.EqualTo(Path.GetFullPath(_cache)));
            Assert.That(ContentAcquireLauncher.LastResult!.cacheRoot, Is.EqualTo(_cache));
        }

        [Test]
        public async Task SettingsReadThrows_IsFailedWithItsOwnNumber_WhetherOrNotRunning()
        {
            var acquires = 0;
            var throwing = Ports(load: () => throw new IOException("fixture settings failure"),
                acquire: (_, _, _, _, _) => { Interlocked.Increment(ref acquires); return Task.FromResult(Result(ContentAcquisitionState.NotFound)); });
            int idle = 0;
            Assert.DoesNotThrow(() => idle = ContentAcquireLauncher.Start(throwing));
            Assert.That(ContentAcquireLauncher.IsRunning, Is.False);
            Assert.That(ContentAcquireLauncher.LastResult!.operation, Is.EqualTo(idle));
            Assert.That(ContentAcquireLauncher.LastResult.state, Is.EqualTo("Failed"));
            Assert.That(ContentAcquireLauncher.LastResult.reason, Does.Contain("fixture settings failure"));

            var gate = new TaskCompletionSource<ContentAcquisitionResult>();
            var running = ContentAcquireLauncher.Start(Ports(acquire: (_, _, _, _, _) => gate.Task));
            int whileRunning = 0;
            Assert.DoesNotThrow(() => whileRunning = ContentAcquireLauncher.Start(throwing));
            Assert.That(whileRunning, Is.Not.EqualTo(running));
            Assert.That(ContentAcquireLauncher.LastResult!.operation, Is.EqualTo(whileRunning));
            Assert.That(ContentAcquireLauncher.LastResult.state, Is.EqualTo("Failed"));
            Assert.That(ContentAcquireLauncher.IsRunning, Is.True);
            gate.SetResult(Result(ContentAcquisitionState.NotFound));
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.LastResult!.operation, Is.EqualTo(running));
            Assert.That(ContentAcquireLauncher.LastResult.state, Is.EqualTo("NotFound"));
            Assert.That(acquires, Is.Zero, "設定の読みが投げた要求は取得の口を呼ばない");
        }

        [Test]
        public async Task Acquisition_RunsOffTheMainThread_AndTheFollowUpRunsOnTheMainThreadInOrder()
        {
            Publish("rev-1");
            var mainThread = Thread.CurrentThread.ManagedThreadId;
            var events = new List<string>();
            int acquireThread = 0;
            SynchronizationContext? acquireContext = new SynchronizationContext();
            var operation = 0;
            operation = ContentAcquireLauncher.Start(new ContentAcquirePorts(() => null,
                () => { events.Add("load:" + Main(mainThread)); return Settings(); },
                () => { lock (events) events.Add("clock:" + Main(mainThread)); return DateTime.UtcNow; },
                entry =>
                {
                    events.Add("save:" + Main(mainThread) + ":running=" + ContentAcquireLauncher.IsRunning
                               + ":stored=" + (ContentAcquireLauncher.LastOperation == operation));
                    ContentBaseSelection.Write(_record, entry);
                },
                (request, origins, store, progress, token) =>
                {
                    // 注入した口は記録するだけで thread を切り替えない（切り替えは launcher の固定の Task.Run）。
                    acquireThread = Thread.CurrentThread.ManagedThreadId;
                    acquireContext = SynchronizationContext.Current;
                    lock (events) events.Add("acquire");
                    return ContentAcquisition.AcquireHeldAsync(request, origins, store, token, progress);
                }));
            var finished = ContentAcquireLauncher.Running.ContinueWith(_ =>
                    events.Add("stored:" + Main(mainThread) + ":running=" + ContentAcquireLauncher.IsRunning + ":last=" + ContentAcquireLauncher.LastOperation),
                CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            await ContentAcquireLauncher.Running;
            await finished;
            Assert.That(acquireThread, Is.Not.EqualTo(mainThread), "取得の口は main thread の外で呼ばれる");
            Assert.That(acquireContext, Is.Null, "取得の口の上に同期 context が無い（調停・install が main thread へ戻る経路が無い）");
            Assert.That(ContentAcquireLauncher.LastResult!.state, Is.EqualTo("Acquired"), ContentAcquireLauncher.LastResult.reason);
            Assert.That(events.First(), Is.EqualTo("load:main"));
            Assert.That(events.Where(x => x.StartsWith("clock:", StringComparison.Ordinal)), Is.All.EqualTo("clock:main"));
            var save = events.FindIndex(x => x.StartsWith("save:", StringComparison.Ordinal));
            Assert.That(events[save], Is.EqualTo("save:main:running=True:stored=False"), "記録の保存は結果を置く前");
            Assert.That(events.IndexOf("acquire"), Is.LessThan(save));
            Assert.That(events.Last(), Is.EqualTo("stored:main:running=False:last=" + operation));
        }

        private static string Main(int mainThread) => Thread.CurrentThread.ManagedThreadId == mainThread ? "main" : "worker";

        [Test]
        public async Task Progress_IsReadableDuringTheOperation_AndResetsForANewOperation()
        {
            var reported = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var gate = new TaskCompletionSource<ContentAcquisitionResult>();
            var lanOriginId = ContentOriginSettings.LanOriginId;
            var first = ContentAcquireLauncher.Start(Ports(acquire: (_, _, _, progress, _) =>
            {
                progress.Report(new ContentAcquisitionProgress(lanOriginId, 40, 100));
                reported.TrySetResult(true);
                return gate.Task;
            }));
            await reported.Task;
            var view = JsonUtility.FromJson<ContentAcquireProgressView>(ContentAcquireLauncher.ProgressJson);
            Assert.That((view.operation, view.originId, view.deliveredBytes, view.totalBytes),
                Is.EqualTo((first, lanOriginId, 40L, 100L)));
            StringAssert.Contains("40 of 100 bytes", ContentAcquireLauncher.DescribeProgress(ContentAcquireLauncher.Progress));
            gate.SetResult(Result(ContentAcquisitionState.NotFound));
            await ContentAcquireLauncher.Running;

            var second = ContentAcquireLauncher.Start(Ports(acquire: WaitForCancel));
            view = JsonUtility.FromJson<ContentAcquireProgressView>(ContentAcquireLauncher.ProgressJson);
            Assert.That((view.operation, view.originId, view.deliveredBytes, view.totalBytes), Is.EqualTo((second, "", 0L, 0L)));
            ContentAcquireLauncher.Cancel();
            await ContentAcquireLauncher.Running;
        }

        [Test]
        public async Task WithoutLanBaseUrl_TheOriginListIsTheLocalOneOnly_AndAnInvalidUrlWarnsAndUsesTheLocalOrigin()
        {
            var digest = Publish("rev-1");
            var settingsPath = Path.Combine(_root, "origin.json");
            File.WriteAllText(settingsPath, "{\"originRoot\":\"\",\"lanBaseUrl\":\"\"}");
            var none = ContentOriginSettings.Resolve(settingsPath, _origin);
            Assert.That(none.LanBaseUrl, Is.Empty);
            Assert.That(none.Notes, Is.Empty);
            var single = ContentOriginSettings.Origins(none.Root, none.LanBaseUrl);
            Assert.That(single, Has.Count.EqualTo(1));
            Assert.That(single[0].Origin.Id, Is.EqualTo(ContentOriginSettings.LocalPublishOriginId));
            Assert.That(single[0].Trust, Is.EqualTo(ContentOriginTrust.AcceptDeclared));

            File.WriteAllText(settingsPath, "{\"lanBaseUrl\":\"not a url\"}");
            var invalid = ContentOriginSettings.Resolve(settingsPath, _origin);
            Assert.That(invalid.LanBaseUrl, Is.Empty);
            Assert.That(invalid.Notes, Has.Some.Contains("lanBaseUrl"));
            ContentAcquireLauncher.Start(Ports(load: () => new ContentAcquireSettings(_cache, 1024 * 1024, "spring-full", invalid.Root, invalid.LanBaseUrl,
                ContentOriginSettings.Origins(invalid.Root, invalid.LanBaseUrl), _record, invalid.Notes)));
            await ContentAcquireLauncher.Running;
            var last = ContentAcquireLauncher.LastResult!;
            Assert.That(last.state, Is.EqualTo("Acquired"), last.reason);
            Assert.That(last.manifestSha256, Is.EqualTo(digest));
            Assert.That(last.warnings, Has.Some.Contains("lanBaseUrl"));

            File.WriteAllText(settingsPath, "{\"lanBaseUrl\":\"http://127.0.0.1:8080/lan\"}");
            var lan = ContentOriginSettings.Resolve(settingsPath, _origin);
            var both = ContentOriginSettings.Origins(lan.Root, lan.LanBaseUrl);
            Assert.That(both.Select(x => x.Origin.Id), Is.EqualTo(new[] { ContentOriginSettings.LocalPublishOriginId, ContentOriginSettings.LanOriginId }));
            Assert.That(both[1].Trust, Is.EqualTo(ContentOriginTrust.AcceptDeclared));
        }

        [Test]
        public void PlayEntryCandidate_WhileAcquiring_IsRefusedWithoutSelecting()
        {
            var selections = 0;
            var refused = PlayEntryInterceptor.SelectUnlessAcquiring(true, () =>
            {
                selections++;
                return new PlayEntryCandidateSelection(null, "selected", Array.Empty<string>());
            });
            Assert.That(selections, Is.Zero, "走っている間は選択（検証）を呼ばない");
            Assert.That(refused.Candidate, Is.Null);
            Assert.That(refused.Failure, Does.Contain("Content acquisition is running"));
            Assert.That(refused.Failure, Does.Not.Contain("Content cache lock is unavailable"));

            var expected = new PlayEntryCandidateSelection(null, "selected", Array.Empty<string>());
            Assert.That(PlayEntryInterceptor.SelectUnlessAcquiring(false, () => expected), Is.SameAs(expected));
        }

        private static async Task<ContentAcquisitionResult> WaitForCancel(ContentAcquisitionRequest request, IReadOnlyList<ContentAcquisitionOrigin> origins,
            ContentCacheStore store, IProgress<ContentAcquisitionProgress> progress, CancellationToken token)
        {
            var canceled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using (token.Register(() => canceled.TrySetResult(true))) await canceled.Task;
            return Result(ContentAcquisitionState.Canceled);
        }

        [Test]
        public async Task Cancel_EndsTheRunningAcquisition()
        {
            ContentAcquireLauncher.Start(Ports(acquire: async (_, _, _, _, token) =>
            {
                var canceled = new TaskCompletionSource<bool>();
                using (token.Register(() => canceled.TrySetResult(true))) await canceled.Task;
                return Result(ContentAcquisitionState.Canceled);
            }));
            Assert.That(ContentAcquireLauncher.IsRunning, Is.True);
            ContentAcquireLauncher.Cancel();
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.IsRunning, Is.False);
            Assert.That(ContentAcquireLauncher.LastResult!.state, Is.EqualTo("Canceled"));
        }

        [Test]
        public async Task RecordSaveFailure_KeepsTheAcquisitionAndWarns()
        {
            Publish("rev-1");
            ContentAcquireLauncher.Start(Ports(save: _ => throw new IOException("fixture save failure")));
            await ContentAcquireLauncher.Running;
            var last = ContentAcquireLauncher.LastResult!;
            Assert.That(last.state, Is.EqualTo("Acquired"));
            Assert.That(last.selectionSaved, Is.False);
            Assert.That(last.warnings, Has.Some.Contains("could not be recorded"));
        }

        [Test]
        public async Task AcquiredContentThatPlayCannotUse_IsSaidSo()
        {
            Publish("rev-1", declaration: "spring-whitebox");
            ContentAcquireLauncher.Start(Ports());
            await ContentAcquireLauncher.Running;
            var last = ContentAcquireLauncher.LastResult!;
            Assert.That(last.state, Is.EqualTo("Acquired"), last.reason);
            Assert.That(last.playRevision, Is.Empty);
            Assert.That(last.warnings, Has.Some.Contains("Play will not use the acquired rev-1"));
            Assert.That(last.playRefusalCode, Is.EqualTo(nameof(PlayRefusalCode.NoInstalledContent)));
            Assert.That(last.playNextAction, Is.Not.Empty);
        }

        [TestCase(false, "it uses rev-2")]
        [TestCase(true, "the current candidate is rev-2")]
        public async Task AcquiredRevisionBehindANewerInstall_WarnsWithTheWordingOfTheSupply(bool aliased, string expected)
        {
            Func<ContentAcquireSettings> load = () => aliased
                ? Settings(runPurpose: "spring-whitebox").WithSupply("spring-full", Array.Empty<string>()) : Settings();
            foreach (var revision in new[] { "rev-1", "rev-2" })
            {
                Publish(revision);
                ContentAcquireLauncher.Start(Ports(load: load));
                await ContentAcquireLauncher.Running;
                Assert.That(ContentAcquireLauncher.LastResult!.revision, Is.EqualTo(revision), ContentAcquireLauncher.LastResult.reason);
            }
            // 取得元の head を rev-1 に戻して取り直し、選択の記録だけ失敗させる: 候補は、後から install した rev-2 のまま。
            Publish("rev-1");
            ContentAcquireLauncher.Start(Ports(load: load, save: _ => throw new IOException("fixture save failure")));
            await ContentAcquireLauncher.Running;
            var last = ContentAcquireLauncher.LastResult!;
            Assert.That((last.state, last.revision, last.playRevision), Is.EqualTo(("AlreadyInstalled", "rev-1", "rev-2")), last.reason);
            var warning = last.warnings.Single(x => x.StartsWith("Play will not use the acquired rev-1", StringComparison.Ordinal));
            StringAssert.Contains(expected, warning);
            if (aliased) StringAssert.DoesNotContain("uses rev-2", ContentAcquireLauncher.Describe(last));
        }

        [Test]
        public void TriggerStart_EditorBusy_IsDeferredWithoutAnOperation_AndLeavesTheNumberAndTheLastResult()
        {
            var before = ContentAcquireLauncher.Start(Ports(busy: "Stop Play first."));
            var lastJson = ContentAcquireLauncher.LastResultJson;
            var start = ContentAcquireLauncher.Start(Ports(busy: "Stop Play first."), ContentAcquireTriggers.PlayEntry);
            Assert.That(start.Kind, Is.EqualTo(ContentAcquireStartKind.Deferred));
            Assert.That((start.Operation, start.OperationId, start.WaitFor), Is.EqualTo((0, "", "")), "Editor が忙しい時は待つべき id が空");
            Assert.That(start.Reason, Is.EqualTo("Stop Play first."));
            Assert.That(start.Refusal?.Code, Is.EqualTo(PlayRefusalCode.CompilingOrImporting));
            Assert.That(start.Refusal?.NextAction, Is.Not.Empty);
            Assert.That(ContentAcquireLauncher.LastResultJson, Is.EqualTo(lastJson), "直近の結果を変えない");
            Assert.That(ContentAcquireLauncher.IsRunning, Is.False);
            Assert.That(ContentAcquireLauncher.Start(Ports(busy: "Stop Play first.")), Is.EqualTo(before + 1), "番号を使わない");
        }

        [Test]
        public void TriggerStart_SettingsReadThrows_IsRefusedWithoutAnOperation()
        {
            var lastJson = ContentAcquireLauncher.LastResultJson;
            var start = ContentAcquireLauncher.Start(Ports(load: () => throw new IOException("fixture settings failure")),
                ContentAcquireTriggers.Request);
            Assert.That(start.Kind, Is.EqualTo(ContentAcquireStartKind.Refused));
            Assert.That((start.Operation, start.OperationId, start.WaitFor), Is.EqualTo((0, "", "")));
            Assert.That(start.Reason, Does.Contain("fixture settings failure"));
            Assert.That(start.Refusal?.Code, Is.EqualTo(PlayRefusalCode.AcquireSettingsUnknown));
            Assert.That(start.Refusal?.NextAction, Is.Not.Empty);
            Assert.That(ContentAcquireLauncher.IsRunning, Is.False);
            Assert.That(ContentAcquireLauncher.LastResultJson, Is.EqualTo(lastJson));
        }

        [Test]
        public async Task TriggerStart_StartedJoinedAndDeferredForAnotherKey()
        {
            var gate = new TaskCompletionSource<ContentAcquisitionResult>();
            var started = ContentAcquireLauncher.Start(Ports(acquire: (_, _, _, _, _) => gate.Task), ContentAcquireTriggers.PlayEntry);
            Assert.That(started.Kind, Is.EqualTo(ContentAcquireStartKind.Started));
            Assert.That(started.OperationId, Is.Not.Empty);
            Assert.That(ContentAcquireLauncher.RunningOperationId, Is.EqualTo(started.OperationId));

            var joined = ContentAcquireLauncher.Start(Ports(), ContentAcquireTriggers.Request);
            Assert.That(joined.Kind, Is.EqualTo(ContentAcquireStartKind.Joined));
            Assert.That((joined.Operation, joined.OperationId), Is.EqualTo((started.Operation, started.OperationId)));
            Assert.That((started.Trigger, joined.Trigger), Is.EqualTo((ContentAcquireTriggers.PlayEntry, ContentAcquireTriggers.PlayEntry)),
                "合流は走っている操作を始めたきっかけを返す");

            var lastJson = ContentAcquireLauncher.LastResultJson;
            var deferred = ContentAcquireLauncher.Start(Ports(load: () => Settings(cacheRoot: _cache + "-other")),
                ContentAcquireTriggers.PlayEntry);
            Assert.That(deferred.Kind, Is.EqualTo(ContentAcquireStartKind.Deferred));
            Assert.That(deferred.WaitFor, Is.EqualTo(started.OperationId), "合流の key が違う時は走っている操作の id を待つ");
            Assert.That(deferred.Refusal?.Code, Is.EqualTo(PlayRefusalCode.OtherAcquisitionRunning));
            Assert.That(deferred.Refusal?.NextAction, Is.Not.Empty);
            Assert.That((deferred.Operation, deferred.OperationId), Is.EqualTo((0, "")));
            Assert.That(ContentAcquireLauncher.LastResultJson, Is.EqualTo(lastJson));
            Assert.That(ContentAcquireLauncher.RunningOperationId, Is.EqualTo(started.OperationId), "合流と先行の待ちは走っている操作を変えない");

            gate.SetResult(Result(ContentAcquisitionState.NotFound));
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.RunningOperationId, Is.Empty);
            Assert.That(ContentAcquireLauncher.TryGetOutcome(started.OperationId, out var outcome), Is.True);
            Assert.That((outcome.operation, outcome.operationId, outcome.trigger, outcome.state),
                Is.EqualTo((started.Operation, started.OperationId, ContentAcquireTriggers.PlayEntry, "NotFound")));
            Assert.That((outcome.keyRunPurpose, outcome.keyDiskBudgetBytes, outcome.keyOriginRoot), Is.EqualTo(("spring-full", 1024L * 1024, _origin)));
        }

        [Test]
        public async Task PublicStart_KeepsItsNumberContract_AndRecordsTheManualTrigger()
        {
            var operation = ContentAcquireLauncher.Start(Ports(acquire: (_, _, _, _, _) => Task.FromResult(Result(ContentAcquisitionState.NotFound))));
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.LastResult!.operation, Is.EqualTo(operation));
            Assert.That(ContentAcquireLauncher.LastResult.trigger, Is.EqualTo(ContentAcquireTriggers.Manual));
            Assert.That(ContentAcquireLauncher.LastResult.operationId, Is.Not.Empty);
        }

        [Test]
        public async Task SameInputsAsNow_ComparesTheOperationKeyWithTheCurrentSettings()
        {
            var current = Settings();
            var start = ContentAcquireLauncher.Start(Ports(load: () => current,
                acquire: (_, _, _, _, _) => Task.FromResult(Result(ContentAcquisitionState.NotFound))), ContentAcquireTriggers.PlayEntry);
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.SameInputsAsNow(Ports(load: () => current), start.OperationId, out _), Is.True);
            Assert.That(ContentAcquireLauncher.SameInputsAsNow(Ports(load: () => Settings(cacheRoot: _cache.ToUpperInvariant() + Path.DirectorySeparatorChar)),
                start.OperationId, out _), Is.True, "cache root の大小文字と末尾の区切りだけの違い");
            Assert.That(ContentAcquireLauncher.SameInputsAsNow(Ports(load: () => Settings(cacheRoot: _cache + "-other")), start.OperationId, out var changed),
                Is.False);
            Assert.That(changed, Is.Empty);
            Assert.That(ContentAcquireLauncher.SameInputsAsNow(Ports(load: () => throw new IOException("fixture settings failure")), start.OperationId,
                out var thrown), Is.False);
            Assert.That(thrown, Does.Contain("fixture settings failure"));
            Assert.That(ContentAcquireLauncher.SameInputsAsNow(Ports(), Guid.NewGuid().ToString("N"), out var unknown), Is.False);
            Assert.That(unknown, Is.Not.Empty);
        }

        // ---- script の reload の直前の処理（AC8 の単体）。callback が呼ぶ internal の口を直接呼ぶ。時刻は使わず、上限への到達は待つ口を
        // 偽を返す物に差し替えて作る。----

        private static string EndLine(int operation) => "#" + operation + " end state=";

        [Test]
        public async Task Reload_CancelsTheOperation_WaitsForTheWorkerOnce_AndStoresTheCodeUnloadOutcome()
        {
            var waits = new List<TimeSpan>();
            var lastJsonBefore = ContentAcquireLauncher.LastResultJson;
            CancellationToken seen = default;
            var start = ContentAcquireLauncher.Start(Ports(
                acquire: (r, o, s, p, token) => { seen = token; return WaitForCancel(r, o, s, p, token); },
                wait: (task, limit) => { waits.Add(limit); return ContentAcquirePorts.WaitWithoutThrowing(task, limit); }), ContentAcquireTriggers.PlayEntry);
            var continuation = ContentAcquireLauncher.Running;

            ContentAcquireLauncher.BeforeAssemblyReload();

            Assert.That(waits, Is.EqualTo(new[] { ContentAcquireLauncher.ReloadWaitLimit }), "worker の task を待つ口を 1 回、上限つきで呼ぶ");
            Assert.That(seen.IsCancellationRequested, Is.True, "token を取り消す");
            Assert.That(ContentAcquireLauncher.IsRunning, Is.False);
            Assert.That(ContentAcquireLauncher.TryGetOutcome(start.OperationId, out var outcome), Is.True);
            Assert.That((outcome.state, outcome.interruption, outcome.reason),
                Is.EqualTo(("Canceled", ContentAcquireInterruptions.CodeUnload, ContentAcquireLauncher.ReloadCanceledReason)));
            Assert.That(outcome.refusalCode, Is.EqualTo(nameof(PlayRefusalCode.CancelledByReload)));
            Assert.That(outcome.nextAction, Is.Not.Empty);
            Assert.That(ContentAcquireLauncher.LastResult!.operationId, Is.EqualTo(start.OperationId), "直近の結果も同じ物");
            Assert.That(ContentAcquireLauncher.LastResultJson, Is.Not.EqualTo(lastJsonBefore));
            Assert.That(Lines("#" + start.Operation + " reload: waited "), Is.EqualTo(1), "reload の行に待った ms");
            Assert.That(Lines(EndLine(start.Operation)), Is.EqualTo(1));
            Assert.Throws<ObjectDisposedException>(() => _ = seen.WaitHandle, "worker が終わっていれば取消の source を破棄する");

            await continuation;
            Assert.That(Lines(EndLine(start.Operation)), Is.EqualTo(1), "後で動いた続きは Finish を 2 回目に行わない");
            Assert.That(ContentAcquireLauncher.TryGetOutcome(start.OperationId, out var after), Is.True);
            Assert.That(after.interruption, Is.EqualTo(ContentAcquireInterruptions.CodeUnload), "続きが結果を書き換えない");
        }

        [Test]
        public async Task Reload_WaitLimitReached_StoresTheUnstoppedOutcome_KeepsTheSource_AndKeepsAdmissionClosed()
        {
            var gate = new TaskCompletionSource<ContentAcquisitionResult>();
            CancellationToken seen = default;
            var start = ContentAcquireLauncher.Start(Ports(acquire: (_, _, _, _, token) => { seen = token; return gate.Task; },
                wait: (_, _) => false), ContentAcquireTriggers.Manual);
            var continuation = ContentAcquireLauncher.Running;

            ContentAcquireLauncher.BeforeAssemblyReload();

            Assert.That(ContentAcquireLauncher.IsRunning, Is.False, "診断の結果を残して走っていない状態にする");
            Assert.That(ContentAcquireLauncher.TryGetOutcome(start.OperationId, out var outcome), Is.True);
            Assert.That((outcome.state, outcome.interruption, outcome.reason),
                Is.EqualTo(("Canceled", ContentAcquireInterruptions.CodeUnload, ContentAcquireLauncher.ReloadUnstoppedReason)));
            Assert.That(Lines("Warning:[ContentAcquire] #" + start.Operation + " " + ContentAcquireLauncher.ReloadUnstoppedReason), Is.EqualTo(1));
            Assert.DoesNotThrow(() => _ = seen.WaitHandle, "走り続ける worker が token を持つので取消の source を破棄しない");

            var loads = 0;
            var lastJson = ContentAcquireLauncher.LastResultJson;
            var deferred = ContentAcquireLauncher.Start(Ports(load: () => { loads++; return Settings(); }), ContentAcquireTriggers.Request);
            Assert.That((deferred.Kind, deferred.WaitFor, deferred.Reason),
                Is.EqualTo((ContentAcquireStartKind.Deferred, "", ContentAcquireLauncher.ReloadAdmissionClosedReason)), "受け付けは閉じたまま");
            Assert.That(deferred.Refusal?.Code, Is.EqualTo(PlayRefusalCode.ReloadInProgress));
            Assert.That(deferred.Refusal?.NextAction, Is.Not.Empty);
            Assert.That(loads, Is.Zero, "設定を読まない");
            Assert.That(ContentAcquireLauncher.LastResultJson, Is.EqualTo(lastJson));
            var publicNumber = ContentAcquireLauncher.Start(Ports(load: () => { loads++; return Settings(); }));
            Assert.That((ContentAcquireLauncher.LastResult!.operation, ContentAcquireLauncher.LastResult.state), Is.EqualTo((publicNumber, "Rejected")));
            Assert.That(loads, Is.Zero);

            gate.SetResult(Result(ContentAcquisitionState.Canceled));
            await continuation;
            Assert.That(Lines(EndLine(start.Operation)), Is.EqualTo(1));
        }

        [Test]
        public async Task Reload_AfterTheWorkerSucceeded_KeepsTheAcquiredOutcome_AndSavesTheBaseOnce()
        {
            var digest = Publish("rev-1");
            var saves = 0;
            var workerDone = new ManualResetEventSlim(false);
            var start = ContentAcquireLauncher.Start(Ports(
                save: entry => { saves++; ContentBaseSelection.Write(_record, entry); },
                acquire: async (request, origins, store, progress, token) =>
                {
                    var result = await ContentAcquisition.AcquireAsync(request, origins, store, token, progress);
                    workerDone.Set();
                    return result;
                }), ContentAcquireTriggers.Request);
            var continuation = ContentAcquireLauncher.Running;
            // worker の終わりの信号を待つ（main thread の続きはまだ動かない）。取消は worker が結果を返した後に届く。
            Assert.That(workerDone.Wait(TimeSpan.FromMinutes(1)), Is.True);

            ContentAcquireLauncher.BeforeAssemblyReload();

            Assert.That(ContentAcquireLauncher.TryGetOutcome(start.OperationId, out var outcome), Is.True);
            Assert.That((outcome.state, outcome.revision, outcome.manifestSha256, outcome.interruption), Is.EqualTo(("Acquired", "rev-1", digest, "")),
                outcome.reason);
            Assert.That(outcome.selectionSaved, Is.True);
            Assert.That(outcome.playRevision, Is.Empty, "Play の revision の確かめは reload を待たせるので行わない");
            Assert.That(saves, Is.EqualTo(1));

            await continuation;
            Assert.That(saves, Is.EqualTo(1), "続きは選んだ base の保存を 2 回目に行わない");
            Assert.That(Lines(EndLine(start.Operation)), Is.EqualTo(1));
        }

        [Test]
        public async Task Reload_FaultedWorker_IsFailedWithTheExceptionMessage_AndFinishesOnce()
        {
            var start = ContentAcquireLauncher.Start(Ports(acquire: (_, _, _, _, _) => throw new InvalidOperationException("fixture acquire failure")),
                ContentAcquireTriggers.PlayEntry);
            var continuation = ContentAcquireLauncher.Running;

            ContentAcquireLauncher.BeforeAssemblyReload();

            Assert.That(ContentAcquireLauncher.TryGetOutcome(start.OperationId, out var outcome), Is.True);
            Assert.That(outcome.state, Is.EqualTo("Failed"));
            Assert.That(outcome.reason, Does.Contain("fixture acquire failure"));
            Assert.That(ContentAcquireLauncher.IsRunning, Is.False);
            await continuation;
            Assert.That(Lines(EndLine(start.Operation)), Is.EqualTo(1));
        }

        [Test]
        public void Reload_WithoutARunningOperation_OnlyClosesAdmission()
        {
            var lastJson = ContentAcquireLauncher.LastResultJson;
            var waits = 0;
            ContentAcquireLauncher.BeforeAssemblyReload();
            Assert.That(ContentAcquireLauncher.AdmissionClosed, Is.True);
            Assert.That(ContentAcquireLauncher.LastResultJson, Is.EqualTo(lastJson), "結果の保存が無い");
            var start = ContentAcquireLauncher.Start(Ports(wait: (_, _) => { waits++; return true; }), ContentAcquireTriggers.PlayEntry);
            Assert.That((start.Kind, start.WaitFor), Is.EqualTo((ContentAcquireStartKind.Deferred, "")));
            Assert.That(waits, Is.Zero);
            Assert.That(ContentAcquireLauncher.IsRunning, Is.False);
        }

        [Test]
        public async Task Reload_ContinuationOfTheInterruptedOperation_DoesNotTouchALaterOperation()
        {
            var first = new TaskCompletionSource<ContentAcquisitionResult>();
            var a = ContentAcquireLauncher.Start(Ports(acquire: (_, _, _, _, _) => first.Task, wait: (_, _) => false), ContentAcquireTriggers.Manual);
            var continuationA = ContentAcquireLauncher.Running;
            ContentAcquireLauncher.BeforeAssemblyReload();
            // test の domain だけで受け付けを開け直し、A の続きが動く前に B を始める。
            ContentAcquireLauncher.ReopenAdmissionForTests();
            var second = new TaskCompletionSource<ContentAcquisitionResult>();
            var b = ContentAcquireLauncher.Start(Ports(acquire: (_, _, _, _, _) => second.Task), ContentAcquireTriggers.Request);
            Assert.That(b.Kind, Is.EqualTo(ContentAcquireStartKind.Started));
            var lastAfterB = ContentAcquireLauncher.LastResultJson;

            first.SetResult(Result(ContentAcquisitionState.Acquired));
            await continuationA;
            Assert.That(ContentAcquireLauncher.RunningOperationId, Is.EqualTo(b.OperationId), "A の続きは B の走っている状態を変えない");
            Assert.That(ContentAcquireLauncher.LastResultJson, Is.EqualTo(lastAfterB), "A の続きは直近の結果を書かない");
            Assert.That(ContentAcquireLauncher.TryGetOutcome(a.OperationId, out var outcomeA), Is.True);
            Assert.That(outcomeA.reason, Is.EqualTo(ContentAcquireLauncher.ReloadUnstoppedReason));
            Assert.That(Lines(EndLine(a.Operation)), Is.EqualTo(1));

            second.SetResult(Result(ContentAcquisitionState.NotFound));
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.TryGetOutcome(b.OperationId, out var outcomeB), Is.True);
            Assert.That(outcomeB.state, Is.EqualTo("NotFound"));
        }

        [Test]
        public async Task Reload_WhenBuildingTheOutcomeThrows_StillCancels_ClosesAdmission_AndStopsRunning()
        {
            var throwClock = false;
            CancellationToken seen = default;
            var start = ContentAcquireLauncher.Start(Ports(
                acquire: (r, o, s, p, token) => { seen = token; return WaitForCancel(r, o, s, p, token); },
                clock: () => throwClock ? throw new IOException("fixture clock failure") : DateTime.UtcNow), ContentAcquireTriggers.Request);
            var continuation = ContentAcquireLauncher.Running;
            throwClock = true;
            UnityEngine.TestTools.LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("fixture clock failure"));

            Assert.DoesNotThrow(ContentAcquireLauncher.BeforeAssemblyReload);

            Assert.That(ContentAcquireLauncher.AdmissionClosed, Is.True, "受け付けの印は callback の最初に立つ");
            Assert.That(seen.IsCancellationRequested, Is.True);
            Assert.That(ContentAcquireLauncher.IsRunning, Is.False);
            Assert.That(ContentAcquireLauncher.TryGetOutcome(start.OperationId, out var outcome), Is.True);
            Assert.That((outcome.state, outcome.interruption), Is.EqualTo(("Canceled", ContentAcquireInterruptions.CodeUnload)));
            await continuation;
        }

        [Test]
        public async Task Reload_AfterTheUserCanceled_KeepsTheUserReason_AndNoInterruption()
        {
            var start = ContentAcquireLauncher.Start(Ports(acquire: WaitForCancel), ContentAcquireTriggers.Manual);
            var continuation = ContentAcquireLauncher.Running;
            ContentAcquireLauncher.Cancel();

            ContentAcquireLauncher.BeforeAssemblyReload();

            Assert.That(ContentAcquireLauncher.TryGetOutcome(start.OperationId, out var outcome), Is.True);
            Assert.That((outcome.state, outcome.interruption), Is.EqualTo(("Canceled", "")));
            Assert.That(outcome.reason, Is.Not.EqualTo(ContentAcquireLauncher.ReloadCanceledReason));
            await continuation;
        }

        [Test]
        public void WaitForWorker_DefaultWait_ReturnsTrueForFaultedAndCanceledTasks_WithoutThrowing()
        {
            var faulted = Task.FromException(new InvalidOperationException("fixture"));
            var canceled = Task.FromCanceled(new CancellationToken(true));
            Assert.That(ContentAcquirePorts.WaitWithoutThrowing(faulted, TimeSpan.Zero), Is.True);
            Assert.That(ContentAcquirePorts.WaitWithoutThrowing(canceled, TimeSpan.Zero), Is.True);
            Assert.That(ContentAcquirePorts.WaitWithoutThrowing(new TaskCompletionSource<bool>().Task, TimeSpan.Zero), Is.False);
            Assert.That(ContentAcquirePorts.WaitWithoutThrowing(Task.CompletedTask, TimeSpan.Zero), Is.True);
            _ = faulted.Exception;
        }

        [Test]
        public async Task NoOrigin_EndsNotFoundAndLeavesTheRecordAlone()
        {
            ContentAcquireLauncher.Start(Ports());
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.LastResult!.state, Is.EqualTo("NotFound"));
            Assert.That(File.Exists(_record), Is.False);
        }

        // ---- checkout の pin（S4-3d）。pin の file は settings が持つ temp の path。----

        private string PinPath => Path.Combine(_root, "pin.json");

        private ContentAcquireSettings PinnedSettings(string? cacheRoot = null) =>
            new(cacheRoot ?? _cache, 1024 * 1024, "spring-full", _origin, "", ContentOriginSettings.Origins(_origin, ""), _record,
                Array.Empty<string>(), PinPath);

        private void WritePin(params (string ContentSet, string Revision, string Digest)[] pins) =>
            File.WriteAllText(PinPath, "{\"version\":1,\"pins\":[" + string.Join(",", pins.Select(x =>
                "{\"contentSet\":\"" + x.ContentSet + "\",\"target\":\"" + VerifyPlayLauncher.Target + "\",\"revision\":\"" + x.Revision
                + "\",\"manifestSha256\":\"" + x.Digest + "\"}")) + "]}");

        private void WritePin(string revision, string digest) => WritePin(("spring-full", revision, digest));

        private void BreakPin() => File.WriteAllText(PinPath, "{ not json");

        private ContentAcquirePorts PinnedPorts(Func<ContentAcquisitionRequest, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore,
            IProgress<ContentAcquisitionProgress>, CancellationToken, Task<ContentAcquisitionResult>>? acquire = null) =>
            Ports(load: () => PinnedSettings(), acquire: acquire);

        // cache root の下の全 file の相対 path と SHA-256（無ければ null）。
        private SortedDictionary<string, string>? CacheFiles()
        {
            if (!Directory.Exists(_cache)) return null;
            var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
            using var sha = SHA256.Create();
            foreach (var file in Directory.GetFiles(_cache, "*", SearchOption.AllDirectories))
            {
                string hash;
                try { hash = Hex(sha.ComputeHash(File.ReadAllBytes(file))); }
                catch (IOException) { hash = "locked"; }
                files[Path.GetRelativePath(_cache, file).Replace('\\', '/')] = hash;
            }
            return files;
        }

        private static IEnumerable<string> Except(IReadOnlyDictionary<string, string>? files, string excluded) =>
            files == null ? Array.Empty<string>() : files.Where(x => x.Key != excluded).Select(x => x.Key + " " + x.Value);

        private string? RecordHash() => File.Exists(_record) ? Hex(SHA256.Create().ComputeHash(File.ReadAllBytes(_record))) : null;

        private string[] InstalledRevisions() =>
            Directory.Exists(Path.Combine(_cache, "installed", "spring-full"))
                ? Directory.GetDirectories(Path.Combine(_cache, "installed", "spring-full"), "*", SearchOption.AllDirectories)
                    .Where(x => File.Exists(Path.Combine(x, "receipt.json"))).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToArray()!
                : Array.Empty<string>();

        [Test]
        public async Task Pin_AcquiresThePinnedRevisionInsteadOfTheHead_AndPlayUsesIt()
        {
            var digest1 = Publish("rev-1");
            Publish("rev-2"); // head は rev-2
            WritePin("rev-1", digest1);
            ContentAcquireLauncher.Start(PinnedPorts());
            await ContentAcquireLauncher.Running;

            var last = ContentAcquireLauncher.LastResult!;
            Assert.That((last.state, last.revision, last.manifestSha256, last.digestAuthority, last.targetOrigin),
                Is.EqualTo(("Acquired", "rev-1", digest1, "Pinned", "")), last.reason);
            Assert.That(last.playRevision, Is.EqualTo("rev-1"));
            Assert.That(last.playReason, Does.Contain("pinned"));
            var saved = ContentBaseSelection.Read(_record, _cache, "spring-full", VerifyPlayLauncher.Target).Entry!;
            Assert.That((saved.revision, saved.manifestSha256, saved.digestAuthority), Is.EqualTo(("rev-1", digest1, "Pinned")));
            Assert.That((last.keyPinRevision, last.keyPinManifestSha256), Is.EqualTo(("rev-1", digest1)), "終わった操作の key に pin の欄");
            StringAssert.Contains("\"keyPinRevision\": \"rev-1\"", ContentAcquireLauncher.LastResultJson);
            Assert.That(InstalledRevisions(), Is.EqualTo(new[] { "rev-1" }), "head の rev-2 を取らない");
        }

        [Test]
        public async Task Pin_PlayRevisionIsThePinEvenWhenAnotherRevisionIsInstalled()
        {
            var digest1 = Publish("rev-1");
            Publish("rev-2");
            ContentAcquireLauncher.Start(PinnedPorts()); // pin なし → head の rev-2
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.LastResult!.revision, Is.EqualTo("rev-2"));

            WritePin("rev-1", digest1);
            ContentAcquireLauncher.Start(PinnedPorts());
            await ContentAcquireLauncher.Running;
            var last = ContentAcquireLauncher.LastResult!;
            Assert.That((last.state, last.revision, last.playRevision), Is.EqualTo(("Acquired", "rev-1", "rev-1")), last.reason);
        }

        [Test]
        public async Task Pin_RevisionMissingAtTheOrigin_IsNotFound_TakesNothing_AndKeepsTheRecord()
        {
            var digest1 = Publish("rev-1");
            Publish("rev-2");
            WritePin("rev-1", digest1);
            ContentAcquireLauncher.Start(PinnedPorts());
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.LastResult!.state, Is.EqualTo("Acquired"));
            var installed = Except(CacheFiles(), "").Where(x => x.StartsWith("installed/", StringComparison.Ordinal)).ToArray();
            var record = RecordHash();

            WritePin("r-missing", digest1);
            ContentAcquireLauncher.Start(PinnedPorts());
            await ContentAcquireLauncher.Running;
            var last = ContentAcquireLauncher.LastResult!;
            Assert.That(last.state, Is.EqualTo("NotFound"), last.reason);
            Assert.That(InstalledRevisions(), Is.EqualTo(new[] { "rev-1" }), "head の rev-2 を取らない");
            Assert.That(Except(CacheFiles(), "").Where(x => x.StartsWith("installed/", StringComparison.Ordinal)), Is.EqualTo(installed),
                "install 済みの file が前後で同じ");
            Assert.That(RecordHash(), Is.EqualTo(record), "選んだ base の記録は前のまま");
        }

        [Test]
        public async Task Pin_DigestDifferentFromTheTransport_IsIntegrityFailure_TakesNothing_AndKeepsTheRecord()
        {
            Publish("rev-1");
            Publish("rev-2");
            ContentAcquireLauncher.Start(PinnedPorts()); // pin なし → head の rev-2 を install し記録する
            await ContentAcquireLauncher.Running;
            var installed = Except(CacheFiles(), "").Where(x => x.StartsWith("installed/", StringComparison.Ordinal)).ToArray();
            var record = RecordHash();

            WritePin("rev-1", new string('a', 64));
            ContentAcquireLauncher.Start(PinnedPorts());
            await ContentAcquireLauncher.Running;
            var last = ContentAcquireLauncher.LastResult!;
            Assert.That(last.state, Is.EqualTo("IntegrityFailure"), last.reason);
            Assert.That(InstalledRevisions(), Is.EqualTo(new[] { "rev-2" }), "rev-1 を install しない");
            Assert.That(Except(CacheFiles(), "").Where(x => x.StartsWith("installed/", StringComparison.Ordinal)), Is.EqualTo(installed));
            Assert.That(RecordHash(), Is.EqualTo(record));
        }

        [Test]
        public void UnreadablePin_IsRefused_PublicStartIsFailed_AndTheCacheRootIsNotCreated()
        {
            Publish("rev-1");
            BreakPin();
            var acquires = 0;
            var ports = PinnedPorts((_, _, _, _, _) => { Interlocked.Increment(ref acquires); return Task.FromResult(Result(ContentAcquisitionState.NotFound)); });
            var lastJson = ContentAcquireLauncher.LastResultJson;
            var start = ContentAcquireLauncher.Start(ports, ContentAcquireTriggers.PlayEntry);
            Assert.That(start.Kind, Is.EqualTo(ContentAcquireStartKind.Refused));
            Assert.That((start.Operation, start.OperationId), Is.EqualTo((0, "")));
            Assert.That(start.Reason, Does.Contain(PinPath));
            Assert.That(start.Refusal?.Code, Is.EqualTo(PlayRefusalCode.PinUnreadable));
            Assert.That(start.Refusal?.NextAction, Is.Not.Empty);
            Assert.That(ContentAcquireLauncher.LastResultJson, Is.EqualTo(lastJson), "直近の結果を変えない");

            var operation = ContentAcquireLauncher.Start(ports);
            var last = ContentAcquireLauncher.LastResult!;
            Assert.That((last.operation, last.state), Is.EqualTo((operation, "Failed")));
            Assert.That(last.reason, Does.Contain(PinPath));
            Assert.That(last.refusalCode, Is.EqualTo(nameof(PlayRefusalCode.PinUnreadable)));
            Assert.That(last.nextAction, Is.Not.Empty);
            Assert.That(acquires, Is.Zero, "取得の口を 1 回も呼ばない");
            Assert.That(Directory.Exists(_cache), Is.False, "cache root を作らない");
            Assert.That(File.Exists(_record), Is.False, "記録を作らない");
        }

        [Test]
        public async Task UnreadablePin_LeavesAnInstalledCacheAndTheRecordByteForByte()
        {
            Publish("rev-1");
            ContentAcquireLauncher.Start(PinnedPorts()); // pin なしで install と記録を作る
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.LastResult!.state, Is.EqualTo("Acquired"));
            var before = Except(CacheFiles(), "").ToArray();
            var record = RecordHash();
            Assert.That(record, Is.Not.Null);

            // 他の contentSet の entry だけが壊れていても、file 全体を読めないとする。
            File.WriteAllText(PinPath, "{\"version\":1,\"pins\":[{\"contentSet\":\"spring-whitebox\",\"target\":\"" + VerifyPlayLauncher.Target
                                       + "\",\"revision\":\"rev-9\",\"manifestSha256\":\"not-a-digest\"}]}");
            Assert.That(ContentAcquireLauncher.Start(PinnedPorts(), ContentAcquireTriggers.Request).Kind, Is.EqualTo(ContentAcquireStartKind.Refused));
            ContentAcquireLauncher.Start(PinnedPorts());
            Assert.That(ContentAcquireLauncher.LastResult!.state, Is.EqualTo("Failed"), "head を取らない");
            Assert.That(ContentAcquireLauncher.IsRunning, Is.False);
            Assert.That(Except(CacheFiles(), "").ToArray(), Is.EqualTo(before), "control の lock を含め、新しい file が無い");
            Assert.That(RecordHash(), Is.EqualTo(record));
        }

        [Test]
        public async Task PinOfAnotherContentSetOnly_TakesTheHead()
        {
            var digest1 = Publish("rev-1");
            var digest2 = Publish("rev-2");
            WritePin(("spring-whitebox", "rev-1", digest1));
            ContentAcquireLauncher.Start(PinnedPorts());
            await ContentAcquireLauncher.Running;
            var last = ContentAcquireLauncher.LastResult!;
            Assert.That((last.state, last.revision, last.manifestSha256, last.digestAuthority), Is.EqualTo(("Acquired", "rev-2", digest2, "Declared")),
                last.reason);
            Assert.That((last.keyPinRevision, last.keyPinManifestSha256), Is.EqualTo(("", "")));
        }

        [Test]
        public async Task EveryTrigger_CarriesThePin([Values(ContentAcquireTriggers.Manual, ContentAcquireTriggers.PlayEntry, ContentAcquireTriggers.Request)]
            string trigger)
        {
            var digest1 = Publish("rev-1");
            Publish("rev-2");
            WritePin("rev-1", digest1);
            ContentAcquisitionRequest? seen = null;
            var start = ContentAcquireLauncher.Start(PinnedPorts((request, origins, store, progress, token) =>
            {
                seen = request;
                return ContentAcquisition.AcquireAsync(request, origins, store, token, progress);
            }), trigger);
            Assert.That(start.Kind, Is.EqualTo(ContentAcquireStartKind.Started));
            await ContentAcquireLauncher.Running;
            Assert.That((seen!.Pin!.Revision, seen.Pin.ManifestSha256), Is.EqualTo(("rev-1", digest1)));
            var last = ContentAcquireLauncher.LastResult!;
            Assert.That((last.trigger, last.state, last.revision, last.digestAuthority), Is.EqualTo((trigger, "Acquired", "rev-1", "Pinned")), last.reason);
        }

        [Test]
        public void Admission_ThePinIsPartOfTheKey()
        {
            const string d1 = "1111111111111111111111111111111111111111111111111111111111111111";
            const string d2 = "2222222222222222222222222222222222222222222222222222222222222222";
            ContentAcquireKey Key(string revision = "", string digest = "") => new("spring-full", @"C:\osm\cache", 100, @"C:\osm\o", "", revision, digest);
            Assert.That(ContentAcquireLauncher.Admit(Key(), Key()), Is.EqualTo(ContentAcquireAdmission.Join));
            Assert.That(ContentAcquireLauncher.Admit(Key("rev-1", d1), Key("rev-1", d1)), Is.EqualTo(ContentAcquireAdmission.Join));
            Assert.That(ContentAcquireLauncher.Admit(Key(), Key("rev-1", d1)), Is.EqualTo(ContentAcquireAdmission.Reject), "pin なしの操作に pin の要求が合流しない");
            Assert.That(ContentAcquireLauncher.Admit(Key("rev-1", d1), Key()), Is.EqualTo(ContentAcquireAdmission.Reject));
            Assert.That(ContentAcquireLauncher.Admit(Key("rev-1", d1), Key("rev-2", d1)), Is.EqualTo(ContentAcquireAdmission.Reject));
            Assert.That(ContentAcquireLauncher.Admit(Key("rev-1", d1), Key("rev-1", d2)), Is.EqualTo(ContentAcquireAdmission.Reject));
        }

        [Test]
        public async Task PinWrittenWhileAnUnpinnedAcquisitionRuns_DoesNotJoinIt()
        {
            var gate = new TaskCompletionSource<ContentAcquisitionResult>();
            var running = ContentAcquireLauncher.Start(PinnedPorts((_, _, _, _, _) => gate.Task), ContentAcquireTriggers.Manual);
            Assert.That(running.Kind, Is.EqualTo(ContentAcquireStartKind.Started));
            Assert.That(ContentAcquireLauncher.Start(PinnedPorts(), ContentAcquireTriggers.Request).Kind, Is.EqualTo(ContentAcquireStartKind.Joined),
                "pin を変えなければ合流する");

            WritePin("rev-1", new string('1', 64));
            var deferred = ContentAcquireLauncher.Start(PinnedPorts(), ContentAcquireTriggers.PlayEntry);
            Assert.That(deferred.Kind, Is.EqualTo(ContentAcquireStartKind.Deferred));
            Assert.That(deferred.WaitFor, Is.EqualTo(running.OperationId));
            Assert.That(deferred.Reason, Does.Contain("pin"));
            var number = ContentAcquireLauncher.Start(PinnedPorts());
            Assert.That(number, Is.Not.EqualTo(running.Operation), "走っている操作の番号を返さない");
            Assert.That((ContentAcquireLauncher.LastResult!.operation, ContentAcquireLauncher.LastResult.state), Is.EqualTo((number, "Rejected")));
            Assert.That(ContentAcquireLauncher.RunningOperationId, Is.EqualTo(running.OperationId));

            gate.SetResult(Result(ContentAcquisitionState.NotFound));
            await ContentAcquireLauncher.Running;
        }

        [Test]
        public async Task PinnedAcquisitionRunning_OtherEntryChangeJoins_BrokenPinIsRefused()
        {
            const string d1 = "1111111111111111111111111111111111111111111111111111111111111111";
            WritePin(("spring-full", "rev-1", d1), ("spring-whitebox", "rev-9", new string('9', 64)));
            var gate = new TaskCompletionSource<ContentAcquisitionResult>();
            var running = ContentAcquireLauncher.Start(PinnedPorts((_, _, _, _, _) => gate.Task), ContentAcquireTriggers.Manual);
            Assert.That(running.Kind, Is.EqualTo(ContentAcquireStartKind.Started));

            WritePin(("spring-full", "rev-1", d1), ("spring-whitebox", "rev-8", new string('8', 64)));
            var joined = ContentAcquireLauncher.Start(PinnedPorts(), ContentAcquireTriggers.Request);
            Assert.That((joined.Kind, joined.OperationId), Is.EqualTo((ContentAcquireStartKind.Joined, running.OperationId)),
                "比べるのはその宣言と target の pin だけ");

            BreakPin();
            var lastJson = ContentAcquireLauncher.LastResultJson;
            var refused = ContentAcquireLauncher.Start(PinnedPorts(), ContentAcquireTriggers.PlayEntry);
            Assert.That((refused.Kind, refused.Operation), Is.EqualTo((ContentAcquireStartKind.Refused, 0)));
            Assert.That(ContentAcquireLauncher.LastResultJson, Is.EqualTo(lastJson));
            var number = ContentAcquireLauncher.Start(PinnedPorts());
            Assert.That(number, Is.Not.EqualTo(running.Operation));
            Assert.That(ContentAcquireLauncher.LastResult!.state, Is.EqualTo("Failed"));
            Assert.That(ContentAcquireLauncher.LastResult.reason, Does.Contain(PinPath));
            Assert.That(ContentAcquireLauncher.RunningOperationId, Is.EqualTo(running.OperationId), "走っている操作は続く");

            gate.SetResult(Result(ContentAcquisitionState.NotFound));
            await ContentAcquireLauncher.Running;
        }

        [Test]
        public async Task SameInputsAsNow_ComparesThePin_ForARunningAndAFinishedOperation()
        {
            const string d1 = "1111111111111111111111111111111111111111111111111111111111111111";
            WritePin("rev-1", d1);
            var gate = new TaskCompletionSource<ContentAcquisitionResult>();
            var start = ContentAcquireLauncher.Start(PinnedPorts((_, _, _, _, _) => gate.Task), ContentAcquireTriggers.PlayEntry);

            void AssertComparisons(string phase)
            {
                WritePin("rev-1", d1);
                Assert.That(ContentAcquireLauncher.SameInputsAsNow(PinnedPorts(), start.OperationId, out var same), Is.True, phase + ": pin を変えない: " + same);
                WritePin("rev-2", d1);
                Assert.That(ContentAcquireLauncher.SameInputsAsNow(PinnedPorts(), start.OperationId, out _), Is.False, phase + ": pin を書き換えた");
                File.Delete(PinPath);
                Assert.That(ContentAcquireLauncher.SameInputsAsNow(PinnedPorts(), start.OperationId, out _), Is.False, phase + ": pin の file を消した");
                BreakPin();
                Assert.That(ContentAcquireLauncher.SameInputsAsNow(PinnedPorts(), start.OperationId, out var broken), Is.False, phase + ": 壊した");
                Assert.That(broken, Does.Contain(PinPath), phase);
            }

            AssertComparisons("走っている操作");
            gate.SetResult(Result(ContentAcquisitionState.NotFound));
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.TryGetOutcome(start.OperationId, out var outcome), Is.True);
            Assert.That((outcome.keyPinRevision, outcome.keyPinManifestSha256), Is.EqualTo(("rev-1", d1)));
            AssertComparisons("終わった操作（結果から key を作り直す）");
        }

        [Test]
        public async Task Pin_IsReadOnceWhenStarting_AndTheWorkerDoesNotRereadIt()
        {
            var digest1 = Publish("rev-1");
            var digest2 = Publish("rev-2");
            WritePin("rev-1", digest1);
            var entered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            ContentAcquireLauncher.Start(PinnedPorts(async (request, origins, store, progress, token) =>
            {
                entered.SetResult(true);
                await release.Task;
                return await ContentAcquisition.AcquireAsync(request, origins, store, token, progress);
            }));
            await entered.Task;
            WritePin("rev-2", digest2);
            release.SetResult(true);
            await ContentAcquireLauncher.Running;
            var last = ContentAcquireLauncher.LastResult!;
            Assert.That((last.state, last.revision, last.playRevision), Is.EqualTo(("Acquired", "rev-1", "rev-1")), last.reason);
        }
    }
}
