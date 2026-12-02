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
    /// 読めない file（壊れた JSON、版が 1 でない、最上位に <c>pins</c> の配列が 1 つだけ無い（key が無い・<c>null</c>・配列でない・2 つある）、
    /// 同じ宣言と target の entry が 2 件以上、どれかの entry の値が <see cref="ContentPin"/> の検査に落ちる）は、聞かれた宣言と target の entry が正しくても file 全体を読めないとする（1 つの file の一部だけを信じる規則を作らない）。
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
            var shape = PinsArrayProblem(json);
            if (shape != null) return Unreadable(path, contentSet, target, shape);
            var pins = document.pins;
            if (pins == null) return Unreadable(path, contentSet, target, "\"pins\" is not an array");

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

        /// <summary>
        /// 本文の最上位の object に <c>pins</c> の配列がちょうど 1 つあるかを確かめ、無ければ理由を返す（あれば null）。
        /// <para>
        /// <see cref="JsonUtility"/> は key が無い・<c>null</c>・配列でない <c>pins</c> と <c>"pins": []</c> を区別せず、どれも entry の無い
        /// 文書に読みうる。それを「pin なし」と読むと、書き違えた pin の file で head へ黙って切り替わる（読めない pin の契約に反する）。
        /// そこで本文の字面を最上位の 1 段だけ走査する。値の中身の検査は <see cref="JsonUtility"/> と entry の検査に任せ、ここでは
        /// <c>pins</c> の値が配列で始まることだけを見る。key の大小文字は区別する（<see cref="JsonUtility"/> の欄の対応と同じ）。
        /// 走査できない字面は壊れた JSON として読めない側に倒す。
        /// </para>
        /// </summary>
        private static string? PinsArrayProblem(string json)
        {
            const string broken = "it is not valid JSON";
            var i = SkipSpace(json, 0);
            if (i >= json.Length || json[i] != '{') return "it is not a JSON object";
            i++;
            var pinsCount = 0;
            var expectKey = true;
            while (true)
            {
                i = SkipSpace(json, i);
                if (i >= json.Length) return broken;
                var c = json[i];
                if (c == '}') break;
                if (c == ',' && !expectKey) { expectKey = true; i++; continue; }
                if (c != '"' || !expectKey) return broken;
                var key = ReadString(json, ref i);
                if (key == null) return broken;
                i = SkipSpace(json, i);
                if (i >= json.Length || json[i] != ':') return broken;
                i = SkipSpace(json, i + 1);
                if (i >= json.Length) return broken;
                if (string.Equals(key, "pins", StringComparison.Ordinal))
                {
                    pinsCount++;
                    if (json[i] != '[') return "\"pins\" is not an array (write \"pins\": [] for no pins)";
                }
                i = SkipValue(json, i);
                if (i < 0) return broken;
                expectKey = false;
            }
            if (pinsCount == 0) return "it has no \"pins\" array (write \"pins\": [] for no pins)";
            if (pinsCount > 1) return "it has more than one \"pins\"";
            return null;
        }

        private static int SkipSpace(string s, int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\r' || s[i] == '\n' || s[i] == '\uFEFF')) i++;
            return i;
        }

        /// <summary><paramref name="i"/> の <c>"</c> から文字列を読み、escape を戻した値を返す（閉じない・escape が不正なら null）。</summary>
        private static string? ReadString(string s, ref int i)
        {
            var value = new StringBuilder();
            for (i++; i < s.Length; i++)
            {
                var c = s[i];
                if (c == '"') { i++; return value.ToString(); }
                if (c != '\\') { value.Append(c); continue; }
                if (++i >= s.Length) return null;
                switch (s[i])
                {
                    case '"': value.Append('"'); break;
                    case '\\': value.Append('\\'); break;
                    case '/': value.Append('/'); break;
                    case 'b': value.Append('\b'); break;
                    case 'f': value.Append('\f'); break;
                    case 'n': value.Append('\n'); break;
                    case 'r': value.Append('\r'); break;
                    case 't': value.Append('\t'); break;
                    case 'u':
                        if (i + 4 >= s.Length
                            || !int.TryParse(s.Substring(i + 1, 4), System.Globalization.NumberStyles.AllowHexSpecifier,
                                System.Globalization.CultureInfo.InvariantCulture, out var code)) return null;
                        value.Append((char)code);
                        i += 4;
                        break;
                    default: return null;
                }
            }
            return null;
        }

        /// <summary><paramref name="i"/> から値を 1 つ飛ばし、その次の位置を返す（閉じない値は -1）。入れ子は括弧の深さだけを数える。</summary>
        private static int SkipValue(string s, int i)
        {
            if (s[i] == '"') return ReadString(s, ref i) == null ? -1 : i;
            if (s[i] != '{' && s[i] != '[')
            {
                while (i < s.Length && s[i] != ',' && s[i] != '}' && s[i] != ']' && SkipSpace(s, i) == i) i++;
                return i;
            }
            var depth = 0;
            while (i < s.Length)
            {
                var c = s[i];
                if (c == '"') { if (ReadString(s, ref i) == null) return -1; continue; }
                if (c == '{' || c == '[') depth++;
                else if (c == '}' || c == ']') { depth--; if (depth == 0) return i + 1; }
                i++;
            }
            return -1;
        }

        private static ContentPinRead Unreadable(string path, string contentSet, string target, string reason) =>
            new(path, contentSet, target, null, "The pin file " + path + " cannot be read: " + reason + ". Fix or remove it; the head is not used instead.");
    }
}
