#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Editor.Build.Content
{
    /// <summary>
    /// 単位に分けた revision の記録の和: 索引と単位ごとの記録（単位の <c>transport.json</c>）から、上書きの計画に渡す 1 つの base の記録を作る。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 単位の publish は sourceFiles・sourceClosure・index を各単位の root の閉包に絞り、閉包の記録の group を単位ごとに振る
    /// （<see cref="ContentTransportPublisher.StageDirectory"/>）。和は sourceFiles と index の和を取り、閉包は root と asset の和を取ってから
    /// group を振り直す（<see cref="ContentSourceClosureRecord.Create"/>）。同じ asset が単位ごとに別の group に入るのは正しい記録の形なので、
    /// group は比べない。比べるのは path の sha256、GUID の path、index の和と索引の root の和、宣言の名前。
    /// </para>
    /// <para>
    /// 和の閉包の記録の状態は今の目的 build の規則に写る: どれかの単位の記録が版 0 なら <see cref="ContentSourceClosureState.Missing"/>、
    /// 未対応の版なら <see cref="ContentSourceClosureState.Unsupported"/>、単位の記録が壊れている・和が矛盾するなら
    /// <see cref="ContentSourceClosureState.Invalid"/>。単位の記録そのものが無い（写しも installed も索引の digest に合わない）時は
    /// sourceFiles も欠けるので、版 0 と同じ分類にせず例外で止める（呼び手の入口は取得のやり直しを案内する）。
    /// </para>
    /// <para>
    /// 単位ごとの閉包（その単位の全ての root の閉包の asset の GUID の和）は、上書きの要る単位の導出（<see cref="ContentUnitOverlayRequirement"/>）が使う。
    /// 和の状態が <see cref="ContentSourceClosureState.Present"/> の時だけ意味を持つ。
    /// </para>
    /// </remarks>
    internal sealed class ContentUnitBaseRecord
    {
        private ContentUnitBaseRecord(ContentRevisionIndex index, ContentTransportManifest manifest, ContentSourceClosureReadResult closure,
            IReadOnlyList<KeyValuePair<string, ISet<string>>> unitClosures, string? declarationName)
        {
            Index = index; Manifest = manifest; Closure = closure; UnitClosures = unitClosures; DeclarationName = declarationName;
        }

        internal ContentRevisionIndex Index { get; }
        /// <summary>和の manifest（contentSet・revision・target は索引の値、revision は <c>.u.</c> の無い名前）。計画の編集の検出が sourceFiles を読む。</summary>
        internal ContentTransportManifest Manifest { get; }
        /// <summary>和の閉包の記録の読みの結果（目的 build の <see cref="ContentSourceClosureRecord.Read"/> と同じ型と状態）。</summary>
        internal ContentSourceClosureReadResult Closure { get; }
        /// <summary>索引の単位の順に、その単位の閉包の asset の GUID の集合（<see cref="Closure"/> が Present の時だけ中身がある）。</summary>
        internal IReadOnlyList<KeyValuePair<string, ISet<string>>> UnitClosures { get; }
        /// <summary>全ての単位で同じ宣言の名前（宣言の無い base では null）。</summary>
        internal string? DeclarationName { get; }

        /// <param name="records">索引の単位の順の記録の bytes（<c>ContentUnitAcquisition.ReadUnitRecords</c> の値。null は「記録なし」）。</param>
        /// <exception cref="InvalidOperationException">記録の無い単位がある、記録が JSON として読めない、記録の contentSet・revision・target が索引と合わない。</exception>
        internal static ContentUnitBaseRecord Create(ContentRevisionIndex index, IReadOnlyList<KeyValuePair<string, byte[]?>> records)
        {
            if (index == null || !index.IsValid) throw new ArgumentException("A verified revision index is required.", nameof(index));
            if (records == null) throw new ArgumentNullException(nameof(records));
            if (!records.Select(x => x.Key).SequenceEqual(index.Units.Select(x => x.Name), StringComparer.Ordinal))
                throw new ArgumentException("The records must follow the units of the index.", nameof(records));
            var missing = records.Where(x => x.Value == null).Select(x => x.Key).ToArray();
            if (missing.Length != 0)
                throw new InvalidOperationException("The records (transport.json) of units " + string.Join(", ", missing) + " of revision " + index.Revision +
                                                    " are not in the content cache or do not match the revision index; acquire the revision again to save them.");
            var manifests = new List<ContentTransportManifest>(records.Count);
            for (var i = 0; i < records.Count; i++)
                manifests.Add(ReadUnit(index, index.Units[i], records[i].Value!));

            var declarationName = Normalize(manifests[0].declaration?.name);
            var union = new ContentTransportManifest
            {
                version = 1,
                product = manifests[0].product,
                contentSet = index.ContentSet,
                revision = index.Revision,
                target = index.Target,
                unityVersion = manifests[0].unityVersion,
                rootSchemaVersion = manifests[0].rootSchemaVersion,
                playerConfigSchemaVersion = manifests[0].playerConfigSchemaVersion,
                declaration = manifests[index.Units.Select(x => x.Name).ToList().IndexOf(index.BootstrapUnit)].declaration ?? new ContentManifestDeclaration(),
                sourceClosure = new ContentSourceClosure(),
            };
            var empty = index.Units.Select(x => new KeyValuePair<string, ISet<string>>(x.Name, new HashSet<string>(StringComparer.Ordinal))).ToArray();

            // sourceFiles の和（同じ path は大文字小文字を無視して 1 つ。sha256 が違えば矛盾）と index の和は、閉包の状態に依らず作る
            // （版 0 の記録でも計画は sourceFiles で編集を比べる）。
            var files = new Dictionary<string, ContentSourceFile>(StringComparer.OrdinalIgnoreCase);
            string? fileConflict = null;
            foreach (var file in manifests.SelectMany(x => x.sourceFiles ?? Array.Empty<ContentSourceFile>()).Where(x => x != null))
            {
                if (!files.TryGetValue(file.path, out var seen)) files.Add(file.path, new ContentSourceFile { path = file.path, sha256 = file.sha256 });
                else if (!string.Equals(seen.sha256, file.sha256, StringComparison.Ordinal))
                    fileConflict ??= "Source file '" + file.path + "' has different hashes in two units.";
            }
            union.sourceFiles = files.Values.OrderBy(x => x.path, StringComparer.Ordinal).ToArray();
            union.index = new ContentTransportIndex
            {
                version = 1,
                entries = manifests.SelectMany(x => x.index?.entries ?? Array.Empty<ContentTransportIndexEntry>()).Where(x => x != null)
                    .Select(x => new ContentTransportIndexEntry { logicalKey = x.logicalKey, kind = x.kind, representation = x.representation })
                    .OrderBy(x => x.logicalKey, StringComparer.Ordinal).ThenBy(x => x.kind, StringComparer.Ordinal)
                    .ThenBy(x => x.representation, StringComparer.Ordinal).ToArray(),
            };

            ContentUnitBaseRecord Result(ContentSourceClosureReadResult closure, IReadOnlyList<KeyValuePair<string, ISet<string>>>? units = null)
                => new(index, union, closure, units ?? empty, declarationName);

            // 単位ごとの記録の状態を今の読み口で読む。壊れた記録を優先し、次に未対応、次に版 0 の順で和の状態にする。
            var reads = manifests.Select(ContentSourceClosureRecord.Read).ToArray();
            for (var i = 0; i < reads.Length; i++)
                if (reads[i].State == ContentSourceClosureState.Invalid)
                    return Result(Invalid("Unit " + index.Units[i].Name + ": " + reads[i].Detail));
            for (var i = 0; i < reads.Length; i++)
                if (reads[i].State == ContentSourceClosureState.Unsupported)
                    return Result(new ContentSourceClosureReadResult(ContentSourceClosureState.Unsupported, "Unit " + index.Units[i].Name + ": " + reads[i].Detail));
            for (var i = 0; i < reads.Length; i++)
                if (reads[i].State == ContentSourceClosureState.Missing)
                    return Result(new ContentSourceClosureReadResult(ContentSourceClosureState.Missing, "Unit " + index.Units[i].Name + ": " + reads[i].Detail));

            // 和の矛盾（どの版でも記録の和を 1 つの base の記録として信用できない）。
            if (fileConflict != null) return Result(Invalid(fileConflict));
            for (var i = 1; i < manifests.Count; i++)
                if (!string.Equals(Normalize(manifests[i].declaration?.name), declarationName, StringComparison.Ordinal))
                    return Result(Invalid("Unit " + index.Units[i].Name + " has another declaration name."));
            var indexKeys = index.Units.SelectMany(x => x.Roots).Select(Key).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            var unionKeys = union.index.entries.Select(Key).ToArray();
            if (!indexKeys.SequenceEqual(unionKeys, StringComparer.Ordinal))
                return Result(Invalid("The index entries of the unit records differ from the roots of the revision index."));
            var paths = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var asset in reads.SelectMany(x => x.Roots).SelectMany(x => x.Assets))
            {
                if (!paths.TryGetValue(asset.Guid, out var path)) paths.Add(asset.Guid, asset.Path);
                else if (!string.Equals(path, asset.Path, StringComparison.Ordinal))
                    return Result(Invalid("Asset GUID " + asset.Guid + " has different paths in two units."));
            }

            // 閉包の和: root と asset の和から group を振り直す（publisher の記録と同じ作り方）。作った記録を今の読み口にそのまま通す。
            union.sourceClosure = ContentSourceClosureRecord.Create(reads.SelectMany(x => x.Roots));
            var closureRead = ContentSourceClosureRecord.Read(union);
            if (closureRead.State != ContentSourceClosureState.Present) return Result(Invalid("The union of the unit records: " + closureRead.Detail));
            var unitClosures = index.Units.Select((x, i) => new KeyValuePair<string, ISet<string>>(x.Name,
                new HashSet<string>(reads[i].Roots.SelectMany(r => r.Assets).Select(a => a.Guid), StringComparer.Ordinal))).ToArray();
            return Result(closureRead, unitClosures);
        }

        private static ContentTransportManifest ReadUnit(ContentRevisionIndex index, ContentRevisionIndexUnit unit, byte[] bytes)
        {
            ContentTransportManifest? manifest;
            try { manifest = JsonUtility.FromJson<ContentTransportManifest>(new UTF8Encoding(false, true).GetString(bytes)); }
            catch (Exception ex) { throw new InvalidOperationException("The record of unit " + unit.Name + " cannot be read: " + ex.Message, ex); }
            if (manifest == null) throw new InvalidOperationException("The record of unit " + unit.Name + " cannot be read.");
            if (!string.Equals(manifest.contentSet, index.ContentSet, StringComparison.Ordinal) || !string.Equals(manifest.revision, unit.Identity, StringComparison.Ordinal)
                || !string.Equals(manifest.target, index.Target, StringComparison.Ordinal))
                throw new InvalidOperationException("The record of unit " + unit.Name + " does not match the revision index identity.");
            return manifest;
        }

        private static string? Normalize(string? name) => string.IsNullOrEmpty(name) ? null : name;
        private static string Key(ContentTransportIndexEntry x) => x.logicalKey + "\n" + x.kind + "\n" + x.representation;
        private static ContentSourceClosureReadResult Invalid(string detail) => new(ContentSourceClosureState.Invalid, detail);
    }
}
