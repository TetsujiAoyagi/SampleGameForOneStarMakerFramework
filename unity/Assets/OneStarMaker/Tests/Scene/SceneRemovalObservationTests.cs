#nullable enable

using System;
using System.Collections;
using System.Linq;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 個体を閉じた時点ごとの、SceneLoad・SceneUnload の行。読み手（区間の集計、取得の合図）は、行の数と stage の名前に依る。
    /// </summary>
    [TestFixture]
    public sealed class SceneRemovalObservationTests : SceneOperationTestBase
    {
        private readonly FakeTelemetrySink _sink = new();
        private TelemetryLevel _level;

        private IScenes Scenes => Director;

        [SetUp]
        public void StartCapture()
        {
            _level = AppTelemetry.Level;
            AppTelemetry.Level = TelemetryLevel.Verbose;
            AppTelemetry.AddSink(_sink);
        }

        [TearDown]
        public void EndCapture()
        {
            AppTelemetry.RemoveSink(_sink);
            AppTelemetry.Level = _level;
            _sink.ClearRecords();
        }

        [UnityTest]
        public IEnumerator RemovedWhilePreLoading_WritesOnlyTheRequestedRow() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand));
            var hold = new UniTaskCompletionSource();
            Factory.OnCreated = scene => scene.PreLoadAction = _ => hold.Task;
            var add = Scenes.Add("A");
            await WaitAsync("A preloads", () => StateIs("A", SceneState.PreLoading));
            var removal = Scenes.Remove("A");
            var again = Scenes.Remove("A");
            hold.TrySetResult();
            await Within(removal);
            await Within(again);
            await NotReadyAsync(add);
            Assert.That(Stages(TelemetryStartType.SceneUnload, "A"), Is.EqualTo("CancelRequested,AlreadyUnloading"));
            Assert.That(Stages(TelemetryStartType.SceneLoad, "A"), Is.EqualTo("Canceled"));
        });

        [UnityTest]
        public IEnumerator RemovedWhileLoading_WritesOneSpan() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("A", null, LoadType.OnDemand));
            var load = Director.SceneLoadGates["A"] = new UniTaskCompletionSource();
            var add = Scenes.Add("A");
            await WaitAsync("A loads", () => StateIs("A", SceneState.Loading));
            var removal = Scenes.Remove("A");
            var again = Scenes.Remove("A");
            load.TrySetResult();
            await Within(removal);
            await Within(again);
            await NotReadyAsync(add);
            Assert.That(Stages(TelemetryStartType.SceneUnload, "A"), Is.EqualTo("AlreadyUnloading,Completed"));
            Assert.That(Stages(TelemetryStartType.SceneLoad, "A"), Is.EqualTo("Canceled"));
        });

        /// <summary>必須の子の Remove は、親の Ready まで効かない。遅らせた事の行と、効いた時の span が 1 本ずつ出る。</summary>
        [UnityTest]
        public IEnumerator RequiredChildRemovedBeforeParentReady_WritesDeferredThenOneSpan() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("N", "P", LoadType.NecessaryAlways));
            var hold = new UniTaskCompletionSource();
            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity == "N")
                {
                    scene.PreLoadAction = _ => hold.Task;
                }
            };
            var add = Scenes.Add("P");
            await WaitAsync("N preloads", () => StateIs("N", SceneState.PreLoading));
            var removal = Scenes.Remove("N");
            var again = Scenes.Remove("N");
            Assert.That(Stages(TelemetryStartType.SceneUnload, "N"), Is.EqualTo("Deferred,AlreadyDeferred"));
            hold.TrySetResult();
            await Within(add);
            await Within(removal);
            await Within(again);
            Assert.That(Stages(TelemetryStartType.SceneUnload, "N"), Is.EqualTo("Deferred,AlreadyDeferred,Completed"));
            Assert.That(Stages(TelemetryStartType.SceneLoad, "P"), Is.EqualTo("Completed"));
            Assert.That(Stages(TelemetryStartType.SceneUnload, "P"), Is.Empty);
        });

        /// <summary>観測の値の名前は、外の集計が文字列で読む。減らさず、変えない。</summary>
        [Test]
        public void OutcomeNames_KeepWhatReadersMatch()
        {
            Assert.That(Enum.GetNames(typeof(SceneLoadOutcome)), Is.SupersetOf(new[] { "Completed", "Canceled", "Failed" }));
            Assert.That(Enum.GetNames(typeof(SceneUnloadOutcome)), Is.SupersetOf(new[]
            {
                "Completed", "AlreadyUnloading", "AlreadyDeferred", "CancelRequested", "Deferred", "Failed",
            }));
        }

        private string Stages(TelemetryStartType name, string identity)
            => string.Join(",", _sink.Records.Where(row => row.Name == name && row.Payload.TargetIdentity == identity)
                .Select(row => row.Payload.Stage));
    }
}
