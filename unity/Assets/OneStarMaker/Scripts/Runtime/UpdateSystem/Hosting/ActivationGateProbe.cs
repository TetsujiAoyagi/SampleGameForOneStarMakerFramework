#nullable enable

using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.Telemetry;

namespace OneStarMaker.Runtime.UpdateSystem.Hosting
{
    internal sealed class ActivationGateProbe
    {
        internal readonly LoadProbeTelemetry.Point Start;
        internal readonly string Stage;
        internal int ClosedUpdates;

        internal ActivationGateProbe(string stage, in LoadProbeTelemetry.Point start)
        {
            Start = start;
            Stage = stage;
        }

        internal void Complete(int activatedCount, bool success, in LoadProbeTelemetry.Point end)
        {
            var fields = new LoadProbeFields(gateClosedUpdates: ClosedUpdates, activatedCount: activatedCount);
            LoadProbeTelemetry.Write(TelemetryStartType.UpdateActivationGate, null, Stage, success, Start, end, fields);
        }
    }
}
