#nullable enable

using NUnit.Framework;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime;

namespace OneStarMaker.Tests.SceneSystem
{
    public sealed class TelemetryLevelResolverTests
    {
        [TestCase("verbose", false, TelemetryLevel.Verbose, false)]
        [TestCase("SuMmArY", true, TelemetryLevel.Summary, false)]
        [TestCase("OFF", true, TelemetryLevel.Off, false)]
        [TestCase(null, true, TelemetryLevel.Verbose, false)]
        [TestCase("", false, TelemetryLevel.Summary, false)]
        [TestCase("invalid", true, TelemetryLevel.Verbose, true)]
        [TestCase("invalid", false, TelemetryLevel.Summary, true)]
        public void Resolve_UsesConfiguredValueOrBuildDefault(string? value, bool debug,
            TelemetryLevel expected, bool expectedInvalid)
        {
            Assert.AreEqual(expected, TelemetryLevelResolver.Resolve(value, debug, out var invalid));
            Assert.AreEqual(expectedInvalid, invalid);
        }
    }
}
