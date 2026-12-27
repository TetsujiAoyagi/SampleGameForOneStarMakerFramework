#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using OneStarMaker.Tests.SceneSystem.KernelComparison;

namespace OneStarMaker.SceneKernelOfflineTests
{
    /// <summary>
    /// K1b の台本の生成（HANDOFF §2.3 の「台本の生成」）。today の変種で再入の無い 4 シナリオを探索し、遷移の種類
    /// （入力の種類、相手の段、その遷移で使った変種の表の行の記号）ごとに、写せる候補の中で最短（次に入力の列の辞書順）の
    /// 列を 1 本選び、台本の歩の語彙に写して Core/GeneratedCases.cs に書く。
    /// 候補は探索の幅優先の木の経路である（同じ状態に後から着いた経路は展開しないので、候補に入らない）。
    /// 写し方: 台本は UI を付ける（ViewIn・ViewOut は段として握る）ので、同期の段は ScopeRelease だけである。
    /// ScopeRelease の Complete は、開始した歩の直後の歩の時だけ削り、解放の失敗はその開始の歩の前の Arm（同期に終える）に写す。
    /// 開始と Complete の間に別の入力が挟まる経路は写せない候補で、写せる候補の無い種類は「比べていない」に書く。
    /// 最後の歩で始まった ScopeRelease は、比べる側では開始の中で終わる（狙った遷移の後なので候補から外さない）。
    /// </summary>
    internal static class KernelScriptGenerator
    {
        internal static readonly string[] Scenarios = { "single_plain", "ondemand_exit_plain", "required_plain", "chain_plain" };

        /// <summary>K2b の仮配線の台本: 既定の中核（default）で探索する 5 シナリオ。</summary>
        internal static readonly string[] WiringScenarios = { "single_plain", "ondemand_exit_plain", "required_plain", "chain_plain", "addchild" };

        internal const string FileRelative = "unity/Assets/OneStarMaker/Tests/Scene/KernelComparison/Core/GeneratedCases.cs";

        /// <summary>遷移の種類の前半（入力の種類と相手の段）。歩を当てる前の port から作る。</summary>
        internal static string KindHead(FakeKernelPort p, in Ev e)
        {
            switch (e.Kind)
            {
                case EvKind.Complete:
                    return "Complete " + e.Stage + "." + e.Result;
                case EvKind.Dispose:
                    return "Dispose";
                case EvKind.Add:
                {
                    PortInstance? latest = null;
                    foreach (PortInstance x in p.Instances)
                    {
                        if (x.Name == e.Name && !x.IsEnded) latest = x;
                    }

                    return "Add " + (latest == null ? "none" : StageOf(p, latest));
                }
                default:
                {
                    PortInstance? x = p.FindCanon(e.Instance);
                    return e.Kind + " " + (x == null ? "none" : StageOf(p, x));
                }
            }
        }

        private static string StageOf(FakeKernelPort p, PortInstance x)
        {
            string state = x.States.Count == 0 ? "None" : x.States[x.States.Count - 1].ToString();
            var stages = p.Pending.Where(ps => ps.InstanceId == x.Id).Select(ps => ps.Stage.ToString()).ToList();
            return state + (x.IsClosed ? "/closed" : "") + "/" + (stages.Count == 0 ? "idle" : string.Join("+", stages));
        }

        /// <summary>歩 e が、節 n の最後の歩で始まった 1 つの ScopeRelease を完了させるか。</summary>
        internal static bool Completes(in KernelExplorer.Node n, in Ev e)
            => n.GenOpen >= 0 && e.Kind == EvKind.Complete && e.Stage == KernelStage.ScopeRelease && e.Instance == n.GenOpen;

        internal sealed class Best
        {
            internal readonly Ev[] Path;
            internal readonly string[] Text;

            internal Best(Ev[] path, string[] text)
            {
                Path = path;
                Text = text;
            }
        }

        /// <summary>1 つのシナリオの探索の間に、遷移の種類ごとの最良の候補を集める（探索の直列の部分から呼ぶ）。</summary>
        internal sealed class Collector
        {
            internal readonly ScenarioSpec Spec;
            internal readonly SortedDictionary<string, Best> BestOf = new SortedDictionary<string, Best>(StringComparer.Ordinal);
            internal readonly SortedSet<string> Seen = new SortedSet<string>(StringComparer.Ordinal);

