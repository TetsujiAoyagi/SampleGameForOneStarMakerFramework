#nullable enable

using System;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Foundation.UpdateSystem;
using OneStarMaker.Foundation.UpdateSystem.World;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.UpdateSystem.Api;

namespace OneStarMaker.Runtime.AssetManagement
{
    internal sealed class AssetRetentionSampler : IUpdateElement, IDisposable
    {
        internal const string LayerId = "OneStarMaker.AssetRetention";
        private const int LayerOrder = 70;
        private const double SampleIntervalSeconds = 1;
        private const double RepublishIntervalSeconds = 10;

        private readonly Func<TelemetryLevel> _level;
        private readonly Func<double> _clock;
        private readonly Func<AssetRetentionSnapshot> _capture;
        private readonly Action<AssetRetentionSnapshot, long, bool, TelemetryLevel> _publish;
        private UpdateCoordinator? _coordinator;
        private double _lastSampleTime = double.NegativeInfinity;
        private double _lastPublishTime = double.NegativeInfinity;
        private uint? _lastSampleFrame;
        private AssetRetentionSnapshot? _lastPublished;
        private long _snapshotSequence;
        private bool _restarted = true;
        private bool _active;
        private bool _disposed;

        internal AssetRetentionSampler(Func<TelemetryLevel> level, Func<double> clock,
            Func<AssetRetentionSnapshot> capture, Action<AssetRetentionSnapshot, long, bool, TelemetryLevel> publish)
        {
            _level = level;
            _clock = clock;
            _capture = capture;
            _publish = publish;
        }

        internal bool Register()
        {
            var coordinator = UpdateSystemRuntime.Coordinator;
            if (_disposed || coordinator == null || _coordinator != null ||
                !UpdateSystemRuntime.RegisterElement(LayerId, this, LayerOrder))
                return false;
            _coordinator = coordinator;
            return true;
        }

        public void OnElementStart() => _active = !_disposed;
        public void OnElementUpdate(in UpdateFrameContext context) { }

        public void OnElementLateUpdate(in UpdateFrameContext context)
        {
            if (!_active)
                return;

            var level = _level();
            if (level == TelemetryLevel.Off)
            {
                _restarted = true;
                return;
            }

            double now = _clock();
            if (context.FrameIndex == _lastSampleFrame || now - _lastSampleTime < SampleIntervalSeconds)
                return;

            _lastSampleTime = now;
            _lastSampleFrame = context.FrameIndex;
            var snapshot = _capture();
            if (!_restarted && _lastPublished != null && snapshot.Matches(_lastPublished) &&
                now - _lastPublishTime < RepublishIntervalSeconds)
                return;

            // Commit the attempted sample first. Partial or lost sink writes can be detected by the reader.
            bool restarted = _restarted;
            _restarted = false;
            _lastPublished = snapshot;
            _lastPublishTime = now;
            _publish(snapshot, ++_snapshotSequence, restarted, level);
        }

        public void Dispose()
        {
            // An unregister can remain queued until the next structural phase.
            _disposed = true;
            _active = false;
            _coordinator?.UnregisterElement(this);
            _coordinator = null;
        }
    }
}
