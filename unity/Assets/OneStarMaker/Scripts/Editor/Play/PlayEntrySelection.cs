#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace OneStarMaker.Editor.Play
{
    /// <summary>
    /// 1 回の操作が使う宣言と経路の選択（解決済みの宣言の内容と、その時点の保存値を含む）。Play の押下はこの値を押下の間だけ固定し、
    /// 待ちの後の再判定・取得の開始と合流・Play の直前に今の選択と照合する（<see cref="Compare"/>）。値だけで、状態機械を持たない。
    /// </summary>
    internal sealed class PlayEntrySelection
    {
        /// <summary>選択の出所（record と理由の文に出す）。</summary>
        internal const string FromSaved = "saved selection";
        internal const string FromOnePlayLedger = "one-play ledger";

        private PlayEntrySelection(PlayEntryHost host, string declaration, PlayEntryRoute route, string representation,
            IReadOnlyList<KeyValuePair<string, string>> runtimeDefaults, string firstScene, string savedRunPurpose, PlayEntryRoute savedRoute,
            string origin, string ledgerGeneration, string supply, IReadOnlyList<string> supplyNotes)
        {
            Supply = supply; SupplyNotes = supplyNotes;
            Host = host; Declaration = declaration; Route = route; Representation = representation; RuntimeDefaults = runtimeDefaults;
            FirstScene = firstScene; SavedRunPurpose = savedRunPurpose; SavedRoute = savedRoute; Origin = origin; LedgerGeneration = ledgerGeneration;
        }

        internal PlayEntryHost Host { get; }
        internal string Declaration { get; }
        /// <summary>base にする共有ビルドの宣言の名前（別名を選ばなければ <see cref="Declaration"/> と同じ）。押下の間は固定した値を持ち回る。</summary>
        internal string Supply { get; }
        /// <summary>供給を選ぶ時に飛ばした共有ビルドの理由（<see cref="SharedBuildChoice.Result.Notes"/>）。</summary>
        internal IReadOnlyList<string> SupplyNotes { get; }
        internal PlayEntryRoute Route { get; }
        internal string Representation { get; }
        internal IReadOnlyList<KeyValuePair<string, string>> RuntimeDefaults { get; }
        internal string FirstScene { get; }
        /// <summary>この値を作った時の保存値（Run Purpose と経路）。押下の後の利用者の選択の変更を見分ける。</summary>
        internal string SavedRunPurpose { get; }
        internal PlayEntryRoute SavedRoute { get; }
        internal string Origin { get; }
        /// <summary>この値を作った時の「1 回の Play で戻す」ledger の世代（無ければ空）。</summary>
        internal string LedgerGeneration { get; }

        /// <summary>登録から宣言を解決する。未登録の名前・初回 Scene の無い宣言は <see cref="ArgumentException"/>（既定へ落とさない）。</summary>
        internal static PlayEntrySelection Resolve(PlayEntryHost host, string declaration, PlayEntryRoute route, string savedRunPurpose,
            PlayEntryRoute savedRoute, string origin, string ledgerGeneration, string? supply = null, IReadOnlyList<string>? supplyNotes = null)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            var found = host.Find(declaration);
            return new PlayEntrySelection(host, found.Name, route, found.Representation.Primary, found.RuntimeDefaults.ToArray(),
                host.FirstSceneOf(found.Name), savedRunPurpose, savedRoute, origin, ledgerGeneration ?? string.Empty,
                supply ?? found.Name, supplyNotes ?? Array.Empty<string>());
        }

        /// <summary>
        /// 取得を待った後に選び直した供給 <paramref name="supply"/> が、押下で固定した供給と違えば理由を返す（待つ間に同名の pin を書いた、手元の
        /// graph が変わった）。待った共有ビルドと別の物で Play に入らない。
        /// </summary>
        internal PlayRefusal? CompareSupply(string supply) => string.Equals(Supply, supply, StringComparison.Ordinal) ? null
            : PlayRefusal.Create(PlayRefusalCode.SelectionChanged, "The shared build for '" + Declaration + "' changed from '" + Supply + "' to '" + supply +
                "' while Play waited for content acquisition. Press Play again.");

        /// <summary>
        /// 押下で固定した選択 <paramref name="pinned"/> と、今集めた選択 <paramref name="current"/> の照合。保存値（Run Purpose・経路）の変化と、
        /// 同じ名前の宣言の内容（表現・runtime 既定値・初回 Scene）の変化を理由にする。一致すれば null。どちらかが無い（手組みの facts）なら null。
        /// </summary>
        internal static PlayRefusal? Compare(PlayEntrySelection? pinned, PlayEntrySelection? current)
        {
            if (pinned == null || current == null) return null;
            if (!string.Equals(pinned.SavedRunPurpose, current.SavedRunPurpose, StringComparison.Ordinal) || pinned.SavedRoute != current.SavedRoute)
                return PlayRefusal.Create(PlayRefusalCode.SelectionChanged, "The selection changed from " + pinned.SavedRunPurpose + " / " + pinned.SavedRoute + " to " + current.SavedRunPurpose + " / " +
                       current.SavedRoute + " after Play was pressed; this Play keeps neither. Press Play again to use the new selection.");
            if (!string.Equals(pinned.Declaration, current.Declaration, StringComparison.Ordinal) || pinned.Route != current.Route)
                return PlayRefusal.Create(PlayRefusalCode.SelectionChanged, "The declaration or route of this Play changed from " + pinned.Declaration + " / " + pinned.Route + " to " +
                       current.Declaration + " / " + current.Route + ". Press Play again.");
            if (!string.Equals(pinned.Representation, current.Representation, StringComparison.Ordinal)
                || !string.Equals(pinned.FirstScene, current.FirstScene, StringComparison.Ordinal)
                || !SameDefaults(pinned.RuntimeDefaults, current.RuntimeDefaults))
                return PlayRefusal.Create(PlayRefusalCode.DeclarationChanged, "The declaration '" + pinned.Declaration + "' changed (representation, runtime defaults or first scene) after Play was pressed. " +
                       "Press Play again.");
            return null;
        }

        private static bool SameDefaults(IReadOnlyList<KeyValuePair<string, string>> a, IReadOnlyList<KeyValuePair<string, string>> b) =>
            a.Count == b.Count && a.All(x => b.Any(y => string.Equals(x.Key, y.Key, StringComparison.OrdinalIgnoreCase)
                                                        && string.Equals(x.Value, y.Value, StringComparison.Ordinal)));
    }
}
