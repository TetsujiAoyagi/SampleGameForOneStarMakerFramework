#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Build.Selection;

namespace OneStarMaker.Editor.Play
{
    /// <summary>
    /// 宣言から Editor Play の config（process 環境変数）を作る変換。Play As・検証 Play・From published directory が共有する。
    /// <para>
    /// 環境変数の接頭辞と、表現の主値を Variant の値へ写す規則はゲームの決まりで、登録（<see cref="PlayEntryHost"/>）から読む
    /// （Framework の ResolveSceneVariant は <c>assets:sceneVariant</c> を読むだけ）。写像は Play As の <c>assets:sceneVariant</c> だけに使い、
    /// directory の <c>content:representation</c> は主値の文字列のまま置く。directory の起動は representation の空を拒否するので、ここを共有の写像にしない。
    /// 各関数の <c>host</c> を省くと製品の登録を使う（test と別の登録は明示に渡す）。
    /// </para>
    /// </summary>
    internal static class PurposeLaunchSettings
    {
        internal const string RuntimeModeKey = LaunchKeys.RuntimeMode;
        internal const string SceneVariantKey = LaunchKeys.SceneVariant;
        internal const string FirstSceneKey = LaunchKeys.FirstScene;

        /// <summary>製品の登録の環境変数の接頭辞（Runtime の起動と同じ値）。</summary>
        internal static string EnvironmentPrefix => PlayHostAccess.Default.Read().Require().EnvironmentPrefix;

        /// <summary>製品の登録の app-config（Runtime の起動と同じ file）。</summary>
        internal static string AppConfigPath => PlayHostAccess.Default.Read().Require().AppConfigPath;

        /// <summary>config key（<c>a:b</c>）を、EnvironmentVariableConfigProvider が同じ key へ読み戻す環境変数名にする。</summary>
        internal static string EnvironmentName(string configKey) => EnvironmentName(configKey, null);

        internal static string EnvironmentName(string configKey, PlayEntryHost? host) =>
            LaunchKeys.EnvironmentName(Host(host).EnvironmentPrefix, configKey);

        /// <summary>表現の主値を Play As の <c>assets:sceneVariant</c> へ写す（登録の関数。空は Variant なし）。</summary>
        internal static string SceneVariantOf(string primary) => SceneVariantOf(primary, null);

        internal static string SceneVariantOf(string primary, PlayEntryHost? host) => Host(host).SceneVariantOf(primary);

        private static PlayEntryHost Host(PlayEntryHost? host) => host ?? PlayHostAccess.Default.Read().Require();

        /// <summary>
        /// Play As の config。<see cref="LaunchSettings.Placed"/> を環境に置き、<see cref="LaunchSettings.Controlled"/> の全 key を
        /// 外の値・コマンドラインとの競合の検査に掛ける。Variant の値が空の <c>assets:sceneVariant</c> は、空文字の環境変数が
        /// key の削除と同じになるので置かない。その実効値は下位の層（app-config）の値になるため
        /// <see cref="LaunchSettings.RequiresEmptyLowerLayer"/> に挙げ、呼び手が下位の層の空を確かめる。
        /// </summary>
        internal static LaunchSettings PlayAs(BuildPurposeDeclaration declaration, PlayEntryHost? host = null)
        {
            if (declaration == null) throw new ArgumentNullException(nameof(declaration));
            var resolved = Host(host);
            var variant = resolved.SceneVariantOf(declaration.Representation.Primary);
            var placed = new List<KeyValuePair<string, string>> { new(RuntimeModeKey, "addressables") };
            var emptyLower = new List<string>();
            if (variant.Length == 0) emptyLower.Add(SceneVariantKey);
            else placed.Add(new KeyValuePair<string, string>(SceneVariantKey, variant));
            placed.AddRange(declaration.RuntimeDefaults);
            var controlled = placed.Select(x => x.Key).Concat(emptyLower).ToArray();
            return new LaunchSettings(placed, controlled, emptyLower, resolved.EnvironmentPrefix);
        }

        /// <summary>
        /// directory の検証 Play の環境変数の集合。content の 5 key は Delivery 窓と同じ値（<see cref="ContentDeliveryPlayBridge.ContentValues"/>）、
        /// そのうえに manifest の宣言の runtime 既定値と、App が宣言に決めた初回 Scene を置く。
        /// 検証 Play と From published directory はどちらもここを通るので、初回 Scene は引数で受けたものだけが入る。
        /// </summary>
        internal static IReadOnlyList<KeyValuePair<string, string>> DirectoryPlay(
            string revisionRoot, string manifestSha256, string identity, string representation,
            IEnumerable<KeyValuePair<string, string>> runtimeDefaults, string firstScene, PlayEntryHost? host = null)
        {
            if (string.IsNullOrWhiteSpace(firstScene)) throw new ArgumentException("First scene is required.", nameof(firstScene));
            var resolved = Host(host);
            var values = new List<KeyValuePair<string, string>>(
                ContentDeliveryPlayBridge.ContentValues(revisionRoot, manifestSha256, identity, representation, resolved));
            values.Add(new KeyValuePair<string, string>(EnvironmentName(FirstSceneKey, resolved), firstScene));
            foreach (var pair in runtimeDefaults)
                values.Add(new KeyValuePair<string, string>(EnvironmentName(pair.Key, resolved), pair.Value));
            return values;
        }

