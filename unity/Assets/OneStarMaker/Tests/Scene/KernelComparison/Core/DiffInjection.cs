#nullable enable

using System.Collections.Generic;
using System.Linq;

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    /// <summary>
    /// 自己検査「見逃さない」（AC-4 の (3)）の違いの入れ方。Director の観測の写しの 1 つの歩の 1 つの種類に、違いを 1 つ入れる。
    /// 比べる関数が、その種類で、入れた歩の MISMATCH を出せば PASS。入れる所が見つからなければ FAIL（空振りを通さない）。
    /// </summary>
    internal sealed class DiffInjection
    {
        internal readonly string Id;
        internal readonly string ScriptId;
        internal readonly TraceKind Kind;
        private readonly System.Func<List<string>, List<string>?> _edit;

        private DiffInjection(string id, string scriptId, TraceKind kind, System.Func<List<string>, List<string>?> edit)
        {
            Id = id;
            ScriptId = scriptId;
            Kind = kind;
            _edit = edit;
        }

        /// <summary>入れられる最初の歩に入れて比べる。合えば null、合わなければ理由。</summary>
        internal string? Check(ComparisonTrace original)
        {
            if (Kind == TraceKind.Script)
            {
                // 最後の歩を Unissuable にする（到達点は最後の歩なので、片方だけが届かない組になる）。
                int last = original.StepCount - 1;
                ComparisonTrace cut = original.AsUnissuableAt(last, "Unissuable(" + last + ":self)");
                KindAnswer s = TraceComparer.Compare(original, cut, last).First(x => x.Kind == Kind);
                return s.Verdict == ComparisonVerdict.Mismatch && s.Step == last
                    ? null
                    : "最後の歩の Unissuable を出さない: " + TraceComparer.Line(ScriptId, "self", s);
            }

            for (int step = 0; step < original.StepCount; step++)
            {
                List<string>? edited = _edit(new List<string>(original.Cell(Kind, step)));
                if (edited == null) continue;
                ComparisonTrace mutated = original.WithCell(Kind, step, _ => edited);
                KindAnswer a = TraceComparer.Compare(original, mutated, original.StepCount - 1).First(x => x.Kind == Kind);
                if (a.Verdict == ComparisonVerdict.Mismatch && a.Step == step) return null;
                return "入れた歩 " + step + " の違いを出さない: " + TraceComparer.Line(ScriptId, "self", a);
            }

            return "違いを入れる所が無い（" + ScriptId + " の " + TraceKinds.Name(Kind) + "）";
        }

        private static List<string>? DropFirst(List<string> cell)
        {
            if (cell.Count == 0) return null;
            cell.RemoveAt(0);
            return cell;
        }

        private static List<string>? Replace(List<string> cell, string from, string to)
        {
            int i = cell.FindIndex(x => x.Contains(from));
            if (i < 0) return null;
            cell[i] = cell[i].Replace(from, to);
            return cell;
        }

        /// <summary>同じ個体の隣り合う 2 つの通知を入れ替える。</summary>
        private static List<string>? SwapNotices(List<string> cell)
        {
            for (int i = 0; i + 1 < cell.Count; i++)
            {
                string a = cell[i];
                string b = cell[i + 1];
                if (a.Substring(0, a.IndexOf(':')) == b.Substring(0, b.IndexOf(':')) && a != b)
                {
                    cell[i] = b;
                    cell[i + 1] = a;
                    return cell;
                }
            }

            return null;
        }

        internal static List<DiffInjection> All() => new List<DiffInjection>
        {
            new DiffInjection("diff_stage", "single_lifecycle", TraceKind.Stage, DropFirst),
            new DiffInjection("diff_cancel", "preload_cancel_runs_cleanup", TraceKind.Cancel, DropFirst),
            new DiffInjection("diff_transition", "single_lifecycle", TraceKind.Transition, c => Replace(c, ":Loading", ":Loaded")),
            new DiffInjection("diff_notice", "single_lifecycle", TraceKind.Notice, SwapNotices),
            new DiffInjection("diff_notice_order", "single_lifecycle", TraceKind.Notice, c => Replace(c, "PreLoading@None", "PreLoading@PreLoading")),
            new DiffInjection("diff_lifecycle", "single_lifecycle", TraceKind.Lifecycle, c => Replace(c, "end:Removed", "end:Failed")),
            new DiffInjection("diff_pending", "single_lifecycle", TraceKind.Pending, DropFirst),
            new DiffInjection("diff_outcome", "load_failure_then_release_failure", TraceKind.Outcome,
                c => Replace(c, "NotReady(Failed)", "NotReady(Removed)")),
            new DiffInjection("diff_quarantine", "load_failure_then_release_failure", TraceKind.Quarantine, DropFirst),
            new DiffInjection("diff_script", "required_stabled_awaits_own_removal", TraceKind.Script, c => c),
        };
    }
}