            internal Collector(ScenarioSpec spec)
            {
                Spec = spec;
            }

            internal void Offer(List<KernelExplorer.Node> nodes, int parent, KernelExplorer.Successor s)
            {
                if (s.Kind == null) return;
                Seen.Add(s.Kind);
                KernelExplorer.Node n = nodes[parent];
                bool mappable = !n.GenDoomed && (n.GenOpen == -1 || Completes(n, s.Event));
                if (!mappable) return;
                int length = n.Depth + 1;
                if (BestOf.TryGetValue(s.Kind, out Best? b) && b.Path.Length < length) return;
                Ev[] path = new Ev[length];
                for (int i = parent; nodes[i].Parent >= 0; i = nodes[i].Parent) path[nodes[i].Depth - 1] = nodes[i].Event;
                path[length - 1] = s.Event;
                string[] text = path.Select(e => e.Describe(Spec.Definitions)).ToArray();
                if (b != null && b.Path.Length == length && Compare(text, b.Text) >= 0) return;
                BestOf[s.Kind] = new Best(path, text);
            }

            private static int Compare(string[] a, string[] b)
            {
                for (int i = 0; i < Math.Min(a.Length, b.Length); i++)
                {
                    int c = string.CompareOrdinal(a[i], b[i]);
                    if (c != 0) return c;
                }

                return a.Length.CompareTo(b.Length);
            }
        }

        /// <summary>4 シナリオを today で探索して集める。探索が PASS でなければ、その理由を返す。</summary>
        internal static (List<Collector> Collectors, string? Error) Collect(Func<string, ExploreResult?>? alreadyRun = null, bool wiring = false)
        {
            var list = new List<Collector>();
            foreach (string id in wiring ? WiringScenarios : Scenarios)
            {
                ScenarioSpec spec = KernelScenarios.All().First(s => s.Id == id);
                if (!wiring) spec = spec.AsToday();
                var c = new Collector(spec);
                ExploreResult r = KernelExplorer.Explore(spec, c);
                if (r.Status != "PASS") return (list, id + " の探索が " + r.Status + ": " + r.Violation);
                list.Add(c);
            }

            return (list, null);
        }

        // ── 台本への写し ───────────────────────────────────────────

        private static string Label(KernelDefinitions defs, int canon) => defs.NameOf(canon / 1000) + "#" + canon % 1000;

        /// <summary>入力の列を、台本の歩（C# の式）の列に写す。</summary>
        internal static List<string> MapSteps(KernelDefinitions defs, Ev[] path)
        {
            // 削る歩（直前の歩で始まった ScopeRelease の Complete）と、その開始の歩（削った歩が続けば、その先頭）。
            var anchorOf = new int[path.Length];
            var dropped = new bool[path.Length];
            for (int i = 0; i < path.Length; i++)
            {
                anchorOf[i] = i;
                if (i > 0 && path[i].Kind == EvKind.Complete && path[i].Stage == KernelStage.ScopeRelease)
                {
                    dropped[i] = true;
                    anchorOf[i] = anchorOf[i - 1];
                }
            }

            var armsBefore = new List<string>[path.Length];
            for (int i = 0; i < path.Length; i++) armsBefore[i] = new List<string>();
            for (int i = 0; i < path.Length; i++)
            {
                if (dropped[i] && path[i].Result == KernelStageResult.ReleaseFailed)
                {
                    armsBefore[anchorOf[i]].Add("ScriptText.OnStage(\"" + Label(defs, path[i].Instance)
                                                + "\", KernelStage.ScopeRelease, ArmActionKind.CompleteSync, \"\", KernelStageResult.ReleaseFailed)");
                }
            }

            var steps = new List<string>();
            for (int i = 0; i < path.Length; i++)
            {
                steps.AddRange(armsBefore[i]);
                if (dropped[i]) continue;
                Ev e = path[i];
                steps.Add(e.Kind switch
                {
                    EvKind.Add => "ScriptStep.Add(\"" + defs.NameOf(e.Name) + "\")",
                    EvKind.AddChild => "ScriptStep.AddChild(\"" + Label(defs, e.Instance) + "\", \"" + defs.NameOf(e.Name) + "\")",
                    EvKind.Remove => "ScriptStep.Remove(\"" + Label(defs, e.Instance) + "\")",
                    EvKind.Withdraw => "ScriptStep.Withdraw(\"" + Label(defs, e.Instance) + "\", 0)",
                    EvKind.Dispose => "ScriptStep.Dispose",
                    _ => "ScriptStep.Complete(\"" + Label(defs, e.Instance) + "\", KernelStage." + e.Stage + ", KernelStageResult." + e.Result + ")",
                });
            }

            return steps;
        }

