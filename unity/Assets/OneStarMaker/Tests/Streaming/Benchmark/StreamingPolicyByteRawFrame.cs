#nullable enable

using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using Unity.Profiling.LowLevel;
using UnityEditor.Profiling;
using UnityEditorInternal;
using static OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyByteRecords;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    internal sealed class StreamingPolicyByteRawFrame
    {
        private readonly int _frame, _threadIndex, _begin, _end, _beginId, _endId;
        private readonly int _tickCount;

        internal StreamingPolicyByteRawFrame(int frame, int threadIndex, ulong thread, int begin, int end,
            int beginId, int endId, int tickCount)
        {
            (_frame, _threadIndex, Thread, _begin, _end) = (frame, threadIndex, thread, begin, end);
            (_beginId, _endId, _tickCount) = (beginId, endId, tickCount);
        }

        internal ulong Thread { get; }

        internal IReadOnlyList<Window> Read(TextWriter log)
        {
            using var view = ProfilerDriver.GetRawFrameDataView(_frame, _threadIndex);
            Require(view.valid && view.threadId == Thread && _end < view.sampleCount &&
                view.GetSampleMarkerId(_begin) == _beginId && view.GetSampleMarkerId(_end) == _endId,
                "Raw capture changed before readback");
            log.WriteLine($"frame|{_frame}|{_threadIndex}|{Thread}|{_begin}|{_beginId}|{_end}|{_endId}|{view.sampleCount}");

            var tickIds = new Dictionary<int, int>();
            for (var i = 0; i < _tickCount; i++)
            {
                var marker = view.GetMarkerId(StreamingPolicyByteProfile.TickMarker(i));
                if (marker >= 0) tickIds.Add(marker, i);
            }
            var add = view.GetMarkerId(StreamingPolicyByteProfile.AddMarker);
            var remove = view.GetMarkerId(StreamingPolicyByteProfile.RemoveMarker);
            var allocations = view.GetMarkerId("GC.Alloc");
            var schema = allocations < 0 ? null : view.GetMarkerMetadataInfo(allocations);
            var info = schema != null && schema.Length > 0 ? schema[0] : (FrameDataView.MarkerMetadataInfo?)null;
            var integer = info?.type is ProfilerMarkerDataType.Int64 or ProfilerMarkerDataType.UInt64
                or ProfilerMarkerDataType.Int32 or ProfilerMarkerDataType.UInt32;
            var bytes = info?.unit == ProfilerMarkerDataUnit.Bytes;
            log.WriteLine($"gc-alloc-schema|{allocations}|0|{info?.name}|{info?.type}|{info?.unit}");

            var windows = new List<Window>();
            var currentTick = -1;
            var tickEnd = -1;
            for (var sample = _begin + 1; sample < _end; sample++)
            {
                var id = view.GetSampleMarkerId(sample);
                if (tickIds.TryGetValue(id, out var tick))
                {
                    Require(sample >= tickEnd, "Nested raw Tick");
                    currentTick = tick;
                    var window = ReadWindow(view, log, sample, tick, Kind.Tick, allocations, integer, bytes);
                    tickEnd = window.End;
                    Require(tickEnd <= _end, "Raw Tick extends outside capture anchors");
                    windows.Add(window);
                }
                else if (id == add || id == remove)
                {
                    Require(sample < tickEnd, "Raw request outside its Tick");
                    windows.Add(ReadWindow(view, log, sample, currentTick, id == add ? Kind.Add : Kind.Remove,
                        allocations, integer, bytes));
                }
            }
            return windows;
        }

        private Window ReadWindow(RawFrameDataView view, TextWriter log, int sample, int tick, Kind kind,
            int allocationId, bool integer, bool bytes)
        {
            var end = checked(sample + 1 + view.GetSampleChildrenCountRecursive(sample));
            Require(end > sample && end <= view.sampleCount, "Invalid raw tree range");
            long sum = 0;
            long? first = null, second = null;
            var firstSample = -1;
            var events = 0;
            var complete = true;
            for (var i = sample + 1; i < end; i++)
            {
                if (view.GetSampleMarkerId(i) != allocationId) continue;
                events++;
                var count = view.GetSampleMetadataCount(i);
                var value = count > 0 && integer ? view.GetSampleMetadataAsLong(i, 0) : (long?)null;
                log.WriteLine($"gc-alloc|{_frame}|{Thread}|{sample}|{i}|{allocationId}|{count}|{value}");
                var observed = AllocationBytes(value, integer, bytes);
                complete &= observed.HasValue;
                sum = checked(sum + observed.GetValueOrDefault());
                // 対照は最大 2 件。欠測した位置を詰めると受付後の割当が受付に化ける。
                if (events == 1)
                {
                    firstSample = i;
                    first = observed;
                }
                else if (events == 2) second = observed;
            }
            log.WriteLine($"raw-window|{_frame}|{Thread}|{tick}|{kind}|{sample}|{end}|{view.GetSampleMarkerId(sample)}|{(complete ? sum : (long?)null)}");
            return new Window(tick, kind, Thread, sample, end, complete ? sum : null, events, first, second, firstSample);
        }
    }
}
