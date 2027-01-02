#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Editor.Build.Content
{
    /// <summary>共有版（上書きの base）と手元の違いの種類。</summary>
    public enum ContentOverlayDifferenceKind
    {
        /// <summary><c>Assets/</c> の script（shader の include と <c>.meta</c> を含む）。対象は最寄りの asmdef・asmref の folder。</summary>
        Script,
        /// <summary>package の解決した版か中身。対象は package の名前（<c>Packages/manifest.json</c> はその path）。</summary>
        Package,
        /// <summary>project の設定。対象は <c>ProjectSettings/</c> の file か、描画の設定が指す <c>Assets/</c> の asset（値はその閉包の全体）。</summary>
        Setting,
        /// <summary>Unity の版。値は hash でなく版の文字列。</summary>
        UnityVersion,
        /// <summary>
        /// 手元の選択の root が共有版で使っていた asset が、手元に無い。対象は共有版の path。
        /// 認めると、この asset が無い物として作り直す。取得していないだけなら、認めずに取得する。
        /// </summary>
        MissingAsset,
    }

    /// <summary>
    /// 共有版と手元の違い 1 件（不変）。等しさは種類・対象・両側の値で決まるので、host は認めた集合を保存し、次の計画に渡せる
    /// （違いの中身が変わっていれば等しくならず、計画はまた止まる）。
    /// </summary>
    /// <remarks>
    /// <see cref="ContentOverlayDifferenceKind.MissingAsset"/> を認めると、この asset が無い物として作り直す。取得していないだけなら、
    /// 認めずに取得する（消したのか取得していないのかを OSM は見分けられない）。
    /// </remarks>
    public sealed class ContentOverlayDifference : IEquatable<ContentOverlayDifference>
    {
        /// <param name="kind">違いの種類。</param>
        /// <param name="target">違う物の名前（種類ごとの形は <see cref="ContentOverlayDifferenceKind"/>）。</param>
        /// <param name="sharedValue">
        /// 共有版の側の値（SHA-256。Unity の版は版の文字列、手元に無い asset は GUID・file・<c>.meta</c> から作った値）。共有版に無ければ null。
        /// </param>
        /// <param name="localValue">手元の側の値。手元に無ければ null。</param>
        public ContentOverlayDifference(ContentOverlayDifferenceKind kind, string target, string? sharedValue, string? localValue)
        {
            if (string.IsNullOrWhiteSpace(target)) throw new ArgumentException("A difference needs a target.", nameof(target));
            Kind = kind; Target = target; SharedValue = sharedValue; LocalValue = localValue;
        }
        public ContentOverlayDifferenceKind Kind { get; }
        public string Target { get; }
        public string? SharedValue { get; }
        public string? LocalValue { get; }

        public bool Equals(ContentOverlayDifference? other) => other != null && Kind == other.Kind
            && string.Equals(Target, other.Target, StringComparison.Ordinal)
            && string.Equals(SharedValue, other.SharedValue, StringComparison.Ordinal)
            && string.Equals(LocalValue, other.LocalValue, StringComparison.Ordinal);
        public override bool Equals(object? obj) => Equals(obj as ContentOverlayDifference);
        public override int GetHashCode() => HashCode.Combine(Kind, Target, SharedValue, LocalValue);

        /// <summary>利用者に見せる文。</summary>
        public override string ToString() => Kind switch
        {
            ContentOverlayDifferenceKind.MissingAsset => "'" + Target + "' is used by the shared build but is missing from this checkout. Accepting this " +
                "rebuilds your content as if the asset does not exist. If it is only not fetched, fetch it instead of accepting.",
            ContentOverlayDifferenceKind.UnityVersion => "The shared build was made with Unity " + SharedValue + ", but this Editor is " + LocalValue + ".",
            _ => Kind + " '" + Target + "' " + (SharedValue == null ? "is only in this checkout." : LocalValue == null
                ? "is only in the shared build." : "differs from the shared build."),
        };
    }

    /// <summary>
    /// 検査つきの計画（<see cref="ContentOverlayPlanner.PlanChecked"/>）の結果（不変）。<see cref="Plan"/> が null の時は上書きを作らず、
    /// 共有版だけで動かす事もしない。<see cref="Blockers"/> と <see cref="Differences"/> を利用者に示して止まる。
    /// </summary>
    public sealed class ContentOverlayCheckedPlan
    {
        internal ContentOverlayCheckedPlan(IEnumerable<string> blockers, IEnumerable<ContentOverlayDifference> differences, ContentOverlayPlan? plan)
        {
            Blockers = Array.AsReadOnly(blockers.ToArray());
            Differences = Array.AsReadOnly(differences.ToArray());
            Plan = plan;
        }

        /// <summary>続けられない理由の文。認めて続ける道は無い。</summary>
        public IReadOnlyList<string> Blockers { get; }
        /// <summary>共有版と手元の違いの全て。この集合をそのまま認めて計画を作り直すと、<see cref="Blockers"/> が無ければ <see cref="Plan"/> が入る。</summary>
        public IReadOnlyList<ContentOverlayDifference> Differences { get; }
        /// <summary>
        /// 理由が無く、違いが無いか、違いの全てを認めた時だけ在る計画。認めた違いは <see cref="ContentOverlayPlan.AcceptedDifferences"/> に残る。
        /// </summary>
        public ContentOverlayPlan? Plan { get; }
    }

    /// <summary>検査つきの計画が集めた違いと、分類・鍵・build の照合に渡す値（不変）。検査なしの計画はこれを持たない。</summary>
    internal sealed class ContentOverlayCheck
    {
        private ContentOverlayCheck(IReadOnlyList<ContentOverlayDifference> differences, BuildEnvironment environment, ISet<string> missingGuids)
        { Differences = differences; Environment = environment; MissingGuids = missingGuids; }

        public IReadOnlyList<ContentOverlayDifference> Differences { get; }
        /// <summary>計画の時の手元の環境。</summary>
        public BuildEnvironment Environment { get; }
        /// <summary>違いに挙げた「手元に無い asset」の GUID。分類はこの集合だけを削除と読む（違いの一覧と分類の範囲を食い違わせない）。</summary>
        public ISet<string> MissingGuids { get; }

        /// <summary>環境・Unity の版・手元に無い asset の違いを、途中で止めずに全て集める。</summary>
        /// <remarks>
        /// 手元に無い asset を見るのは、手元の選択の root と GUID が同じ記録の root の閉包だけ。logical key・表現・kind は違ってよい。
        /// 共有版にだけ在る root の asset は、手元に無くても違いに数えない（共有版の版で動き、手元では作らない）。
        /// </remarks>
        internal static ContentOverlayCheck Collect(ContentTransportManifest manifest, BuildEnvironment shared, BuildEnvironment local,
            IEnumerable<ContentOverlayPlanner.LocalRoot> roots, IContentOverlayLocalSource source)
        {
            var hashes = manifest.sourceFiles.GroupBy(x => x.path, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.First().sha256, StringComparer.Ordinal);
            string Hash(string path) => hashes.TryGetValue(path, out var value) ? value : "";
            var missing = roots.Where(x => x.RecordOfSameGuid != null).SelectMany(x => x.RecordOfSameGuid!.Assets)
                .GroupBy(x => x.Guid, StringComparer.Ordinal).Select(x => x.First())
                .Where(x => source.ResolveGuid(x.Guid) == null).OrderBy(x => x.Path, StringComparer.Ordinal).ToArray();
            return new ContentOverlayCheck(
                Array.AsReadOnly(BuildEnvironmentRecord.Differences(shared, local).Concat(missing.Select(x => new ContentOverlayDifference(
                    ContentOverlayDifferenceKind.MissingAsset, x.Path,
                    ContentSourceHashes.Sha256Text(x.Guid + "\n" + Hash(x.Path) + "\n" + Hash(x.Path + ContentSourceHashes.MetaSuffix)), null))).ToArray()),
                local, new HashSet<string>(missing.Select(x => x.Guid), StringComparer.Ordinal));
        }

        /// <summary>違いが無いか、<paramref name="accepted"/> が違いの集合と（両側の値まで）完全に一致するか。</summary>
        internal bool IsAcceptedBy(IEnumerable<ContentOverlayDifference>? accepted) => Differences.Count == 0
            || (accepted != null && new HashSet<ContentOverlayDifference>(accepted).SetEquals(Differences));
    }
}