        private static string DefsText(KernelDefinitions defs)
        {
            var items = new List<string>();
            for (int i = 0; i < defs.Count; i++)
            {
                int parent = defs.ParentOf(i);
                string kind = defs.KindOf(i) switch
                {
                    KernelChildKind.Required => "req",
                    KernelChildKind.Incremental => "inc",
                    KernelChildKind.OnDemand => "dem",
                    _ => "",
                };
                items.Add("\"" + (parent < 0 ? defs.NameOf(i) : defs.NameOf(i) + ":" + defs.NameOf(parent) + ":" + kind) + "\"");
            }

            return string.Join(", ", items);
        }

        private static string Short(string scenario) => scenario.Replace("_plain", "");

        private static string Quote(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

        /// <summary>生成した台本の file の中身（改行は LF）。</summary>
        internal static string Render(List<Collector> collectors, bool wiring = false)
        {
            var sb = new StringBuilder();
            sb.Append("#nullable enable\n\n");
            sb.Append("// 生成した台本（HANDOFF K1b §2.3 の「台本の生成」）。手で編集しない。\n");
            sb.Append("// 作り直し: dotnet run --project tools/SceneKernelOfflineTests -c Release -- " + (wiring ? "--write-wiring <file>" : "--write-generated") + "\n");
            sb.Append("// 各台本の GeneratedTarget は「シナリオ|入力の種類 相手の段|行の記号|state=最後の歩の直前の中核の状態の hash」で、最後の歩が狙った遷移である。\n");
            sb.Append("// その後に「|on=最後の歩の相手（Add は名前、AddChild は 親>名前、他は世代つきの個体、Dispose は -）」が続く。\n");
            sb.Append("// 狙いが同期の段の Complete（台本では削った歩）なら、末尾に「|sync=最後の歩の中で終える同期の段の 個体 段.結果 の列」が付く。\n\n");
            sb.Append("using OneStarMaker.Runtime.SceneSystem.Kernel;\n\n");
            sb.Append("namespace OneStarMaker.Tests.SceneSystem.KernelComparison\n{\n");
            sb.Append("    internal static class " + (wiring ? "KernelWiringGeneratedCases" : "GeneratedCases") + "\n    {\n");
            sb.Append("        internal static ComparisonScript[] All() => new ComparisonScript[]\n        {\n");
            var notCompared = new List<string>();
            foreach (Collector c in collectors)
            {
                KernelDefinitions defs = c.Spec.Definitions;
                int n = 0;
                foreach (string kind in c.Seen)
                {
                    string target = c.Spec.Id + "|" + kind;
                    if (!c.BestOf.TryGetValue(kind, out Best? b))
                    {
                        notCompared.Add(target + "|同期の段の間に入力が挟まる");
                        continue;
                    }

                    // 台本の最後の歩に写る入力（削った Complete が続けば、その開始の歩）の直前の、中核の状態。
                    int anchor = b.Path.Length - 1;
                    while (anchor > 0 && b.Path[anchor].Kind == EvKind.Complete && b.Path[anchor].Stage == KernelStage.ScopeRelease) anchor--;
                    (SceneKernel k, FakeKernelPort p) = KernelExplorer.Replay(c.Spec, b.Path, anchor, false);
                    target += "|state=" + StateHash(k, p.EndedCores());
                    target += "|on=" + ObjectOf(defs, b.Path[anchor]);
                    if (anchor < b.Path.Length - 1)
                    {
                        // 削った Complete（最後の歩の中で adapter が終える同期の段）の個体と結果を、終える順に。
                        target += "|sync=" + string.Join(";", b.Path.Skip(anchor + 1)
                            .Select(e => Label(defs, e.Instance) + " " + e.Stage + "." + e.Result));
                    }

                    List<string> steps = MapSteps(defs, b.Path);
                    string id = (wiring ? "kw_" : "gen_") + Short(c.Spec.Id) + "_" + n.ToString("D3");
                    n++;
                    string rows = kind.Substring(kind.LastIndexOf('|') + 1);
                    string mark = rows == "-" ? "—" : string.Join(" ", rows.Split(' ').Select(Variants.DeltaOfRow).Distinct());
                    sb.Append("            new ComparisonScript(").Append(Quote(id)).Append(",\n");
                    sb.Append("                ScriptText.Defs(").Append(DefsText(defs)).Append("),\n");
                    sb.Append("                ScriptText.Steps(\n");
                    for (int i = 0; i < steps.Count; i++)
                    {
                        sb.Append("                    ").Append(steps[i]).Append(i + 1 < steps.Count ? ",\n" : "),\n");
                    }

                    sb.Append("                ").Append(steps.Count - 1).Append(", true, ").Append(Quote(mark)).Append(", ")
                        .Append(Quote(target)).Append("),\n");
                }
            }

            sb.Append("        };\n\n");
            sb.Append("        /// <summary>写せる候補の無かった遷移の種類と理由（答えの表の「比べていない」）。</summary>\n");
            sb.Append("        internal static readonly string[] NotCompared =\n        {\n");
            foreach (string s in notCompared) sb.Append("            ").Append(Quote(s)).Append(",\n");
            sb.Append("        };\n    }\n}\n");
            return sb.ToString();
        }

        /// <summary>中核の写し（KernelSnapshot）の FNV-1a の 64 bit（16 桁の 16 進）。</summary>
        internal static string StateHash(SceneKernel kernel, IEnumerable<KernelInstance> ended)
        {
            ulong h = 14695981039346656037UL;
            foreach (char ch in KernelSnapshot.Take(kernel, ended).Text)
            {
                h ^= ch;
                h *= 1099511628211UL;
            }

            return h.ToString("x16");
        }

        internal static string RepoRoot()
        {
            string? dir = AppContext.BaseDirectory;
            // 台本を作り直す時も存在し、CI の入力に含まれる csproj を目印にする。
            while (dir != null && !File.Exists(Path.Combine(dir, "tools", "SceneKernelOfflineTests", "SceneKernelOfflineTests.csproj")))
                dir = Path.GetDirectoryName(dir);
            if (dir == null) throw new InvalidOperationException("repo の root が見つからない: " + AppContext.BaseDirectory);
            return dir;
        }

        internal static string FilePath() => Path.Combine(RepoRoot(), FileRelative);

        /// <summary>gen-sync: commit した file が、今の探索から作り直した物と（改行を LF に揃えて）一致するか。</summary>
        internal static string? Sync(List<Collector> collectors)
        {
            string path = FilePath();
            if (!File.Exists(path)) return "生成した台本の file が無い: " + FileRelative;
            string onDisk = File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n");
            string fresh = Render(collectors);
            if (onDisk == fresh) return null;
            string[] a = onDisk.Split('\n');
            string[] b = fresh.Split('\n');
            for (int i = 0; i < Math.Max(a.Length, b.Length); i++)
            {
                string x = i < a.Length ? a[i] : "(無し)";
                string y = i < b.Length ? b[i] : "(無し)";
                if (x != y) return "生成した台本が今の探索と食い違う（" + (i + 1) + " 行目）\n    file:  " + x + "\n    fresh: " + y;
            }

            return "生成した台本が今の探索と食い違う";
        }

        /// <summary>
        /// gen-reach: 生成した台本を today の中核の adapter で再生し、最後の歩まで全部出せて、最後の歩の直前の中核の状態が
        /// 探索の経路のその時点の状態と同じで（写しが入力の順を変えていない）、最後の歩が狙った入力の種類で、
        /// 最後の歩の相手が探索の入力の相手と同じで、最後の歩で使った行の記号が狙った物を含み、狙いが同期の段の Complete なら最後の歩の中で adapter が終えた同期の段が
        /// 狙いの個体・結果と同じ順で合う事を確かめる。食い違いの一覧を返す。
        /// </summary>
        internal static List<string> Reach(bool wiring = false)
        {
            var errors = new List<string>();
            foreach (ComparisonScript script in wiring ? KernelWiringGeneratedCases.All() : GeneratedCases.All())
            {
                string target = script.GeneratedTarget ?? "";
                string[] parts = target.Split('|');
                bool syncTarget = parts.Length > 1 && parts[1].StartsWith("Complete ScopeRelease", StringComparison.Ordinal);
                if (parts.Length != (syncTarget ? 6 : 5) || !parts[3].StartsWith("state=", StringComparison.Ordinal)
                    || !parts[4].StartsWith("on=", StringComparison.Ordinal)
                    || (syncTarget && !parts[5].StartsWith("sync=", StringComparison.Ordinal)))
                {
                    errors.Add(script.Id + ": 狙った遷移の形が違う: " + target);
                    continue;
                }

                var recorder = new RowRecorder();
                var driver = wiring ? new KernelDriver(script) : new KernelDriver(script, Variants.Today(null, recorder));
                int last = script.Steps.Length - 1;
                string? stop = driver.RunRange(0, last);
                if (stop != null)
                {
                    errors.Add(script.Id + ": 最後の歩の前で出せなくなった: " + stop);
                    continue;
                }

                string state = StateHash(driver.Kernel, driver.EndedInstances);
                if ("state=" + state != parts[3])
                {
                    errors.Add(script.Id + ": 最後の歩の直前の中核の状態が、探索の経路と違う（" + state + " / " + parts[3] + "）");
                    continue;
                }

                recorder.Rows.Clear();
                driver.SyncCompleted.Clear();
                stop = driver.RunRange(last, last + 1);
                if (stop != null)
                {
                    errors.Add(script.Id + ": 最後の歩を出せない: " + stop);
                    continue;
                }

                ScriptStep step = script.Steps[last];
                string head = parts[1];
                string on = parts[4].Substring("on=".Length);
                if (ObjectOf(step) != on)
                {
                    errors.Add(script.Id + ": 最後の歩の相手が狙いと違う: " + step.Text + " / on=" + on);
                    continue;
                }

                if (syncTarget)
                {
                    string? syncError = SyncMismatch(parts[5].Substring("sync=".Length).Split(';'), driver.SyncCompleted);
                    if (syncError != null)
                    {
                        errors.Add(script.Id + ": " + syncError);
                        continue;
                    }
                }

                bool kindOk = syncTarget
                    || (head.StartsWith("Complete ", StringComparison.Ordinal)
                        ? step.Kind == ScriptStepKind.Complete && head == "Complete " + step.Stage + "." + step.Result
                        : head.StartsWith(step.Kind + " ", StringComparison.Ordinal) || head == step.Kind.ToString());
                if (!kindOk)
                {
                    errors.Add(script.Id + ": 最後の歩が狙った入力の種類でない: " + step.Text + " / " + head);
                    continue;
                }

                if (parts[2] != "-")
                {
                    string[] missing = parts[2].Split(' ').Where(r => !recorder.Rows.Contains(r)).ToArray();
                    if (missing.Length > 0) errors.Add(script.Id + ": 最後の歩で行の記号に届かない: " + string.Join(" ", missing));
                }
            }

            return errors;
        }

        /// <summary>
        /// 削った Complete（探索の経路の、最後の歩の後の同期の段の完了）が、最後の歩の中で adapter が終えた同期の段に、
        /// 同じ個体・段・結果で同じ順に在るか（adapter はそれ以外の同期の段も終えうるので、部分列で照らす）。
        /// </summary>
        /// <summary>探索の入力の相手（台本の歩の写しとは別に、Ev から作る）。</summary>
        private static string ObjectOf(KernelDefinitions defs, in Ev e) => e.Kind switch
        {
            EvKind.Add => defs.NameOf(e.Name),
            EvKind.AddChild => Label(defs, e.Instance) + ">" + defs.NameOf(e.Name),
            EvKind.Dispose => "-",
            _ => Label(defs, e.Instance),
        };

        /// <summary>台本の歩の相手（<see cref="ObjectOf(KernelDefinitions, in Ev)"/> と同じ形）。</summary>
        private static string ObjectOf(ScriptStep step) => step.Kind switch
        {
            ScriptStepKind.Add => step.Name,
            ScriptStepKind.AddChild => step.Label + ">" + step.Name,
            ScriptStepKind.Dispose => "-",
            _ => step.Label,
        };

        private static string? SyncMismatch(string[] wanted, List<string> done)
        {
            int j = 0;
            foreach (string w in wanted)
            {
                while (j < done.Count && done[j] != w) j++;
                if (j == done.Count)
                {
                    return "最後の歩で同期の段が狙いのとおりに終わらない: 狙い " + string.Join(";", wanted)
                           + " / 実際 " + (done.Count == 0 ? "(無し)" : string.Join(";", done));
                }

                j++;
            }

            return null;
        }
    }
}
