#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using OneStarMaker.Runtime.Telemetry;
using OneStarMaker.Runtime.UpdateSystem.Hosting;
using OneStarMaker.Runtime.AssetManagement.Internal;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// Scene の観測専用の処理が、組立の builder と名指しの例外の外に現れない事を IL の位置と回数で固定する。
    /// 表は手で書く。増えても減っても失敗するので、変える時は置き場所の理由を確かめてから直す。
    /// </summary>
    [TestFixture]
    public sealed class SceneTelemetryAssemblyBoundaryTests
    {
        private const string Snapshot = "RuntimeTelemetryMemorySnapshot&";
        private const string Factory = "RuntimeTelemetryMetadataFactory.";
        private const string Classify = "call | " + Factory + "ClassifyMemoryDelta(" + Snapshot + "," + Snapshot + ",TelemetryThresholds)";
        private const string ManagedDelta = "call | " + Factory + "GetManagedDeltaMb(" + Snapshot + "," + Snapshot + ")";
        private const string NativeDelta = "call | " + Factory + "GetNativeDeltaMb(" + Snapshot + "," + Snapshot + ")";
        private const string CreateTelemetry = "call | " + Factory + "CreateTimingMemoryTelemetry(" + Snapshot + "," + Snapshot + ",String,String)";
        private const string CaptureReference = "ldftn | " + Factory + "CaptureMemorySnapshot()";
        private const string Thresholds = "call | AppTelemetry.get_Thresholds()";
        private const string Notify = "call | AppTelemetry.NotifyBottleneck(String)";
        private const string GenerateId = "call | AppTelemetry.GenerateId()";
        private const string WithSequence = "call | TelemetryPayload.WithInstanceSequence(Int64)";
        private const string NewMetadata =
            "call | Metadata..ctor(Single,Single,Int64,Int64,Int32,Int32,Int32,Int32,Int32,Int32,Int32,Int32)";
        private const string NewRecord =
            "call | TelemetryRecord..ctor(Int64,Int64,Int64,TelemetryStartType,Int64,Int64,Double,Boolean,Nullable`1<TelemetryTagType>," +
            "TelemetryLevel,Metadata,String,Int64,Nullable`1<Int32>,Nullable`1<Int32>,Nullable`1<TelemetryKind>,TelemetryPayload)";
        private const string UtcNow = "call | DateTime.get_UtcNow()";
        private const string StartNew = "call | Stopwatch.StartNew()";
        private const string Elapsed = "call | Stopwatch.get_Elapsed()";
        private const string TotalMilliseconds = "call | TimeSpan.get_TotalMilliseconds()";
        private const string LoadProbeFieldsCtor = "call | LoadProbeFields..ctor(Nullable`1<Int64>,Nullable`1<Int64>,Nullable`1<Int64>,Nullable`1<Int64>,Nullable`1<Int32>,Nullable`1<Int32>,Nullable`1<Int64>)";
        private const string LoadProbePayload = "call | TelemetryPayload.ForLoadProbe(String,String,LoadProbeFields&,Int64,Nullable`1<Int64>,Int64)";
        private const string LoadProbeWrite = "call | LoadProbeTelemetry.Write(TelemetryStartType,String,String,Boolean,LoadProbeTelemetry+Point&,LoadProbeTelemetry+Point&,LoadProbeFields&,Nullable`1<Int64>,Int64)";
        private const string SessionId = "call | UnitySessionCorrelationContext.get_SessionId()";
        private const string NextProducerSequence = "call | UnitySessionCorrelationContext.NextProducerSequence()";
        private const string WriteRecord = "call | AppTelemetry.WriteRecord(TelemetryRecord&)";
        private const string IsEnabled = "call | AppTelemetry.get_IsEnabled()";
        private const string LoadProbeClock = "call | SceneTelemetry+Builders.get_LoadProbeCapture()";

        private static readonly (string Method, string Use, int Count)[] Allowed =
        {
            ("SceneTelemetry+Builders..ctor/0", "ldftn | LoadProbeTelemetry.Capture()", 1),
            ("SceneTelemetry+Builders..ctor/0", "ldftn | LoadProbeTelemetry.ObservationMicroseconds()", 1),
            // 初期化: 観測の ID の採番と、memory の取得の既定の参照（呼び出しではない）。
            ("SceneDirector..ctor/9", GenerateId, 1),
            ("SceneDirector..ctor/9", CaptureReference, 1),
            ("SceneTransitions..ctor/3", CaptureReference, 1),

            // 要求の計時の開始。後から取れない値なので、ここだけは builder の外に残る。終わりの値は builder が取る。
            ("SceneDirector+<AddSceneRequest>d__.MoveNext/0", UtcNow, 1),
            ("SceneDirector+<AddSceneRequest>d__.MoveNext/0", StartNew, 1),
            ("SceneDirector+<UnloadSceneCore>d__.MoveNext/0", UtcNow, 1),
            ("SceneDirector+<UnloadSceneCore>d__.MoveNext/0", StartNew, 1),

            // 新たに走査する primitive が既存の Scene 観測で使われる位置と回数。
            ("SceneDirector+<AddSceneRequest>d__.MoveNext/0", IsEnabled, 2),
            ("SceneDirector+<UnloadSceneCore>d__.MoveNext/0", IsEnabled, 1),
            ("SceneDirector.<UnloadSceneCore>g__WriteOutcome/4", IsEnabled, 1),
            ("SceneDirector.WriteRemoveOutcome/3", IsEnabled, 1),
            ("SceneTelemetry.BuildRecord/6", SessionId, 1),
            ("SceneTelemetry.BuildRecord/6", NextProducerSequence, 1),
            ("SceneTelemetry.CanBuildSpan/3", IsEnabled, 1),
            ("SceneTelemetry.Write/7", IsEnabled, 1),
            ("SceneTelemetry.Write/7", WriteRecord, 1),
            ("SceneTransitions.FinishSpan/5", IsEnabled, 1),

            // 時計の換算。
            ("SceneTelemetry.ObservationMicroseconds/0", "call | LoadProbeTelemetry.ObservationMicroseconds()", 1),
            ("LoadProbeTelemetry.ObservationMicroseconds/0", "call | Stopwatch.GetTimestamp()", 1),
            ("LoadProbeTelemetry.Capture/0", "call | LoadProbeTelemetry.ObservationMicroseconds()", 1),
            ("LoadProbeTelemetry.Capture/0", SessionId, 1),
            ("LoadProbeTelemetry.Capture/0", UtcNow, 1),
            ("LoadProbeTelemetry.Capture/0", "call | LoadProbeTelemetry.CaptureFrame()", 1),
            ("LoadProbeTelemetry.CaptureFrame/0", "call | UnityPlayerLoopFrameObservation.TryGetCurrentFrame()", 1),
            ("LoadProbeTelemetry.Write/9", IsEnabled, 1),
            ("LoadProbeTelemetry.Write/9", SessionId, 1),
            ("LoadProbeTelemetry.Write/9", NextProducerSequence, 1),
            ("LoadProbeTelemetry.Write/9", LoadProbeFieldsCtor, 1),
            ("LoadProbeTelemetry.Write/9", LoadProbePayload, 1),
            ("LoadProbeTelemetry.Write/9", GenerateId, 2),
            ("LoadProbeTelemetry.Write/9", NewMetadata, 1),
            ("LoadProbeTelemetry.Write/9", NewRecord, 1),
            ("LoadProbeTelemetry.Write/9", WriteRecord, 1),
            ("SceneRequest..ctor/4", "call | SceneTelemetry.BuildRequestStart()", 1),
            ("SceneTelemetry.BuildRequestStart/0", "call | SceneTelemetry.ObservationMicroseconds()", 1),
            ("SceneTelemetry.BuildRequestStart/0", UtcNow, 1),
            ("SceneTelemetry.BuildRequestStart/0", "call | UnityPlayerLoopFrameObservation.TryGetCurrentFrame()", 1),
            ("SceneTelemetry.OnLoadStarted/0", IsEnabled, 1),
            ("SceneTelemetry.OnLoadStarted/0", LoadProbeClock, 1),
            ("SceneTelemetry.OnLoadClosing/1", IsEnabled, 1),
            ("SceneTelemetry.OnLoadClosing/1", "call | SceneTelemetry+Builders.get_LoadProbeClosingClock()", 1),
            ("SceneTelemetry.CompleteLoadPeriod/1", IsEnabled, 1),
            ("SceneTelemetry.CompleteLoadPeriod/1", LoadProbeClock, 1),
            ("ContentSceneLoadProbe..ctor/1", "ldftn | LoadProbeTelemetry.ObservationMicroseconds()", 1),
            ("ContentSceneLoadProbe.TryObserveTime/1", IsEnabled, 1),
            ("ContentSceneLoadProbe.CaptureEndTime/0", IsEnabled, 1),
            ("ContentSceneLoadProbe.CaptureEndTime/0", SessionId, 1),
            ("ContentSceneLoadProbe.CaptureEndTime/0", UtcNow, 1),
            ("ContentSceneLoadProbe.Complete/4", IsEnabled, 1),
            ("ContentSceneLoadProbe.Complete/4", "call | LoadProbeTelemetry.CaptureFrame()", 1),
            ("ContentSceneLoadProbe.Complete/4", LoadProbeFieldsCtor, 1),
            ("ContentSceneLoadProbe.Complete/4", LoadProbeWrite, 1),
            ("ActivationGateProbe.Complete/2", LoadProbeFieldsCtor, 1),
            ("ActivationGateProbe.Complete/2", LoadProbeWrite, 1),
            ("SceneLoadPeriodProbe.Complete/2", LoadProbeFieldsCtor, 1),
            ("SceneLoadPeriodProbe.Complete/2", LoadProbeWrite, 1),
            ("SceneDirector+ScenePair..ctor/3", "call | SceneLifecycleManager.set_PhaseObserver(IScenePhaseObserver)", 1),
            ("SceneDirector.RunCleanupSync/3", "call | SceneLifecycleManager.CloseCurrentPhase()", 1),
            ("SceneRequest.Publish/0", "call | SceneTelemetry.WriteRequest(String,SceneInstance,SceneAddOutcome,SceneTelemetry+RequestStart)", 1),
            ("SceneTelemetry.BuildRequest/5", "call | SceneTelemetry.ObservationMicroseconds()", 1),
            ("SceneTelemetry.BuildRequest/5", UtcNow, 1),
            ("SceneTelemetry.BuildRequest/5", "call | UnityPlayerLoopFrameObservation.TryGetCurrentFrame()", 1),
            ("SceneTelemetry.BuildRequest/5", "call | TelemetryPayload.ForSceneRequest(String,String,Int64,Nullable`1<Int64>,Int64)", 1),

            ("SceneTelemetry.BuildPhase/6", "call | SceneTelemetry.ObservationMicroseconds()", 1),
            ("SceneTelemetry.BuildPhase/6", UtcNow, 1),
            ("SceneTelemetry.BuildPhase/6", StageOf(nameof(SceneState)), 1),
            ("SceneTelemetry.BuildPhase/6", "call | TelemetryPayload.ForStableBoundary(String,Int64,Int64,Int64)", 1),

            ("SceneTelemetry.BuildLoadRequest/3", UtcNow, 1),
            ("SceneTelemetry.BuildLoadRequest/3", Elapsed, 1),
            ("SceneTelemetry.BuildLoadRequest/3", TotalMilliseconds, 1),
            ("SceneTelemetry.BuildLoadRequest/3", StageOf(nameof(SceneLoadOutcome)), 1),

            ("SceneTelemetry.BuildUnloadRequest/3", UtcNow, 1),
            ("SceneTelemetry.BuildUnloadRequest/3", Elapsed, 1),
            ("SceneTelemetry.BuildUnloadRequest/3", TotalMilliseconds, 1),
            ("SceneTelemetry.BuildUnloadRequest/3", StageOf(nameof(SceneUnloadOutcome)), 1),

            ("SceneTelemetry.BuildRecord/6", GenerateId, 2),
            ("SceneTelemetry.BuildRecord/6", NewMetadata, 1),
            ("SceneTelemetry.BuildRecord/6", NewRecord, 1),
            ("SceneTelemetry.BuildRecord/6", "call | TelemetryPayload.ForLifecycle(String,String)", 1),
            ("SceneTelemetry.BuildRecord/6", WithSequence, 1),

            ("SceneTelemetry.BuildLoadSpan/5", Classify, 1),
            ("SceneTelemetry.BuildLoadSpan/5", Thresholds, 1),
            ("SceneTelemetry.BuildLoadSpan/5", Notify, 1),
            ("SceneTelemetry.BuildLoadSpan/5", "call | ZString.Format<Double,Double,String>(String,Double,Double,String)", 1),
            ("SceneTelemetry.BuildLoadSpan/5", ManagedDelta, 1),
            ("SceneTelemetry.BuildLoadSpan/5", NativeDelta, 1),
            ("SceneTelemetry.BuildLoadSpan/5", CreateTelemetry, 1),
            ("SceneTelemetry.BuildLoadSpan/5", StageOf(nameof(SceneLoadOutcome)), 1),
            ("SceneTelemetry.BuildLoadSpan/5", WithSequence, 1),

            ("SceneTelemetry.BuildUnloadSpan/6", Classify, 1),
            ("SceneTelemetry.BuildUnloadSpan/6", Thresholds, 1),
            ("SceneTelemetry.BuildUnloadSpan/6", Notify, 1),
            ("SceneTelemetry.BuildUnloadSpan/6", "call | ZString.Format<Double,Double,String>(String,Double,Double,String)", 1),
            ("SceneTelemetry.BuildUnloadSpan/6", ManagedDelta, 1),
            ("SceneTelemetry.BuildUnloadSpan/6", NativeDelta, 1),
            ("SceneTelemetry.BuildUnloadSpan/6", CreateTelemetry, 1),
            ("SceneTelemetry.BuildUnloadSpan/6", StageOf(nameof(SceneUnloadOutcome)), 1),
            ("SceneTelemetry.BuildUnloadSpan/6", WithSequence, 1),

            ("SceneTransitions.BuildSpan/4", Classify, 1),
            ("SceneTransitions.BuildSpan/4", Thresholds, 1),
            ("SceneTransitions.BuildSpan/4", Notify, 1),
            ("SceneTransitions.BuildSpan/4", "call | ZString.Format<Double,Double,String,String>(String,Double,Double,String,String)", 1),
            ("SceneTransitions.BuildSpan/4", ManagedDelta, 1),
            ("SceneTransitions.BuildSpan/4", NativeDelta, 1),
            ("SceneTransitions.BuildSpan/4", CreateTelemetry, 1),
        };

        [Test]
        public void AssemblyIsInsideGuardedBuilders()
        {
            var errors = new List<string>();
            var found = SceneTelemetryAssemblyScanner.Scan(
                new[] { typeof(SceneDirector), typeof(SceneBase), typeof(SceneRequest), typeof(SceneTelemetry), typeof(SceneTransitions),
                    typeof(LoadProbeTelemetry), typeof(ContentSceneLoadProbe), typeof(ActivationGateProbe), typeof(SceneLoadPeriodProbe) }, errors);
            foreach (var pair in found)
            {
                TestContext.WriteLine(pair.Value + " x " + pair.Key);
            }

            var expected = Allowed.ToDictionary(row => row.Method + " | " + row.Use, row => row.Count, StringComparer.Ordinal);
            foreach (var key in expected.Keys.Union(found.Keys).OrderBy(key => key, StringComparer.Ordinal))
            {
                expected.TryGetValue(key, out var want);
                found.TryGetValue(key, out var actual);
                if (want != actual)
                {
                    errors.Add(key + ": expected " + want + ", found " + actual);
                }
            }

            Assert.That(errors, Is.Empty, string.Join("\n", errors));
            CheckScannerRejects();
            CheckFinishSpanReleasesBeforeRecord();
        }

        /// <summary>
        /// 検査器が、許可の無い位置の primitive と、型の分からない ToString（box した stage を含む）を見逃さず、
        /// stage でない enum の文字列化を primitive に数えない事の対照。
        /// </summary>
        private static void CheckScannerRejects()
        {
            var errors = new List<string>();
            var found = SceneTelemetryAssemblyScanner.Scan(new[] { typeof(Probe) }, errors);

            Assert.That(found.Keys, Is.EquivalentTo(new[]
            {
                "SceneTelemetryAssemblyBoundaryTests+Probe.Clock/0 | " + UtcNow,
                "SceneTelemetryAssemblyBoundaryTests+Probe.Stage/1 | " + StageOf(nameof(SceneState)),
            }));
            Assert.That(errors, Has.Count.EqualTo(2), string.Join("\n", errors));
            Assert.That(errors, Has.Some.Contains("Probe.Unknown/1: unrecognized ToString"));
            Assert.That(errors, Has.Some.Contains("Probe.BoxedStage/1: unrecognized ToString"));
        }

        /// <summary>Foundation の FinishSpan が、record を作るかの判定より先に current を解放する事だけを見る。</summary>
        private static void CheckFinishSpanReleasesBeforeRecord()
        {
            var finish = typeof(AppTelemetry).GetMethods(BindingFlags.Public | BindingFlags.Static).Single(m => m.Name == nameof(AppTelemetry.FinishSpan));
            var calls = SceneContractScanner.ReadInstructions(finish).Select(i => (i.Member as MethodBase)?.Name).Where(name => name != null).ToList();
            var release = calls.IndexOf("ClearIfCurrent");
            var level = calls.IndexOf("get_Level");
            var record = calls.IndexOf("CreateCorrelatedRecord");

            Assert.That(release, Is.GreaterThanOrEqualTo(0));
            Assert.That(level, Is.GreaterThan(release), "the level decides the record after the release");
            Assert.That(record, Is.GreaterThan(level), "the record is created after the decision");
        }

        private static string StageOf(string enumName) => "call | constrained " + enumName + " Object.ToString()";

        /// <summary>検査器の確認用（実行はしない）。</summary>
        private static class Probe
        {
            public static long Clock() => DateTime.UtcNow.Ticks;

            public static string Stage(SceneState state) => state.ToString();

            public static string NotStage(SceneTransitionRejectReason reason) => reason.ToString();

            public static string? Unknown(object value) => value.ToString();

            public static string? BoxedStage(SceneState state) => ((object)state).ToString();
        }
    }
}
