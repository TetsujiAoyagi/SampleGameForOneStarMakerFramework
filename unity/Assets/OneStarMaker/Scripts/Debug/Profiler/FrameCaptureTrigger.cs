#nullable enable

using System;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;

namespace OneStarMaker.Debug
{
    // Sink delivery can use a registry snapshot taken before removal. The gate closes that race and
    // hands a single immutable cue to LateUpdate without observing Unity API state on the writer.
    internal sealed class FrameCaptureTrigger : ITelemetrySink
    {
        private readonly object _gate = new();
        private readonly string _session;
        private readonly string _target;
        private (int CompletionFrame, long ProducerSequence)? _cue;
        private bool _closed;
        private bool _taken;

        internal FrameCaptureTrigger(string session, string target)
        {
            _session = session;
            _target = target;
            AppTelemetry.AddSink(this);
        }

        public void Write(in TelemetryRecord record)
        {
            if (record.Name != TelemetryStartType.SceneLoad || record.Kind != TelemetryKind.Span ||
                !record.IsSuccess || record.Payload.Stage != "Completed" ||
                !string.Equals(record.SessionId, _session, StringComparison.Ordinal) ||
                !string.Equals(record.Payload.TargetIdentity, _target, StringComparison.Ordinal) ||
                record.ProducerSequence <= 0 || record.UnityFrameAtStart is not int start ||
                record.UnityFrameAtEnd is not int end || start < 0 || start > end)
                return;

            lock (_gate)
            {
                if (!_closed && !_taken)
                    _cue ??= (end, record.ProducerSequence);
            }
        }

        internal bool TryTake(out (int CompletionFrame, long ProducerSequence) cue)
        {
            lock (_gate)
            {
                cue = _cue.GetValueOrDefault();
                bool available = !_closed && _cue.HasValue;
                if (available)
                {
                    _cue = null;
                    _taken = true;
                }
                return available;
            }
        }

        public void Flush() { }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_closed)
                    return;
                _closed = true;
                _cue = null;
            }
            AppTelemetry.RemoveSink(this);
        }
    }
}
