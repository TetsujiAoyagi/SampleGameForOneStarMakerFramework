#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.SceneKernelOfflineTests
{
    /// <summary>
    /// Scene の寿命の中核（Runtime/SceneSystem/Kernel）の検査。引数なしで全部を流す。
    /// 出力: 検査ごとに 1 行（PASS / FAIL / INCOMPLETE と検査の id）、FAIL の次に違反と反例の手順、最後に TOTAL。
    /// 終了コードは全部が PASS の時だけ 0。`--only &lt;id&gt;`（繰り返し可）で検査を選ぶ。
    /// `--group k1a|k1a-incremental|k1a-chain|k1a-grid|k1b|k1b-grid-abandon|k1b-siblings|k2a|k2a-late|k2a-never|k2a-never-grid|k2a-wide` で検査の群を選ぶ（CI が job を分けるため。どの検査もちょうど 1 つの群に入る）。
    /// k2a-wide は所要が長いので、この群を選んだ時だけ流す（引数なしの run と CI には入らない）。
    /// `--list` は選ばれる検査の id だけを出して、検査を流さない。
    /// </summary>
    internal static class Program
    {
        private static int _pass;
        private static int _fail;
        private static int _incomplete;

        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            var only = new HashSet<string>();
            string? group = null;
            bool listOnly = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--only" && i + 1 < args.Length) only.Add(args[++i]);
                else if (args[i] == "--group" && i + 1 < args.Length && Array.IndexOf(Groups, args[i + 1]) >= 0) group = args[++i];
                else if (args[i] == "--list") listOnly = true;
                else if (args[i] == "--dump-kernel" && i + 1 < args.Length)
                {
                    // K1b の台本を中核の adapter で流し、写しを出す（原因を絞る時だけ使う。検査ではない）。
                    // 2 つ目の引数は default（既定）・today・delta-<Δ>。省けば default。
                    string script = args[++i];
                    string which = i + 1 < args.Length ? args[++i] : "default";
                    var rows = new OneStarMaker.Tests.SceneSystem.KernelComparison.RowRecorder();
                    KernelContractVariant? v = which == "default" ? (KernelContractVariant?)null
                        : OneStarMaker.Tests.SceneSystem.KernelComparison.Variants.Today(which == "today" ? null : which.Substring(6), rows);
                    Console.Write(OneStarMaker.Tests.SceneSystem.KernelComparison.KernelDriver
                        .Run(OneStarMaker.Tests.SceneSystem.KernelComparison.ComparisonCases.ById(script), v).Dump());
                    Console.WriteLine("rows: " + string.Join(" ", rows.Rows));
                    return 0;
                }
                else if (args[i] == "--write-generated")
                {
                    // 生成した台本の file を作り直す（HANDOFF K1b §2.3 の「台本の生成」）。
                    (List<KernelScriptGenerator.Collector> cs, string? err) = KernelScriptGenerator.Collect();
                    if (err != null)
                    {
                        Console.WriteLine("生成できない: " + err);
                        return 1;
                    }

                    System.IO.File.WriteAllText(KernelScriptGenerator.FilePath(), KernelScriptGenerator.Render(cs), new UTF8Encoding(false));
                    Console.WriteLine("書いた: " + KernelScriptGenerator.FileRelative + " scripts=" + cs.Sum(c => c.BestOf.Count)
                                      + " kinds=" + cs.Sum(c => c.Seen.Count));
                    return 0;
                }
                else if (args[i] == "--write-wiring" && i + 1 < args.Length)
                {
                    // K2b の仮配線の台本: 既定の中核の探索から作る。書いた後の再生の検査は --reach-wiring（作り直した file で build し直す）。
                    (List<KernelScriptGenerator.Collector> cs, string? err) = KernelScriptGenerator.Collect(null, true);
                    if (err != null)
                    {
                        Console.WriteLine("生成できない: " + err);
                        return 1;
                    }

                    System.IO.File.WriteAllText(args[++i], KernelScriptGenerator.Render(cs, true), new UTF8Encoding(false));
                    int seen = cs.Sum(c => c.Seen.Count), mapped = cs.Sum(c => c.BestOf.Count);
                    Console.WriteLine("書いた: scripts=" + mapped + " kinds=" + seen + " not_compared=" + (seen - mapped));
                    return 0;
                }
                else if (args[i] == "--reach-wiring")
                {
                    List<string> errors = KernelScriptGenerator.Reach(true);
                    Console.WriteLine("reach-wiring errors=" + errors.Count + "\n" + string.Join("\n", errors.Take(20)));
                    return errors.Count == 0 ? 0 : 1;
                }
                else if (args[i] == "--measure-cost")
                {
                    return KernelCostChecks.MeasureCost();
                }
#if RECHECK_STAGE1
                else if (args[i] == "--recheck-stage1" && i + 3 < args.Length)
                {
                    // 段 1 の突き合わせ（D3）: record|diff、defs.csv、種の数。
                    return KernelRecheckStage1.Stage1(args[i + 1], args[i + 2], int.Parse(args[i + 3]));
                }
#endif
                else if (args[i] == "--rows")
                {
                    foreach (var c in OneStarMaker.Tests.SceneSystem.KernelComparison.ComparisonCases.All())
                    {
                        Console.WriteLine(c.Id + ": " + string.Join(" ", OneStarMaker.Tests.SceneSystem.KernelComparison.ComparisonPairs.RowsUsed(c)));
                    }

                    return 0;
                }
                else
                {
                    Console.WriteLine("使い方: SceneKernelOfflineTests [--only <検査の id>]... [--group k1a|k1b|k2a|k2a-wide] [--list] | --dump-kernel <K1b の台本の id> [default|today|delta-<Δ>] | --rows | --write-generated | --write-wiring <file> | --reach-wiring | --measure-cost");
                    return 2;
                }
            }

            bool Want(string id)
            {
                if (only.Count > 0 && !only.Contains(id)) return false;
                if (group != null ? GroupOf(id) != group : GroupOf(id) == GroupK2aWide) return false;
                if (!listOnly) return true;
                Console.WriteLine(id);
                return false;
            }

            var total = Stopwatch.StartNew();

            if (Want("key:covers_all_fields")) Report("key:covers_all_fields", KeyCoversAllFields());
            if (Want("key:budget_distinguishes")) Report("key:budget_distinguishes", KeyBudgetDistinguishes());

            if (Want("key:sync_completion_keeps_notice_choices"))
            {
                Report("key:sync_completion_keeps_notice_choices", SyncCompletionKeepsNoticeChoices());
            }

            if (Want("case:foreign_instance_rejected"))
            {
                Report("case:foreign_instance_rejected", KernelContractCases.ForeignInstancesRejected());
            }

            foreach (ContractCase c in KernelContractCases.All())
            {
                string id = "case:" + c.Id;
                if (!Want(id)) continue;
                (string? err, List<string> done) = KernelContractCases.Run(c);
                if (err == null)
                {
                    Pass(id, "steps=" + c.Steps.Length + " orders=2");
                }
                else
                {
                    Fail(id, err + "（" + (done.Count + 1) + " 歩目）", done);
                }
            }

            foreach ((string id, Func<(string? Error, string Stats)> run) in KernelCostChecks.All())
            {
                if (!Want(id)) continue;
                (string? err, string stats) = run();
                if (err == null) Pass(id, stats);
                else Fail(id, stats + "\n    " + err, null);
            }

            foreach ((string id, Func<(string? Error, string Stats)> run) in KernelRecheckChecks.All())
            {
                if (!Want(id)) continue;
                (string? err, string stats) = run();
                if (err == null) Pass(id, stats);
                else Fail(id, stats + "\n    " + err, null);
            }

            foreach (HazardCase h in KernelHazards.All())
            {
                string id = "hazard:" + h.Spec.Id;
                if (!Want(id)) continue;
                ExploreResult r = KernelExplorer.Explore(h.Spec);
                bool stuck = r.Status == "FAIL" && r.Violation != null && r.Violation.StartsWith("L1", StringComparison.Ordinal);
                bool goals = (r.Reached & h.Spec.Goals) == h.Spec.Goals;
                string observed = r.Status == "PASS" ? "止まらない" : stuck ? "止まる" : r.Status == "INCOMPLETE" ? "未完走" : "別の違反";
                string expected = h.ExpectStuck ? "止まる" : "止まらない";
                string stats = "expected=" + expected + " observed=" + observed + " " + Stats(r);
                bool ok = (h.ExpectStuck ? stuck : r.Status == "PASS") && goals;
                if (ok)
                {
                    Pass(id, stats);
                }
                else
                {
                    string why = !goals ? "到達の目標に届かなかった: " + (h.Spec.Goals & ~r.Reached) : r.Violation ?? "止まるはずの形が止まらなかった";
                    Fail(id, stats + "\n    " + why, r.Trace);
                }
            }

            foreach (ScenarioSpec s in KernelScenarios.All())
            {
                string id = "explore:" + s.Id;
                if (!Want(id)) continue;
                ExploreResult r = KernelExplorer.Explore(s);
                string goals = "goals=" + Count(r.Reached & s.Goals) + "/" + Count(s.Goals);
                string stats = Stats(r) + " " + goals;
                if (r.Status == "PASS")
                {
                    Pass(id, stats);
                }
                else if (r.Status == "INCOMPLETE")
                {
                    _incomplete++;
                    Console.WriteLine("INCOMPLETE " + id + " " + stats + "\n    " + r.Violation);
                }
                else
                {
                    Fail(id, stats + "\n    " + r.Violation, r.Trace);
                }
            }

            // K1b: 写した K1a の契約の例と await の地図を、既定の中核の adapter で流し、写した期待を当てる（台本の写しと adapter の照合）。
            var copies = OneStarMaker.Tests.SceneSystem.KernelComparison.KernelCopyExpectations.All();
            foreach (var script in OneStarMaker.Tests.SceneSystem.KernelComparison.ComparisonCases.K1aCopies())
            {
                string id = "k1a-copy:" + script.Id;
                if (!Want(id)) continue;
                if (!copies.TryGetValue(script.Id, out var expectations))
                {
                    Fail(id, "写した期待が無い", null);
                    continue;
                }

                var trace = OneStarMaker.Tests.SceneSystem.KernelComparison.KernelDriver.Run(script);
                string? err = OneStarMaker.Tests.SceneSystem.KernelComparison.KernelCopyExpectations.Check(script, trace, expectations);
                if (err == null) Pass(id, "steps=" + script.Steps.Length + " expectations=" + expectations.Length);
                else Fail(id, err + "\n" + trace.Dump(), null);
            }

            // K1b: 同じシナリオを、Δ を全部外した変種（today）で探索する（HANDOFF §5 の変種の除外だけを外す）。
            // 生成の 4 シナリオでは、同じ探索で台本の生成の候補も集める（gen-sync）。
            var collectors = new Dictionary<string, KernelScriptGenerator.Collector>();
            foreach (ScenarioSpec s0 in KernelScenarios.All())
            {
                string id = "explore-today:" + s0.Id;
                if (!Want(id)) continue;
                ScenarioSpec s = s0.AsToday();
                KernelScriptGenerator.Collector? collector = Array.IndexOf(KernelScriptGenerator.Scenarios, s0.Id) >= 0
                    ? new KernelScriptGenerator.Collector(s) : null;
                ExploreResult r = KernelExplorer.Explore(s, collector);
                if (collector != null && r.Status == "PASS") collectors[s0.Id] = collector;
                string goals = "goals=" + Count(r.Reached & s.Goals) + "/" + Count(s.Goals);
                string stats = Stats(r) + " " + goals;
                if (r.Status == "PASS") Pass(id, stats);
                else if (r.Status == "INCOMPLETE")
                {
                    _incomplete++;
                    Console.WriteLine("INCOMPLETE " + id + " " + stats + "\n    " + r.Violation);
                }
                else Fail(id, stats + "\n    " + r.Violation, r.Trace);
            }

            // K1b: 生成した台本（HANDOFF §2.3 の「台本の生成」、AC-2 の (4)）。
            if (Want("gen-sync"))
            {
                var sw = Stopwatch.StartNew();
                string? err = null;
                var list = new List<KernelScriptGenerator.Collector>();
                foreach (string sid in KernelScriptGenerator.Scenarios)
                {
                    if (collectors.TryGetValue(sid, out var c))
                    {
                        list.Add(c);
                        continue;
                    }

                    ScenarioSpec spec = KernelScenarios.All().First(x => x.Id == sid).AsToday();
                    var nc = new KernelScriptGenerator.Collector(spec);
                    ExploreResult r = KernelExplorer.Explore(spec, nc);
                    if (r.Status != "PASS")
                    {
                        err = sid + " の探索が " + r.Status + ": " + r.Violation;
                        break;
                    }

                    list.Add(nc);
                }

                err ??= KernelScriptGenerator.Sync(list);
                string stats = "scripts=" + list.Sum(c => c.BestOf.Count) + " kinds=" + list.Sum(c => c.Seen.Count)
                               + " seconds=" + sw.Elapsed.TotalSeconds.ToString("F1");
                if (err == null) Pass("gen-sync", stats);
                else Fail("gen-sync", stats + "\n    " + err, null);
            }

            if (Want("gen-reach"))
            {
                List<string> errors = KernelScriptGenerator.Reach();
                string stats = "scripts=" + OneStarMaker.Tests.SceneSystem.KernelComparison.GeneratedCases.All().Length
                               + " not_compared=" + OneStarMaker.Tests.SceneSystem.KernelComparison.GeneratedCases.NotCompared.Length;
                if (errors.Count == 0) Pass("gen-reach", stats);
                else Fail("gen-reach", stats + "\n    " + string.Join("\n    ", errors.Take(20)), null);
            }

            // K1b: 行の記号 Δ1.c の記録の条件（Unity の自己検査と同じ関数）。
            if (Want("row-delta1c"))
            {
                string? why = OneStarMaker.Tests.SceneSystem.KernelComparison.KernelSelfChecks.RowDelta1cOnlyForParentWait();
                if (why == null) Pass("row-delta1c", "");
                else Fail("row-delta1c", why, null);
            }

            foreach (ContractCase c in KernelAbandonCases.Cases())
            {
                string id = "abandon-case:" + c.Id;
                if (Want(id)) ReportCase(id, c);
            }

            foreach ((string id, ScenarioSpec spec) in KernelAbandonCases.Explorations())
            {
                if (Want(id)) ReportExploration(id, KernelExplorer.Explore(spec), spec);
            }

            // 今の契約の組（Δ を全部外した変種）での見限り。
            foreach (HazardCase h in KernelHazards.All())
            {
                string id = "abandon-today-hazard:" + h.Spec.Id;
                if (Want(id)) ReportTodayHazard(id, h);
            }

            ContractCase today = KernelAbandonCases.TodayCase();
            if (Want("abandon-today-case:" + today.Id)) ReportCase("abandon-today-case:" + today.Id, today);

            if (listOnly) return 0;

            int executed = _pass + _fail + _incomplete;
            Console.WriteLine("TOTAL pass=" + _pass + " fail=" + _fail + " incomplete=" + _incomplete
                              + " seconds=" + total.Elapsed.TotalSeconds.ToString("F1"));
            return _fail == 0 && _incomplete == 0 && executed > 0 ? 0 : 1;
        }

        private const string GroupK1a = "k1a";
        private const string GroupK1aIncremental = "k1a-incremental";
        private const string GroupK1aChain = "k1a-chain";
        private const string GroupK1aGrid = "k1a-grid";
        private const string GroupK1b = "k1b";
        private const string GroupK1bGridAbandon = "k1b-grid-abandon";
        private const string GroupK1bSiblings = "k1b-siblings";
        private const string GroupK2a = "k2a";
        private const string GroupK2aLate = "k2a-late";
        private const string GroupK2aNever = "k2a-never";
        private const string GroupK2aNeverGrid = "k2a-never-grid";
        private const string GroupK2aWide = "k2a-wide";
        private static readonly string[] Groups =
        {
            GroupK1a, GroupK1aIncremental, GroupK1aChain, GroupK1aGrid, GroupK1b, GroupK1bGridAbandon, GroupK1bSiblings,
            GroupK2a, GroupK2aLate, GroupK2aNever, GroupK2aNeverGrid, GroupK2aWide,
        };

        /// <summary>
        /// 検査の群。K1a の検査（key・case・hazard・explore）と出入りの費用の検査（cost）と、K2a の検査（既定の中核の見限り。CI に収まらない形は
        /// k2a-wide）と、K1b の検査（それ以外: k1a-copy・explore-today・gen-sync・gen-reach・row-delta1c と、今の契約の変種を流す
        /// abandon-today-*）。CI の job の所要を上限の内に収めるために job を分ける単位である。
        /// gen-sync は同じ run の explore-today の 4 形（single_plain・ondemand_exit_plain・required_plain・chain_plain）の探索の結果を使うので、それと同じ群に置く。
        /// </summary>
        private static string GroupOf(string id)
        {
            bool Is(string prefix) => id.StartsWith(prefix, StringComparison.Ordinal);

            if (id == "explore:incremental") return GroupK1aIncremental;
            if (id == "explore:chain" || id == "explore:chain_plain") return GroupK1aChain;
            if (Is("explore:grid_")) return GroupK1aGrid;
            if (Is("key:") || Is("case:") || Is("cost:") || Is("recheck:") || Is("hazard:") || Is("explore:")) return GroupK1a;
            if (KernelAbandonCases.IsWide(id)) return GroupK2aWide;
            if (Is("abandon-never:grid_")) return GroupK2aNeverGrid;
            if (Is("abandon-never:")) return GroupK2aNever;
            if (Is("abandon-today-") || Is("explore-today:grid_")) return GroupK1bGridAbandon;
            if (id == "explore-today:siblings") return GroupK1bSiblings;
            if (Is("abandon-late:")) return GroupK2aLate;
            return Is("abandon-") ? GroupK2a : GroupK1b;
        }

        private static void ReportCase(string id, ContractCase c)
        {
            (string? err, List<string> done) = KernelContractCases.Run(c);
            if (err == null) Pass(id, "steps=" + c.Steps.Length + " orders=2");
            else Fail(id, err + "（" + (done.Count + 1) + " 歩目）", done);
        }

        private static void ReportExploration(string id, ExploreResult r, ScenarioSpec s)
        {
            string stats = Stats(r) + " goals=" + Count(r.Reached & s.Goals) + "/" + Count(s.Goals);
            if (r.Status == "PASS") Pass(id, stats);
            else if (r.Status == "INCOMPLETE")
            {
                _incomplete++;
                Console.WriteLine("INCOMPLETE " + id + " " + stats + "\n    " + r.Violation);
            }
            else Fail(id, stats + "\n    " + r.Violation, r.Trace);
        }

        /// <summary>
        /// 今の契約の組で 2 回流す。見限りが無ければ、期待した形だけが止まる（今の契約で止まる形の記録）。見限り 1 回を足せば、
        /// どの形も流れる。
        /// </summary>
        private static void ReportTodayHazard(string id, HazardCase h)
        {
            bool expectStuck = h.ExpectStuck || KernelAbandonCases.StuckOnlyToday.Contains(h.Spec.Id);
            Goal goals = Goal.HookAwaitIssued | (expectStuck ? Goal.None : Goal.AwaitedHookReturned);
            ExploreResult plain = KernelExplorer.Explore(h.Spec.AsToday().WithGoals(goals));
            bool stuck = plain.Status == "FAIL" && plain.Violation != null && plain.Violation.StartsWith("L1", StringComparison.Ordinal);
            string first = "expected=" + (expectStuck ? "止まる" : "止まらない") + " " + Stats(plain);
            if ((expectStuck ? !stuck : plain.Status != "PASS") || (plain.Reached & goals) != goals)
            {
                Fail(id, "見限り無し: " + first + "\n    " + (plain.Violation ?? "止まるはずの形が止まらなかった"), plain.Trace);
                return;
            }

            ScenarioSpec spec = h.Spec.WithAbandon(AbandonMode.Hazard).AsToday();
            ExploreResult r = KernelExplorer.Explore(spec);
            if (r.Status == "PASS") Pass(id, first + " | 見限り 1 回: " + Stats(r));
            else Fail(id, "見限り 1 回: " + Stats(r) + "\n    " + r.Violation, r.Trace);
        }

        private static int Count(Goal g)
        {
            int n = 0;
            for (int v = (int)g; v != 0; v &= v - 1) n++;
            return n;
        }

        private static string Stats(ExploreResult r)
            => "states=" + r.States + " transitions=" + r.Transitions + " c1=" + r.C1Compared + " quiescent=" + r.Quiescent + " prunes=" + r.Prunes
               + " effects=" + r.Effects.ToString("x16")
