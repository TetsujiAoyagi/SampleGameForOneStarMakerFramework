#nullable enable

using System.Linq;
using NUnit.Framework;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.UpdateSystem.Hosting;
using OneStarMaker.Tests.AssetManagement;
using OneStarMaker.Tests.SceneSystem.TestDoubles;

namespace OneStarMaker.Tests.Bootstrap
{
    /// <summary>
    /// 常駐サービスの集合は BeforeSceneLoad の途中で失敗すると一部だけ埋まったまま ReleaseAll に渡り、
    /// ReleaseAll は SubsystemRegistration・quitting・失敗時と複数回呼ばれる。未設定と二重の Dispose が安全であることを固定する。
    /// </summary>
    [TestFixture]
    public sealed class FrameworkServiceSetTests
    {
        [Test]
        public void Dispose_WithNothingSet_DoesNotThrow()
        {
            var services = new FrameworkServiceSet();

            Assert.DoesNotThrow(services.Dispose);
            Assert.That(services.LoggerFactory, Is.Null);
            Assert.That(services.DebugSocket, Is.Null);
            Assert.That(services.UpdateSystemHost, Is.Null);
            Assert.That(services.Vfx, Is.Null);
        }

        [Test]
        public void Dispose_CalledTwice_DoesNotThrow()
        {
            var services = new FrameworkServiceSet();
            services.Dispose();

            Assert.DoesNotThrow(services.Dispose);
        }

        /// <summary>保持数の計測は未接続でも警告が出ない所があるので、集合に登録した sampler が実際に行を出すことを見る。</summary>
        [Test]
        public void RegisteredRetentionSamplerPublishes()
        {
            var previous = AppTelemetry.Level;
            var sink = new FakeTelemetrySink();
            var services = new FrameworkServiceSet();
            AppTelemetry.AddSink(sink);
            try
            {
                AppTelemetry.Level = TelemetryLevel.Summary;
                var host = new UpdateSystemHost();
                services.UpdateSystemHost = host;
                services.RegisterAssetRetention(new Runtime.AssetManagement.AssetManagement(new FakeAssetBackend()));
                host.Coordinator.ActivatePendingRegistrations();
                host.Coordinator.RunUpdate(1, 1);
                host.Coordinator.RunLateUpdate(1, 1);

                Assert.That(sink.Records.Count(row => row.Name == TelemetryStartType.AssetRetention), Is.EqualTo(1));
            }
            finally
            {
                services.Dispose();
                AppTelemetry.RemoveSink(sink);
                AppTelemetry.Level = previous;
            }
        }
    }
}
