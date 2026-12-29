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
    /// `--group k1a|k1a-incremental|k1a-chain|k1a-grid|k2a|k2a-late|k2a-never|k2a-never-grid|k2a-wide|k3` で検査の群を選ぶ（CI が job を分けるため。どの検査もちょうど 1 つの群に入る）。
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
                    // 台本を中核の adapter で流し、写しを出す（原因を絞る時だけ使う。検査ではない）。
                    string script = args[++i];
                    Console.Write(OneStarMaker.Tests.SceneSystem.KernelComparison.KernelDriver
                        .Run(OneStarMaker.Tests.SceneSystem.KernelComparison.ComparisonCases.ById(script)).Dump());
                    return 0;
                }
                else if (args[i] == "--write-generated")
                {
                    // 生成した台本の file を作り直す。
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
                else if (args[i] == "--measure-cost")
                {
                    return KernelCostChecks.MeasureCost();
                }
                else
                {
                    Console.WriteLine("使い方: SceneKernelOfflineTests [--only <検査の id>]... [--group k1a|k2a|k2a-wide|k3] [--list] | --dump-kernel <台本の id> | --write-generated | --measure-cost");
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

            if (Want("case:tag_marks_what_the_add_created"))
            {
                Report("case:tag_marks_what_the_add_created", KernelBoundaryCases.TagMarksWhatTheAddCreated());
            }

            if (Want("case:closed_facts_stop_everything"))
            {
                Report("case:closed_facts_stop_everything", KernelBoundaryCases.ClosedFactsStopEverything());
            }

            if (Want("case:over_limit_continues")) Report("case:over_limit_continues", KernelBoundaryCases.OverLimitContinues());
            if (Want("case:port_exception_does_not_restart"))
            {
                Report("case:port_exception_does_not_restart", KernelBoundaryCases.PortExceptionDoesNotRestart());
            }

            if (Want("case:dispose_inside_scope_create")) Report("case:dispose_inside_scope_create", KernelBoundaryCases.DisposeInsideScopeCreate());
            foreach (ContractCase c in KernelContractCases.All().Concat(KernelBoundaryCases.All()))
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

            // 台本の元になるシナリオでは、同じ探索で台本の候補も集める（gen-sync が使う）。
            var collectors = new Dictionary<string, KernelScriptGenerator.Collector>();
            foreach (ScenarioSpec s in KernelScenarios.All())
            {
                string id = "explore:" + s.Id;
                if (!Want(id)) continue;
                KernelScriptGenerator.Collector? collector = Array.IndexOf(KernelScriptGenerator.Scenarios, s.Id) >= 0
                    ? new KernelScriptGenerator.Collector(s) : null;
                ExploreResult r = KernelExplorer.Explore(s, collector);
                if (collector != null && r.Status == "PASS") collectors[s.Id] = collector;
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

            if (Want("gen-sync"))
            {
                var sw = Stopwatch.StartNew();
                (List<KernelScriptGenerator.Collector> list, string? err) = KernelScriptGenerator.Collect(collectors);
                err ??= KernelScriptGenerator.Sync(list);
                string stats = "scripts=" + list.Sum(c => c.BestOf.Count) + " kinds=" + list.Sum(c => c.Seen.Count)
                               + " seconds=" + sw.Elapsed.TotalSeconds.ToString("F1");
                if (err == null) Pass("gen-sync", stats);
                else Fail("gen-sync", stats + "\n    " + err, null);
            }

            if (Want("gen-reach")) ReportScripts("gen-reach", KernelScriptGenerator.Reach());
            if (Want("gen-unfinished"))
            {
                ReportScripts("gen-unfinished", OneStarMaker.Tests.SceneSystem.KernelComparison.ScriptAgreement.CheckKernelAlone());
            }

            // 写した契約の例と await の地図を、既定の中核の adapter で流し、写した期待を当てる（台本の写しと adapter の照合）。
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

            foreach (ContractCase c in KernelAbandonCases.Cases())
            {
                string id = "abandon-case:" + c.Id;
                if (Want(id)) ReportCase(id, c);
            }

            foreach ((string id, ScenarioSpec spec) in KernelAbandonCases.Explorations())
            {
                if (Want(id)) ReportExploration(id, KernelExplorer.Explore(spec), spec);
            }

            foreach (ScenarioSpec spec in KernelReopenCases.Explorations())
            {
                string id = "reopen:" + spec.Id;
                if (Want(id)) ReportExploration(id, KernelExplorer.Explore(spec), spec);
            }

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
        private const string GroupK2a = "k2a";
        private const string GroupK2aLate = "k2a-late";
        private const string GroupK2aNever = "k2a-never";
        private const string GroupK2aNeverGrid = "k2a-never-grid";
        private const string GroupK2aWide = "k2a-wide";
        private const string GroupK3 = "k3";
        private static readonly string[] Groups =
        {
            GroupK1a, GroupK1aIncremental, GroupK1aChain, GroupK1aGrid,
            GroupK2a, GroupK2aLate, GroupK2aNever, GroupK2aNeverGrid, GroupK2aWide, GroupK3,
        };

        /// <summary>
        /// 検査の群。中核の規則の検査（key・case・hazard・explore）と、出入りの費用の検査（cost）と、台本の検査（k1a-copy・gen-）と、
        /// 見限りの検査（CI に収まらない形は k2a-wide）。CI の job の所要を上限の内に収めるために job を分ける単位である。
        /// gen-sync は、同じ run の explore:chain_plain の探索の結果を使うので、それと同じ群に置く。
        /// 知らない名前は例外にする（どの群にも入らない検査が、CI から黙って落ちるのを防ぐ）。
        /// </summary>
        private static string GroupOf(string id)
        {
            bool Is(string prefix) => id.StartsWith(prefix, StringComparison.Ordinal);

            if (id == "explore:incremental") return GroupK1aIncremental;
            if (id == "explore:chain" || id == "explore:chain_plain" || id == "gen-sync") return GroupK1aChain;
            if (Is("explore:grid_")) return GroupK1aGrid;
            if (Is("key:") || Is("case:") || Is("cost:") || Is("recheck:") || Is("hazard:") || Is("explore:") || Is("k1a-copy:")
                || id == "gen-reach" || id == "gen-unfinished") return GroupK1a;
            if (KernelAbandonCases.IsWide(id)) return GroupK2aWide;
            if (Is("abandon-never:grid_")) return GroupK2aNeverGrid;
            if (Is("abandon-never:")) return GroupK2aNever;
            if (Is("abandon-late:")) return GroupK2aLate;
            if (Is("abandon-")) return GroupK2a;
            if (Is("reopen:")) return GroupK3;
            throw new InvalidOperationException("群の決まっていない検査: " + id);
        }

        private static void ReportScripts(string id, List<string> errors)
        {
            string stats = "scripts=" + OneStarMaker.Tests.SceneSystem.KernelComparison.GeneratedCases.All().Length
                           + " not_compared=" + OneStarMaker.Tests.SceneSystem.KernelComparison.GeneratedCases.NotCompared.Length;
            if (errors.Count == 0) Pass(id, stats);
            else Fail(id, stats + "\n    " + string.Join("\n    ", errors.Take(20)), null);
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

        private static int Count(Goal g)
        {
            int n = 0;
            for (int v = (int)g; v != 0; v &= v - 1) n++;
            return n;
        }

        private static string Stats(ExploreResult r)
            => "states=" + r.States + " transitions=" + r.Transitions + " c1=" + r.C1Compared + " quiescent=" + r.Quiescent + " prunes=" + r.Prunes
               + " effects=" + r.Effects.ToString("x16") + " seconds=" + r.Seconds.ToString("F1");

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
