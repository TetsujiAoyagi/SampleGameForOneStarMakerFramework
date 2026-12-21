#nullable enable

using System;
using System.IO;
using Unity.Profiling;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Profiling;
using UnityProfiler = UnityEngine.Profiling.Profiler;
using static OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyByteRecords;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    // Owned by a single capture in the dedicated batch test; raw views never outlive Read.
    internal sealed class StreamingPolicyByteProfile : StreamingPolicyByteProbe, IDisposable
    {
        private readonly ProfilerMarker[] _ticks;
        internal const string AddMarker = "S92.Byte.Add", RemoveMarker = "S92.Byte.Remove";
        private readonly ProfilerMarker _add = new(AddMarker), _remove = new(RemoveMarker);
        private readonly ProfilerMarker _start, _end;
        private readonly string _startName, _endName;
        private readonly bool _profileEditor, _cpu, _enabled;
        private readonly int _managedThread = Environment.CurrentManagedThreadId;
        private bool _ownsCapture;
        private bool _captureStarted;
        private int _activeTick, _firstBefore = -1;

        internal bool HasCompletedCapture { get; private set; }

        internal StreamingPolicyByteProfile(int count)
        {
            Require(Application.isBatchMode && !ProfilerDriver.enabled && !UnityProfiler.enableBinaryLog &&
                !ProfilerDriver.deepProfiling && !UnityProfiler.enableAllocationCallstacks,
                "The dedicated batch cannot own an uninstrumented CPU capture");
            _profileEditor = ProfilerDriver.profileEditor;
            _cpu = ProfilerDriver.IsAreaEnabled(ProfilerArea.CPU);
            _enabled = ProfilerDriver.enabled;
            var id = Guid.NewGuid().ToString("N");
            _startName = "S92.Byte.Start." + id;
            _endName = "S92.Byte.End." + id;
            _start = new ProfilerMarker(_startName);
            _end = new ProfilerMarker(_endName);
            _ticks = new ProfilerMarker[count];
            for (var i = 0; i < count; i++) _ticks[i] = new ProfilerMarker(TickMarker(i));
        }

        internal static string TickMarker(int tick) => "S92.Byte.Tick." + tick;

        internal void Arm()
        {
            // History clearing is confined to this isolated batch and follows the ownership check.
            Require(!_ownsCapture && !ProfilerDriver.enabled, "Profiler ownership changed");
            ProfilerDriver.ClearAllFrames();
            _ownsCapture = true;
            ProfilerDriver.profileEditor = true;
            ProfilerDriver.SetAreaEnabled(ProfilerArea.CPU, true);
            ProfilerDriver.enabled = true;
            CheckCapture();
        }

        internal void BeginCapture(TextWriter log)
        {
            CheckCapture();
            _firstBefore = ProfilerDriver.firstFrameIndex;
            Mark(_start);
            _captureStarted = true;
            log.WriteLine($"anchor-issued|start|{_startName}|{_managedThread}|{_firstBefore}|{ProfilerDriver.lastFrameIndex}");
        }

        internal void EndCapture(TextWriter log)
        {
            CheckCapture();
            Require(_captureStarted, "Profiler capture start was not observed");
            Mark(_end);
            HasCompletedCapture = true;
            log.WriteLine($"anchor-issued|end|{_endName}|{_managedThread}|{ProfilerDriver.firstFrameIndex}|{ProfilerDriver.lastFrameIndex}");
        }

        private void CheckCapture()
        {
            Require(_ownsCapture && ProfilerDriver.enabled && ProfilerDriver.profileEditor &&
                ProfilerDriver.IsAreaEnabled(ProfilerArea.CPU), "Editor CPU capture was not active");
            if (Environment.CurrentManagedThreadId != _managedThread)
                throw new InvalidOperationException("Capture thread changed");
        }

        internal void WarmMarkers()
        {
            foreach (var tick in _ticks) Mark(tick);
            Mark(_add);
            Mark(_remove);
        }

        private static void Mark(ProfilerMarker marker)
        {
            marker.Begin();
            marker.End();
        }

        protected override void OpenTick(int tick)
        {
            _activeTick = tick;
            _ticks[tick].Begin();
        }

        public override void EndTick() => _ticks[_activeTick].End();
        internal override void BeginRequest(Kind kind) => (kind == Kind.Add ? _add : _remove).Begin();
        internal override void EndRequest(Kind kind) => (kind == Kind.Add ? _add : _remove).End();

        internal StreamingPolicyByteRawFrame? FindFrame(TextWriter log, int update, out bool partial)
        {
            CheckCapture();
            var first = ProfilerDriver.firstFrameIndex;
            var last = ProfilerDriver.lastFrameIndex;
            log.WriteLine($"history-poll|{update}|{_firstBefore}|{first}|{last}");
            ObserveHistoryStart(ref _firstBefore, first);
            partial = false;
            StreamingPolicyByteRawFrame? match = null;
            for (var frame = first; frame >= 0 && frame <= last; frame++)
            {
                for (var thread = 0; ; thread++)
                {
                    using var view = ProfilerDriver.GetRawFrameDataView(frame, thread);
                    if (!view.valid) break;
                    var startId = view.GetMarkerId(_startName);
                    var endId = view.GetMarkerId(_endName);
                    if (startId < 0 && endId < 0) continue;
                    var begin = FindAnchor(view, startId);
                    var end = FindAnchor(view, endId);
                    if (begin < 0 && end < 0) continue;
                    if (begin < 0 || end < 0)
                    {
                        partial = true;
                        continue;
                    }
                    Require(match == null && begin < end && view.threadId != 0, "Ambiguous raw capture anchors");
                    match = new StreamingPolicyByteRawFrame(frame, thread, view.threadId, begin, end,
                        startId, endId, _ticks.Length);
                }
            }
            Require(match == null || !partial, "Raw capture contains additional unmatched anchors");
            return match;
        }

        private static int FindAnchor(RawFrameDataView view, int marker)
        {
            if (marker < 0) return -1;
            var anchor = -1;
            for (var i = 0; i < view.sampleCount; i++)
            {
                if (view.GetSampleMarkerId(i) != marker) continue;
                Require(anchor < 0, "Duplicate raw capture anchor");
                anchor = i;
            }
            return anchor;
        }

        internal void Save(string path, TextWriter log)
        {
            CheckCapture();
            ProfilerDriver.enabled = false;
            var first = ProfilerDriver.firstFrameIndex;
            var last = ProfilerDriver.lastFrameIndex;
            log.WriteLine($"capture-history|{first}|{last}");
            if (first >= 0)
            {
                Require(ProfilerDriver.SaveProfile(path) && File.Exists(path) && new FileInfo(path).Length > 0,
                    "Profiler capture could not be saved");
                log.WriteLine("capture-file|" + Path.GetFileName(path));
            }
            ObserveHistoryStart(ref _firstBefore, first);
        }

        public void Dispose()
        {
            if (!_ownsCapture) return;
            ProfilerDriver.enabled = false;
            try
            {
                ProfilerDriver.ClearAllFrames();
            }
            finally
            {
                ProfilerDriver.SetAreaEnabled(ProfilerArea.CPU, _cpu);
                ProfilerDriver.profileEditor = _profileEditor;
                ProfilerDriver.enabled = _enabled;
                _ownsCapture = false;
            }
        }
    }
}
