#nullable enable

using System;
using System.Collections.Generic;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.SceneKernelOfflineTests
{
    /// <summary>予算の欄。(Add, Remove, 取り下げ, 前進の失敗, 解放の失敗, Dispose, 見限り, 戻らない段, 名前を空ける) の回数の上限。AddChild は Add から数える。</summary>
    internal static class B
    {
        internal const int Add = 0;
        internal const int Remove = 1;
        internal const int Withdraw = 2;
        internal const int Fail = 3;
        internal const int ReleaseFail = 4;
        internal const int Dispose = 5;
        internal const int Abandon = 6;
        /// <summary>走っている段を、もう完了しない事にする回数（OnStabled を含む）。</summary>
        internal const int Hang = 7;
        /// <summary>隔離された名前を空ける回数（空いた時だけ減る。断られた呼び出しは状態を変えないので数えない）。</summary>
        internal const int Reopen = 8;
        internal const int Count = 9;
    }

    /// <summary>到達の目標（AC-10）。探索のどこかで観測されなければ FAIL。</summary>
    [Flags]
    internal enum Goal
    {
        None = 0,
        RootReady = 1 << 0,
        EndedRemoved = 1 << 1,
        EndedFailed = 1 << 2,
        NameQuarantined = 1 << 3,
        EndedReleaseFailed = 1 << 4,
        RequestWithdrawn = 1 << 5,
        WaiterDisposed = 1 << 6,
        ChildReady = 1 << 7,
        NewParentFailsOnQuarantinedChild = 1 << 8,
        SecondGenerationChildReady = 1 << 9,
        HookAwaitIssued = 1 << 10,
        AwaitedHookReturned = 1 << 11,
        /// <summary>見限られた個体が普通に終わった。</summary>
        AbandonedEnded = 1 << 12,
        /// <summary>戻らない段を持つ個体を見限った。</summary>
        HungAbandoned = 1 << 13,
        /// <summary>撤去を待っている hook の個体を見限った後に、その hook が戻った。</summary>
        AwaitedHookReturnedAfterAbandon = 1 << 14,
        /// <summary>直接見限っていない個体に、伝播で印が付いた。</summary>
        AbandonPropagated = 1 << 15,
        /// <summary>隔離された名前が空いた。</summary>
        Reopened = 1 << 16,
        /// <summary>隔離されたが持ち主がまだ終わっていない名前は、空かなかった。</summary>
        ReopenRefusedWhileHeld = 1 << 17,
        /// <summary>効果を渡している途中に、名前が空いた。</summary>
        ReopenedInsideNotice = 1 << 18,
        /// <summary>空いた後の名前で作った個体が、Ready になった。</summary>
        ReadyAfterReopen = 1 << 19,
    }

    /// <summary>見限りの探索の種類。静止の時の合否（KernelInvariants.CheckQuiescent）を選ぶ。</summary>
    internal enum AbandonMode
    {
        None = 0,
        /// <summary>段は必ず戻る。静止の時は、見限りの無い時と同じ条件を全部当てる。</summary>
        Late,
        /// <summary>1 つの段が永久に戻らない。</summary>
        Never,
        /// <summary>hook が Remove の完了を待つ。</summary>
        Hazard,
    }

    internal enum HazardTarget
    {
        Self,
        Parent,
        Root,
        Named,
    }

    /// <summary>hook の中の await: hook が Remove を出し、その完了を hook の中で待つ。</summary>
    internal sealed class HazardSpec
    {
        internal readonly int Name;
        internal readonly KernelStage Hook;
        internal readonly HazardTarget Target;
        internal readonly int NamedTarget;

        internal HazardSpec(int name, KernelStage hook, HazardTarget target, int namedTarget)
        {
            Name = name;
            Hook = hook;
            Target = target;
            NamedTarget = namedTarget;
        }
    }

    internal sealed class ScenarioSpec
    {
        internal readonly string Id;
        internal readonly KernelDefinitions Definitions;
        internal readonly int[] Budget;
        internal readonly int[] MaxGeneration;
        /// <summary>名前だけの Add を出してよい名前。</summary>
        internal readonly int[] Addable;
        internal readonly bool[] Removable;
        /// <summary>AddChild を出す（親の名前, 子の名前）。親は生きている個体のどれか。</summary>
        internal readonly (int Parent, int Child)[] AddChildPairs;
        /// <summary>再入の探索（段の開始の中の同期の完了、Added と SceneState の受け手からの同期の API）。</summary>
        internal readonly bool Reentry;
        internal readonly HazardSpec? Hazard;
        internal readonly Goal Goals;
        internal readonly string Note;
        internal readonly AbandonMode Abandon;

        internal ScenarioSpec(string id, KernelDefinitions definitions, int[] budget, int[] maxGeneration, int[] addable,
            bool[] removable, (int, int)[] addChildPairs, bool reentry, HazardSpec? hazard, Goal goals, string note,
            AbandonMode abandon = AbandonMode.None)
        {
            Abandon = abandon;
            Id = id;
            Definitions = definitions;
            Budget = budget;
            MaxGeneration = maxGeneration;
            Addable = addable;
            Removable = removable;
            AddChildPairs = addChildPairs;
            Reentry = reentry;
            Hazard = hazard;
            Goals = goals;
            Note = note;
        }
    }

    internal static class ScenarioSpecs
    {
        /// <summary>到達の目標だけを替えた写し。</summary>
        internal static ScenarioSpec WithGoals(this ScenarioSpec s, Goal goals)
            => new ScenarioSpec(s.Id, s.Definitions, (int[])s.Budget.Clone(), s.MaxGeneration, s.Addable, s.Removable, s.AddChildPairs,
                s.Reentry, s.Hazard, goals, s.Note, s.Abandon);

        /// <summary>元の予算のまま、名前を空ける回数と、その到達の目標を足した写し。</summary>
        internal static ScenarioSpec WithReopen(this ScenarioSpec s, int count, Goal goals)
        {
            var budget = (int[])s.Budget.Clone();
            budget[B.Reopen] = count;
            return new ScenarioSpec(s.Id, s.Definitions, budget, s.MaxGeneration, s.Addable, s.Removable, s.AddChildPairs,
                s.Reentry, s.Hazard, s.Goals | goals, s.Note, s.Abandon);
        }

        /// <summary>元の予算のまま、見限り 1 回（Never は戻らない段 1 回も）と、その種類の到達の目標を足した写し。</summary>
        internal static ScenarioSpec WithAbandon(this ScenarioSpec s, AbandonMode mode)
        {
            var budget = (int[])s.Budget.Clone();
            budget[B.Abandon] = 1;
            if (mode == AbandonMode.Never) budget[B.Hang] = 1;
            Goal goals = s.Goals | mode switch
            {
                AbandonMode.Late => Goal.AbandonedEnded,
                AbandonMode.Never => Goal.HungAbandoned,
                AbandonMode.Hazard => Goal.AwaitedHookReturned | Goal.AwaitedHookReturnedAfterAbandon,
                _ => throw new ArgumentException(mode.ToString()),
            };
            if (KernelScenarios.HasChildDefinition(s.Definitions)) goals |= Goal.AbandonPropagated;
            return new ScenarioSpec(s.Id, s.Definitions, budget, s.MaxGeneration, s.Addable, s.Removable, s.AddChildPairs,
                s.Reentry, s.Hazard, goals, s.Note, mode);
        }
    }

    /// <summary>定義を書くための短い形。"P" = 根、"C:P:req" = P の必須の子、inc = 逐次、dem = 要求。</summary>
    internal static class Defs
    {
        internal static KernelDefinitions Of(params string[] items)
        {
            var list = new List<KernelDefinition>();
            foreach (string item in items)
            {
                string[] parts = item.Split(':');
                if (parts.Length == 1)
                {
                    list.Add(new KernelDefinition(parts[0], null, KernelChildKind.Root));
                    continue;
                }

                KernelChildKind kind = parts[2] switch
                {
                    "req" => KernelChildKind.Required,
                    "inc" => KernelChildKind.Incremental,
                    "dem" => KernelChildKind.OnDemand,
                    _ => throw new ArgumentException(item),
                };
                list.Add(new KernelDefinition(parts[0], parts[1], kind));
            }

            return new KernelDefinitions(list);
        }
    }

    /// <summary>
    /// HANDOFF §5 のシナリオ 57 件（名前つき 21 件と、形の総当たり grid の 36 件）。名前つきの予算と世代の上限は
    /// 研究のモデルの値を写した（addchild を除く）。
    /// </summary>
    internal static class KernelScenarios
    {
        internal static ScenarioSpec Make(string id, KernelDefinitions defs, (int, int, int, int, int, int) budget,
            string maxGen, string? addable, string? removable, string note, bool reentry = false,
            string? addChild = null)
        {
            int n = defs.Count;
            var gen = new int[n];
            for (int i = 0; i < n; i++)
            {
                gen[i] = 2;
            }

            foreach (string kv in maxGen.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] p = kv.Split('=');
                gen[defs.IndexOf(p[0])] = int.Parse(p[1]);
            }

            int[] add = addable == null ? AllNames(n) : Names(defs, addable);
            var rem = new bool[n];
            foreach (int r in removable == null ? AllNames(n) : Names(defs, removable))
            {
                rem[r] = true;
            }

            var pairs = new List<(int, int)>();
            if (addChild != null)
            {
                foreach (string pc in addChild.Split(' '))
                {
                    string[] p = pc.Split('>');
                    pairs.Add((defs.IndexOf(p[0]), defs.IndexOf(p[1])));
                }
            }

            var b = new int[B.Count]; // 見限りと戻らない段は 0（WithAbandon が足す）
            new[] { budget.Item1, budget.Item2, budget.Item3, budget.Item4, budget.Item5, budget.Item6 }.CopyTo(b, 0);
            return new ScenarioSpec(id, defs, b, gen, add, rem, pairs.ToArray(), reentry, null, GoalsFor(defs, b, id), note);
        }

        /// <summary>HANDOFF §5 の到達の目標を、定義と予算から決める。</summary>
        internal static Goal GoalsFor(KernelDefinitions defs, int[] budget, string id)
        {
            Goal g = Goal.RootReady | Goal.EndedRemoved;
            if (budget[B.Fail] > 0) g |= Goal.EndedFailed;
            if (budget[B.ReleaseFail] > 0) g |= Goal.NameQuarantined | Goal.EndedReleaseFailed;
            if (budget[B.Withdraw] > 0) g |= Goal.RequestWithdrawn;
            if (budget[B.Dispose] > 0) g |= Goal.WaiterDisposed;
            if (defs.Count > 1 && HasChildDefinition(defs)) g |= Goal.ChildReady;
            if (id == "poison" || id == "mixed_inc_req" || id == "mixed_req_inc") g |= Goal.NewParentFailsOnQuarantinedChild;
            if (id == "rejoin") g |= Goal.SecondGenerationChildReady;
            return g;
        }

        internal static bool HasChildDefinition(KernelDefinitions defs)
        {
            for (int i = 0; i < defs.Count; i++)
            {
                if (defs.ParentOf(i) >= 0) return true;
            }

            return false;
        }

        private static int[] AllNames(int n)
        {
            var a = new int[n];
            for (int i = 0; i < n; i++) a[i] = i;
            return a;
        }

        private static int[] Names(KernelDefinitions defs, string names)
        {
            var list = new List<int>();
            foreach (string s in names.Split(' '))
            {
                list.Add(defs.IndexOf(s));
            }

            return list.ToArray();
        }

        internal static readonly KernelDefinitions One = Defs.Of("A");
        internal static readonly KernelDefinitions Dem = Defs.Of("P", "D:P:dem");
        internal static readonly KernelDefinitions Req = Defs.Of("P", "C:P:req");
        internal static readonly KernelDefinitions Chain = Defs.Of("R", "M:R:req", "L:M:dem");

        internal static List<ScenarioSpec> All()
        {
            List<ScenarioSpec> all = Named();
            all.AddRange(Grid());
            return all;
        }

        /// <summary>
        /// 3 個の名前の形の総当たり。形（fan: A・B とも P の子、line: B は A の子）× A の種類 × B の種類 × 予算。
        /// 手で選んだシナリオに依らない面を作る。再入は入れない（全部の遷移で C1 を比べる）。
        /// </summary>
        private static List<ScenarioSpec> Grid()
        {
            string[] kinds = { "req", "inc", "dem" };
            var list = new List<ScenarioSpec>();
            foreach (string shape in new[] { "fan", "line" })
            {
                string parentOfB = shape == "fan" ? "P" : "A";
                foreach (string a in kinds)
                {
                    foreach (string b in kinds)
                    {
                        KernelDefinitions defs = Defs.Of("P", "A:P:" + a, "B:" + parentOfB + ":" + b);
                        string id = "grid_" + shape + "_" + a + "_" + b;
                        list.Add(Make(id + "_r2", defs, (2, 1, 0, 0, 2, 0), "", null, null, "形の総当たり（隔離が 2 回）"));
                        list.Add(Make(id + "_a3", defs, (3, 1, 0, 0, 1, 0), "", null, null, "形の総当たり（要求が 3 回）"));
                    }
                }
            }

            return list;
        }

        private static List<ScenarioSpec> Named()
        {
            return new List<ScenarioSpec>
            {
                Make("single", One, (4, 3, 2, 2, 1, 1), "A=4", null, null,
                    "ロード中の撤去と再要求、新旧の世代、取消と失敗、解放の失敗の後の再要求、終了", reentry: true),
                Make("ondemand_exit", Dem, (2, 1, 1, 1, 0, 1), "", null, null, "終了と未完了の処理", reentry: true),
                Make("required_exit", Req, (2, 1, 1, 1, 0, 1), "", null, null, "終了と未完了の処理"),
                Make("two_roots", Defs.Of("A", "B"), (3, 2, 0, 1, 1, 0), "", null, null, "片方の失敗・隔離が他方を止めない"),
                Make("ondemand_fault", Dem, (3, 2, 0, 1, 1, 0), "", null, null, "前進の失敗・解放の失敗と撤去の競合"),
                Make("ondemand_race", Dem, (3, 3, 1, 0, 0, 0), "", null, null, "部分木の閉鎖と個別の操作、祖先の自動生成と取り下げ"),
                Make("required", Req, (3, 2, 1, 1, 1, 0), "", null, null, "子の失敗・遅らせた Remove・解放の失敗と親の競合", reentry: true),
                Make("chain_fault", Chain, (1, 2, 0, 1, 1, 0), "R=1 M=1 L=1", "L", null, "失敗と解放の失敗が上へ伝わる"),
                Make("poison", Defs.Of("P", "A:P:req", "B:P:req"), (2, 1, 0, 0, 1, 0), "", "P", "P", "隔離の後の再生成"),
                Make("mixed_inc_req", Defs.Of("P", "A:P:inc", "B:P:req"), (2, 1, 0, 0, 1, 0), "", "P", "P", "定義の順: 逐次 → 必須"),
                Make("mixed_req_inc", Defs.Of("P", "A:P:req", "B:P:inc"), (2, 1, 0, 0, 1, 0), "", "P", "P", "定義の順: 必須 → 逐次"),
                Make("rejoin", Chain, (3, 1, 0, 1, 0, 0), "R=1 M=2 L=2", "L M", "M", "遅らせた Remove の後の再要求"),
                Make("fork", Defs.Of("P", "M:P:req", "N:P:req", "L:N:req"), (1, 2, 0, 1, 0, 0), "P=1 M=1 N=1 L=1", "P", null,
                    "Ready の枝と深い必須の枝"),
                Make("siblings", Defs.Of("P", "X:P:dem", "Y:P:dem"), (3, 2, 0, 1, 1, 0), "P=1 X=2 Y=1", "X Y", null,
                    "兄弟の退場の前に解放しない、解放の失敗の後の他の進行"),
                Make("chain", Chain, (2, 2, 1, 1, 0, 0), "", "L R", null, "祖先の自動生成、入れ子の撤去と取り下げ", reentry: true),
                Make("incremental", Defs.Of("P", "N:P:req", "I:P:inc"), (2, 2, 0, 1, 0, 0), "", null, null, "逐次の子は親の Ready を止めない"),
                Make("addchild", Dem, (3, 2, 1, 1, 0, 0), "", "P", null, "親の個体を指す要求（S20 と Δ6）", addChild: "P>D"),
                Make("single_plain", One, (4, 3, 2, 2, 1, 1), "A=4", null, null, "single の再入なし（全部の遷移の C1）"),
                Make("ondemand_exit_plain", Dem, (2, 1, 1, 1, 0, 1), "", null, null, "ondemand_exit の再入なし（全部の遷移の C1）"),
                Make("required_plain", Req, (3, 2, 1, 1, 1, 0), "", null, null, "required の再入なし（全部の遷移の C1）"),
                Make("chain_plain", Chain, (2, 2, 1, 1, 0, 0), "", "L R", null, "chain の再入なし（全部の遷移の C1）"),
            };
        }
    }
}
