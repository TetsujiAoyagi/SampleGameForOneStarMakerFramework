#nullable enable

using System;
using OneStarMaker.Editor.ContentOverlay;
using OneStarMaker.Editor.PlaySnapshot;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// Play 入口が置く・検査する config key の正本と、config key から環境変数名への唯一の変換。Runtime の起動が読む key の字面で、
    /// 接頭辞だけが登録（ゲーム）の値。コマンドラインの検査、app-config の下位の層の検査、ledger の書込と戻し、遊べる Player の子の環境が共用する。
    /// snapshot と上書きの key は Framework の公開定数を参照する。
    /// </summary>
    internal static class LaunchKeys
    {
        internal const string RuntimeMode = "content:runtimeMode";
        internal const string FirstScene = "content:firstScene";
        internal const string SceneVariant = "assets:sceneVariant";
        internal const string InstalledRevisionPath = "content:installedRevisionPath";
        internal const string ManifestSha256 = "content:manifestSha256";
        internal const string BuildIdentity = "content:buildIdentity";
        internal const string Representation = "content:representation";
        internal const string DirectoryPath = "content:directoryPath";
        internal const string UnitCacheRoot = "content:unitCacheRoot";
        internal const string UnitContentSet = "content:unitContentSet";
        internal const string UnitRevisionIndexSha256 = "content:unitRevisionIndexSha256";
        internal const string UnitDiskBudgetBytes = "content:unitDiskBudgetBytes";
        internal const string UnitOriginDirectory = "content:unitOriginDirectory";
        internal const string UnitOriginHttp = "content:unitOriginHttp";
        internal const string SnapshotExpected = PlaySnapshotSession.ExpectedConfigKey;
        internal const string OverlayPath = ContentOverlayPlayConfig.OverlayPathKey;
        internal const string OverlayIdentity = ContentOverlayPlayConfig.OverlayIdentityKey;
        internal const string OverlayDigest = ContentOverlayPlayConfig.OverlayDigestKey;
        internal const string UnitOverlayBaseUnits = ContentOverlayPlayConfig.UnitOverlayBaseUnitsKey;

        /// <summary>config key（<c>a:b</c>）を、Runtime の EnvironmentVariableConfigProvider が同じ key へ読み戻す環境変数名にする。</summary>
        internal static string EnvironmentName(string prefix, string configKey)
        {
            if (string.IsNullOrEmpty(prefix)) throw new ArgumentException("The environment prefix is empty.", nameof(prefix));
            if (string.IsNullOrWhiteSpace(configKey)) throw new ArgumentException("Config key is required.", nameof(configKey));
            return prefix + configKey.Replace(":", "__").ToUpperInvariant();
        }

        /// <summary>登録の接頭辞の環境変数か（Windows の環境変数名は大文字小文字を区別しない）。</summary>
        internal static bool IsPrefixed(string prefix, string name) =>
            !string.IsNullOrEmpty(prefix) && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }
}
