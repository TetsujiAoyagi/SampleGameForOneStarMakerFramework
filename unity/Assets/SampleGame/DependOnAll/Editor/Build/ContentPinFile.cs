#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using OneStarMaker.Runtime.BuildContent.Distribution;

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
    /// 読めない file（壊れた JSON、最上位が object でない、<c>version</c> が整数の 1 でない、最上位に <c>pins</c> の配列が 1 つだけ無い
    /// （key が無い・<c>null</c>・配列でない・2 つある）、<c>pins</c> の要素が object でない、entry の値が文字列でない
    /// （対にならない surrogate の escape を含む）、key の名前が対にならない surrogate の escape を持つ、
    /// 同じ宣言と target の entry が 2 件以上、どれかの entry の値が <see cref="ContentPin"/> の検査に落ちる）は、聞かれた宣言と target の
    /// entry が正しくても file 全体を読めないとする（1 つの file の一部だけを信じる規則を作らない）。「pin なし」の書き方は明示の
    /// <c>"pins": []</c> だけ。最上位と entry の未知の key は無視する。
    /// 例外は漏らさず、理由に file の path を入れて返す（pin を使わない利用者の Play を壊さない）。
    /// </para>
    /// </summary>
    internal static class ContentPinFile
    {
        internal const string DefaultPath = "UserSettings/OSMContentPin.json";

        private const string NoPinsHint = " (write \"pins\": [] for no pins)";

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

        /// <summary>
        /// file の本文の検査（<see cref="Read"/> の後段。<paramref name="path"/> は理由に載せるだけ）。
        /// <para>
        /// 本文は <see cref="JsonDocument"/> の 1 回の解釈だけで読む。別の解釈（字面の走査や <c>JsonUtility</c>）と組み合わせない:
        /// 2 つの解釈が食い違うと、片方だけが通す字面で「pin なし」に落ちうる。既定の options は末尾のカンマ・comment・root の後の
        /// 余分な文字を <see cref="JsonException"/> にするので、それらは壊れた JSON として読めない。<c>JsonUtility</c> と違って欠けた key や
        /// 型の違う値を既定値で埋めないので、key が無い・<c>null</c>・型が違う値をここで区別して読めない側に倒す。
        /// </para>
        /// </summary>
        internal static ContentPinRead Parse(string json, string path, string contentSet, string target)
        {
            JsonDocument document;
            try { document = JsonDocument.Parse(json); }
            catch (JsonException ex) { return Unreadable(path, contentSet, target, "it is not valid JSON (" + ex.Message + ")"); }
            using (document)
            {
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object) return Unreadable(path, contentSet, target, "it is not a JSON object");

                var problem = Single(root, "it", "version", out var version);
                if (problem != null) return Unreadable(path, contentSet, target, problem + " (expected 1)");
                if (version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var number) || number != 1)
                    return Unreadable(path, contentSet, target, "version " + version.GetRawText() + " is not supported (expected 1)");

                problem = Single(root, "it", "pins", out var pins);
                if (problem != null) return Unreadable(path, contentSet, target, problem + NoPinsHint);
                if (pins.ValueKind != JsonValueKind.Array) return Unreadable(path, contentSet, target, "\"pins\" is not an array" + NoPinsHint);

                ContentPin? found = null;
                var keys = new HashSet<string>(StringComparer.Ordinal);
                var index = 0;
                foreach (var entry in pins.EnumerateArray())
                {
                    var at = "pins[" + index++ + "]";
                    if (entry.ValueKind != JsonValueKind.Object) return Unreadable(path, contentSet, target, at + " is not an object");
                    if (EntryString(entry, at, "contentSet", out var entrySet) is { } setProblem) return Unreadable(path, contentSet, target, setProblem);
                    if (EntryString(entry, at, "target", out var entryTarget) is { } targetProblem) return Unreadable(path, contentSet, target, targetProblem);
                    if (EntryString(entry, at, "revision", out var revision) is { } revisionProblem) return Unreadable(path, contentSet, target, revisionProblem);
                    if (EntryString(entry, at, "manifestSha256", out var digest) is { } digestProblem) return Unreadable(path, contentSet, target, digestProblem);
                    if (string.IsNullOrWhiteSpace(entrySet) || string.IsNullOrWhiteSpace(entryTarget))
                        return Unreadable(path, contentSet, target, at + " has no contentSet or target");
                    ContentPin pin;
                    try { pin = new ContentPin(revision, digest); }
                    catch (ArgumentException ex) { return Unreadable(path, contentSet, target, at + " is not a valid pin (" + ex.Message + ")"); }
                    if (!keys.Add(entrySet + "\n" + entryTarget))
                        return Unreadable(path, contentSet, target, "more than one pin for " + entrySet + " " + entryTarget);
                    if (string.Equals(entrySet, contentSet, StringComparison.Ordinal) && string.Equals(entryTarget, target, StringComparison.Ordinal))
                        found = pin;
                }
                return new ContentPinRead(path, contentSet, target, found, string.Empty);
            }
        }

        /// <summary>
        /// object の <paramref name="name"/>（大文字小文字を区別する）の property がちょうど 1 つならその値を置いて null を返し、
        /// 無い・2 つ以上なら <paramref name="owner"/> を主語にした理由を返す。<see cref="JsonDocument"/> は重複した key を受け入れるので、
        /// どちらを信じるかの規則を作らずに読めない側に倒す。
        /// </summary>
        private static string? Single(JsonElement obj, string owner, string name, out JsonElement value) =>
            Find(obj, owner, name, out value, out var count) ?? (count == 0 ? owner + " has no \"" + name + "\"" : null);

        /// <summary>
        /// object の <paramref name="name"/> の property を数え、2 つ以上なら理由を返す（無い時は <paramref name="count"/> が 0 で null）。
        /// <para>
        /// 名前の比較（<see cref="JsonProperty.NameEquals(string)"/>）も escape した名前をその場で戻すので、対にならない surrogate の
        /// escape を持つ名前で <see cref="InvalidOperationException"/> を投げる（Unity の Mono の <c>System.Text.Json</c> で確かめた）。
        /// その名前が探す key かどうかを決められないので、未知の key として無視せず、理由つきの読めない pin にする。捕まえるのはこの
        /// 比較の例外だけ。
        /// </para>
        /// </summary>
        private static string? Find(JsonElement obj, string owner, string name, out JsonElement value, out int count)
        {
            value = default;
            count = 0;
            foreach (var property in obj.EnumerateObject())
            {
                bool matches;
                try { matches = property.NameEquals(name); }
                catch (InvalidOperationException ex) { return owner + " has a property name that is not a valid string (" + ex.Message + ")"; }
                if (!matches) continue;
                value = property.Value;
                count++;
            }
            return count > 1 ? owner + " has more than one \"" + name + "\"" : null;
        }

        /// <summary>
        /// entry の文字列の値。key が無い時は空にする（空の値は後の検査で読めない pin になる）。文字列でない値と重複した key は理由を返す。
        /// </summary>
        private static string? EntryString(JsonElement entry, string at, string name, out string value)
        {
            value = string.Empty;
            var problem = Find(entry, at, name, out var element, out var count);
            if (problem != null) return problem;
            if (count == 0) return null;
            if (element.ValueKind != JsonValueKind.String) return at + "." + name + " is not a string";
            // JsonDocument は文字列の unescape を GetString まで遅らせる。対にならない surrogate の escape（例 "\ud800"）は構文としては
            // Parse を通り、ここで InvalidOperationException になる。この例外だけを読めない理由にする: Parse の全体を広く捕まえると
            // 他の欠陥まで「読めない pin」に隠れる。
            try { value = element.GetString() ?? string.Empty; }
            catch (InvalidOperationException ex) { return at + "." + name + " is not a valid string (" + ex.Message + ")"; }
            return null;
        }

        private static ContentPinRead Unreadable(string path, string contentSet, string target, string reason) =>
            new(path, contentSet, target, null, "The pin file " + path + " cannot be read: " + reason + ". Fix or remove it; the head is not used instead.");
    }
}
