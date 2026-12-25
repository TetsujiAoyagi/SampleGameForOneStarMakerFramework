#nullable enable

using System;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace OneStarMaker.Editor.Build
{
    /// <summary>
    /// リモート配信 Addressables ビルドを Unity バッチモードから実行するエントリポイント。
    /// </summary>
    /// <remarks>
    /// <para>
    /// CI / リモート PC 上の PowerShell スクリプト (<c>tools/rebuild-remote.ps1</c>) から
    /// <c>-executeMethod OneStarMaker.Editor.Build.VariantRemoteBuildBatch.Build</c> で呼び出す。
    /// </para>
    /// <para>
    /// 処理内容:
    /// </para>
    /// <list type="number">
    /// <item>
    /// <description>
    /// コマンドライン引数 <c>-variantProfile</c> で指定された
    /// <see cref="BuildVariantProfile"/> を読み込む（未指定時は RemoteFull）。
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// Addressables Settings の Active Player Data Builder を
    /// <see cref="VariantFilteringBuildScript"/> に切り替え、
    /// その <c>_activeProfile</c> フィールドにプロファイルを設定する。
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// <see cref="AddressableAssetSettings.BuildPlayerContent"/> を実行し、
    /// Remote Catalog とバンドルを <c>ServerData/[BuildTarget]/</c> へ出力する。
    /// </description>
    /// </item>
    /// </list>
    /// <para>
    /// 成功時は終了コード 0、失敗時は 1 を <see cref="EditorApplication.Exit"/> で返す。
    /// バッチ自動化では終了コードの返却が必須のため、すべての分岐で Exit を呼ぶ。
    /// </para>
    /// </remarks>
    internal static class VariantRemoteBuildBatch
    {
        /// <summary>ログ出力時の共通プレフィックス。</summary>
        private const string LogPrefix = "[VariantRemoteBuildBatch]";

        /// <summary>
        /// <c>-variantProfile</c> 未指定時に使用する既定 BuildVariantProfile のアセットパス。
        /// </summary>
        private const string DefaultProfileAssetPath =
            "Assets/OneStarMaker/Editor/BuildProfiles/RemoteFull.asset";

        /// <summary>
        /// リモート配信 Addressables ビルドを実行する。
        /// </summary>
        /// <remarks>
        /// Unity バッチモード起動例:
        /// <code>
        /// Unity.exe -batchmode -quit -projectPath &lt;path&gt;
        ///   -executeMethod OneStarMaker.Editor.Build.VariantRemoteBuildBatch.Build
        ///   -variantProfile Assets/OneStarMaker/Editor/BuildProfiles/RemoteFull.asset
        ///   -logFile -
        /// </code>
        /// </remarks>
        public static void Build()
        {
            Debug.LogError(
                $"{LogPrefix} Remote Addressables batch build is retired. " +
                "Use OneStarMaker/Content/Build and Content Delivery. Addressables groups are not mutated.");
            EditorApplication.Exit(1);
        }

        /// <summary>
        /// コマンドライン引数から <c>-variantProfile</c> の値を取得する。
        /// </summary>
        /// <returns>BuildVariantProfile のアセットパス。</returns>
        private static string ResolveVariantProfilePath()
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "-variantProfile", StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }

            return DefaultProfileAssetPath;
        }
    }
}