        /// <summary>
        /// 単位に分けた revision の Play の環境変数の集合（<see cref="ContentDeliveryPlayBridge.UnitContentValues"/> の上に、bootstrap の単位の
        /// manifest の宣言の runtime 既定値と初回 Scene を置く）。
        /// </summary>
        internal static IReadOnlyList<KeyValuePair<string, string>> UnitPlay(string cacheRoot, string contentSet, string revision, string indexSha256,
            long diskBudgetBytes, string originRoot, string lanBaseUrl, string representation, IEnumerable<KeyValuePair<string, string>> runtimeDefaults,
            string firstScene, PlayEntryHost? host = null)
        {
            if (string.IsNullOrWhiteSpace(firstScene)) throw new ArgumentException("First scene is required.", nameof(firstScene));
            var resolved = Host(host);
            var values = new List<KeyValuePair<string, string>>(ContentDeliveryPlayBridge.UnitContentValues(cacheRoot, contentSet, revision, indexSha256,
                diskBudgetBytes, originRoot, lanBaseUrl, representation, resolved));
            values.Add(new KeyValuePair<string, string>(EnvironmentName(FirstSceneKey, resolved), firstScene));
            foreach (var pair in runtimeDefaults)
                values.Add(new KeyValuePair<string, string>(EnvironmentName(pair.Key, resolved), pair.Value));
            return values;
        }

        /// <summary><see cref="DirectoryPlay"/> が置く config key。値は install の後まで決まらないが、競合の検査は install の前に行う。</summary>
        internal static IReadOnlyList<string> DirectoryPlayConfigKeys(IEnumerable<KeyValuePair<string, string>> runtimeDefaults) =>
            ContentDeliveryPlayBridge.ContentConfigKeys.Append(FirstSceneKey).Concat(runtimeDefaults.Select(x => x.Key)).ToArray();

        /// <summary>
        /// 混成の経路の環境変数。検証 Play の値から初回 Scene を除き（開いている Scene の複製から始まる）、snapshot を宣言した印を足す。
        /// 環境変数は空文字を置けないので、初回 Scene の実効値を空にするには下位の層（app-config）に値が無いことを入口が別に確かめる。
        /// 印の key は <c>content:</c> の名前空間ではなく、Player の protected config の照合に入らない。
        /// </summary>
        internal static IReadOnlyList<KeyValuePair<string, string>> SnapshotPlay(IEnumerable<KeyValuePair<string, string>> directoryPlay,
            PlayEntryHost? host = null)
        {
            var resolved = Host(host);
            var firstScene = EnvironmentName(FirstSceneKey, resolved);
            var expected = EnvironmentName(SnapshotExpectedKey, resolved);
            var values = directoryPlay
                .Where(x => !string.Equals(x.Key, firstScene, StringComparison.OrdinalIgnoreCase)
                            && !string.Equals(x.Key, expected, StringComparison.OrdinalIgnoreCase))
                .ToList();
            values.Add(new KeyValuePair<string, string>(expected, "true"));
            return values;
        }

        /// <summary>snapshot を宣言した印の config key（Framework の Play snapshot の session が持つ値）。</summary>
        internal const string SnapshotExpectedKey = LaunchKeys.SnapshotExpected;

        /// <summary>混成の経路が実効値を保証する config key（競合の検査に掛ける）。</summary>
        internal static IReadOnlyList<string> SnapshotPlayConfigKeys(IEnumerable<KeyValuePair<string, string>> runtimeDefaults) =>
            DirectoryPlayConfigKeys(runtimeDefaults).Append(SnapshotExpectedKey).ToArray();

        /// <summary>上書きの directory の path の config key（Framework の Editor の公開定数）。</summary>
        internal const string OverlayPathKey = LaunchKeys.OverlayPath;
        /// <summary>上書きの build の identity の config key（同上）。</summary>
        internal const string OverlayIdentityKey = LaunchKeys.OverlayIdentity;
        /// <summary>単位の base に上書きを重ねる Play の、上書きの層より前に登録する単位の config key（同上）。</summary>
        internal const string UnitOverlayBaseUnitsKey = LaunchKeys.UnitOverlayBaseUnits;

        /// <summary>
        /// 経路 Built + local edits が実効値を保証する config key（競合の検査に掛ける）。混成の経路の key に上書きの 2 key と、単位の base の
        /// 上書きの起動の組の key を足す。上書きを登録しない Play では上書きの key を置かないが、コマンドラインに値があると起動が重ねるので、
        /// 置く時と同じく検査する。
        /// </summary>
        internal static IReadOnlyList<string> LocalEditsPlayConfigKeys(IEnumerable<KeyValuePair<string, string>> runtimeDefaults) =>
            SnapshotPlayConfigKeys(runtimeDefaults).Append(OverlayPathKey).Append(OverlayIdentityKey).Append(UnitOverlayBaseUnitsKey).ToArray();

        internal sealed class LaunchSettings
        {
            internal LaunchSettings(IReadOnlyList<KeyValuePair<string, string>> placed, IReadOnlyList<string> controlled,
                IReadOnlyList<string> requiresEmptyLowerLayer, string environmentPrefix)
            { Placed = placed; Controlled = controlled; RequiresEmptyLowerLayer = requiresEmptyLowerLayer; _environmentPrefix = environmentPrefix; }

            private readonly string _environmentPrefix;

            /// <summary>環境に置く config key=value。</summary>
            internal IReadOnlyList<KeyValuePair<string, string>> Placed { get; }
            /// <summary>この経路が実効値を保証する config key（置かない key を含む）。</summary>
            internal IReadOnlyList<string> Controlled { get; }
            /// <summary>置かずに、下位の層（app-config）が空であることで実効値を空にする config key。</summary>
            internal IReadOnlyList<string> RequiresEmptyLowerLayer { get; }

            internal IReadOnlyList<KeyValuePair<string, string>> PlacedEnvironment =>
                Placed.Select(x => new KeyValuePair<string, string>(LaunchKeys.EnvironmentName(_environmentPrefix, x.Key), x.Value)).ToArray();
        }
    }
}
