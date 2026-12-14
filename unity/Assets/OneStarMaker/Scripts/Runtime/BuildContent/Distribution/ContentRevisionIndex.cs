#nullable enable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using UnityEngine;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    // revision の索引（`<公開先>/<revision>/revision.json`）の保存形。1 つの build の revision を分けた単位の集合を、
    // 各単位の transport manifest の SHA-256 で結ぶ。利用者はこの file の bytes の SHA-256 を pin する。
    // 並びは値から決まる（単位は名前、root は logical key・kind・表現、複製は GUID の ordinal 順）ので、同じ build の結果からは同じ bytes。
    [Serializable]
    public sealed class ContentRevisionIndexFile
    {
        public int version;
        public string contentSet = "";
        public string revision = "";
        public string target = "";
        public string unityVersion = "";
        public int rootSchemaVersion;
        public string bootstrapUnit = "";
        // 宣言（単位の木・bootstrap）と単位ごとの root の key の正規化した列の SHA-256。
        public string planDigest = "";
        public ContentRevisionIndexUnitFile[] units = Array.Empty<ContentRevisionIndexUnitFile>();
        public ContentRevisionDuplicationFile duplication = new();
    }

    [Serializable]
    public sealed class ContentRevisionIndexUnitFile
    {
        public string name = "";
        // 親の単位の名前。common だけが空。単位の木の正本で、索引の digest に覆われる。
        public string parent = "";
        public string identity = "";
        public string manifestSha256 = "";
        // content/ の file の size の和（取得の転送量）。
        public long contentBytes;
        // 単位の Unity の build の所要（ミリ秒）。境界の粒度を決める材料の観測で、照合には使わない。
        public long buildMilliseconds;
        public ContentTransportIndexEntry[] roots = Array.Empty<ContentTransportIndexEntry>();
    }

    [Serializable]
    public sealed class ContentRevisionDuplicationFile
    {
        // 2 つ以上の単位の閉包に入った source の asset（GUID の ordinal 順）。
        public ContentRevisionDuplicatedSourceFile[] sources = Array.Empty<ContentRevisionDuplicatedSourceFile>();
        // content/ の file で、sha256 が 2 つ以上の単位に同じ値で現れる file の数（全ての単位の出現を数える）と bytes の和。
        public int identicalFiles;
        public long identicalBytes;
    }

    [Serializable]
    public sealed class ContentRevisionDuplicatedSourceFile
    {
        public string guid = "";
        public string path = "";
        public string[] units = Array.Empty<string>();
    }

    public enum ContentRevisionIndexFailure
    {
        None,
        /// <summary>file が manifest と同じ上限（4 MiB）を超える。</summary>
        TooLarge,
        /// <summary>bytes の sha256 が pin した digest と違う。</summary>
        DigestMismatch,
        /// <summary>UTF-8 の JSON の object として読めない、または必須の欄が無い。</summary>
        InvalidFormat,
        /// <summary>版が 1 でない。</summary>
        UnsupportedVersion,
        /// <summary>値の検査に落ちた（木が成り立たない、bootstrap が無い、identity の不一致、key の重なり等）。</summary>
        InvalidIndex,
    }

    /// <summary>検証済みの索引の単位 1 つ。</summary>
    public sealed class ContentRevisionIndexUnit
    {
        internal ContentRevisionIndexUnit(string name, string? parent, string identity, string manifestSha256, long contentBytes,
            long buildMilliseconds, IReadOnlyList<ContentTransportIndexEntry> roots)
        {
            Name = name; Parent = parent; Identity = identity; ManifestSha256 = manifestSha256; ContentBytes = contentBytes;
            BuildMilliseconds = buildMilliseconds; Roots = roots;
        }

        public string Name { get; }
        /// <summary>親の単位。common だけが null。</summary>
        public string? Parent { get; }
        public string Identity { get; }
        public string ManifestSha256 { get; }
        public long ContentBytes { get; }
        public long BuildMilliseconds { get; }
        public IReadOnlyList<ContentTransportIndexEntry> Roots { get; }
    }

    /// <summary>2 つ以上の単位に写った source の asset。</summary>
    public sealed class ContentRevisionDuplicatedSource
    {
        internal ContentRevisionDuplicatedSource(string guid, string path, IReadOnlyList<string> units) { Guid = guid; Path = path; Units = units; }
        public string Guid { get; }
        public string Path { get; }
        public IReadOnlyList<string> Units { get; }
    }

    /// <summary>
    /// revision の索引の読み口。登録も content の file も開かず、索引の bytes だけで、単位の木・key から単位の照合・祖先の列・観測を答える。
    /// 祖先の列を出すのは <see cref="Ancestors"/> だけで、取得と登録はこの関数を使う（規則を 2 か所に書かない）。
    /// </summary>
    /// <remarks>
    /// 読む順は目的 build の索引と同じ: (a) 上限と digest、(b) 形（JSON の object と必須の欄）、(c) 版、(d) 値。値の検査は、
    /// common がちょうど 1 つで親を持たず、他の全ての単位の親が索引にあり環が無いこと、bootstrap の単位があること、
    /// 単位の名前の規則と大文字小文字を無視した一意、各単位の identity が revision と名前から作った値であること、
    /// 1 つの (logical key, kind) の全ての表現が 1 つの単位にあり、単位の間で root の key が重ならないこと。
    /// どれかに落ちた索引は検証の失敗で、別の解釈に落とさない。
    /// </remarks>
    public sealed class ContentRevisionIndex
    {
        /// <summary>単位の identity の区切り。今の build の identity（UTC 時刻 + GUID）は '.' を含まないので重ならない。</summary>
        public const string UnitSeparator = ".u.";
        public const string CommonUnit = "common";
        public const int MaxUnitNameLength = 48;
        public const string FileName = "revision.json";

        private readonly Dictionary<string, ContentRevisionIndexUnit> _byName;
        private readonly ContentEntryTable<string>? _keys;

        private ContentRevisionIndex(ContentRevisionIndexFailure failure, string detail, ContentRevisionIndexFile? file,
            IReadOnlyList<ContentRevisionIndexUnit> units, ContentEntryTable<string>? keys, string? digest)
        {
            Failure = failure;
            Detail = detail;
            Units = units;
            _keys = keys;
            _byName = units.ToDictionary(x => x.Name, StringComparer.Ordinal);
            Sha256 = digest;
            if (file == null) return;
            ContentSet = file.contentSet; Revision = file.revision; Target = file.target; UnityVersion = file.unityVersion; RootSchemaVersion = file.rootSchemaVersion;
            BootstrapUnit = file.bootstrapUnit; PlanDigest = file.planDigest;
            Duplications = Array.AsReadOnly(file.duplication.sources.Select(x => new ContentRevisionDuplicatedSource(
                x.guid, x.path, Array.AsReadOnly((string[])x.units.Clone()))).ToArray());
            IdenticalFiles = file.duplication.identicalFiles;
            IdenticalBytes = file.duplication.identicalBytes;
        }

        public bool IsValid => Failure == ContentRevisionIndexFailure.None;
        public ContentRevisionIndexFailure Failure { get; }
        /// <summary>診断用の説明。分岐には <see cref="Failure"/> を使う。</summary>
        public string Detail { get; }
        /// <summary>検証した bytes の SHA-256（pin した digest と同じ値）。検証に落ちた時は null。</summary>
        public string? Sha256 { get; }
        public string ContentSet { get; } = "";
        public string Revision { get; } = "";
        public string Target { get; } = "";
        public string UnityVersion { get; } = "";
        /// <summary>索引が書く root schema の版（索引の値そのもの。要求時解決の候補の互換の事実に使う）。</summary>
        internal int RootSchemaVersion { get; }
        public string BootstrapUnit { get; } = "";
        public string PlanDigest { get; } = "";
        /// <summary>単位（単位の木の親 → 子、同じ深さは名前の ordinal 順。登録の順と同じ）。検証に落ちた時は空。</summary>
        public IReadOnlyList<ContentRevisionIndexUnit> Units { get; }
        public IReadOnlyList<ContentRevisionDuplicatedSource> Duplications { get; } = Array.Empty<ContentRevisionDuplicatedSource>();
        public int IdenticalFiles { get; }
        public long IdenticalBytes { get; }

        /// <summary>bootstrap の単位とその祖先の content の bytes の和（Play を始めるのに最低限取る量）。</summary>
        public long BootstrapClosureBytes
        {
            get
            {
                RequireValid();
                return Ancestors(BootstrapUnit).Concat(new[] { BootstrapUnit }).Sum(x => _byName[x].ContentBytes);
            }
        }

        /// <summary>単位の identity（<c>&lt;revision&gt;.u.&lt;unit&gt;</c>）。</summary>
        public static string UnitIdentity(string revision, string unit) => revision + UnitSeparator + unit;

        /// <summary>identity が単位の identity の形（<see cref="UnitSeparator"/> を含む）か。受け入れの根拠ではなく、拒む側にだけ使う。</summary>
        public static bool IsUnitIdentity(string? identity) => identity != null && identity.Contains(UnitSeparator);

        public static bool IsValidUnitName(string? name)
            => !string.IsNullOrEmpty(name) && name!.Length <= MaxUnitNameLength && name.IndexOf('.') < 0 && ContentManifestValidation.Segment(name);

        public ContentRevisionIndexUnit? FindUnit(string name)
        {
            RequireValid();
            return name != null && _byName.TryGetValue(name, out var unit) ? unit : null;
        }

        /// <summary>
        /// 単位の祖先の列（一番上の common から親まで）。取得で足す単位と、登録で揃っていることを求める単位はこの列。
        /// </summary>
        /// <exception cref="ArgumentException">索引に無い単位。</exception>
        public IReadOnlyList<string> Ancestors(string unit)
        {
            RequireValid();
            if (unit == null || !_byName.TryGetValue(unit, out var current))
                throw new ArgumentException("The unit is not in the revision index: " + unit, nameof(unit));
            var list = new List<string>();
            while (current.Parent != null)
            {
                list.Add(current.Parent);
                current = _byName[current.Parent];
            }
            list.Reverse();
            return list.AsReadOnly();
        }

        /// <summary>
        /// 選んだ単位とその祖先の全て（登録の順: 単位の木の親 → 子、同じ深さは名前の ordinal 順）。
        /// </summary>
        public IReadOnlyList<string> WithAncestors(IEnumerable<string> units)
        {
            RequireValid();
            if (units == null) throw new ArgumentNullException(nameof(units));
            var set = new HashSet<string>(StringComparer.Ordinal);
            foreach (var unit in units)
            {
                foreach (var ancestor in Ancestors(unit)) set.Add(ancestor);
                set.Add(unit);
            }
            return Units.Select(x => x.Name).Where(set.Contains).ToList().AsReadOnly();
        }

        /// <summary>
        /// key（logical key・kind・表現）を持つ単位の名前。表現の fallback は登録した directory の解決と同じ（要求した表現が無ければ Full）。
        /// 1 つの key の全ての表現は 1 つの単位にあるので、答えは登録した単位の集合に依らない。どの単位にも無ければ null。
        /// </summary>
        public string? FindUnitOf(BuildContentKind kind, string logicalKey, string? representation = null)
        {
            RequireValid();
            if (logicalKey == null) throw new ArgumentNullException(nameof(logicalKey));
            return _keys!.TryResolve(logicalKey, representation, kind, out var unit) ? unit : null;
        }

        public static ContentRevisionIndex Read(byte[] bytes, string expectedSha256)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            if (expectedSha256 == null) throw new ArgumentNullException(nameof(expectedSha256));
            if (bytes.Length > ContentManifestValidation.MaxManifestBytes)
                return Invalid(ContentRevisionIndexFailure.TooLarge, "The revision index exceeds its byte limit.");
            var digest = ContentDeliveryFiles.Sha256(bytes);
            if (!string.Equals(digest, expectedSha256, StringComparison.Ordinal))
                return Invalid(ContentRevisionIndexFailure.DigestMismatch, "The revision index digest does not match the pinned digest.");
            ContentRevisionIndexFile? file;
            try
            {
                var json = new UTF8Encoding(false, true).GetString(bytes);
                ContentManifestValidation.RequireObjectFields(json, "version", "contentSet", "revision", "target", "unityVersion",
                    "rootSchemaVersion", "bootstrapUnit", "planDigest", "units", "duplication");
                file = JsonUtility.FromJson<ContentRevisionIndexFile>(json);
            }
            catch (Exception ex) when (ex is DecoderFallbackException or ContentDeliveryException or ArgumentException)
            {
                return Invalid(ContentRevisionIndexFailure.InvalidFormat, "The revision index is not a valid JSON object: " + ex.Message);
            }
            if (file == null) return Invalid(ContentRevisionIndexFailure.InvalidFormat, "The revision index is empty.");
            if (file.version != 1)
                return Invalid(ContentRevisionIndexFailure.UnsupportedVersion, "The revision index version " + file.version + " is not supported.");
            return Validate(file, digest);
        }

        private static ContentRevisionIndex Validate(ContentRevisionIndexFile file, string digest)
        {
            if (!ContentManifestValidation.Segment(file.contentSet) || !ContentManifestValidation.Segment(file.revision) || IsUnitIdentity(file.revision)
                || string.IsNullOrEmpty(file.target))
                return Invalid(ContentRevisionIndexFailure.InvalidIndex, "The revision index has an invalid content set, revision or target.");
            // Unity の版は照合しない記録（要求時解決の事実と登録の Warning に使う）。記録として必須なので、空・空白は形式の不備として拒む。
            if (string.IsNullOrWhiteSpace(file.unityVersion))
                return Invalid(ContentRevisionIndexFailure.InvalidIndex, "The revision index has a blank Unity version.");
            if (file.units == null || file.units.Any(x => x == null) || file.duplication == null || file.duplication.sources == null)
                return Invalid(ContentRevisionIndexFailure.InvalidIndex, "The revision index has a null unit or duplication table.");
            var names = new HashSet<string>(StringComparer.Ordinal);
            var folded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var unit in file.units)
            {
                if (!IsValidUnitName(unit.name))
                    return Invalid(ContentRevisionIndexFailure.InvalidIndex, "The unit name is invalid: " + unit.name);
                if (!names.Add(unit.name) || !folded.Add(unit.name))
                    return Invalid(ContentRevisionIndexFailure.InvalidIndex, "The unit name is not unique (case-insensitive): " + unit.name);
                if (!string.Equals(unit.identity, UnitIdentity(file.revision, unit.name), StringComparison.Ordinal))
                    return Invalid(ContentRevisionIndexFailure.InvalidIndex, "The unit identity does not match the revision and unit name: " + unit.identity);
                if (!ContentManifestValidation.Hash(unit.manifestSha256))
                    return Invalid(ContentRevisionIndexFailure.InvalidIndex, "The unit manifest digest is not a SHA-256: " + unit.name);
                if (unit.contentBytes < 0 || unit.buildMilliseconds < 0 || unit.roots == null)
                    return Invalid(ContentRevisionIndexFailure.InvalidIndex, "The unit has negative sizes or no root list: " + unit.name);
            }
            var tops = file.units.Where(x => x.parent.Length == 0).ToArray();
            if (tops.Length != 1 || !string.Equals(tops[0].name, CommonUnit, StringComparison.Ordinal))
                return Invalid(ContentRevisionIndexFailure.InvalidIndex, "The unit tree must have exactly one top unit named '" + CommonUnit + "'.");
            var parents = file.units.ToDictionary(x => x.name, x => x.parent.Length == 0 ? null : x.parent, StringComparer.Ordinal);
            foreach (var unit in file.units)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                var current = unit.name;
                while (current != null)
                {
                    if (!seen.Add(current)) return Invalid(ContentRevisionIndexFailure.InvalidIndex, "The unit tree has a cycle at " + unit.name + ".");
                    if (!parents.TryGetValue(current, out var parent))
                        return Invalid(ContentRevisionIndexFailure.InvalidIndex, "The parent unit is not in the index: " + current);
                    current = parent;
                }
            }
            if (!names.Contains(file.bootstrapUnit))
                return Invalid(ContentRevisionIndexFailure.InvalidIndex, "The bootstrap unit is not in the index: " + file.bootstrapUnit);
            var keys = new ContentEntryTable<string>();
            var keyUnits = new Dictionary<(string, string), string>();
            foreach (var unit in file.units)
                foreach (var entry in unit.roots)
                {
                    if (entry == null || string.IsNullOrWhiteSpace(entry.logicalKey) || entry.representation == null
                        || (entry.representation.Length != 0 && string.IsNullOrWhiteSpace(entry.representation)))
                        return Invalid(ContentRevisionIndexFailure.InvalidIndex, "A root entry has a missing or blank value in unit " + unit.name + ".");
                    BuildContentKind kind;
                    if (string.Equals(entry.kind, nameof(BuildContentKind.Scene), StringComparison.Ordinal)) kind = BuildContentKind.Scene;
                    else if (string.Equals(entry.kind, nameof(BuildContentKind.Object), StringComparison.Ordinal)) kind = BuildContentKind.Object;
                    else return Invalid(ContentRevisionIndexFailure.InvalidIndex, "A root entry kind is unknown: " + entry.kind);
                    if (keyUnits.TryGetValue((entry.logicalKey, entry.kind), out var owner) && !string.Equals(owner, unit.name, StringComparison.Ordinal))
                        return Invalid(ContentRevisionIndexFailure.InvalidIndex,
                            "The key " + entry.logicalKey + " (" + entry.kind + ") is in units " + owner + " and " + unit.name + ".");
                    keyUnits[(entry.logicalKey, entry.kind)] = unit.name;
                    if (!keys.TryAdd(entry.logicalKey, entry.representation, kind, unit.name))
                        return Invalid(ContentRevisionIndexFailure.InvalidIndex, "The revision index contains duplicate root entries: " + entry.logicalKey);
                }
            int Depth(string name) { var d = 0; for (var p = parents[name]; p != null; p = parents[p]) d++; return d; }
            var units = file.units.OrderBy(x => Depth(x.name)).ThenBy(x => x.name, StringComparer.Ordinal)
                .Select(x => new ContentRevisionIndexUnit(x.name, x.parent.Length == 0 ? null : x.parent, x.identity, x.manifestSha256,
                    x.contentBytes, x.buildMilliseconds, Array.AsReadOnly(x.roots.Select(Copy).ToArray())))
                .ToArray();
            return new ContentRevisionIndex(ContentRevisionIndexFailure.None, "The revision index is valid.", file, Array.AsReadOnly(units), keys, digest);
        }

        private static ContentTransportIndexEntry Copy(ContentTransportIndexEntry x)
            => new ContentTransportIndexEntry { logicalKey = x.logicalKey, kind = x.kind, representation = x.representation };

        private void RequireValid()
        {
            if (!IsValid) throw new InvalidOperationException("The revision index is not valid: " + Failure + " (" + Detail + ").");
        }

        private static ContentRevisionIndex Invalid(ContentRevisionIndexFailure failure, string detail)
            => new(failure, detail, null, Array.Empty<ContentRevisionIndexUnit>(), null, null);
    }
}
