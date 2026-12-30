#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Editor.Play
{
    /// <summary>
    /// 登録したゲームの取得元の列: 手元の publish 済みの directory（batch と検証 Play が publish する root。登録の既定の root）と、
    /// 任意の LAN の取得元（同じ配置を配る HTTP の server）。当たる順は手元 → LAN。
    /// どちらも申告の digest を認める（手元は書いた本人の同じ disk、LAN は owner の決定。申告と bytes の食い違いは検出するが、
    /// 同じ server が head と bytes を揃えて変えた時の真正性は pin がある時だけ保証される）。
    /// <para>
    /// 場所の上書きと LAN の URL は任意で、利用者が <c>UserSettings/OSMContentOrigin.json</c>（git 管理外）を手で編集する（窓に欄を足さない）。
    /// 取得の開始のたびに file を 1 回読み、Editor の中に写しを持たない（Editor を開いたまま変えられる。走っている取得は古い設定のまま続く）。
    /// 場所の directory が無くても拒まず、取得元が「無い」と答える。LAN の URL が使えない時は LAN の取得元を足さず、理由を注意に出す。
    /// </para>
    /// </summary>
    internal static class ContentOriginSettings
    {
        /// <summary>結果と選んだ base の記録に出る、既定の directory の取得元の id（製品の登録の値）。</summary>
        internal static string LocalPublishOriginId => PlayHostAccess.Default.Read().Require().LocalPublishOriginId;
        /// <summary>LAN の取得元の id（製品の登録の値）。</summary>
        internal static string LanOriginId => PlayHostAccess.Default.Read().Require().LanOriginId;
        internal const string SettingsPath = "UserSettings/OSMContentOrigin.json";

        [Serializable]
        internal sealed class Settings
        {
            /// <summary>取得元の root の絶対 path。空なら既定の root。</summary>
            public string originRoot = "";
            /// <summary>LAN の取得元の URL（絶対の http(s)）。空なら LAN の取得元を使わない。</summary>
            public string lanBaseUrl = "";
        }

        /// <summary>1 回の読みで決まる、取得元の列を決める値。</summary>
        internal readonly struct Resolved
        {
            internal Resolved(string root, string lanBaseUrl, IReadOnlyList<string> notes,
                string? rootProblem = null, string? lanProblem = null, bool unreadable = false)
            {
                Root = root;
                LanBaseUrl = lanBaseUrl;
                Notes = notes;
                RootProblem = rootProblem;
                LanProblem = lanProblem;
                Unreadable = unreadable;
            }

            internal string Root { get; }
            /// <summary>使える LAN の URL（使えない・無い時は空）。</summary>
            internal string LanBaseUrl { get; }
            internal IReadOnlyList<string> Notes { get; }
            internal string? RootProblem { get; }
            internal string? LanProblem { get; }
            internal bool Unreadable { get; }
        }

        /// <summary>製品の登録の手元の取得元の既定の root。</summary>
        internal static string DefaultRoot => Path.GetFullPath(PlayHostAccess.Default.Read().Require().DefaultOriginRoot);

        /// <summary>取得元の root と、既定に戻した理由（戻していなければ空）。file が無い・壊れている・相対 path の時は既定の root。</summary>
        internal static (string Root, string Note) ResolveRoot(string settingsPath, string defaultRoot)
        {
            var resolved = Resolve(settingsPath, defaultRoot, includeLan: false);
            return (resolved.Root, resolved.Notes.Count == 0 ? string.Empty : resolved.Notes[0]);
        }

        /// <summary>設定の file を 1 回だけ読み、取得元の root と LAN の URL を決める。</summary>
        internal static Resolved Resolve(string settingsPath, string defaultRoot) => Resolve(settingsPath, defaultRoot, includeLan: true);

        private static Resolved Resolve(string settingsPath, string defaultRoot, bool includeLan)
        {
            if (!File.Exists(settingsPath)) return new Resolved(defaultRoot, string.Empty, Array.Empty<string>());
            Settings? value;
            try { value = JsonUtility.FromJson<Settings>(File.ReadAllText(settingsPath)); }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
            {
                var problem = settingsPath + " cannot be read (" + ex.Message + "); the default origin root is used.";
                return new Resolved(defaultRoot, string.Empty, new[] { problem }, problem, problem, unreadable: true);
            }
            if (value == null) return new Resolved(defaultRoot, string.Empty, Array.Empty<string>());
            var notes = new List<string>();
            var root = defaultRoot;
            string? rootProblem = null, lanProblem = null;
            if (!string.IsNullOrWhiteSpace(value.originRoot))
            {
                if (Path.IsPathRooted(value.originRoot)) root = Path.GetFullPath(value.originRoot);
                else notes.Add(rootProblem = "originRoot in " + settingsPath + " is not absolute; the default origin root is used.");
            }
            var lan = string.Empty;
            if (includeLan && !string.IsNullOrWhiteSpace(value.lanBaseUrl))
            {
                if (TryLanUri(value.lanBaseUrl, out _)) lan = value.lanBaseUrl.Trim();
                else notes.Add(lanProblem = "lanBaseUrl in " + settingsPath + " is not an absolute http(s) URL; the LAN origin is not used.");
            }
            return new Resolved(root, lan, notes, rootProblem, lanProblem);
        }

        /// <summary>LAN の URL として使えるか（絶対の http か https）。</summary>
        internal static bool TryLanUri(string value, out Uri uri)
        {
            if (Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var parsed) && (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps))
            {
                uri = parsed;
                return true;
            }
            uri = null!;
            return false;
        }

        internal static IReadOnlyList<ContentAcquisitionOrigin> Origins(string root) => Origins(root, null);

        /// <summary>取得元の列（手元 → LAN）。<paramref name="lanBaseUrl"/> が使えない値なら LAN の取得元を足さない。</summary>
        internal static IReadOnlyList<ContentAcquisitionOrigin> Origins(string root, string? lanBaseUrl) =>
            Origins(root, lanBaseUrl, PlayHostAccess.Default.Read().Require());

        /// <summary>取得元の列。id は <paramref name="host"/> の登録の値。</summary>
        internal static IReadOnlyList<ContentAcquisitionOrigin> Origins(string root, string? lanBaseUrl, PlayEntryHost host)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            var origins = new List<ContentAcquisitionOrigin>
            {
                new(ContentOrigins.Directory(host.LocalPublishOriginId, root), ContentOriginTrust.AcceptDeclared),
            };
            if (!string.IsNullOrWhiteSpace(lanBaseUrl) && TryLanUri(lanBaseUrl!, out var uri))
                origins.Add(new ContentAcquisitionOrigin(ContentOrigins.Http(host.LanOriginId, uri), ContentOriginTrust.AcceptDeclared));
            return origins;
        }
    }
}
