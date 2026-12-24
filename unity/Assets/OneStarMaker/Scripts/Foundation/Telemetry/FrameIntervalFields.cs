#nullable enable

namespace OneStarMaker.Foundation.Telemetry
{
    /// <summary>Optional fields shared by an interval window, capture boundary or capture sample.</summary>
    public readonly struct FrameIntervalFields
    {
        public readonly int? UnityFrame;
        public readonly long? FirstFrame;
        public readonly long? LastFrame;
        public readonly int? ExpectedSlots;
        public readonly int? ValidSlots;
        public readonly int? MissingSlots;
        public readonly long? IntervalMicroseconds;
        public readonly long? MaxIntervalMicroseconds;
        public readonly int? FramesUnder25000;
        public readonly int? FramesUnder41667;
        public readonly int? FramesUnder58333;
        public readonly int? FramesAtLeast58333;
        public readonly long? TriggerProducerSequence;

        public FrameIntervalFields(int? unityFrame = null,
            long? firstFrame = null,
            long? lastFrame = null,
            int? expectedSlots = null,
            int? validSlots = null,
            int? missingSlots = null,
            long? intervalMicroseconds = null,
            long? maxIntervalMicroseconds = null,
            int? framesUnder25000 = null,
            int? framesUnder41667 = null,
            int? framesUnder58333 = null,
            int? framesAtLeast58333 = null,
            long? triggerProducerSequence = null)
        {
            UnityFrame = unityFrame;
            FirstFrame = firstFrame;
            LastFrame = lastFrame;
            ExpectedSlots = expectedSlots;
            ValidSlots = validSlots;
            MissingSlots = missingSlots;
            IntervalMicroseconds = intervalMicroseconds;
            MaxIntervalMicroseconds = maxIntervalMicroseconds;
            FramesUnder25000 = framesUnder25000;
            FramesUnder41667 = framesUnder41667;
            FramesUnder58333 = framesUnder58333;
            FramesAtLeast58333 = framesAtLeast58333;
            TriggerProducerSequence = triggerProducerSequence;
        }
    }
}
