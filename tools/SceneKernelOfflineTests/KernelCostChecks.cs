#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.SceneKernelOfflineTests
{
    /// <summary>
    /// 出入りの費用の検査（cost:）と、上限の規模の撤去の所要の測定（--measure-cost）。
    /// roundtrip は、出入りを繰り返しても、中核から辿れる object・list と配列の要素・1 往復で調べる数が増えない事を見る。
    /// limit は、上限の規模（256 個体）の部分木を、1 回の Remove の呼び出しの中で全部外し切る事を見る。
    /// どちらも条件は「対象が全部 Ready、段は同期に終わる、通知の受け手から API を呼び足さない」（戻らない段を置く形を除く）。
    /// 所要は runner の速さで変わるので、検査ではなく測定にして CI で流さない。
    /// </summary>
    internal static class KernelCostChecks
    {
        /// <summary>1 回の撤去で閉じる個体の上限（SceneKernel.PumpStepLimit の説明）。</summary>
        private const int Limit = 256;
        private const int RoundTrips = 1024;

        /// <summary>
        /// 段を開始の中で終える port。個体の参照を持たない（持つと、中核が捨てた個体を port が生かしてしまう）。
        /// Special の名前と段だけ、失敗で返すか、戻さない。
        /// </summary>
        private sealed class SyncPort : IKernelPort
        {
            internal SceneKernel Kernel = null!;
            private readonly int _name;
            private readonly KernelStage _stage;
            private readonly bool _hang;

            internal SyncPort(int name = -1, KernelStage stage = KernelStage.None, bool hang = false)
            {
                _name = name;
                _stage = stage;
                _hang = hang;
            }

            public void StartStage(KernelInstance instance, KernelStage stage)
            {
                bool special = stage == _stage && instance.Name == _name;
                if (special && _hang) return;
                Kernel.Complete(instance, stage, special ? KernelStageResult.Failed : KernelStageResult.Succeeded);
            }

            public void RequestCancel(KernelInstance instance, KernelStage stage)
            {
            }

            public void Receive(in KernelEffect effect)
            {
            }

            /// <summary>上限の規模の内では、1 回の呼び出しの中で終わる。</summary>
            public void ContinueLater() => throw new InvalidOperationException("L2 上限の規模の内で、続きを頼まれた");
        }

        private static SceneKernel NewKernel(KernelDefinitions defs, SyncPort port)
        {
            var kernel = new SceneKernel(defs, port);
            port.Kernel = kernel;
            return kernel;
        }

        // ── 往復 ─────────────────────────────────────────────────────

        private sealed class RoundTripShape
        {
            internal readonly string Id;
            internal readonly KernelDefinitions Defs;
            /// <summary>往復の前に Ready にして、残し続ける個体の名前（無ければ null）。</summary>
            internal readonly string? Keep;
            /// <summary>往復で Add して Remove する名前。</summary>
            internal readonly string Target;
            internal readonly KernelStage Special;
            internal readonly bool Hang;
            /// <summary>Add から戻った時の要求の結果。形が狙いどおりに流れた事を見る（流れなければ費用も増えない）。</summary>
            internal readonly KernelRequestOutcomeKind AfterAdd;

            internal RoundTripShape(string id, KernelDefinitions defs, string? keep, string target, KernelRequestOutcomeKind afterAdd,
                KernelStage special = KernelStage.None, bool hang = false)
            {
                Id = id;
                Defs = defs;
                Keep = keep;
                Target = target;
                AfterAdd = afterAdd;
                Special = special;
                Hang = hang;
            }
        }

        private static List<RoundTripShape> RoundTripShapes()
        {
            KernelDefinitions child = Defs.Of("P", "C:P:dem");
            return new List<RoundTripShape>
            {
                new RoundTripShape("child", child, "P", "C", KernelRequestOutcomeKind.Ready),
                new RoundTripShape("root", Defs.Of("A"), null, "A", KernelRequestOutcomeKind.Ready),
                new RoundTripShape("root_with_required", Defs.Of("P", "N:P:req", "K:N:req"), null, "P", KernelRequestOutcomeKind.Ready),
                new RoundTripShape("logic_failed", child, "P", "C", KernelRequestOutcomeKind.NotReady, KernelStage.Logic),
                new RoundTripShape("stabled_never_returns", child, "P", "C", KernelRequestOutcomeKind.Pending, KernelStage.Stabled, true),
                new RoundTripShape("viewin_never_returns", child, "P", "C", KernelRequestOutcomeKind.Pending, KernelStage.ViewIn, true),
            };
        }

        private static (string? Error, string Stats) RunRoundTrip(RoundTripShape s)
        {
            int target = s.Defs.IndexOf(s.Target);
            var port = new SyncPort(s.Special == KernelStage.None ? -1 : target, s.Special, s.Hang);
            SceneKernel kernel = NewKernel(s.Defs, port);
            if (s.Keep != null) kernel.Add(s.Keep);
            int kept = kernel.Instances.Count;

            (long Objects, long Elements) held2 = default;
            (long Objects, long Elements) heldLast = default;
            long looked2 = 0;
            long lookedLast = 0;
            string? error = null;
            for (int i = 1; i <= RoundTrips + 1; i++)
            {
                long before = KernelScanProbe.Count;
                string? wrong = OneRoundTrip(kernel, target, s.AfterAdd);
                long looked = KernelScanProbe.Count - before;
                // 最初の食い違いを残し、数は最後まで取る（何がどれだけ増えたかを出力で読むため）。
                error ??= wrong == null ? null : i + " 往復目: " + wrong;
                if (i == 2) (held2, looked2) = (Measure(kernel), looked);
                if (i == RoundTrips) heldLast = Measure(kernel);
                if (i == RoundTrips + 1) lookedLast = looked;
            }

            int ended = kernel.Instances.Count(x => x.IsEnded);
            string stats = "objects=" + held2.Objects + "/" + heldLast.Objects + " elements=" + held2.Elements + "/" + heldLast.Elements
                           + " looked=" + looked2 + "/" + lookedLast + " instances=" + kernel.Instances.Count + " ended=" + ended;
            if (error == null && ended > 0) error = "終わった個体を持っている";
            if (error == null && kernel.Instances.Count != kept) error = "生きている個体の数が、往復の前と違う";
            if (error == null && held2 != heldLast) error = "中核から辿れる物が、往復で増えた（2 往復の後 / " + RoundTrips + " 往復の後）";
            if (error == null && looked2 != lookedLast) error = "1 往復で調べた数が増えた（2 回目 / " + (RoundTrips + 1) + " 回目）";
            if (error == null && looked2 <= 0) error = "調べた数を数えていない";
            return (error, stats);
        }

        private static string? OneRoundTrip(SceneKernel kernel, int target, KernelRequestOutcomeKind afterAdd)
        {
            KernelRequest? request = kernel.Add(target).Request;
            if (request == null) return "Add が拒否された";
            KernelRequestOutcomeKind got = request.Outcome.Kind;
            KernelRemoval removal = kernel.Remove(request.Instance);
            if (got != afterAdd) return "Add から戻った時の要求が " + got + "（期待 " + afterAdd + "）";
            if (!removal.IsSettled) return "Remove が、呼び出しの中で決着しなかった";
            return null;
        }

        /// <summary>
        /// 中核と、中核の型の static の field から辿れる object の数と、list・配列の要素の数の和。list は Count を数え、
        /// 空きの容量は数えない。偽の port・delegate・文字列は辿らない。
        /// </summary>
        private static (long Objects, long Elements) Measure(SceneKernel kernel)
        {
            var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
            var stack = new Stack<object>();
            long elements = 0;
            void Push(object? o)
            {
                if (o == null || o is IKernelPort || o is Delegate || o is string) return;
                Type t = o.GetType();
                if (t.IsPrimitive || t.IsEnum || t.IsPointer) return;
                if (t.IsValueType || seen.Add(o)) stack.Push(o);
            }

            Push(kernel);
            foreach (Type t in typeof(SceneKernel).Assembly.GetTypes())
            {
                if (t.Namespace != typeof(SceneKernel).Namespace || t.ContainsGenericParameters) continue;
                foreach (FieldInfo f in t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (!f.IsLiteral) Push(f.GetValue(null));
                }
            }

            while (stack.Count > 0)
            {
                object o = stack.Pop();
                Type t = o.GetType();
                if (o is Array || (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>)))
                {
                    var list = (System.Collections.IList)o;
                    elements += list.Count;
                    foreach (object? e in list) Push(e);
                    continue;
                }

                for (Type? k = t; k != null && k != typeof(object) && k != typeof(ValueType); k = k.BaseType)
                {
                    foreach (FieldInfo f in k.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        Push(f.GetValue(o));
                    }
                }
            }

            return (seen.Count, elements);
        }

        // ── 上限の規模の撤去 ──────────────────────────────────────────

        private sealed class LimitShape
        {
            internal readonly string Id;
            internal readonly KernelDefinitions Defs;
            /// <summary>根（定義の 0 番）の部分木を全部 Ready にする Add の名前。</summary>
            internal readonly int[] Adds;

            internal LimitShape(string id, string[] items, IEnumerable<int> adds)
            {
                Id = id;
                Defs = SceneKernelOfflineTests.Defs.Of(items);
                Adds = adds.ToArray();
            }
        }

        private static List<LimitShape> LimitShapes()
        {
            string[] Tree(Func<int, string> item) => Enumerable.Range(0, Limit).Select(i => i == 0 ? "N0" : item(i)).ToArray();
            IEnumerable<int> all = Enumerable.Range(0, Limit);
            return new List<LimitShape>
            {
                new LimitShape("fan", Tree(i => "N" + i + ":N0:dem"), all),
                // 季節の下のセルと、セルごとの環境の子の形: 奇数がセル、偶数がその子。
                new LimitShape("fan_env", Tree(i => "N" + i + ":N" + (i % 2 == 1 ? 0 : i - 1) + ":dem"), all),
                new LimitShape("chain", Tree(i => "N" + i + ":N" + (i - 1) + ":dem"), all),
                new LimitShape("required_fan", Tree(i => "N" + i + ":N0:req"), new[] { 0 }),
                new LimitShape("required_chain", Tree(i => "N" + i + ":N" + (i - 1) + ":req"), new[] { 0 }),
            };
        }

        /// <summary>木を作って根を外す。Remove の呼び出しから戻るまでだけを計る。</summary>
        private static (string? Error, double Milliseconds) RemoveWholeTree(LimitShape s)
        {
            SceneKernel kernel = NewKernel(s.Defs, new SyncPort());
            foreach (int name in s.Adds) kernel.Add(name);
            KernelInstance[] tree = kernel.Instances.ToArray();
            int ready = tree.Count(x => x.Ready && !x.IsClosed);
            if (tree.Length != Limit || ready != Limit) return ("Ready の個体が " + Limit + " でない: " + ready + "/" + tree.Length, 0);

            KernelInstance root = tree.Single(x => x.Parent == null);
            KernelRemoval removal;
            var sw = Stopwatch.StartNew();
            try
            {
                removal = kernel.Remove(root);
            }
            catch (InvalidOperationException ex)
            {
                return ("Remove が例外を投げた: " + ex.Message, 0);
            }

            double ms = sw.Elapsed.TotalMilliseconds;
            int left = tree.Count(x => !x.IsEnded);
            if (left > 0) return ("Remove が戻った時に、終わっていない個体が " + left + " 残った", ms);
            if (!removal.IsSettled || removal.Outcome.End != KernelEndReason.Removed || removal.Outcome.SubtreeReleaseFailed)
            {
                return ("Remove の結果が「外された」でない", ms);
            }

            return (null, ms);
        }

        // ── 入口 ─────────────────────────────────────────────────────

        internal static List<(string Id, Func<(string? Error, string Stats)> Run)> All()
        {
            var list = new List<(string, Func<(string?, string)>)>();
            foreach (RoundTripShape s in RoundTripShapes()) list.Add(("cost:roundtrip_" + s.Id, () => RunRoundTrip(s)));
            foreach (LimitShape s in LimitShapes()) list.Add(("cost:limit_" + s.Id, () => (RemoveWholeTree(s).Error, "instances=" + Limit)));
            return list;
        }

        /// <summary>--measure-cost: 形ごとに、暖機 5 回の後に 5 回流した撤去の所要の中央値と最大。検査ではない。</summary>
        internal static int MeasureCost()
        {
            const int runs = 5;
            foreach (LimitShape s in LimitShapes())
            {
                var ms = new List<double>();
                for (int i = 0; i < runs * 2; i++)
                {
                    (string? error, double t) = RemoveWholeTree(s);
                    if (error != null)
                    {
                        Console.WriteLine("測れない: " + s.Id + ": " + error);
                        return 1;
                    }

                    if (i >= runs) ms.Add(t);
                }

                ms.Sort();
                Console.WriteLine("COST limit_" + s.Id + " instances=" + Limit + " runs=" + runs + " median_ms=" + ms[runs / 2].ToString("F2")
                                  + " max_ms=" + ms[runs - 1].ToString("F2"));
            }

            return 0;
        }
    }
}
