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

                var first = await Scenes.Add("Solo");
                await Scenes.Remove(first);
                var firstEvents = events.ToArray();
                events.Clear();
                var second = await Scenes.Add("Solo");
                await Scenes.Remove(second);
                var secondEvents = events.ToArray();

                Assert.That(firstEvents, Is.Not.Empty);
                Assert.That(firstEvents.All(e => ReferenceEquals(e.Instance, first)), Is.True, "AC13: every notification of the first generation carries it");
                Assert.That(secondEvents.All(e => ReferenceEquals(e.Instance, second)), Is.True, "AC13: every notification of the second generation carries it");
                var firstTypes = firstEvents.Select(e => e.Type).ToArray();
                Assert.That(firstTypes, Has.Member(SceneEventType.Added));
                Assert.That(firstTypes, Has.Member(SceneEventType.Ready));
                Assert.That(firstTypes, Has.Member(SceneEventType.Removed));
                Assert.That(second.Sequence, Is.GreaterThan(first.Sequence), "AC13: the sequence increases for the next generation");

                var loads = sink.Records.Where(r => r.Name == TelemetryStartType.SceneLoad && r.Payload.TargetIdentity == "Solo").ToArray();
                var unloads = sink.Records.Where(r => r.Name == TelemetryStartType.SceneUnload && r.Payload.TargetIdentity == "Solo").ToArray();
                Assert.That(loads.Select(r => r.Payload.Stage), Is.EqualTo(new[] { "Completed", "Completed" }), "AC13: span name and stage are unchanged");
                Assert.That(loads.Select(r => r.Payload.InstanceSequence), Is.EqualTo(new[] { first.Sequence, second.Sequence }), "§4.14: the load span carries the sequence");
                Assert.That(unloads.Select(r => r.Payload.InstanceSequence), Is.EqualTo(new[] { first.Sequence, second.Sequence }), "§4.14: the unload span carries the sequence");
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