#if OSM_KERNEL_DECISION_PROBE
               + " cycles=" + r.Cycles.ToString("x16")
#endif
               + " seconds=" + r.Seconds.ToString("F1");

        private static void Report(string id, string? error)
        {
            if (error == null) Pass(id, "");
            else Fail(id, error, null);
        }

        private static void Pass(string id, string detail)
        {
            _pass++;
            Console.WriteLine("PASS " + id + (detail.Length > 0 ? " " + detail : ""));
        }

        private static void Fail(string id, string detail, List<string>? trace)
        {
            _fail++;
            Console.WriteLine("FAIL " + id + " " + detail);
            if (trace == null) return;
            for (int i = 0; i < trace.Count; i++)
            {
                Console.WriteLine("      " + (i + 1).ToString().PadLeft(3) + ". " + trace[i]);
            }
        }

        /// <summary>鍵が、中核の 3 つの型（SceneKernel・KernelInstance・KernelNameSlots）の全部の field を辿った。</summary>
        private static string? KeyCoversAllFields()
        {
            ScenarioSpec spec = KernelScenarios.All()[0];
            (SceneKernel k, FakeKernelPort p) = KernelExplorer.NewPair(spec, false);
            p.DoAdd(0);
            var fields = new HashSet<string>();
            KernelExplorer.KeyOf(k, fields);
            var missing = new List<string>();
            foreach (Type t in new[] { typeof(SceneKernel), typeof(KernelInstance), typeof(KernelNameSlots) })
            {
                foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    string id = t.Name + "." + f.Name;
                    if (!fields.Contains(id)) missing.Add(id);
                }
            }

            return missing.Count == 0 ? null : "鍵が辿っていない field: " + string.Join(", ", missing);
        }

        /// <summary>
        /// 再入の探索の選択の生成: PreLoad が開始の中で同期に成功した歩でも、その後の Loading の通知の受け手に、
        /// Remove・Add・Dispose の選択が出る（1 歩に 1 回の制限は、受け手の API だけを数える）。
        /// </summary>
        private static string? SyncCompletionKeepsNoticeChoices()
        {
            ScenarioSpec spec = KernelScenarios.All().First(s => s.Id == "single");
            (_, FakeKernelPort p) = KernelExplorer.NewPair(spec, false);
            var sync = new Decision(0, PointKind.StageStart, (int)KernelStage.PreLoad, Choice.SyncOk, 0);
            KernelExplorer.Apply(p, new Ev(EvKind.Add, 0, 0, KernelStage.None, KernelStageResult.Succeeded, new[] { sync }));
            foreach (EncounteredPoint e in p.Encountered)
            {
                if (e.Point.Point != PointKind.State || e.Point.Sub != (int)SceneState.Loading) continue;
                bool all = new[] { Choice.RemoveSelf, Choice.AddName, Choice.Dispose }
                    .All(c => e.Alternatives.Any(a => a.Choice == c));
                return all ? null : "同期の完了の後の Loading の通知に、選択が足りない";
            }

            return "同期の完了の後の Loading の通知に、選択の点が出ない";
        }

        /// <summary>中核と port が同じで、探索の側の残りの予算だけが違う 2 つの状態の鍵が違う。</summary>
        private static string? KeyBudgetDistinguishes()
        {
            ScenarioSpec spec = KernelScenarios.All().First(s => s.Id == "two_roots");
            (SceneKernel k1, FakeKernelPort p1) = KernelExplorer.NewPair(spec, false);
            (SceneKernel k2, FakeKernelPort p2) = KernelExplorer.NewPair(spec, false);
            p1.DoAdd(0);
            p2.DoAdd(0);
            if (KernelExplorer.KeyOf(k1) != KernelExplorer.KeyOf(k2)) return "同じ入力の 2 つの状態の鍵が違う";
            p2.Budget[B.Add]--;
            return KernelExplorer.KeyOf(k1) == KernelExplorer.KeyOf(k2) ? "予算だけが違う 2 つの状態が同じ鍵になった" : null;
        }
    }
}
