#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.SceneKernelCost
{
    /// <summary>
    /// 段 1 の費用の道具の入口。
    /// d2 DEFS … 14 場面 × 見る順の 2 方向。効果の列の hash、決定の記録の hash、終わりの状態の hash、frame ごとの見た回数を 1 行ずつ出す。
    /// looks … L1 の形（1 つの親と n - 1 の子）の 64・128・256 個体の撤去で、個体を見た回数を出す。
    /// timing DEFS OUT.csv ROTATION … 所要の run を 1 回。場面ごとの中央値を標準出力へ出す。
    /// </summary>
    internal static class RecheckCostProgram
    {
        private static int Main(string[] args)
        {
            switch (args[0])
            {
                case "d2": return D2(CostScenes.All(File.ReadAllLines(args[1])));
                case "looks": return Looks();
                case "timing": return Timing(CostScenes.All(File.ReadAllLines(args[1])), args[2], int.Parse(args[3], CultureInfo.InvariantCulture));
                default: return 2;
            }
        }

        private static string StateHash(SceneKernel kernel)
        {
            ulong h = 14695981039346656037UL;
            foreach (char ch in KernelSnapshot.Take(kernel, Array.Empty<KernelInstance>()).Text)
            {
                h = unchecked((h ^ ch) * 1099511628211UL);
            }

            return h.ToString("x16");
        }

        /// <summary>場面を 1 回流す。戻りは、frame ごとの見た回数。</summary>
        private static long[] Play(CostScene scene, bool backward, out RecordingPort port, out CostSample sample, out string error)
        {
            port = new RecordingPort();
#if OSM_KERNEL_DECISION_PROBE
            KernelDecisionProbe.Hash = 14695981039346656037UL;
#endif
            sample = new CostSample(scene, port, backward);
            int alive = sample.Alive;
            error = alive == scene.AliveBefore && sample.CountReady() == alive ? "" : "start ";
            var looks = new long[scene.Frames];
            for (int frame = 0; frame < scene.Frames; frame++)
            {
                sample.Prepare(frame);
#if OSM_KERNEL_SCAN_PROBE
                long before = KernelScanProbe.Count;
                sample.Execute();
                looks[frame] = KernelScanProbe.Count - before;
#else
                sample.Execute();
#endif
            }

            error = (error + sample.EndError()).Trim();
            return looks;
        }

        private static int D2(List<CostScene> scenes)
        {
            bool ok = true;
            foreach (CostScene scene in scenes)
            {
                foreach (bool backward in new[] { false, true })
                {
                    long[] looks = Play(scene, backward, out RecordingPort port, out CostSample sample, out string error);
                    ok &= error.Length == 0;
                    ulong decisions = 0;
#if OSM_KERNEL_DECISION_PROBE
                    decisions = KernelDecisionProbe.Hash;
#endif
                    Console.WriteLine("D2 " + scene.Id + " dir=" + (backward ? "backward" : "forward") + " effects=" + port.Effects
                        + " effects_hash=" + port.Hash.ToString("x16") + " decisions=" + decisions.ToString("x16")
                        + " state=" + StateHash(sample.Kernel) + " alive=" + sample.Alive + " settled=" + sample.CountSettled()
                        + " held=" + port.Held.Count + " error=[" + error + "]");
                    Console.WriteLine("LOOKS " + scene.Id + " dir=" + (backward ? "backward" : "forward") + " total=" + looks.Sum()
                        + " frames=" + string.Join(";", looks) + " base=" + string.Join(";", scene.Looks));
                }
            }

            Console.WriteLine("RESULT d2 ok=" + ok);
            return ok ? 0 : 1;
        }

        private static int Looks()
        {
            foreach (int n in new[] { 64, 128, 256 })
            {
                var rows = new List<KernelDefinition>();
                for (int i = 0; i < n; i++)
                {
                    rows.Add(i == 0 ? new KernelDefinition("N0", null, KernelChildKind.Root) : new KernelDefinition("N" + i, "N0", KernelChildKind.OnDemand));
                }

                var scene = new CostScene
                {
                    Id = "L1x" + n, Definitions = new KernelDefinitions(rows), Population = rows.Select(r => r.Name).ToArray(),
                    Removes = new[] { "N0" }, AliveBefore = n, AliveAfter = 0, Looks = new long[1], Samples = 1,
                };
                foreach (bool backward in new[] { false, true })
                {
                    long[] looks = Play(scene, backward, out _, out _, out string error);
                    Console.WriteLine("LOOKS fan n=" + n + " dir=" + (backward ? "backward" : "forward") + " looks=" + looks[0] + " error=[" + error + "]");
                }
            }

            return 0;
        }

        private static int Timing(List<CostScene> scenes, string outPath, int rotation)
        {
            var runner = new CostRunner(scenes, rotation);
            while (runner.Step())
            {
            }

            runner.WriteCsv(outPath, "recheck", "dotnet", rotation);
            var points = new Dictionary<string, List<CostPoint>>();
            var errors = new List<string>();
            foreach (string line in File.ReadAllLines(outPath).Skip(1))
            {
                string[] c = line.Split(',');
                if (c[15].Length > 0) errors.Add(c[4] + " sample=" + c[5] + " frame=" + c[6] + " " + c[15]);
                int sampleIndex = int.Parse(c[5], CultureInfo.InvariantCulture);
                if (sampleIndex < 0) continue;
                if (!points.TryGetValue(c[4], out List<CostPoint>? list)) points[c[4]] = list = new List<CostPoint>();
                double ms = long.Parse(c[7], CultureInfo.InvariantCulture) * 1000.0 / long.Parse(c[8], CultureInfo.InvariantCulture);
                list.Add(new CostPoint(sampleIndex, int.Parse(c[6], CultureInfo.InvariantCulture), ms, int.Parse(c[9], CultureInfo.InvariantCulture)));
            }

            var text = new StringBuilder();
            foreach (CostScene s in scenes)
            {
                CostSummary x = CostStatistics.Summarize(points[s.Id], s.LineMs);
                text.Append("TIMING ").Append(s.Id).Append(" median_ms=").Append(x.MedianMs.ToString("F4", CultureInfo.InvariantCulture))
                    .Append(" median_frame=").Append(x.MedianFrame).Append(" p95_ms=").Append(x.P95Ms.ToString("F4", CultureInfo.InvariantCulture))
                    .Append(" max_ms=").Append(x.MaxMs.ToString("F4", CultureInfo.InvariantCulture)).Append(" samples=").Append(x.Samples).Append('\n');
            }

            Console.Write(text.ToString());
            Console.WriteLine("RESULT timing errors=" + errors.Count + (errors.Count > 0 ? " first=" + errors[0] : ""));
            return errors.Count == 0 ? 0 : 1;
        }
    }
}
