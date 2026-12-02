#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// pin の file の、1 つの宣言と target についての読みの結果。<see cref="Problem"/> が空でなければ読めず（<see cref="Pin"/> は null）、
    /// 空で <see cref="Pin"/> が null なら pin なし（file が無い、その宣言と target の entry が無い、読まない設定）。
    /// </summary>
    internal sealed class ContentPinRead
    {
        internal ContentPinRead(string path, string contentSet, string target, ContentPin? pin, string problem)
        {
            Path = path;
            ContentSet = contentSet;
            Target = target;
            Pin = pin;
            Problem = problem;
        }

        internal string Path { get; }
        internal string ContentSet { get; }
        internal string Target { get; }
        internal ContentPin? Pin { get; }
        internal string Problem { get; }

        /// <summary>合流の key と結果の欄に入れる pin の revision（pin なしは空）。</summary>
        internal string KeyRevision => Pin?.Revision ?? string.Empty;

        /// <summary>合流の key と結果の欄に入れる pin の digest（pin なしは空）。</summary>
        internal string KeyManifestSha256 => Pin?.ManifestSha256 ?? string.Empty;

        /// <summary>
        /// 取得の要求に入れる pin。読めない pin は例外にする: 取得はこれを設定の読みの失敗として拒み、「pin なし」と読んで head へ
        /// 切り替えない（利用者は pin を置いた時点で head を使わない意思を示している）。
        /// </summary>
        internal ContentPin? RequirePin()
        {
            if (Problem.Length != 0) throw new InvalidOperationException(Problem);
            return Pin;
        }

        /// <summary>利用者向けの pin の 1 行（Play の候補の拒否の理由に載る）。pin がある時だけ使う。</summary>
        internal string Describe() =>
            "The pin file " + Path + " pins " + ContentSet + " " + Target + " to " + KeyRevision + " (manifest " + KeyManifestSha256 + ").";
    }

    /// <summary>
    /// checkout ごとの pin の file（<c>UserSettings/OSMContentPin.json</c>。git 管理外）を読む。形は
    /// <c>{"version":1,"pins":[{"contentSet","target","revision","manifestSha256"}]}</c>。
    /// <para>
    /// 書くのは利用者と外部の道具（CI・VCS の adapter・checkout hook）で、製品の code はこの file を書かない（壊れた file を書き直して
    /// 他の entry を失わせる経路を作らない）。呼ばれるたびに読み、Editor の中に写しを持たない。
    /// </para>
    /// <para>
    /// 読めない file（壊れた JSON、版が 1 でない、同じ宣言と target の entry が 2 件以上、どれかの entry の値が <see cref="ContentPin"/> の
    /// 検査に落ちる）は、聞かれた宣言と target の entry が正しくても file 全体を読めないとする（1 つの file の一部だけを信じる規則を作らない）。
    /// 例外は漏らさず、理由に file の path を入れて返す（pin を使わない利用者の Play を壊さない）。
    /// </para>
    /// </summary>
    internal static class ContentPinFile
    {
        internal const string DefaultPath = "UserSettings/OSMContentPin.json";

        [Serializable]
        private sealed class Document
        {
            // 欄の無い file を版 1 と読まない。
            public int version;
            public Entry[] pins = Array.Empty<Entry>();
        }

        [Serializable]
        private sealed class Entry
        {
            public string contentSet = "";
            public string target = "";
            public string revision = "";
            public string manifestSha256 = "";
        }

        /// <summary>
        /// <paramref name="path"/> が空なら読まない（pin なし）。file が無い（file か親の directory が無いと分かった）時だけ pin なしで、
        /// それ以外の読みの失敗は理由つきの読めない pin にする。
        /// <para>
        /// 先に <see cref="File.Exists"/> で分けない: <see cref="File.Exists"/> は権限が足りない・path が directory・path の形が不正などで
        /// 存在を確かめられない時も偽を返すので、実在するが読めない pin の file を「pin なし」と読み、head へ黙って切り替えてしまう。
        /// 直に読み、不存在の例外だけを pin なしにする。
        /// </para>
        /// </summary>
        internal static ContentPinRead Read(string path, string contentSet, string target)
        {
            if (string.IsNullOrEmpty(path)) return new ContentPinRead(string.Empty, contentSet, target, null, string.Empty);
            string text;
            try { text = File.ReadAllText(path, new UTF8Encoding(false, true)); }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                return new ContentPinRead(path, contentSet, target, null, string.Empty);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException
                                           or DecoderFallbackException or System.Security.SecurityException)
            {
                return Unreadable(path, contentSet, target, ex.Message);
            }
            return Parse(text, path, contentSet, target);
        }

        /// <summary>file の本文の検査（<see cref="Read"/> の後段。<paramref name="path"/> は理由に載せるだけ）。</summary>
        internal static ContentPinRead Parse(string json, string path, string contentSet, string target)
        {
            Document? document;
            try { document = JsonUtility.FromJson<Document>(json); }
            catch (ArgumentException ex) { return Unreadable(path, contentSet, target, "it is not valid JSON (" + ex.Message + ")"); }
            if (document == null) return Unreadable(path, contentSet, target, "it is not a JSON object");
            if (document.version != 1) return Unreadable(path, contentSet, target, "version " + document.version + " is not supported (expected 1)");
            var pins = document.pins ?? Array.Empty<Entry>();

            ContentPin? found = null;
            var keys = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < pins.Length; i++)
            {
                var entry = pins[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.contentSet) || string.IsNullOrWhiteSpace(entry.target))
                    return Unreadable(path, contentSet, target, "pins[" + i + "] has no contentSet or target");
                ContentPin pin;
                try { pin = new ContentPin(entry.revision, entry.manifestSha256); }
                catch (ArgumentException ex) { return Unreadable(path, contentSet, target, "pins[" + i + "] is not a valid pin (" + ex.Message + ")"); }
                if (!keys.Add(entry.contentSet + "\n" + entry.target))
                    return Unreadable(path, contentSet, target, "more than one pin for " + entry.contentSet + " " + entry.target);
                if (string.Equals(entry.contentSet, contentSet, StringComparison.Ordinal) && string.Equals(entry.target, target, StringComparison.Ordinal))
                    found = pin;
            }
            return new ContentPinRead(path, contentSet, target, found, string.Empty);
        }

        private static ContentPinRead Unreadable(string path, string contentSet, string target, string reason) =>
            new(path, contentSet, target, null, "The pin file " + path + " cannot be read: " + reason + ". Fix or remove it; the head is not used instead.");
    }
}
