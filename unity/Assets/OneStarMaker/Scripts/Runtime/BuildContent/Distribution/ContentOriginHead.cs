#nullable enable

using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>
    /// 取得元の head の file の形。取得元の root の <c>.origin/&lt;contentSet&gt;/&lt;target&gt;.json</c> に置く。時刻の欄は持たない。
    /// 書き手が別の assembly（Editor の publish）に居るので public にする。
    /// <list type="bullet">
    /// <item>版 1: 単位に分けない目的 build。path は root からの相対の 1 revision の directory（その下に <c>transport.json</c> と <c>content/</c>）、
    /// <see cref="manifestSha256"/> は <c>transport.json</c> の SHA-256。<see cref="form"/> は書かない（版 1 の bytes は今までと同じ）。</item>
    /// <item>版 2: 単位に分けた revision（<see cref="form"/> は <c>"units"</c>）。<see cref="manifestSha256"/> は revision の入口の file
    /// （<c>&lt;revision&gt;/revision.json</c>、索引）の SHA-256、path は revision の名前と等しい（索引は常に <c>&lt;revision&gt;/revision.json</c> から読む）。</item>
    /// </list>
    /// 欄の名前と意味（「revision の入口の file の digest」）を版で揃えるので、head から digest を写す外部の道具は形を知らずに済む。
    /// </summary>
    [Serializable]
    public sealed class ContentOriginHeadFile
    {
        public int version = ContentOriginHead.Version;
        public string contentSet = "";
        public string target = "";
        public string revision = "";
        /// <summary>版 2 だけの欄（<see cref="ContentOriginHead.UnitsForm"/>）。版 1 では空。</summary>
        public string form = "";
        public string manifestSha256 = "";
        public string path = "";
    }

    /// <summary>revision の形: 単位に分けない目的 build（入口の file は <c>transport.json</c>）か、単位に分けた revision（入口の file は <c>revision.json</c>）。</summary>
    public enum ContentRevisionForm { Whole, Units }

    public enum ContentOriginHeadState
    {
        /// <summary>版 1、または <c>form</c> が <c>"units"</c> の版 2 として読めて、照会の contentSet・target と合う。</summary>
        Present,
        /// <summary>版 0（head なし）。file の不在は取得元が自分で確かめて「head なし」と答える。</summary>
        None,
        /// <summary>版 3 以上、または版 2 の知らない <c>form</c>。読み手は使わない。</summary>
        Unsupported,
        /// <summary>形の失敗（大きさ、JSON、型、欄の欠け、相対でない path、hash の形、照会と違う contentSet・target、版 2 の <c>form</c> の欠け、
        /// 版 2 の path が revision と違う）。</summary>
        Invalid,
    }

    public sealed class ContentOriginHeadRead
    {
        internal ContentOriginHeadRead(ContentOriginHeadState state, ContentOriginHeadFile? head, string reason,
            ContentRevisionForm form = ContentRevisionForm.Whole)
        {
            State = state;
            Head = head;
            Reason = reason;
            Form = form;
        }

        public ContentOriginHeadState State { get; }
        /// <summary><see cref="ContentOriginHeadState.Present"/> の時だけ在る。</summary>
        public ContentOriginHeadFile? Head { get; }
        public string Reason { get; }
        /// <summary>head が指す revision の形（版 1 は <see cref="ContentRevisionForm.Whole"/>、版 2 は <see cref="ContentRevisionForm.Units"/>）。
        /// <see cref="ContentOriginHeadState.Present"/> の時だけ意味を持つ。</summary>
        public ContentRevisionForm Form { get; }
    }

    /// <summary><see cref="ContentOriginHead.Create"/>・<see cref="ContentOriginHead.CreateUnits"/> が作った head の bytes と、その中身。</summary>
    public sealed class ContentOriginHeadDraft
    {
        internal ContentOriginHeadDraft(byte[] bytes, ContentOriginHeadFile head)
        {
            Bytes = bytes;
            Head = head;
        }

        public byte[] Bytes { get; }
        public ContentOriginHeadFile Head { get; }
        /// <summary>取得元の root からの head の file の相対 path。</summary>
        public string RelativePath => ContentOriginHead.RelativePath(Head.contentSet, Head.target);
    }

    /// <summary>
    /// head の形の規則を 1 か所に持つ: 作り方（書き手用）と、bytes からの読みと検査（全ての取得元用）。
    /// 読みの規則は <see cref="ContentPurposeIndex"/> に揃える（版 0 は「なし」、3 以上は「未対応」、形の失敗は「壊れている」）。
    /// 版 2 は <c>form</c> が <c>"units"</c> の時だけ読み、<c>form</c> が無ければ「壊れている」、知らない値なら「未対応」にする。
    /// </summary>
    public static class ContentOriginHead
    {
        /// <summary>目的 build の head の版。</summary>
        public const int Version = 1;
        /// <summary>単位に分けた revision の head の版。</summary>
        public const int UnitsVersion = 2;
        /// <summary>版 2 の <c>form</c> の値。</summary>
        public const string UnitsForm = "units";
        public const int MaxBytes = 64 * 1024;
        private const string HeadDirectory = ".origin";

        public static string RelativePath(string contentSet, string target)
        {
            ContentOriginQuery.RequireSegment(contentSet, nameof(contentSet));
            ContentOriginQuery.RequireSegment(target, nameof(target));
            return HeadDirectory + "/" + contentSet + "/" + target + ".json";
        }

        /// <summary>
        /// 公開した <c>transport.json</c> の bytes から contentSet・target・revision と SHA-256 を読んで head の bytes を作る。
        /// 書き手が hash と manifest の解析を写さずに済むよう、ここに置く。manifest の互換（Unity の版など）は見ない
        /// （読み手の installer が見る。head は「何を勧めるか」だけを運ぶ）。
        /// </summary>
        public static ContentOriginHeadDraft Create(byte[] manifestBytes, string relativePath)
        {
            if (manifestBytes == null) throw new ArgumentNullException(nameof(manifestBytes));
            if (manifestBytes.Length > ContentManifestValidation.MaxManifestBytes)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Manifest exceeds its byte limit.");
            if (!ContentManifestValidation.Relative(relativePath))
                throw new ArgumentException("Head path must be relative to the origin root.", nameof(relativePath));
            ContentTransportManifest manifest;
            try
            {
                var json = new UTF8Encoding(false, true).GetString(manifestBytes);
                ContentManifestValidation.ValidateRequiredFields(json);
                manifest = JsonUtility.FromJson<ContentTransportManifest>(json) ?? throw new FormatException();
            }
            catch (Exception ex) when (ex is not ContentDeliveryException)
            {
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Transport manifest JSON is invalid.", ex);
            }
            if (!ContentManifestValidation.Segment(manifest.contentSet) || !ContentManifestValidation.Segment(manifest.target)
                || !ContentManifestValidation.Segment(manifest.revision))
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Manifest identity is invalid.");
            var head = new ContentOriginHeadFile
            {
                contentSet = manifest.contentSet,
                target = manifest.target,
                revision = manifest.revision,
                manifestSha256 = ContentDeliveryFiles.Sha256(manifestBytes),
                path = relativePath,
            };
            // 版 1 の bytes は form の欄を持たない形で書く（今までの書き手の bytes と同じにする）。
            var file = new WholeHeadFile
            {
                contentSet = head.contentSet, target = head.target, revision = head.revision, manifestSha256 = head.manifestSha256, path = head.path,
            };
            return new ContentOriginHeadDraft(new UTF8Encoding(false).GetBytes(JsonUtility.ToJson(file, true)), head);
        }

        /// <summary>
        /// 公開した索引（<c>&lt;revision&gt;/revision.json</c>）の bytes から版 2 の head を作る。索引の構造を検証し（壊れた索引を指す head を書かない）、
        /// digest は bytes の SHA-256、path は索引の revision（canonical）にする。
        /// </summary>
        public static ContentOriginHeadDraft CreateUnits(byte[] indexBytes)
        {
            if (indexBytes == null) throw new ArgumentNullException(nameof(indexBytes));
            var digest = ContentDeliveryFiles.Sha256(indexBytes);
            var index = ContentRevisionIndex.Read(indexBytes, digest);
            if (!index.IsValid)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Revision index is invalid: " + index.Failure + ": " + index.Detail);
            var head = new ContentOriginHeadFile
            {
                version = UnitsVersion,
                contentSet = index.ContentSet,
                target = index.Target,
                revision = index.Revision,
                form = UnitsForm,
                manifestSha256 = digest,
                path = index.Revision,
            };
            return new ContentOriginHeadDraft(new UTF8Encoding(false).GetBytes(JsonUtility.ToJson(head, true)), head);
        }

        // 版 1 の head の書き出しの形（form の欄を持たない）。
        [Serializable]
        private sealed class WholeHeadFile
        {
            public int version = Version;
            public string contentSet = "";
            public string target = "";
            public string revision = "";
            public string manifestSha256 = "";
            public string path = "";
        }

        public static ContentOriginHeadRead Read(byte[] bytes, string contentSet, string target)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            if (bytes.Length > MaxBytes) return Invalid("Head exceeds " + MaxBytes + " bytes.");
            Dictionary<string, char> types;
            string json;
            try
            {
                json = new UTF8Encoding(false, true).GetString(bytes);
                // 構造（重複 key、過深、末尾の残り）は manifest と同じ読み手で拒み、型は平らな object の値の先頭の文字で見る。
                ContentManifestValidation.RequireObjectFields(json, "version");
                types = FlatValueTypes(json);
            }
            catch (Exception ex) when (ex is ContentDeliveryException or ArgumentException or FormatException)
            {
                return Invalid("Head is not a JSON object: " + ex.Message);
            }
            if (types["version"] != 'n') return Invalid("Head version must be a number.");
            ContentOriginHeadFile head;
            try { head = JsonUtility.FromJson<ContentOriginHeadFile>(json) ?? throw new FormatException(); }
            catch (Exception ex) when (ex is ArgumentException or FormatException) { return Invalid("Head cannot be parsed: " + ex.Message); }
            if (head.version == 0) return new ContentOriginHeadRead(ContentOriginHeadState.None, null, "Head version 0 has no head.");
            if (head.version < 0) return Invalid("Head version is negative.");
            if (head.version > UnitsVersion) return new ContentOriginHeadRead(ContentOriginHeadState.Unsupported, null,
                "Head version " + head.version + " is not supported.");
            var form = ContentRevisionForm.Whole;
            if (head.version == UnitsVersion)
            {
                // 版 2 は form で形を名乗る。欠けた form を目的 build と読むと、単位の revision を transport の digest として照合してしまう。
                if (!types.TryGetValue("form", out var formType)) return Invalid("Head version 2 has no form.");
                if (formType != 's') return Invalid("Head field must be a string: form");
                if (!string.Equals(head.form, UnitsForm, StringComparison.Ordinal))
                    return new ContentOriginHeadRead(ContentOriginHeadState.Unsupported, null, "Head form " + head.form + " is not supported.");
                form = ContentRevisionForm.Units;
            }
            else head.form = "";
            foreach (var name in new[] { "contentSet", "target", "revision", "manifestSha256", "path" })
                if (!types.TryGetValue(name, out var type) || type != 's') return Invalid("Head field must be a string: " + name);
            if (!ContentManifestValidation.Segment(head.contentSet) || !ContentManifestValidation.Segment(head.target)
                || !ContentManifestValidation.Segment(head.revision))
                return Invalid("Head identity is invalid.");
            if (!ContentManifestValidation.Hash(head.manifestSha256)) return Invalid("Head digest must be 64 lowercase hex characters.");
            if (!ContentManifestValidation.Relative(head.path)) return Invalid("Head path must be relative.");
            // 版 2 の path は revision の名前と等しい物だけ（索引の所在は常に <revision>/revision.json で、head の宣言から別の所在を引き継がない）。
            if (form == ContentRevisionForm.Units && !string.Equals(head.path, head.revision, StringComparison.Ordinal))
                return Invalid("Head version 2 path must equal the revision: " + head.path);
            if (!string.Equals(head.contentSet, contentSet, StringComparison.Ordinal) || !string.Equals(head.target, target, StringComparison.Ordinal))
                return Invalid("Head is for " + head.contentSet + "/" + head.target + ", not " + contentSet + "/" + target + ".");
            return new ContentOriginHeadRead(ContentOriginHeadState.Present, head, string.Empty, form);
        }

        private static ContentOriginHeadRead Invalid(string reason) => new(ContentOriginHeadState.Invalid, null, reason);

        // 構造の検査を通った JSON の object について、最上位の key ごとの値の種類（s 文字列、n 数、o object、a 配列、b 真偽、z null）を返す。
        // JsonUtility は型の違う値を黙って既定値や別の型に読むので、型の規則は raw の字面で見る。
        private static Dictionary<string, char> FlatValueTypes(string json)
        {
            var types = new Dictionary<string, char>(StringComparer.Ordinal);
            var i = Skip(json, 0);
            if (i >= json.Length || json[i] != '{') throw new FormatException("Expected an object.");
            i = Skip(json, i + 1);
            while (i < json.Length && json[i] != '}')
            {
                var keyEnd = StringEnd(json, i);
                var key = JsonUtility.FromJson<KeyHolder>("{\"k\":" + json.Substring(i, keyEnd - i) + "}").k;
                i = Skip(json, keyEnd);
                i = Skip(json, i + 1); // ':'
                var c = json[i];
                types[key] = c == '"' ? 's' : c == '{' ? 'o' : c == '[' ? 'a' : c == 't' || c == 'f' ? 'b' : c == 'n' ? 'z' : 'n';
                i = Skip(json, ValueEnd(json, i));
                if (i < json.Length && json[i] == ',') i = Skip(json, i + 1);
            }
            return types;
        }

        [Serializable] private sealed class KeyHolder { public string k = ""; }

        private static int Skip(string json, int i)
        {
            while (i < json.Length && json[i] is ' ' or '\r' or '\n' or '\t') i++;
            return i;
        }

        private static int StringEnd(string json, int i)
        {
            for (i++; i < json.Length; i++)
            {
                if (json[i] == '\\') { i++; continue; }
                if (json[i] == '"') return i + 1;
            }
            throw new FormatException("Unterminated string.");
        }

        private static int ValueEnd(string json, int i)
        {
            if (json[i] == '"') return StringEnd(json, i);
            if (json[i] != '{' && json[i] != '[')
            {
                while (i < json.Length && json[i] is not (',' or '}' or ' ' or '\r' or '\n' or '\t')) i++;
                return i;
            }
            var depth = 0;
            for (; i < json.Length; i++)
            {
                if (json[i] == '"') { i = StringEnd(json, i) - 1; continue; }
                if (json[i] is '{' or '[') depth++;
                else if (json[i] is '}' or ']' && --depth == 0) return i + 1;
            }
            throw new FormatException("Unterminated value.");
        }
    }
}
