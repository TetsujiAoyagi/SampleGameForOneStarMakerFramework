#nullable enable

using System;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Foundation.DebugSocket;
using Cysharp.Text;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Foundation.UpdateSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneStarMaker.Debug
{
    /// <summary>
    /// profiler テレメトリを毎フレーム送出する常駐 Element。
    ///
    /// <para>
    /// 送出は元々 <see cref="DebugProfilerView"/> の <c>Update()</c> にあったが、
    /// あの View は uGUI Canvas が無いため一度も生成されず、結果として
    /// ProfilerSummary / GcSpike / UiCost が Unity から一度も出ていなかった。
    /// MonoBehaviour を持たず UpdateSystem の Element として常駐する形は
    /// <c>CameraSystemUpdateElement</c> の前例をなぞっている。
    /// </para>
    /// </summary>
    public sealed class ProfilerTelemetryEmitter : IUpdateElement, IDisposable
    {
        /// <summary>Profiler 専用 Layer。Runtime の UpdateLayerIds には足さない（Runtime は Debug を知らない）。</summary>
        public const string LayerId = "Profiler";

        /// <summary>Camera=50 / Streaming=60 より後。フレームの計測は全部が終わってから取る。</summary>
        public const int LayerOrder = 90;

        private readonly FrameTimeSampler _sampler;
        private readonly IProfilerUiCostSource _uiCostSource;

        private readonly FrameIntervalObservation _intervals;
        private readonly Func<int?> _readFrame;
        private readonly Func<long> _readTimestamp;
        private readonly Action _sample;
        private readonly Func<int> _readGcCount;
        private string? _captureTarget;
        private FrameCaptureTrigger? _captureTrigger;
        private long _captureId;
        private int? _lastGcCount;
        private bool _paused;
        private bool _isActive = true;

        public ProfilerTelemetryEmitter(FrameTimeSampler sampler, IProfilerUiCostSource uiCostSource)
            : this(sampler, uiCostSource, null, null, UnityPlayerLoopFrameObservation.TryGetCurrentFrame,
                Stopwatch.GetTimestamp, BindSampler(sampler), () => GC.CollectionCount(0))
        {
        }

        public ProfilerTelemetryEmitter(FrameTimeSampler sampler, IProfilerUiCostSource uiCostSource,
            AppConfig config, ILogger<ProfilerTelemetryEmitter>? logger)
            : this(sampler, uiCostSource, config.GetString("telemetry:profiler:captureScene"), logger,
                UnityPlayerLoopFrameObservation.TryGetCurrentFrame, Stopwatch.GetTimestamp, BindSampler(sampler),
                () => GC.CollectionCount(0))
        {
        }

        internal ProfilerTelemetryEmitter(FrameTimeSampler sampler, IProfilerUiCostSource uiCostSource,
            string? captureTarget, ILogger<ProfilerTelemetryEmitter>? logger, Func<int?> readFrame,
            Func<long> readTimestamp, Action sample, Func<int> readGcCount)
        {
            _sampler = sampler ?? throw new ArgumentNullException(nameof(sampler));
            _uiCostSource = uiCostSource ?? throw new ArgumentNullException(nameof(uiCostSource));
            _readFrame = readFrame;
            _readTimestamp = readTimestamp;
            _sample = sample;
            _readGcCount = readGcCount;
            var level = AppTelemetry.Level;
            _paused = level == TelemetryLevel.Off;
            if (string.IsNullOrWhiteSpace(captureTarget))
                logger?.LogInformation("Frame interval capture disabled: no Scene identity configured.");
            else if (level != TelemetryLevel.Verbose)
                logger?.LogInformation("Frame interval capture disabled: startup telemetry level is {Level}.", level);
            else
            {
                _captureTarget = captureTarget;
                logger?.LogInformation("Frame interval capture waiting for SceneLoad/Completed for {Scene}.", captureTarget);
                _captureTrigger = new FrameCaptureTrigger(UnitySessionCorrelationContext.SessionId, captureTarget);
            }
            _intervals = new FrameIntervalObservation(Stopwatch.Frequency, _captureTrigger != null);

            // 有効で始まる時は構築時を GC の基準にし、最初の LateUpdate までの GC も最初のフレームの差分に入れる。
            // Off で始まる時は読まず、有効になった最初のフレームで基準を取る。
            if (!_paused)
                _lastGcCount = _readGcCount();
        }

        /// <summary>登録直後の初期化は不要。サンプラと collector は構築時に揃っている。</summary>
        public void OnElementStart()
        {
        }

        /// <summary>
        /// 計測は LateUpdate 側で行う。Update フェーズでは何もしない。
        /// </summary>
        public void OnElementUpdate(in UpdateFrameContext context)
        {
        }

        /// <summary>
        /// フレームの計測値を取り、閾値判定に通してからレコードを送出する。
        /// 判定そのものは <see cref="ProfilerTelemetryPolicy"/>、
        /// レコード組み立ては <see cref="ProfilerTelemetryRecordFactory"/> が持つ。
        /// </summary>
        public void OnElementLateUpdate(in UpdateFrameContext context)
        {
            if (!_isActive)
            {
                return;
            }

            var level = AppTelemetry.Level;
            if (level != TelemetryLevel.Verbose && _captureTarget != null)
                StopCapture();
            if (level == TelemetryLevel.Off)
            {
                if (!_paused)
                {
                    _paused = true;
                    _intervals.ResetWindow();
                    if (_uiCostSource is ProfilerUiCostCollector collector)
                        collector.Stop();
                }
                return;
            }

            ObserveIntervals();

            if (_paused)
            {
                _paused = false;
                _sampler.ResetTelemetrySummary();
                _lastGcCount = null;
            }
            else
                _sample();

            bool summaryUpdated = _sampler.SummaryUpdated;
            _sampler.SummaryUpdated = false;

            int gcCount = _readGcCount();
            int gcDelta = gcCount - (_lastGcCount ?? gcCount);
            _lastGcCount = gcCount;

            var uiCost = _uiCostSource.Capture();

            var input = new ProfilerFrameInput(
                summaryUpdated: summaryUpdated,
                gcGen0Delta: gcDelta,
                uiCostAvailable: uiCost.IsAvailable,
                canvasRebuildCount: uiCost.CanvasRebuildCount,
                batchCount: uiCost.BatchCount);

            var emission = ProfilerTelemetryPolicy.Decide(
                in input,
                AppTelemetry.Thresholds,
                telemetryEnabled: true);

            if (emission == ProfilerTelemetryEmission.None)
            {
                return;
            }

            var now = DateTime.UtcNow.Ticks;
            int unityFrame = Time.frameCount;

            if ((emission & ProfilerTelemetryEmission.Summary) != 0)
            {
                EmitSummary(now);
            }

            if ((emission & ProfilerTelemetryEmission.GcSpike) != 0)
            {
                EmitGcSpike(gcDelta, unityFrame, now);
            }

            if ((emission & ProfilerTelemetryEmission.UiCost) != 0)
            {
                EmitUiCost(in uiCost, unityFrame, now);
            }
        }

        /// <summary>
        /// Unregister は UpdateSystem の構造変更フェーズまで遅延する。
        /// 所有者は Unregister より先にここを呼び、同フレーム内の再実行を止める。
        /// </summary>
        public void Deactivate()
        {
            _isActive = false;
            StopCapture();
        }

        public void Dispose()
        {
            Deactivate();

            if (_uiCostSource is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        private static Action BindSampler(FrameTimeSampler sampler)
            => (sampler ?? throw new ArgumentNullException(nameof(sampler))).Sample;

        private void ObserveIntervals()
        {
            if (_captureTrigger != null && _captureTrigger.TryTake(out var cue))
            {
                _intervals.BeginCapture(cue.CompletionFrame, cue.ProducerSequence);
                _captureTrigger.Dispose();
                _captureTrigger = null;
            }

            var frame = _readFrame();
            if (frame.HasValue && _intervals.Observe(frame.Value, _readTimestamp()) is { } window)
                AppTelemetry.WriteRecord(ProfilerTelemetryRecordFactory.CreateIntervalSummary(window, DateTime.UtcNow.Ticks));

            for (int sent = 0; sent < 8 && _intervals.TryDrain(out var stage, out var fields); sent++)
            {
                var record = ProfilerTelemetryRecordFactory.CreateIntervalCapture(
                    _captureTarget!, stage, fields, _captureId, DateTime.UtcNow.Ticks);
                _captureId = record.TraceId;
                AppTelemetry.WriteRecord(record);
            }
        }

        private void StopCapture()
        {
            _captureTrigger?.Dispose();
            _captureTrigger = null;
            _captureTarget = null;
            _intervals.AbandonCapture();
        }

        private void EmitSummary(long utcTicks)
        {
            float avgFps = _sampler.CpuAvgMs > 0f ? 1000f / _sampler.CpuAvgMs : 0f;

            AppTelemetry.WriteRecord(ProfilerTelemetryRecordFactory.CreateSummary(
                fps: avgFps,
                cpuAvgMs: _sampler.CpuAvgMs,
                gpuAvgMs: _sampler.GpuAvgMs,
                gpuAvailable: _sampler.IsGpuTimingAvailable,
                utcTicks: utcTicks));
        }

        private void EmitGcSpike(int gcDelta, int unityFrame, long utcTicks)
        {
            AppTelemetry.WriteRecord(
                ProfilerTelemetryRecordFactory.CreateGcSpike(gcDelta, unityFrame, utcTicks));

            var sceneName = SceneManager.GetActiveScene().name;
            var message = ZString.Format(
                "[\u26a0 GC] {0} collections @ frame {1} ({2})",
                gcDelta, unityFrame, sceneName);

            // 文言は移設前の DebugProfilerView と同一。View は AlertStream の購読側に回る。
            AppTelemetry.NotifyBottleneck(message);
        }

        private void EmitUiCost(in ProfilerUiCostSnapshot uiCost, int unityFrame, long utcTicks)
        {
            AppTelemetry.WriteRecord(
                ProfilerTelemetryRecordFactory.CreateUiCost(unityFrame, utcTicks));

            var message = ZString.Format(
                "[\u26a0 UI] {0} rebuilds, {1} batches",
                uiCost.CanvasRebuildCount, uiCost.BatchCount);

            AppTelemetry.NotifyBottleneck(message);
        }
    }
}
