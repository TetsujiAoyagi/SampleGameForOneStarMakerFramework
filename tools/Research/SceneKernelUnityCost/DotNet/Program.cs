#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace OneStarMaker.SceneKernelCost
{
    /// <summary>
    /// .NET の入口。
    /// correctness DEFS SOURCE OUT / timing DEFS SOURCE OUT / analyze DEFS EVIDENCE FIRST_LAUNCH
    /// </summary>
    internal static class Program
    {
        private static int Main(string[] args)
        {
            List<CostScene> scenes = CostScenes.All(File.ReadAllLines(args[1]));
            switch (args[0])
            {
                case "correctness":
                    return CostCorrectness.Run(scenes, args[2], Path.Combine(args[3], "correctness-dotnet.csv"),
                        Path.Combine(args[3], "looks-dotnet.csv")) ? 0 : 1;
                case "timing":
                    var runner = new CostRunner(scenes, 0);
                    while (runner.Step())
                    {
                    }

                    runner.WriteCsv(Path.Combine(args[3], "timing-dotnet-1.csv"), args[2], "dotnet", 1);
                    return 0;
                case "analyze":
                    return Analyze(scenes, args[2], int.Parse(args[3], CultureInfo.InvariantCulture));
                default:
                    return 2;
            }
        }

        // ── 答えの写し（§2.4 の表） ─────────────────────────────────────

        private sealed class Launch
        {
            internal string Name = "";
            internal readonly Dictionary<string, List<CostPoint>> Points = new Dictionary<string, List<CostPoint>>();
            internal readonly List<string> Errors = new List<string>();
            /// <summary>L の、始めは全部 Ready だったのに、1 回の呼び出しで終わらなかったか例外になった標本。</summary>
            internal readonly List<string> Broken = new List<string>();
        }

        private static Launch Read(string path, List<CostScene> scenes)
        {
            var launch = new Launch { Name = Path.GetFileNameWithoutExtension(path) };
            string[] lines = File.ReadAllLines(path);
            if (lines[0] != CostRunner.Header) throw new InvalidDataException(path);
            foreach (string line in lines.Skip(1))
            {
                string[] c = line.Split(',');
                int sample = int.Parse(c[5], CultureInfo.InvariantCulture);
                string error = c[15];
                if (error.Length > 0)
                {
                    string what = launch.Name + " " + c[4] + " sample=" + sample + " frame=" + c[6] + " " + error;
                    if (c[4][0] == 'L' && c[10] == "256" && c[11] == "256") launch.Broken.Add(what);
                    else launch.Errors.Add(what);
                }

                if (sample < 0) continue;
                if (!launch.Points.TryGetValue(c[4], out List<CostPoint>? points)) launch.Points[c[4]] = points = new List<CostPoint>();
                double ms = long.Parse(c[7], CultureInfo.InvariantCulture) * 1000.0 / long.Parse(c[8], CultureInfo.InvariantCulture);
                points.Add(new CostPoint(sample, int.Parse(c[6], CultureInfo.InvariantCulture), ms, int.Parse(c[9], CultureInfo.InvariantCulture)));
            }

            foreach (CostScene s in scenes)
            {
                int rows = launch.Points.TryGetValue(s.Id, out List<CostPoint>? p) ? p.Count : 0;
                if (rows != s.Samples * s.Frames) launch.Errors.Add(launch.Name + " " + s.Id + " 行の数 " + rows);
            }

            return launch;
        }

        private static double Middle(IEnumerable<double> three) => three.OrderBy(x => x).ElementAt(1);

        private static string F(double ms) => ms.ToString("F4", CultureInfo.InvariantCulture);

        private static int Analyze(List<CostScene> scenes, string dir, int first)
        {
            var problems = new List<string>();

            // 正しさ: 照合値、生存数、3 つの実行環境の hash。
            foreach (string line in File.ReadAllLines(Path.Combine(dir, "looks-dotnet.csv")).Skip(1))
            {
                string[] c = line.Split(',');
                if (c[3] != c[4]) problems.Add("照合値が違う: " + line);
            }

            string[] reference = File.ReadAllLines(Path.Combine(dir, "correctness-dotnet.csv"));
            foreach (string env in new[] { "dotnet", "editor", "player" })
            {
                string path = Path.Combine(dir, "correctness-" + env + ".csv");
                string[] lines = File.Exists(path) ? File.ReadAllLines(path) : Array.Empty<string>();
                if (!lines.SequenceEqual(reference)) problems.Add("正しさの run が .NET と違う: " + env);
                if (lines.Skip(1).Any(l => !l.EndsWith(",", StringComparison.Ordinal))) problems.Add("正しさの run の誤り: " + env);
            }

            string settings = Path.Combine(dir, "settings-check.txt");
            if (!File.Exists(settings) || File.ReadAllLines(settings)[0] != "OK") problems.Add("設定が D3 と違う");

            Launch[] launches = Enumerable.Range(first, 3)
                .Select(i => Read(Path.Combine(dir, "timing-player-" + i + ".csv"), scenes)).ToArray();
            foreach (Launch l in launches) problems.AddRange(l.Errors);

            var table = new StringBuilder("env,launch,scene,line_ms,median_ms,median_frame,p95_ms,p95_frame,max_ms,first_ms,over_line,with_gc,samples\n");
            void Rows(Launch l)
            {
                foreach (CostScene s in scenes)
                {
                    CostSummary x = CostStatistics.Summarize(l.Points[s.Id], s.LineMs);
                    table.Append(l.Name.Replace("timing-", "").Replace("-", ",")).Append(',').Append(s.Id).Append(',')
                        .Append(s.LineMs.ToString(CultureInfo.InvariantCulture)).Append(',').Append(F(x.MedianMs)).Append(',').Append(x.MedianFrame)
                        .Append(',').Append(F(x.P95Ms)).Append(',').Append(x.P95Frame).Append(',').Append(F(x.MaxMs)).Append(',').Append(F(x.FirstMs))
                        .Append(',').Append(x.OverLine).Append(',').Append(x.WithCollection).Append(',').Append(x.Samples).Append('\n');
                }
            }

            foreach (string env in new[] { "dotnet", "editor" })
            {
                string path = Path.Combine(dir, "timing-" + env + "-1.csv");
                if (File.Exists(path)) Rows(Read(path, scenes));
            }

            var report = new StringBuilder();
            bool medianOver = false;
            bool p95Over = false;
            string[] broken = launches.SelectMany(l => l.Broken).ToArray();
            if (problems.Count == 0 && broken.Length == 0)
            {
                foreach (Launch l in launches) Rows(l);
                report.Append("scene,line_ms,median_ms,p95_ms,median_margin_percent,p95_margin_percent\n");
                foreach (CostScene s in scenes)
                {
                    CostSummary[] three = launches.Select(l => CostStatistics.Summarize(l.Points[s.Id], s.LineMs)).ToArray();
                    double median = Middle(three.Select(x => x.MedianMs));
                    double p95 = Middle(three.Select(x => x.P95Ms));
                    bool judged = s.LineMs > 0;
                    medianOver |= judged && median > s.LineMs;
                    p95Over |= judged && p95 > s.LineMs;
                    string Margin(double v) => judged ? ((s.LineMs - v) / s.LineMs * 100).ToString("F1", CultureInfo.InvariantCulture) : "";
                    report.Append(s.Id).Append(',').Append(s.LineMs.ToString(CultureInfo.InvariantCulture)).Append(',').Append(F(median)).Append(',')
                        .Append(F(p95)).Append(',').Append(Margin(median)).Append(',').Append(Margin(p95)).Append('\n');
                }
            }

            // 設定の違いは行 1 の条件でもあるので、行 1 は設定が合う時だけ当てる。
            bool settingsOk = !problems.Contains("設定が D3 と違う");
            string answer = broken.Length > 0 && settingsOk ? "規模の約束の破れ"
                : problems.Count > 0 || broken.Length > 0 ? "測れない"
                : medianOver ? "線の外"
                : !p95Over ? "線の内"
                : "割れ";
            string suffix = "-from" + first;
            File.WriteAllText(Path.Combine(dir, "launches" + suffix + ".csv"), table.ToString());
            File.WriteAllText(Path.Combine(dir, "answer" + suffix + ".txt"),
                "答え: " + answer + "\n" + string.Join("\n", broken.Concat(problems).Take(50)) + "\n" + report);
            Console.WriteLine(File.ReadAllText(Path.Combine(dir, "answer" + suffix + ".txt")));
            return 0;
        }
    }
}
