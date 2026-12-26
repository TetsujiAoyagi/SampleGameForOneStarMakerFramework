#nullable enable

namespace OneStarMaker.Foundation.Telemetry
{
    /// <summary>Optional measurements for scene load and activation spans. Null means unobserved.</summary>
    public readonly struct LoadProbeFields
    {
        public readonly long? ProbeSequence;
        public readonly long? QueueMicroseconds;
        public readonly long? NativeStartMicroseconds;
        public readonly long? NativeMicroseconds;
        public readonly int? GateClosedUpdates;
        public readonly int? ActivatedCount;
        public readonly long? LoadingAfterRemovalMicroseconds;

        public LoadProbeFields(long? probeSequence = null, long? queueMicroseconds = null,
            long? nativeStartMicroseconds = null, long? nativeMicroseconds = null,
            int? gateClosedUpdates = null, int? activatedCount = null,
            long? loadingAfterRemovalMicroseconds = null)
        {
            ProbeSequence = probeSequence;
            QueueMicroseconds = queueMicroseconds;
            NativeStartMicroseconds = nativeStartMicroseconds;
            NativeMicroseconds = nativeMicroseconds;
            GateClosedUpdates = gateClosedUpdates;
            ActivatedCount = activatedCount;
            LoadingAfterRemovalMicroseconds = loadingAfterRemovalMicroseconds;
        }
    }
}
