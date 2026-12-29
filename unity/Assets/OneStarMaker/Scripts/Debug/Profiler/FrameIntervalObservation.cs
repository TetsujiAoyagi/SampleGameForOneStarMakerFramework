#nullable enable

using System;
using OneStarMaker.Foundation.Telemetry;

namespace OneStarMaker.Debug
{
    /// <summary>Aggregates consecutive LateUpdate intervals and retains a single optional diagnostic window.</summary>
    internal sealed class FrameIntervalObservation
    {
        private const int WindowSlots = 120;
        private const int CaptureSlots = 600;
        private readonly long _frequency;
        private (long Frame, long Microseconds)[]? _history;
        private int? _previousFrame;
        private long _previousTimestamp;
        private long _windowStart;
        private int _under25000, _under41667, _under58333, _atLeast58333;
        private int _atLeast16667, _atLeast33334;
        private long? _maximum;
        private long? _captureFirst;
        private long _captureLast;
        private long _cursor;
        private long _triggerSequence;
        private int _captureValid;
        private bool _frozen;

        internal FrameIntervalObservation(long frequency, bool captureEnabled)
        {
            _frequency = frequency;
            if (captureEnabled)
                _history = new (long, long)[CaptureSlots];
        }

        internal void ResetWindow()
        {
            _previousFrame = null;
            StartWindow(0);
        }

        internal void AbandonCapture()
        {
            _history = null;
            _captureFirst = null;
            _frozen = false;
        }

        internal void BeginCapture(int completionFrame, long triggerSequence)
        {
            if (_history == null || _captureFirst.HasValue)
                return;

            _captureFirst = (long)completionFrame - 479;
            _captureLast = (long)completionFrame + 120;
            _triggerSequence = triggerSequence;
        }

        internal FrameIntervalFields? Observe(int frame, long timestamp)
        {
            if (frame < 0 || frame == _previousFrame)
                return null;

            long distance = _previousFrame.HasValue ? (long)frame - _previousFrame.Value : 0;
            if (distance < 0)
                return null;

            FrameIntervalFields? closed = null;
            if (!_previousFrame.HasValue || distance >= WindowSlots)
                StartWindow(frame);
            else if (frame >= _windowStart + WindowSlots)
            {
                closed = CloseWindow(timestamp);
                StartWindow(_windowStart + WindowSlots);
            }

            // Freeze before an overshooting observation can overwrite an earlier slot.
            if (frame > _captureLast)
                FreezeCapture();
            if (distance == 1 && TryGetInterval(timestamp, out long microseconds))
            {
                AddToWindow(microseconds);
                if (_history != null && !_frozen)
                    _history[frame % CaptureSlots] = (frame, microseconds);
            }
            if (frame == _captureLast)
                FreezeCapture();

            _previousFrame = frame;
            _previousTimestamp = timestamp;
            if (frame == _windowStart + WindowSlots - 1)
            {
                closed = CloseWindow(timestamp);
                StartWindow(_windowStart + WindowSlots);
            }
            return closed;
        }

        // The ring becomes read-only once frozen, so draining can be split across subsequent updates.
        internal bool TryDrain(out string? stage, out FrameIntervalFields fields)
        {
            stage = null;
            fields = default;
            if (!_frozen || !_captureFirst.HasValue)
                return false;

            long first = _captureFirst.Value;
            if (_cursor < first)
            {
                stage = "Start";
                fields = new FrameIntervalFields(firstFrame: first, lastFrame: _captureLast,
                    expectedSlots: CaptureSlots, triggerProducerSequence: _triggerSequence);
                _cursor = first;
                return true;
            }
            while (_cursor <= _captureLast)
            {
                long frame = _cursor++;
                if (TryGetHistory(frame, out long value))
                {
                    fields = new FrameIntervalFields(unityFrame: (int)frame, intervalMicroseconds: value);
                    return true;
                }
            }

            stage = "End";
            fields = new FrameIntervalFields(firstFrame: first, lastFrame: _captureLast,
                expectedSlots: CaptureSlots, validSlots: _captureValid, missingSlots: CaptureSlots - _captureValid);
            AbandonCapture();
            return true;
        }

        private bool TryGetInterval(long timestamp, out long microseconds)
        {
            // Decimal subtraction avoids wraparound even for out-of-range clock input.
            decimal elapsed = ((decimal)timestamp - _previousTimestamp) * 1000000 / _frequency;
            microseconds = elapsed >= 0 && elapsed <= long.MaxValue ? (long)elapsed : -1;
            return microseconds >= 0;
        }

        private void StartWindow(long firstFrame)
        {
            _windowStart = firstFrame;
            _under25000 = _under41667 = _under58333 = _atLeast58333 = 0;
            _atLeast16667 = _atLeast33334 = 0;
            _maximum = null;
        }

        private void AddToWindow(long value)
        {
            if (value >= 16667) _atLeast16667++;
            if (value >= 33334) _atLeast33334++;
            if (value < 25000) _under25000++;
            else if (value < 41667) _under41667++;
            else if (value < 58333) _under58333++;
            else _atLeast58333++;

            _maximum = Math.Max(_maximum.GetValueOrDefault(), value);
        }

        private FrameIntervalFields CloseWindow(long timestamp)
        {
            int valid = _under25000 + _under41667 + _under58333 + _atLeast58333;
            var fields = new FrameIntervalFields(firstFrame: _windowStart, lastFrame: _windowStart + WindowSlots - 1,
                expectedSlots: WindowSlots, validSlots: valid, missingSlots: WindowSlots - valid,
                maxIntervalMicroseconds: _maximum, framesUnder25000: _under25000, framesUnder41667: _under41667,
                framesUnder58333: _under58333, framesAtLeast58333: _atLeast58333);
            long observation = (timestamp / _frequency) * 1000000 + (timestamp % _frequency) * 1000000 / _frequency;
            return new FrameIntervalFields(fields, _atLeast16667, _atLeast33334, observation);
        }

        private void FreezeCapture()
        {
            if (_frozen || !_captureFirst.HasValue)
                return;

            long first = _captureFirst.Value;
            _cursor = first - 1;
            _captureValid = 0;
            for (long frame = first; frame <= _captureLast; frame++)
                if (TryGetHistory(frame, out _))
                    _captureValid++;
            _frozen = true;
        }

        private bool TryGetHistory(long frame, out long value)
        {
            // Frame zero cannot have a preceding frame and is also the ring's initial stamp.
            value = 0;
            if (_history == null || frame <= 0)
                return false;
            var entry = _history[(int)(frame % CaptureSlots)];
            value = entry.Microseconds;
            return entry.Frame == frame;
        }
    }
}
