#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    /// <summary>観測の種類。種類ごとに別の列として比べ、種類ごとに最初の違いを返す（1 つの種類の違いが他を隠さない）。</summary>
    internal enum TraceKind
    {
        Stage,
        Cancel,
        Transition,
        Notice,
        Lifecycle,
        Pending,
        Outcome,
        Quarantine,
        Script,
    }

    internal static class TraceKinds
    {
        internal static readonly TraceKind[] All =
        {
            TraceKind.Stage, TraceKind.Cancel, TraceKind.Transition, TraceKind.Notice, TraceKind.Lifecycle,
            TraceKind.Pending, TraceKind.Outcome, TraceKind.Quarantine, TraceKind.Script,
        };

        internal static string Name(TraceKind kind) => kind.ToString().ToLowerInvariant();

        /// <summary>個体ごとの事象の列（歩の中の事象を個体ごとに並べ、別の個体の事象の前後は比べない）。</summary>
        internal static bool IsEventKind(TraceKind kind)
            => kind == TraceKind.Stage || kind == TraceKind.Cancel || kind == TraceKind.Transition
               || kind == TraceKind.Notice || kind == TraceKind.Lifecycle;
    }

    /// <summary>
    /// 観測の記録（系に依らない）。adapter が個体を登録し、事象と、歩ごとの静まりの時点の状態の写しを書く。
    /// 個体の名前（名前#世代）は記録の後で決める: 世代は、その名前の個体を受理した順（中核は作った順、Director は
    /// ISceneInstance.Sequence）で数える。記録の途中で名前を決めると、後から見つけた前の世代で名前がずれる。
    /// </summary>
    internal sealed class TraceRecorder
    {
        private readonly List<(string Name, long SortKey)> _instances = new List<(string, long)>();
        private readonly List<StepRecord> _steps = new List<StepRecord>();
        private StepRecord _current = new StepRecord();

        private sealed class StepRecord
        {
            internal readonly List<(TraceKind Kind, int Instance, string Text)> Events = new List<(TraceKind, int, string)>();
            internal readonly List<string> Script = new List<string>();
            internal readonly List<(int Instance, string Text)> Pending = new List<(int, string)>();
            internal readonly List<(string Key, int Instance, string Text)> Outcomes = new List<(string, int, string)>();
            internal readonly List<string> Quarantine = new List<string>();
        }

        /// <summary>出した歩の数（Unissuable の歩は数えない）。到達点の判定に使う。</summary>
        internal int Reached { get; private set; }

        internal bool Truncated { get; private set; }

        /// <summary>記録した事象の数（Director の静まりの判定が、写しの変化を見るのに使う）。</summary>
        internal int EventCount { get; private set; }

        internal int Register(string name, long sortKey)
        {
            _instances.Add((name, sortKey));
            return _instances.Count - 1;
        }

        internal int InstanceCount => _instances.Count;

        internal string NameOf(int instance) => _instances[instance].Name;

        internal void Event(TraceKind kind, int instance, string text)
        {
            _current.Events.Add((kind, instance, text));
            EventCount++;
        }

        internal void ScriptMark(string text)
        {
            _current.Script.Add(text);
            EventCount++;
        }

        /// <summary>歩を出せなかった。この歩の写しを取り、残りの歩をこの系で出さない。</summary>
        internal void Unissuable(int step, string text)
        {
            ScriptMark("Unissuable(" + step + ":" + text + ")");
            Truncated = true;
        }

        /// <summary>歩の後の静まりの時点の状態の写しを書き、歩を閉じる。</summary>
        internal void EndStep(IEnumerable<(int Instance, string Text)> pending,
            IEnumerable<(string Key, int Instance, string Text)> outcomes, IEnumerable<string> quarantine, bool issued)
        {
            _current.Pending.AddRange(pending);
            _current.Outcomes.AddRange(outcomes);
            _current.Quarantine.AddRange(quarantine);
            _steps.Add(_current);
            _current = new StepRecord();
            if (issued)
            {
                Reached++;
            }
        }

        /// <summary>個体の名前（名前#世代）。世代は、同じ名前の個体の受理の順（SortKey の小さい順、0 から）。</summary>
        internal string[] Labels()
        {
            var labels = new string[_instances.Count];
            foreach (IGrouping<string, int> g in Enumerable.Range(0, _instances.Count).GroupBy(i => _instances[i].Name))
            {
                int gen = 0;
                foreach (int i in g.OrderBy(i => _instances[i].SortKey))
                {
                    labels[i] = g.Key + "#" + gen++;
                }
            }

            return labels;
        }

        /// <summary>記録を、比べる写しにする。事象の種類は個体の名前で安定に並べ直す（同じ個体の中の順は残す）。</summary>
        internal ComparisonTrace Render()
        {
            string[] labels = Labels();
            var columns = new Dictionary<TraceKind, List<List<string>>>();
            foreach (TraceKind k in TraceKinds.All)
            {
                columns[k] = new List<List<string>>();
            }

            foreach (StepRecord s in _steps)
            {
                foreach (TraceKind k in TraceKinds.All)
                {
                    List<string> cell;
                    if (TraceKinds.IsEventKind(k))
                    {
                        cell = s.Events.Where(e => e.Kind == k)
                            .Select((e, order) => (Label: labels[e.Instance], Order: order, e.Text))
                            .OrderBy(e => e.Label, StringComparer.Ordinal).ThenBy(e => e.Order)
                            .Select(e => e.Label + ":" + e.Text).ToList();
                    }
                    else if (k == TraceKind.Pending)
                    {
                        cell = s.Pending.Select(p => labels[p.Instance] + "." + p.Text)
                            .OrderBy(x => x, StringComparer.Ordinal).ToList();
                    }
                    else if (k == TraceKind.Outcome)
                    {
                        cell = s.Outcomes.Select(o => o.Key + " " + (o.Instance < 0 ? "-" : labels[o.Instance]) + "=" + o.Text).ToList();
                    }
                    else if (k == TraceKind.Quarantine)
                    {
                        cell = s.Quarantine.OrderBy(x => x, StringComparer.Ordinal).ToList();
                    }
                    else
                    {
                        cell = new List<string>(s.Script);
                    }

                    columns[k].Add(cell);
                }
            }

            return new ComparisonTrace(columns, Reached, Truncated);
        }
    }

    /// <summary>
    /// 比べる写し。種類ごとに、歩ごとの項目の列を持つ。値は記録の後で名前を付けた物で、名前の付け方以外の正規化をしない。
    /// </summary>
    internal sealed class ComparisonTrace
    {
        private readonly Dictionary<TraceKind, List<List<string>>> _columns;

        internal ComparisonTrace(Dictionary<TraceKind, List<List<string>>> columns, int reached, bool truncated)
        {
            _columns = columns;
            Reached = reached;
            Truncated = truncated;
        }

        internal int Reached { get; }

        internal bool Truncated { get; }

        internal int StepCount => _columns[TraceKind.Script].Count;

        internal IReadOnlyList<string> Cell(TraceKind kind, int step) => _columns[kind][step];

        /// <summary>この種類の、全部の歩の項目を順に並べた列（golden の照合に使う）。</summary>
        internal List<string> Flatten(TraceKind kind) => _columns[kind].SelectMany(c => c).ToList();

        internal string CellText(TraceKind kind, int step)
            => step < _columns[kind].Count ? "[" + string.Join(", ", _columns[kind][step]) + "]" : "<none>";

        /// <summary>写しを複製し、1 つの歩の 1 つの種類の項目を書き換える（自己検査で違いを入れる）。</summary>
        internal ComparisonTrace WithCell(TraceKind kind, int step, Func<List<string>, List<string>> edit)
        {
            var copy = new Dictionary<TraceKind, List<List<string>>>();
            foreach (KeyValuePair<TraceKind, List<List<string>>> kv in _columns)
            {
                copy[kv.Key] = kv.Value.Select(c => new List<string>(c)).ToList();
            }

            copy[kind][step] = edit(new List<string>(copy[kind][step]));
            return new ComparisonTrace(copy, Reached, Truncated);
        }

        /// <summary>写しを複製し、step の歩を「出せなかった」にする（自己検査で、最後の歩を Unissuable にする）。</summary>
        internal ComparisonTrace AsUnissuableAt(int step, string mark)
        {
            ComparisonTrace t = WithCell(TraceKind.Script, step, c => new List<string>(c) { mark });
            return new ComparisonTrace(t._columns, System.Math.Min(Reached, step), true);
        }

        /// <summary>写しの全部が同じか（決定性の自己検査）。</summary>
        internal bool SameAs(ComparisonTrace other)
        {
            if (Reached != other.Reached || Truncated != other.Truncated)
            {
                return false;
            }

            foreach (TraceKind k in TraceKinds.All)
            {
                if (_columns[k].Count != other._columns[k].Count)
                {
                    return false;
                }

                for (int i = 0; i < _columns[k].Count; i++)
                {
                    if (!_columns[k][i].SequenceEqual(other._columns[k][i]))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        internal string Dump()
        {
            var b = new StringBuilder();
            for (int i = 0; i < StepCount; i++)
            {
                b.Append("step ").Append(i).Append('\n');
                foreach (TraceKind k in TraceKinds.All)
                {
                    if (_columns[k][i].Count > 0)
                    {
                        b.Append("  ").Append(TraceKinds.Name(k)).Append(' ').Append(CellText(k, i)).Append('\n');
                    }
                }
            }

            return b.ToString();
        }
    }

    internal enum ComparisonVerdict
    {
        Match,
        Mismatch,
        Unverified,
    }

    internal readonly struct KindAnswer
    {
        internal readonly TraceKind Kind;
        internal readonly ComparisonVerdict Verdict;
        internal readonly int Step;
        internal readonly string Left;
        internal readonly string Right;

        internal KindAnswer(TraceKind kind, ComparisonVerdict verdict, int step, string left, string right)
        {
            Kind = kind;
            Verdict = verdict;
            Step = step;
            Left = left;
            Right = right;
        }
    }

    /// <summary>種類ごとに比べる関数と、答えの行の文字列。</summary>
    internal static class TraceComparer
    {
        /// <summary>
        /// 2 つの写しを種類ごとに比べる。両方が到達点（reach の歩）の前で打ち切られていれば、全部の種類を UNVERIFIED にする
        /// （両方が同じ歩で出せずに同じ列になったのを一致と数えない）。片方だけが届かない時は普通に比べ、script の違いとして残る。
        /// </summary>
        internal static List<KindAnswer> Compare(ComparisonTrace left, ComparisonTrace right, int reach)
        {
            var answers = new List<KindAnswer>();
            bool leftReached = left.Reached > reach;
            bool rightReached = right.Reached > reach;
            foreach (TraceKind k in TraceKinds.All)
            {
                if (!leftReached && !rightReached)
                {
                    answers.Add(new KindAnswer(k, ComparisonVerdict.Unverified, -1, left.Reached.ToString(), right.Reached.ToString()));
                    continue;
                }

                answers.Add(CompareKind(left, right, k));
            }

            return answers;
        }

        private static KindAnswer CompareKind(ComparisonTrace left, ComparisonTrace right, TraceKind k)
        {
            int n = Math.Max(left.StepCount, right.StepCount);
            for (int i = 0; i < n; i++)
            {
                bool inLeft = i < left.StepCount;
                bool inRight = i < right.StepCount;
                if (inLeft && inRight && left.Cell(k, i).SequenceEqual(right.Cell(k, i)))
                {
                    continue;
                }

                return new KindAnswer(k, ComparisonVerdict.Mismatch, i, left.CellText(k, i), right.CellText(k, i));
            }

            return new KindAnswer(k, ComparisonVerdict.Match, -1, "", "");
        }

        internal static string Line(string script, string pair, KindAnswer a)
        {
            string head = "K1B " + script + " " + pair + " " + TraceKinds.Name(a.Kind) + " ";
            switch (a.Verdict)
            {
                case ComparisonVerdict.Match:
                    return head + "MATCH";
                case ComparisonVerdict.Unverified:
                    return head + "UNVERIFIED reached=" + a.Left + "/" + a.Right;
                default:
                    return head + "MISMATCH step=" + a.Step + " left=" + OneLine(a.Left) + " right=" + OneLine(a.Right);
            }
        }

        private static string OneLine(string s) => s.Replace("\r", " ").Replace("\n", " ");
    }
}
