#nullable enable

using System.Collections;
using System.Collections.Generic;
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
    /// 通知と telemetry における個体の識別（AC13・§4.14）。通知は個体の参照を運び、連番は次の世代で増える。
    /// 既存の span の名前と stage の文字列は変えず、payload に個体の連番を足す。
    /// </summary>
    [TestFixture]
    public sealed class SceneEventIdentityTests : SceneOperationTestBase
    {
        private IScenes Scenes => Director;

        /// <summary>AC13: 同じ個体の通知は同じ参照、次の世代で連番が増える。span の名前と stage は変わらず、payload に連番が載る。</summary>
        [UnityTest]
        public IEnumerator Events_CarryInstance_SequenceMonotonic()
            => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("Solo", null, LoadType.OnDemand));
            var events = new List<SceneEvent>();
            OnEvent = sceneEvent =>
            {
                if (sceneEvent.SceneIdentify == "Solo")
                {
                    events.Add(sceneEvent);
                }
            };

            var sink = new FakeTelemetrySink();
            var level = AppTelemetry.Level;
            try
            {
                AppTelemetry.Level = TelemetryLevel.Verbose;
                AppTelemetry.AddSink(sink);

                var first = await Within(Scenes.Add("Solo"));
                await Within(Scenes.Remove(first));
                var firstEvents = events.ToArray();
                // 記録は世代ごとに区切る（第 2 世代の記録が空でも、第 1 世代の連番だけでも通る観測にしない）。
                var firstRecordCount = sink.Records.Count;
                events.Clear();
                var second = await Within(Scenes.Add("Solo"));
                await Within(Scenes.Remove(second));
                var secondEvents = events.ToArray();
                var secondRecords = sink.Records.Skip(firstRecordCount).ToArray();
                var firstRecords = sink.Records.Take(firstRecordCount).ToArray();

                foreach (var (label, generation, generationEvents) in new[] { ("first", first, firstEvents), ("second", second, secondEvents) })
                {
                    Assert.That(generationEvents, Is.Not.Empty, "AC13: the " + label + " generation has notifications");
                    Assert.That(generationEvents.All(e => ReferenceEquals(e.Instance, generation)), Is.True,
                        "AC13: every notification of the " + label + " generation carries it");
                    var types = generationEvents.Select(e => e.Type).ToArray();
                    Assert.That(types, Has.Member(SceneEventType.Added), label);
                    Assert.That(types, Has.Member(SceneEventType.Ready), label);
                    Assert.That(types, Has.Member(SceneEventType.Removed), label);
                }

                Assert.That(second.Sequence, Is.GreaterThan(first.Sequence), "AC13: the sequence increases for the next generation");
                foreach (var (label, generation, records) in new[] { ("first", first, firstRecords), ("second", second, secondRecords) })
                {
                    var generationPhases = records.Where(r => r.Name == TelemetryStartType.ScenePhase && r.Payload.TargetIdentity == "Solo").ToArray();
                    Assert.That(generationPhases, Is.Not.Empty, "§4.14: the " + label + " generation has phase records");
                    Assert.That(generationPhases.All(r => r.Payload.InstanceSequence == generation.Sequence), Is.True,
                        "§4.14: the " + label + " generation's phases carry its own sequence");
                }

                // SS-2: 撤去の span は Remove の待ち手の決着（部分木の結果の確定）の後に閉じる。2 つの span が閉じるまで待つ（上限つき）。
                await WaitAsync(
                    "unload spans closed",
                    () => sink.Records.Count(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.TargetIdentity == "Solo") >= 2);
                var loads = sink.Records.Where(r => r.Name == TelemetryStartType.SceneLoad && r.Payload.TargetIdentity == "Solo").ToArray();
                var unloads = sink.Records.Where(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.TargetIdentity == "Solo").ToArray();
                Assert.That(loads.Select(r => r.Payload.Stage), Is.EqualTo(new[] { "Completed", "Completed" }), "AC13: span name and stage are unchanged");
                Assert.That(loads.Select(r => r.Payload.InstanceSequence), Is.EqualTo(new[] { first.Sequence, second.Sequence }), "§4.14: the load span carries the sequence");
                // SS-2: 撤去の span は Remove の待ち手の決着（部分木の結果の確定）の後に閉じるので、世代の間の記録の順は決めない。
                Assert.That(unloads.Select(r => r.Payload.InstanceSequence), Is.EquivalentTo(new[] { first.Sequence, second.Sequence }),
                    "§4.14: the unload span carries the sequence: " + string.Join(",", unloads.Select(r => r.Payload.Stage + "#" + r.Payload.InstanceSequence)));
                var phases = sink.Records.Where(r => r.Name == TelemetryStartType.ScenePhase && r.Payload.TargetIdentity == "Solo").ToArray();
                Assert.That(phases, Is.Not.Empty);
                Assert.That(phases.All(r => r.Payload.InstanceSequence == first.Sequence || r.Payload.InstanceSequence == second.Sequence), Is.True, "§4.14: phases carry the sequence");
            }
            finally
            {
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = level;
            }
        });
    }
}
