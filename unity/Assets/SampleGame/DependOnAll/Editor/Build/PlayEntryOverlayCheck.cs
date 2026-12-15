#nullable enable

using System;
using System.IO;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// 起動の上書きつきの登録の 1 行（<c>identity=… baseRevision=… path=…</c>）の読みと、入口の計画との照合。状態を持たない。
    /// <para>
    /// path の比べ方は Runtime の <c>ContentRevisionGate.TryNormalize</c>（internal）と同じ規則を写したもの: 絶対 path だけを比べ、
    /// <see cref="Path.GetFullPath(string)"/> で畳み、末尾の区切りを落とし（root の区切りは残す）、Windows では大小文字を区別しない。
    /// この Editor assembly からは Runtime の internal を呼べないので写している。規則が一致する事は test が表で固定する。record が
    /// Framework の Editor assembly へ移る時（Runtime の internal を見られる）に、Runtime の規則を直接呼んで写しを消す。
    /// </para>
    /// </summary>
    internal static class PlayEntryOverlayCheck
    {
        private const string IdentityField = "identity=";
        private const string BaseRevisionField = " baseRevision=";
        private const string PathField = " path=";

        /// <summary>登録の行が言う上書きの identity・base の revision・path（行に無い欄は空）。</summary>
        internal readonly struct Registration
        {
            internal Registration(string identity, string baseRevision, string path)
            {
                Identity = identity;
                BaseRevision = baseRevision;
                Path = path;
            }

            internal string Identity { get; }
            internal string BaseRevision { get; }
            internal string Path { get; }
        }

        /// <summary>
        /// 登録の行を読む。path は行末まで（空白を含む path を切らない）。identity と base の revision は空白を含まない値なので次の欄の前まで。
        /// 欄の順は Runtime の <c>ContentOverlayStartup.FormatRegistered</c> と同じ。
        /// </summary>
        internal static Registration Parse(string message)
        {
            var identityStart = message.IndexOf(IdentityField, StringComparison.Ordinal);
            if (identityStart < 0) return new Registration("", "", "");
            identityStart += IdentityField.Length;
            var revisionAt = message.IndexOf(BaseRevisionField, identityStart, StringComparison.Ordinal);
            var pathAt = revisionAt < 0 ? -1 : message.IndexOf(PathField, revisionAt + BaseRevisionField.Length, StringComparison.Ordinal);
            var identityEnd = revisionAt >= 0 ? revisionAt : message.IndexOf(' ', identityStart);
            var identity = identityEnd < 0 ? message.Substring(identityStart) : message.Substring(identityStart, identityEnd - identityStart);
            if (revisionAt < 0) return new Registration(identity, "", "");
            var revisionStart = revisionAt + BaseRevisionField.Length;
            var revision = pathAt < 0 ? message.Substring(revisionStart) : message.Substring(revisionStart, pathAt - revisionStart);
            var path = pathAt < 0 ? "" : message.Substring(pathAt + PathField.Length).TrimEnd('\r', '\n');
            return new Registration(identity, revision, path);
        }

        /// <summary>計画した上書き（identity・base の revision・path）と登録の行の 3 つが全て一致するか。計画の identity が空なら偽。</summary>
        internal static bool Matches(string plannedIdentity, string plannedBaseRevision, string plannedPath, Registration registered) =>
            plannedIdentity.Length != 0
            && string.Equals(plannedIdentity, registered.Identity, StringComparison.Ordinal)
            && string.Equals(plannedBaseRevision, registered.BaseRevision, StringComparison.Ordinal)
            && SamePath(plannedPath, registered.Path);

        /// <summary>2 つの path が同じ directory を指すか（上の規則。どちらかが絶対 path でなければ偽）。</summary>
        internal static bool SamePath(string left, string right) =>
            TryNormalize(left, out var a) && TryNormalize(right, out var b) && string.Equals(a, b, StringComparison.Ordinal);

        private static bool TryNormalize(string path, out string normalized)
        {
            normalized = string.Empty;
            if (string.IsNullOrWhiteSpace(path)) return false;
            try
            {
                if (!System.IO.Path.IsPathRooted(path)) return false;
                var full = System.IO.Path.GetFullPath(path);
                var root = System.IO.Path.GetPathRoot(full) ?? string.Empty;
                full = full.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar);
                if (full.Length < root.Length) full = root;
                normalized = System.IO.Path.DirectorySeparatorChar == '\\' ? full.ToUpperInvariant() : full;
                return true;
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            { return false; }
        }
    }
}
