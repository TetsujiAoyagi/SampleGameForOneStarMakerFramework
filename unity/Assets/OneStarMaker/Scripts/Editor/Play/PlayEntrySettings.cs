#nullable enable

using System;
using UnityEditor;

namespace OneStarMaker.Editor.Play
{
    /// <summary>
    /// Play 入口の RunPurpose と経路の永続。保存先は <c>UserSettings/</c>（git 管理外）で、Editor を閉じても残る。
    /// 保存値が無い・登録に無い時は登録の既定の宣言と Source にする（保存値は書き換えない）。明示の指定の未登録の名前は拒否する。
    /// </summary>
    internal static class PlayEntrySettings
    {
        internal const string RunPurposeKey = "OSM.PlayEntry.RunPurpose";
        internal const string RouteKey = "OSM.PlayEntry.Route";

        internal static string? StoredRoute => EditorUserSettings.GetConfigValue(RouteKey);
        internal static string? StoredRunPurpose => EditorUserSettings.GetConfigValue(RunPurposeKey);

        /// <summary>製品の登録の既定の宣言。</summary>
        internal static string DefaultRunPurpose => PlayHostAccess.Default.Read().Require().Default.Name;

        /// <summary>製品の登録で読む保存値。登録に無い保存値（宣言の改名や削除の後）は既定へ戻す。</summary>
        internal static string RunPurpose
        {
            get => RunPurposeOf(PlayHostAccess.Default.Read().Require());
            set => SetRunPurpose(PlayHostAccess.Default.Read().Require(), value);
        }

        /// <summary><paramref name="host"/> の登録で読む保存値（無い・未登録なら登録の既定）。</summary>
        internal static string RunPurposeOf(PlayEntryHost host)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            var stored = StoredRunPurpose;
            return host.TryFind(stored, out var found) ? found!.Name : host.Default.Name;
        }

        /// <summary>明示の指定。<paramref name="host"/> に無い名前は <see cref="ArgumentException"/>（既定へ落とさない）。</summary>
        internal static void SetRunPurpose(PlayEntryHost host, string value)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            EditorUserSettings.SetConfigValue(RunPurposeKey, host.Find(value).Name);
        }

        internal static PlayEntryRoute Route
        {
            get => Enum.TryParse<PlayEntryRoute>(StoredRoute, ignoreCase: false, out var route) ? route : PlayEntryRoute.Source;
            set => EditorUserSettings.SetConfigValue(RouteKey, value.ToString());
        }
    }
}
