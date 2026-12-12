#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace OneStarMaker.Editor.Build.Content
{
    /// <summary>
    /// 単位の base に上書きを重ねる Play の起動の組（上書きの層より前に登録する単位）を導く。
    /// </summary>
    /// <remarks>
    /// <para>
    /// Unity は同じ id の物を後から登録した directory から読み、登録の順を指定する口が無い。後から足した単位が上書きの版を隠すのは、
    /// その単位の directory に上書きと同じ id の物（上書きの root の asset の写しか、編集した asset の写し）がある時だけで、単位の directory の
    /// 中身はその単位の root の閉包の和で決まる（開発の複製は直接参照する単位の全てに写り、閉包は推移的）。そこで
    /// G = 上書きに入れる root の asset の GUID ∪ 編集の検出が Changed・Moved とした asset の GUID とし、閉包が G と交わる単位を R とする。
    /// 起動の組 = WithAncestors(bootstrap の組 ∪ R)。作り直せない root の単位に写った編集した asset も R に入る。
    /// </para>
    /// <para>
    /// 記録の和が Present でない時（版 0・未対応・壊れている）は、要るか示せないので R を索引の全ての単位にする（少なくしない）。
    /// script をまとめた file は閉包の asset ではないので数えない。この導出は記録の和（publish の形式に従う）と別に置く: R は Unity の
    /// 登録の事実に従って変わり、後から足す形が成り立たないと分かった時の後退先（R を全ての単位にする）もここだけを変える。
    /// </para>
    /// </remarks>
    internal static class ContentUnitOverlayRequirement
    {
        /// <summary>
        /// 起動の組（bootstrap の組を含み、索引の登録の順）。計画が <see cref="ContentOverlayPlanState.BuildRequired"/> でなければ null
        /// （上書きを作らないので、上書きの要る単位も無い）。
        /// </summary>
        internal static IReadOnlyList<string>? Derive(ContentUnitBaseRecord record, ContentOverlayPlan plan)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (plan.State != ContentOverlayPlanState.BuildRequired) return null;
            var index = record.Index;
            var bootstrap = index.WithAncestors(new[] { index.BootstrapUnit });
            if (record.Closure.State != ContentSourceClosureState.Present)
                return index.Units.Select(x => x.Name).ToList().AsReadOnly();
            var touched = new HashSet<string>(plan.OverlayRoots.Select(x => x.Root.PhysicalKey), StringComparer.Ordinal);
            foreach (var edit in plan.Edits)
                if (edit.Guid != null && (edit.Kind == ContentOverlayEditKind.Changed || edit.Kind == ContentOverlayEditKind.Moved))
                    touched.Add(edit.Guid);
            var required = record.UnitClosures.Where(x => x.Value.Overlaps(touched)).Select(x => x.Key);
            return index.WithAncestors(bootstrap.Concat(required));
        }
    }
}
