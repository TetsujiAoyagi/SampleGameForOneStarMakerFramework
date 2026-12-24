#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace OneStarMaker.SceneKernelCost
{
    /// <summary>
    /// 所要の run。Step 1 回が、場面の 1 frame（Player では Player の 1 frame）。標本ごとに中核を作り直し、
    /// 作った後の全 GC と cache の追い出しは計らない。結果は貯めておき、終わってから書く。
    /// </summary>
    internal sealed class CostRunner
    {
        internal const string Header =
            "source,env,launch,order,scene,sample,frame,ticks,frequency,gc,alive_before,ready_before,alive_after,settled,held,error";

        private struct Row
        {
            internal int Order;
            internal int Sample;
            internal int Frame;
            internal long Ticks;
            internal int Collections;
            internal int AliveBefore;
            internal int ReadyBefore;
            internal int AliveAfter;
            internal int Settled;
            internal int Held;
            internal string Error;
        }

        private static readonly byte[] Unrelated = new byte[32 << 20];
        /// <summary>追い出しの読みを、最適化で消させないため。</summary>
        internal static int Sink;

        private readonly List<CostScene> _scenes;
        private readonly List<Row> _rows;
        private int _order;
        private int _sampleIndex = -CostScenes.Warmup;
        private int _frame;
        private int _aliveBefore;
        private int _readyBefore;
        private CostSample? _sample;

        /// <summary>rotation は、場面の順を回す数（起動ごとに変える）。</summary>
        internal CostRunner(List<CostScene> scenes, int rotation)
        {
            _scenes = new List<CostScene>();
            int rows = 0;
            for (int i = 0; i < scenes.Count; i++)
            {
                CostScene s = scenes[(i + rotation) % scenes.Count];
                _scenes.Add(s);
                rows += (s.Samples + CostScenes.Warmup) * s.Frames;
            }

            _rows = new List<Row>(rows);
            for (int i = 0; i < Unrelated.Length; i += 4096) Unrelated[i] = (byte)((i >> 12) | 1);
        }

        private static void EvictCache()
        {
            int sum = 0;
            byte[] data = Unrelated;
            for (int i = 0; i < data.Length; i += 64) sum += data[i];
            Sink += sum;
        }

        /// <summary>場面の 1 frame を流す。全部の場面が終わったら false。</summary>
        internal bool Step()
        {
            if (_order >= _scenes.Count) return false;
            CostScene scene = _scenes[_order];
            string error = "";
            if (_frame == 0)
            {
                _sample = new CostSample(scene, new SilentPort());
                _aliveBefore = _sample.Alive;
                _readyBefore = _sample.CountReady();
                if (_aliveBefore != scene.AliveBefore || _readyBefore != _aliveBefore) error = "start";
                GC.Collect();
            }

            CostSample sample = _sample!;
            sample.Prepare(_frame);
            EvictCache();
            long ticks = 0;
            int collections = GC.CollectionCount(0);
            try
            {
                long from = Stopwatch.GetTimestamp();
                sample.Execute();
                ticks = Stopwatch.GetTimestamp() - from;
            }
            catch (Exception ex)
            {
                error += " exception:" + ex.GetType().Name;
            }

            collections = GC.CollectionCount(0) - collections;
            bool last = _frame == scene.Frames - 1;
            if (last)
            {
                string end = sample.EndError();
                if (end.Length > 0) error += " end:" + end;
            }

            _rows.Add(new Row
            {
                Order = _order, Sample = _sampleIndex, Frame = _frame, Ticks = ticks, Collections = collections,
                AliveBefore = _aliveBefore, ReadyBefore = _readyBefore, AliveAfter = sample.Alive,
                Settled = sample.CountSettled(), Held = sample.Port.Held.Count, Error = error.Trim(),
            });
            if (!last)
            {
                _frame++;
                return true;
            }

            _frame = 0;
            _sample = null;
            if (++_sampleIndex == scene.Samples)
            {
                _sampleIndex = -CostScenes.Warmup;
                _order++;
            }

            return _order < _scenes.Count;
        }

        internal void WriteCsv(string path, string source, string environment, int launch)
        {
            var text = new StringBuilder();
            text.Append(Header).Append('\n');
            foreach (Row r in _rows)
            {
                text.Append(source).Append(',').Append(environment).Append(',').Append(launch).Append(',').Append(r.Order).Append(',')
                    .Append(_scenes[r.Order].Id).Append(',').Append(r.Sample).Append(',').Append(r.Frame).Append(',')
                    .Append(r.Ticks).Append(',').Append(Stopwatch.Frequency).Append(',').Append(r.Collections).Append(',')
                    .Append(r.AliveBefore).Append(',').Append(r.ReadyBefore).Append(',').Append(r.AliveAfter).Append(',')
                    .Append(r.Settled).Append(',').Append(r.Held).Append(',').Append(r.Error).Append('\n');
            }

            File.WriteAllText(path, text.ToString());
        }
    }

    /// <summary>正しさの run。場面を 1 回ずつ流し、効果の列の hash と、数える build では見た回数を書く。</summary>
    internal static class CostCorrectness
    {
        internal const string Header = "source,scene,frames,alive_before,ready_before,alive_after,settled,held,effects,hash,error";

        /// <summary>全部の場面が表のとおりなら true。looksPath は、見た回数を数える build だけが書く。</summary>
        internal static bool Run(List<CostScene> scenes, string source, string path, string looksPath)
        {
            bool ok = true;
            var text = new StringBuilder(Header + "\n");
            var looks = new StringBuilder("source,scene,frame,looks,expected\n");
            foreach (CostScene scene in scenes)
            {
                var port = new RecordingPort();
                var sample = new CostSample(scene, port);
                int alive = sample.Alive;
                int ready = sample.CountReady();
                string error = alive == scene.AliveBefore && ready == alive ? "" : "start ";
                for (int frame = 0; frame < scene.Frames; frame++)
                {
                    sample.Prepare(frame);
#if OSM_KERNEL_SCAN_PROBE
                    long before = Runtime.SceneSystem.Kernel.KernelScanProbe.Count;
                    sample.Execute();
                    long looked = Runtime.SceneSystem.Kernel.KernelScanProbe.Count - before;
                    looks.Append(source).Append(',').Append(scene.Id).Append(',').Append(frame).Append(',').Append(looked).Append(',')
                        .Append(scene.Looks[frame]).Append('\n');
#else
                    sample.Execute();
#endif
                }

                error += sample.EndError();
                ok &= error.Length == 0;
                text.Append(source).Append(',').Append(scene.Id).Append(',').Append(scene.Frames).Append(',').Append(alive).Append(',')
                    .Append(ready).Append(',').Append(sample.Alive).Append(',').Append(sample.CountSettled()).Append(',')
                    .Append(port.Held.Count).Append(',').Append(port.Effects).Append(',').Append(port.Hash.ToString("x16")).Append(',')
                    .Append(error.Trim()).Append('\n');
            }

            File.WriteAllText(path, text.ToString());
#if OSM_KERNEL_SCAN_PROBE
            File.WriteAllText(looksPath, looks.ToString());
#endif
            return ok;
        }
    }
}
