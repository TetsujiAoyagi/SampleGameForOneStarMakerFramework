#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEngine;
using UnityEngine.TestTools;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// launcher の単位の段（AC-C4）。<see cref="ContentAcquirePorts"/> に記録の包みと固定の時刻を注入し、<see cref="ContentAcquireLauncher.Running"/> で待つ。
    /// 取得元は製品の directory の取得元を包んで照会と payload の open を記録し、索引の source も記録の包みで渡す。
    /// </summary>
    public sealed class ContentUnitAcquireStepTests
    {
        private UnitRevisionWorld _world = null!;
        private readonly List<string> _calls = new();
        private readonly List<string> _opened = new();
        private readonly List<ContentAcquisitionRequest> _acquireRequests = new();
        private LoggedOrigin _origin = null!;
        private ContentUnitAcquisitionRequest? _unitRequest;
        private IContentArtifactSource? _unitSource;
        private IReadOnlyList<IContentArtifactSource>? _sources;
        private ContentAcquireProgressView? _lastView;
        private Func<ContentAcquireSettings, IReadOnlyList<IContentArtifactSource>>? _sourcesOverride;
        private Func<ContentUnitAcquisitionResult>? _unitsOverride;

        [SetUp]
        public void SetUp()
        {
            _world = new UnitRevisionWorld();
            _calls.Clear(); _opened.Clear(); _acquireRequests.Clear();
            _unitRequest = null; _unitSource = null; _sources = null; _lastView = null; _sourcesOverride = null; _unitsOverride = null; _recordsOverride = null;
            _origin = new LoggedOrigin(ContentOrigins.Directory("samplegame-local-publish", _world.Origin));
        }

        [TearDown]
        public void TearDown()
        {
            if (!ContentAcquireLauncher.IsRunning) _world.Dispose();
        }

        private IContentArtifactSource Logged(string name, string root) => new LoggedSource(_opened, name, new LocalContentArtifactSource(root));

        // 記録の写しの口の差し替え（null は製品の StoreUnitRecordsAsync を呼ぶ）。どちらも呼び出しを "records" と記録する。
        private Func<ContentUnitRecordsResult>? _recordsOverride;

        // 組の取得の保持（AC10）: 取得の口が返す前に止める gate と、返した保持。
        private TaskCompletionSource<bool>? _unitsGate;
        private TaskCompletionSource<bool>? _unitsReached;
        private ContentHeld<ContentUnitAcquisitionResult>? _unitsHeld;

        private ContentAcquirePorts Ports(string pinPath = "", Func<ContentRetentionHost.Inputs, ContentRetentionDeclaration>? declare = null) => new(
            () => null,
            () => _world.Settings(lan: "", pinPath: pinPath, origins: new[] { new ContentAcquisitionOrigin(_origin, ContentOriginTrust.AcceptDeclared) }),
            () => UnitRevisionWorld.At(200),
            entry => { _calls.Add("save"); ContentBaseSelection.Write(_world.SelectionPath, entry); },
            (request, origins, store, progress, token) => { _calls.Add("acquire"); _acquireRequests.Add(request); return ContentAcquisition.AcquireHeldAsync(request, origins, store, token, progress); },
            null,
            settings => { _calls.Add("sources"); _sources = _sourcesOverride?.Invoke(settings) ?? new[] { Logged("s0", settings.OriginRoot) }; return _sources; },
            async (request, source, origins, store, progress, token) =>
            {
                _calls.Add("units");
                _unitRequest = request;
                _unitSource = source;
                if (_unitsOverride != null) return new ContentHeld<ContentUnitAcquisitionResult>(_unitsOverride(), Array.Empty<IDisposable>());
                var result = await ContentUnitAcquisition.AcquireHeldAsync(request, source, origins, store, token, progress);
                _lastView = ContentAcquireLauncher.Progress;
                _unitsHeld = result;
                if (_unitsGate != null)
                {
                    // 完了の処理（選択の根の宣言）の前に止める。
                    _unitsReached!.TrySetResult(true);
                    await _unitsGate.Task;
                }
                return result;
            },
            (sources, store, index, budget, protectedUnits, token) =>
            {
                _calls.Add("records");
                return _recordsOverride != null ? Task.FromResult(_recordsOverride())
                    : ContentUnitAcquisition.StoreUnitRecordsAsync(sources, store, index, budget, protectedUnits, token);
            },
            declareSelection: declare);

        private async Task<ContentAcquireOutcome> RunAsync(ContentAcquirePorts ports, string trigger = ContentAcquireTriggers.Manual)
        {
            var start = ContentAcquireLauncher.Start(ports, trigger);
            Assert.That(start.Kind, Is.EqualTo(ContentAcquireStartKind.Started), start.Reason);
            await ContentAcquireLauncher.Running;
            Assert.That(ContentAcquireLauncher.TryGetOutcome(start.OperationId, out var outcome), Is.True);
            return outcome;
        }

        private string[] InstalledUnits()
        {
            var directory = Path.Combine(_world.Cache, "installed", UnitRevisionWorld.Set);
            return Directory.Exists(directory)
                ? Directory.GetDirectories(directory).Select(Path.GetFileName).Where(ContentRevisionIndex.IsUnitIdentity)
                    .Select(x => x.Substring(x.LastIndexOf('.') + 1)).OrderBy(x => x, StringComparer.Ordinal).ToArray()
                : Array.Empty<string>();
        }

        private void AssertOnlyBootstrapPayloadsOpened()
        {
            var bootstrap = new[] { "common", "boot" }.Select(UnitRevisionWorld.Identity).ToArray();
            Assert.That(_origin.Opened, Is.Not.Empty);
            Assert.That(_origin.Opened.All(x => bootstrap.Any(b => x.StartsWith(b + "/", StringComparison.Ordinal))), Is.True, string.Join(",", _origin.Opened));
            Assert.That(InstalledUnits(), Is.EqualTo(new[] { "boot", "common" }));
        }

        // HANDOFF CONTENT_CACHE_LOCK の AC10（単位の revision の形）: 組の取得の保持は、完了の処理が選択の根の宣言の呼び出しが返った後に、
        // 宣言の状態（書けた・記録が読めない・例外）に依らず返す。宣言の前は別の store の Evict(0) が組の単位を消さない。
        [TestCase("Written", TestName = "AC10_UnitSetHeldUntilTheSelectionIsDeclared_Written")]
        [TestCase("RecordUnreadable", TestName = "AC10_UnitSetHeldUntilTheSelectionIsDeclared_RecordUnreadable")]
        [TestCase("Throws", TestName = "AC10_UnitSetHeldUntilTheSelectionIsDeclared_Throws")]
        public async Task AC10_UnitSetHeldUntilTheSelectionIsDeclared(string ends)
        {
            _world.WriteHead();
            _unitsGate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _unitsReached = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var declares = 0;
            var heldAtDeclare = new List<bool>();
            var start = ContentAcquireLauncher.Start(Ports(declare: _ =>
            {
                if (++declares == 1) return new ContentRetentionDeclaration("Skipped", Array.Empty<string>());
                heldAtDeclare.Add(_unitsHeld!.IsHolding);
                if (ends == "Throws") throw new IOException("fixture declaration failure");
                return new ContentRetentionDeclaration(ends, Array.Empty<string>());
            }), ContentAcquireTriggers.Manual);
            Assert.That(start.Kind, Is.EqualTo(ContentAcquireStartKind.Started), start.Reason);
            await _unitsReached.Task;
            var bootstrap = new[] { "common", "boot" }.Select(UnitRevisionWorld.Identity).ToArray();
            var during = EvictAll(new ContentCacheStore(_world.Cache));
            Assert.That(InstalledUnits(), Is.EqualTo(new[] { "boot", "common" }), "宣言の前は保持が組の単位を守る");
            Assert.That(during.Where(x => bootstrap.Contains(x.Key)).Select(x => x.Status), Is.All.EqualTo(ContentDeleteStatus.DeferredBusy));
            _unitsGate.TrySetResult(true);
            await ContentAcquireLauncher.Running;
            Assert.That(heldAtDeclare, Is.EqualTo(new[] { true }), "宣言の呼び出しの時はまだ保持している");
            Assert.That(_unitsHeld!.IsHolding, Is.False, "宣言の後に返す");
            EvictAll(new ContentCacheStore(_world.Cache));
            Assert.That(InstalledUnits(), Is.Empty, "返した後の entry は根で守られない（今の保証のまま）");
        }

        private static IReadOnlyList<ContentDeleteResult> EvictAll(ContentCacheStore store)
        {
            try { return store.Evict(0); }
            catch (ContentDeliveryException ex) when (ex.Code == ContentDeliveryFailureCode.BudgetUnsatisfied)
            {
                return (IReadOnlyList<ContentDeleteResult>)ex.Data["DeletionResults"]!;
            }
        }

        // (i)(viii)(ix)(x): pin なし、版 2 の head
        [Test]
        public async Task NoPin_UnitsHead_AcquiresTheBootstrapSetAndRecordsIt()
        {
            _world.WriteHead();
            var outcome = await RunAsync(Ports());

            Assert.That(outcome.state, Is.EqualTo("Acquired"), outcome.reason);
            Assert.That(outcome.form, Is.EqualTo("units"));
            Assert.That(outcome.revision, Is.EqualTo(UnitRevisionWorld.Revision));
            Assert.That(outcome.manifestSha256, Is.EqualTo(_world.IndexSha));
            Assert.That(_calls, Is.EqualTo(new[] { "acquire", "sources", "units", "records", "save" }));
            Assert.That(_unitRequest!.IndexSha256, Is.EqualTo(_world.IndexSha));
            Assert.That(_unitRequest.Units, Is.EqualTo(new[] { "boot" }));
            Assert.That(_origin.Queries.Count(x => x == "(head)"), Is.GreaterThanOrEqualTo(1));
            Assert.That(_opened, Does.Contain("s0:" + UnitRevisionWorld.Revision + "/revision.json"));
            AssertOnlyBootstrapPayloadsOpened();
            var saved = ContentBaseSelection.Read(_world.SelectionPath, _world.Cache, UnitRevisionWorld.Set, VerifyPlayLauncher.Target).Entry!;
            Assert.That((saved.form, saved.revision, saved.manifestSha256), Is.EqualTo(("units", UnitRevisionWorld.Revision, _world.IndexSha)));
            Assert.That(saved.SelectedUtc, Is.EqualTo(UnitRevisionWorld.At(200)));
            var expectedTotal = "payload-common".Length + "payload-boot".Length;
            Assert.That(_lastView!.totalBytes, Is.EqualTo(expectedTotal));
            Assert.That(_lastView.deliveredBytes, Is.EqualTo(expectedTotal));
            Assert.That(_lastView.unit, Is.EqualTo("boot"));
            Assert.That(outcome.playRevision, Is.EqualTo(UnitRevisionWorld.Revision), "launcher の Play の確かめは単位の候補を使う");
            Assert.That(ContentRevisionIndex.IsUnitIdentity(outcome.playRevision), Is.False);
        }

        // (ii): 単位の pin（cold）
        [Test]
        public async Task UnitPin_Cold_UsesOnlyThePinnedIndexWithoutTheHead()
        {
            _world.WriteHead();
            var outcome = await RunAsync(Ports(_world.WritePin(UnitRevisionWorld.Revision, _world.IndexSha)));
            Assert.That(outcome.state, Is.EqualTo("Acquired"), outcome.reason);
            Assert.That(_calls, Is.EqualTo(new[] { "sources", "units", "records", "save" }));
            Assert.That(_origin.Queries.Where(x => x == "(head)"), Is.Empty, "revision を指定しない照会 0");
            Assert.That(_opened, Does.Contain("s0:" + UnitRevisionWorld.Revision + "/revision.json"));
            Assert.That(_unitRequest!.IndexSha256, Is.EqualTo(_world.IndexSha));
            AssertOnlyBootstrapPayloadsOpened();
        }

        // (iii): 目的 build の pin
        [Test]
        public async Task WholePin_LooksForTheIndexThenAcquiresTheWholeBuild()
        {
            var digest = await PublishWholeAsync("r-whole");
            var outcome = await RunAsync(Ports(_world.WritePin("r-whole", digest)));
            Assert.That(outcome.state, Is.EqualTo("Acquired"), outcome.reason);
            Assert.That(outcome.form, Is.Empty);
            Assert.That(_calls, Is.EqualTo(new[] { "sources", "acquire", "save" }));
            Assert.That(_opened, Is.EqualTo(new[] { "s0:r-whole/revision.json" }));
            Assert.That(_acquireRequests.Single().Pin!.ManifestSha256, Is.EqualTo(digest));
        }

        private Task<string> PublishWholeAsync(string revision)
        {
            var directory = Path.Combine(_world.Origin, revision);
            Directory.CreateDirectory(Path.Combine(directory, "content"));
            var payload = Encoding.UTF8.GetBytes("whole");
            File.WriteAllBytes(Path.Combine(directory, "content", "payload.bin"), payload);
            var manifest = new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = UnitRevisionWorld.Set, revision = revision, target = VerifyPlayLauncher.Target,
                unityVersion = UnityEngine.Application.unityVersion, rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                files = new[] { new ContentTransportFile { path = "payload.bin", size = payload.Length, sha256 = UnitRevisionWorld.Sha(payload) } },
            };
            var bytes = Encoding.UTF8.GetBytes(UnityEngine.JsonUtility.ToJson(manifest));
            File.WriteAllBytes(Path.Combine(directory, "transport.json"), bytes);
            return Task.FromResult(UnitRevisionWorld.Sha(bytes));
        }

        // (iv)(v): 単位の段の失敗
        [TestCase("Incomplete", "AcquireUnitsIncomplete")]
        [TestCase("UnitFailed", "AcquireUnitFailed")]
        [TestCase("IndexUnavailable", "AcquireUnitIndexUnavailable")]
        [TestCase("IndexInvalid", "AcquireUnitIndexInvalid")]
        [TestCase("Canceled", "Cancelled")]
        [TestCase("NotFoundAfterUnitRevision", "AcquireUnitIndexUnavailable")]
        [TestCase("PinIndexInvalid", "AcquireUnitIndexInvalid")]
        [TestCase("PinIdentityMismatch", "AcquireUnitIndexInvalid")]
        public async Task UnitStepFailure_SavesNothingAndNeverCallsTheWholeAcquisition(string shape, string code)
        {
            File.WriteAllText(_world.SelectionPath, "{\"version\":1,\"entries\":[]}");
            var before = File.ReadAllBytes(_world.SelectionPath);
            var pinPath = "";
            _world.WriteHead();
            switch (shape)
            {
                case "NotFoundAfterUnitRevision": File.Delete(_world.IndexPath); break;
                case "PinIndexInvalid":
                {
                    var broken = Encoding.UTF8.GetBytes("{\"version\":1,\"broken\":");
                    File.WriteAllBytes(_world.IndexPath, broken);
                    pinPath = _world.WritePin(UnitRevisionWorld.Revision, UnitRevisionWorld.Sha(broken));
                    break;
                }
                case "PinIdentityMismatch":
                {
                    var other = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(_world.IndexBytes).Replace(VerifyPlayLauncher.Target, "Android-Player"));
                    File.WriteAllBytes(_world.IndexPath, other);
                    pinPath = _world.WritePin(UnitRevisionWorld.Revision, UnitRevisionWorld.Sha(other));
                    break;
                }
                default:
                    var state = (ContentUnitAcquisitionState)Enum.Parse(typeof(ContentUnitAcquisitionState), shape);
                    _unitsOverride = () => new ContentUnitAcquisitionResult(state, "fixture " + shape, null, Array.Empty<string>(),
                        Array.Empty<ContentUnitAcquisitionUnitResult>(), null);
                    break;
            }
            var nextAction = PlayRefusal.NextActionFor(Enum.Parse<PlayRefusalCode>(code));
            LogAssert.Expect(LogType.Log, new Regex(@"^\[ContentAcquire\].*end state=.* reason=.+ next="
                + Regex.Escape(PlayEntryRecord.ConsoleToken(nextAction, true))));
            var outcome = await RunAsync(Ports(pinPath));
            Assert.That(outcome.state, Is.Not.EqualTo("Acquired"), shape);
            Assert.That(outcome.refusalCode, Is.EqualTo(code));
            Assert.That(outcome.nextAction, Is.EqualTo(nextAction));
            var rows = PlayStateRows.Build(PlayStateReader.Read()).ToDictionary(row => row.Key);
            Assert.That(rows["Operations.AcquisitionResult"].Text, Does.Contain(outcome.reason));
            Assert.That(rows["Operations.AcquisitionCode"].Text, Is.EqualTo(code));
            Assert.That(rows["Operations.AcquisitionNextAction"].Text, Is.EqualTo(nextAction));
            Assert.That(_calls, Has.None.EqualTo("save"), shape + ": 保存の呼び出し 0");
            Assert.That(File.ReadAllBytes(_world.SelectionPath), Is.EqualTo(before), shape + ": 既存の記録の bytes が変わらない");
            Assert.That(_calls.Count(x => x == "acquire"), Is.EqualTo(pinPath.Length == 0 ? 1 : 0), shape + ": 単位の段に入った後に全体の取得を呼ばない");
            Assert.That(ContentRevisionIndex.IsUnitIdentity(outcome.playRevision), Is.False, shape);
        }

        // ─── 単位の記録の写し（上書きの計画が読む。組の取得の後に 1 回） ───

        private ContentRevisionIndex Index() => ContentRevisionIndex.Read(_world.IndexBytes, _world.IndexSha);

        private string[] UnitsWithoutRecord() => ContentUnitAcquisition.ReadUnitRecords(new ContentCacheStore(_world.Cache), Index())
            .Where(x => x.Value == null).Select(x => x.Key).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        [Test]
        public async Task Acquired_SavesTheRecordOfEveryUnit_AfterTheSet_WithoutOpeningOtherUnitContent()
        {
            _world.WriteHead();
            var outcome = await RunAsync(Ports());
            Assert.That(outcome.state, Is.EqualTo("Acquired"), outcome.reason);
            Assert.That(_calls.IndexOf("records"), Is.GreaterThan(_calls.IndexOf("units")), "組の取得の後");
            Assert.That(UnitsWithoutRecord(), Is.Empty, "索引の全ての単位の記録が読める");
            Assert.That(outcome.attempts.Single(x => x.stage == ContentAcquireLauncher.UnitRecordsStage).outcome, Is.EqualTo("Stored"));
            Assert.That(outcome.warnings.Where(x => x.Contains("unit records")), Is.Empty);
            AssertOnlyBootstrapPayloadsOpened();
        }

        [TestCase(ContentUnitRecordsState.Failed)]
        [TestCase(ContentUnitRecordsState.Incomplete)]
        [TestCase(ContentUnitRecordsState.Canceled)]
        public async Task RecordsNotSaved_LeaveTheAcquisitionState_AndAreAWarningAndAnAttempt(object stateValue)
        {
            var state = (ContentUnitRecordsState)stateValue;
            _world.WriteHead();
            _recordsOverride = () => new ContentUnitRecordsResult(state, "fixture " + state, null, Array.Empty<ContentUnitRecordResult>());
            var outcome = await RunAsync(Ports());
            Assert.That(outcome.state, Is.EqualTo("Acquired"), "写しの失敗と取消は取得の状態を変えない");
            Assert.That(_calls, Does.Contain("save"));
            Assert.That(outcome.warnings.Any(x => x.Contains("unit records") && x.Contains(state.ToString())), Is.True, string.Join(" | ", outcome.warnings));
            var attempt = outcome.attempts.Single(x => x.stage == ContentAcquireLauncher.UnitRecordsStage);
            Assert.That((attempt.outcome, attempt.reason), Is.EqualTo((state.ToString(), "fixture " + state)));
        }

        [Test]
        public async Task SetNotAcquired_SavesNoRecord()
        {
            _world.WriteHead();
            _unitsOverride = () => new ContentUnitAcquisitionResult(ContentUnitAcquisitionState.UnitFailed, "fixture", null, Array.Empty<string>(),
                Array.Empty<ContentUnitAcquisitionUnitResult>(), null);
            var outcome = await RunAsync(Ports());
            Assert.That(outcome.state, Is.Not.EqualTo("Acquired"));
            Assert.That(_calls, Has.None.EqualTo("records"));
            Assert.That(outcome.attempts.Where(x => x.stage == ContentAcquireLauncher.UnitRecordsStage), Is.Empty);
        }

        [Test]
        public async Task AcquiringAgainAfterMissingRecords_SavesThem()
        {
            // 写しの欠けた cache（上書きの計画は記録の無い単位で止まる）から、取得の操作のやり直しで回復する。
            _world.WriteHead();
            _recordsOverride = () => new ContentUnitRecordsResult(ContentUnitRecordsState.Failed, "fixture", null, Array.Empty<ContentUnitRecordResult>());
            await RunAsync(Ports());
            Assert.That(UnitsWithoutRecord(), Is.Not.Empty, "bootstrap の組の外の単位は記録が無い");

            _recordsOverride = null;
            var again = await RunAsync(Ports());
            Assert.That(again.state, Is.EqualTo("Acquired"), again.reason);
            Assert.That(UnitsWithoutRecord(), Is.Empty);
        }

        // (vi): 3 つのきっかけが同じ段を通る
        [Test]
        public async Task EveryTrigger_GoesThroughTheSamePortSequence()
        {
            var sequences = new List<string>();
            foreach (var trigger in new[] { ContentAcquireTriggers.Manual, ContentAcquireTriggers.PlayEntry, ContentAcquireTriggers.Request })
            {
                TearDown();
                SetUp();
                _world.WriteHead();
                var outcome = await RunAsync(Ports(), trigger);
                Assert.That(outcome.state, Is.EqualTo("Acquired"), trigger + ": " + outcome.reason);
                sequences.Add(string.Join(",", _calls));
            }
            Assert.That(sequences.Distinct().Count(), Is.EqualTo(1), string.Join(" | ", sequences));
            Assert.That(sequences[0], Is.EqualTo("acquire,sources,units,records,save"));
        }

        // (vii): 2 番目の source でだけ digest が合う
        [Test]
        public async Task SecondSourceMatches_TheUnitAcquisitionReadsTheIndexFromIt()
        {
            _world.WriteHead();
            var empty = Path.Combine(_world.Root, "empty");
            Directory.CreateDirectory(Path.Combine(empty, UnitRevisionWorld.Revision));
            File.WriteAllText(Path.Combine(empty, UnitRevisionWorld.Revision, "revision.json"), "{\"other\":true}");
            _sourcesOverride = settings => new[] { Logged("s0", empty), Logged("s1", settings.OriginRoot) };
            var outcome = await RunAsync(Ports());
            Assert.That(outcome.state, Is.EqualTo("Acquired"), outcome.reason);
            Assert.That(_unitSource, Is.SameAs(_sources![1]));
            var index = UnitRevisionWorld.Revision + "/revision.json";
            Assert.That(_opened.Take(2), Is.EqualTo(new[] { "s0:" + index, "s1:" + index }));
        }

        private sealed class LoggedSource : IContentArtifactSource
        {
            private readonly List<string> _log;
            private readonly string _name;
            private readonly IContentArtifactSource _inner;
            internal LoggedSource(List<string> log, string name, IContentArtifactSource inner) { _log = log; _name = name; _inner = inner; }

            public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                lock (_log) _log.Add(_name + ":" + relativePath);
                return _inner.OpenReadAsync(relativePath, cancellationToken);
            }

            public void Dispose() => _inner.Dispose();
        }

        /// <summary>照会した revision（head は <c>(head)</c>）と、payload の open（<c>&lt;entry の revision&gt;/&lt;path&gt;</c>）を記録する。</summary>
        private sealed class LoggedOrigin : IContentOrigin
        {
            private readonly IContentOrigin _inner;
            internal LoggedOrigin(IContentOrigin inner) => _inner = inner;
            public string Id => _inner.Id;
            internal List<string> Queries { get; } = new();
            internal List<string> Opened { get; } = new();

            public Task<ContentOriginAnswer> FindAsync(ContentOriginQuery query, CancellationToken cancellationToken)
            {
                lock (Queries) Queries.Add(query.Revision ?? "(head)");
                return _inner.FindAsync(query, cancellationToken);
            }

            public IContentArtifactSource OpenArtifacts(ContentOriginEntry entry)
            {
                var revision = entry.Revision;
                return new Prefixed(this, revision, _inner.OpenArtifacts(entry));
            }

            private sealed class Prefixed : IContentArtifactSource
            {
                private readonly LoggedOrigin _owner;
                private readonly string _prefix;
                private readonly IContentArtifactSource _inner;
                internal Prefixed(LoggedOrigin owner, string prefix, IContentArtifactSource inner) { _owner = owner; _prefix = prefix; _inner = inner; }

                public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
                {
                    lock (_owner.Opened) _owner.Opened.Add(_prefix + "/" + relativePath);
                    return _inner.OpenReadAsync(relativePath, cancellationToken);
                }

                public void Dispose() => _inner.Dispose();
            }
        }
    }
}
