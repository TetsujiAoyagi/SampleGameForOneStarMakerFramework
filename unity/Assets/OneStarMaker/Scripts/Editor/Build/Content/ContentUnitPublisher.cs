#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Editor.Build.Content
{
    /// <summary>単位の publish の結果: revision の索引の path と、利用者が pin する索引の digest。</summary>
    public sealed class ContentUnitPublishResult
    {
        internal ContentUnitPublishResult(string revision, string indexPath, string indexSha256, IReadOnlyList<ContentUnitPublishedUnit> units)
        { Revision = revision; IndexPath = indexPath; IndexSha256 = indexSha256; Units = units; }

        public string Revision { get; }
        /// <summary><c>&lt;公開先&gt;/&lt;revision&gt;/revision.json</c>。</summary>
        public string IndexPath { get; }
        /// <summary>索引の bytes の SHA-256。取得と登録はこの値で revision を結ぶ。</summary>
        public string IndexSha256 { get; }
        /// <summary>単位（索引と同じ順）。</summary>
        public IReadOnlyList<ContentUnitPublishedUnit> Units { get; }
    }

    public sealed class ContentUnitPublishedUnit
    {
        internal ContentUnitPublishedUnit(string name, string identity, string path, string manifestSha256)
        { Name = name; Identity = identity; Path = path; ManifestSha256 = manifestSha256; }

        public string Name { get; }
        public string Identity { get; }
        /// <summary><c>&lt;公開先&gt;/&lt;単位の identity&gt;</c>（<c>transport.json</c> と <c>content/</c>）。</summary>
        public string Path { get; }
        public string ManifestSha256 { get; }
    }

    // 単位に分けた build の publish の I/O。単位ごとに今の 1 directory の公開物（transport.json v1 と content/）を `<公開先>/<単位の identity>/` に、
    // revision の索引を `<公開先>/<revision>/revision.json` に置く。単位は公開先の直下に今の公開物と同じ形で並ぶので、今の取得元の照会
    // （revision を指定した照会に `<revision>/transport.json` で答える）で単位の identity を指定して見つかる。
    //
    // 公開の完了の境界: 全ての単位を staging から公開し、公開した transport.json を読み直して digest を求めた後、最後に索引を公開する
    // （索引の公開が revision の公開の commit point）。途中で失敗すれば索引を公開しないので、公開された索引は欠けた単位を指さない。
    // 先に公開した単位は索引から指されない公開物として残る（取得元の掃除は今の publish と同じく対象外）。同じ result のやり直しで
    // 単位の公開物が既に在る時は、その transport.json の digest が今回の値と同じなら再利用し、違えば失敗にする（索引は公開しない）。
    internal static class ContentUnitPublisher
    {
        internal static ContentUnitPublishResult Publish(BuildContentResult result, string publishRoot)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (publishRoot == null) throw new ArgumentNullException(nameof(publishRoot));
            if (result.Units == null || !result.IsSuccess || result.UnitReportPath == null)
                throw new InvalidOperationException("Only a successful build divided into units can be published with PublishUnits.");
            var preflight = JsonUtility.FromJson<ContentTransportPublisher.PreflightRecord>(File.ReadAllText(result.PreflightPath))
                ?? throw new InvalidOperationException("Preflight report is invalid.");
            if (preflight.identity != result.Identity || preflight.target != BuildContentCoordinator.TargetName)
                throw new InvalidOperationException("Build result and preflight identity do not match.");
            if (!File.Exists(result.OutcomePath))
                throw new InvalidOperationException("Outcome report is missing; only a Full build can be published.");
            var outcome = JsonUtility.FromJson<ContentTransportPublisher.OutcomeRecord>(File.ReadAllText(result.OutcomePath))
                ?? throw new InvalidOperationException("Outcome report is invalid.");
            if (outcome.identity != result.Identity)
                throw new InvalidOperationException("Build result and outcome identity do not match.");
            // publish できる条件は版 1 の ContentTransportPublisher.Publish と ContentUnitRelease の受け付けの検査（request から決まる分を build の前に）にも写る。
            // 変える時は 3 か所を揃える。ここは build の結果（report の file）に対する検査で、入口の検査があっても残す。
            if (outcome.buildMode != nameof(BuildContentMode.Full))
                throw new InvalidOperationException("Only a Full build can be published (buildMode='" + outcome.buildMode + "').");
            if (outcome.overlay)
                throw new InvalidOperationException("An overlay build cannot be published.");
            if (preflight.excluded.Any(x => x.Split('|').Contains(nameof(OneStarMaker.Build.Selection.BuildExclusionReasonCode.NotInSubset))))
                throw new InvalidOperationException("A build of a selected subset cannot be published.");
            var report = JsonUtility.FromJson<ContentUnitReportFile>(File.ReadAllText(result.UnitReportPath))
                ?? throw new InvalidOperationException("Unit report is invalid.");
            if (report.revision != result.Identity || report.state != "Succeeded" || report.units.Length == 0 || report.units.Any(x => !x.built))
                throw new InvalidOperationException("The unit report does not record a successful build of this revision.");
            if (!report.units.Select(x => x.name + "|" + x.identity).OrderBy(x => x, StringComparer.Ordinal)
                    .SequenceEqual(result.Units.Select(x => x.Name + "|" + x.Identity).OrderBy(x => x, StringComparer.Ordinal), StringComparer.Ordinal))
                throw new InvalidOperationException("The unit report and the build result name different units.");

            var root = Path.GetFullPath(publishRoot);
            foreach (var unit in report.units)
            {
                var source = Path.GetFullPath(unit.contentPath);
                if (root.Equals(source, StringComparison.OrdinalIgnoreCase) || root.StartsWith(source + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                    || source.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Publish destination must be separate from the build content source.");
            }
            Directory.CreateDirectory(root);
            var declaration = ContentTransportPublisher.Declaration(result);
            var published = new List<(ContentUnitReportUnit Unit, string Path, byte[] Manifest)>();
            foreach (var unit in report.units)
            {
                var final = Path.Combine(root, unit.identity);
                var staging = ContentTransportPublisher.StagingPathFor(final);
                try
                {
                    var keys = new HashSet<(string, string, string)>(unit.roots.Select(x => (x.logicalKey, x.kind, x.representation)));
                    var written = ContentTransportPublisher.StageDirectory(Path.GetFullPath(unit.contentPath), staging, final, preflight, unit.identity,
                        declaration, unit.roots, x => keys.Contains((x.logicalKey, x.kind, x.representation)));
                    if (Directory.Exists(final))
                    {
                        // 同じ result のやり直し: 在る公開物の manifest の bytes が今回と同じ時だけ再利用する。
                        var existing = Path.Combine(final, "transport.json");
                        if (!File.Exists(existing) || ContentTransportPublisher.Sha256(File.ReadAllBytes(existing)) != ContentTransportPublisher.Sha256(written))
                            throw new IOException("A different publication of unit " + unit.identity + " already exists.");
                    }
                    else ContentStagingMove.Move(staging, final);
                }
                finally
                {
                    if (Directory.Exists(staging)) Directory.Delete(staging, true);
                }
                // 公開した transport.json を読み直し、その bytes の digest を索引に書く（staging の値を信じない）。
                published.Add((unit, final, File.ReadAllBytes(Path.Combine(final, "transport.json"))));
            }

            var index = CreateIndex(report, result.Units, published);
            var indexBytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(index, true));
            var indexSha = ContentTransportPublisher.Sha256(indexBytes);
            var read = ContentRevisionIndex.Read(indexBytes, indexSha);
            if (!read.IsValid)
                throw new InvalidOperationException("The revision index is invalid: " + read.Detail);
            var indexDirectory = Path.Combine(root, result.Identity);
            var indexPath = Path.Combine(indexDirectory, ContentRevisionIndex.FileName);
            if (Directory.Exists(indexDirectory))
            {
                if (!File.Exists(indexPath) || ContentTransportPublisher.Sha256(File.ReadAllBytes(indexPath)) != indexSha)
                    throw new IOException("A different revision index of " + result.Identity + " already exists.");
            }
            else
            {
                var indexStaging = ContentTransportPublisher.StagingPathFor(indexDirectory);
                try
                {
                    Directory.CreateDirectory(indexStaging);
                    File.WriteAllBytes(Path.Combine(indexStaging, ContentRevisionIndex.FileName), indexBytes);
                    ContentStagingMove.Move(indexStaging, indexDirectory);
                }
                finally
                {
                    if (Directory.Exists(indexStaging)) Directory.Delete(indexStaging, true);
                }
            }
            return new ContentUnitPublishResult(result.Identity, indexPath, indexSha, read.Units.Select(u =>
            {
                var entry = published.Single(x => x.Unit.name == u.Name);
                return new ContentUnitPublishedUnit(u.Name, u.Identity, entry.Path, u.ManifestSha256);
            }).ToArray());
        }

        // 索引を作る前に、公開した単位の manifest の index と、単位の directory の root に書いた entry（build の result が持つ記録。
        // manifest は units.json の写しから書くので、別の記録と比べる）が同じ集合であることを確かめる
        // （索引の key → 単位の答えと、単位の directory が実際に持つ root を食い違わせない）。
        private static ContentRevisionIndexFile CreateIndex(ContentUnitReportFile report, IReadOnlyList<BuildContentUnitResult> built,
            IReadOnlyList<(ContentUnitReportUnit Unit, string Path, byte[] Manifest)> published)
        {
            var units = new List<ContentRevisionIndexUnitFile>();
            var shaUnits = new Dictionary<string, List<(string Unit, long Size)>>(StringComparer.Ordinal);
            ContentTransportManifest? first = null;
            foreach (var (unit, _, bytes) in published)
            {
                var manifest = JsonUtility.FromJson<ContentTransportManifest>(Encoding.UTF8.GetString(bytes));
                first ??= manifest;
                var recorded = built.Single(x => x.Name == unit.name).IndexEntries.Select(Key).OrderBy(x => x, StringComparer.Ordinal).ToArray();
                var indexed = manifest.index.entries.Select(Key).OrderBy(x => x, StringComparer.Ordinal).ToArray();
                if (manifest.index.version != 1 || !recorded.SequenceEqual(indexed))
                    throw new InvalidOperationException("The index of unit " + unit.name + " does not match the root entries recorded by the build.");
                if (manifest.revision != unit.identity)
                    throw new InvalidOperationException("The manifest revision of unit " + unit.name + " is not the unit identity.");
                foreach (var file in manifest.files)
                {
                    if (!shaUnits.TryGetValue(file.sha256, out var list)) shaUnits[file.sha256] = list = new List<(string, long)>();
                    list.Add((unit.name, file.size));
                }
                units.Add(new ContentRevisionIndexUnitFile
                {
                    name = unit.name, parent = unit.parent, identity = unit.identity,
                    manifestSha256 = ContentTransportPublisher.Sha256(bytes),
                    contentBytes = manifest.files.Sum(x => x.size),
                    buildMilliseconds = unit.buildMilliseconds,
                    roots = unit.roots.Select(BuildContentResult.Copy).OrderBy(x => x.logicalKey, StringComparer.Ordinal)
                        .ThenBy(x => x.kind, StringComparer.Ordinal).ThenBy(x => x.representation, StringComparer.Ordinal).ToArray()
                });
            }
            var identical = shaUnits.Values.Where(x => x.Select(y => y.Unit).Distinct(StringComparer.Ordinal).Count() > 1).ToArray();
            var sorted = units.OrderBy(x => x.name, StringComparer.Ordinal).ToArray();
            return new ContentRevisionIndexFile
            {
                version = 1,
                contentSet = report.contentSet,
                revision = report.revision,
                target = report.target,
                unityVersion = first!.unityVersion,
                rootSchemaVersion = first.rootSchemaVersion,
                bootstrapUnit = report.bootstrapUnit,
                planDigest = PlanDigest(report.bootstrapUnit, sorted),
                units = sorted,
                duplication = new ContentRevisionDuplicationFile
                {
                    sources = report.duplications.OrderBy(x => x.guid, StringComparer.Ordinal).Select(x => new ContentRevisionDuplicatedSourceFile
                        { guid = x.guid, path = x.path, units = x.units.OrderBy(u => u, StringComparer.Ordinal).ToArray() }).ToArray(),
                    identicalFiles = identical.Sum(x => x.Count),
                    identicalBytes = identical.Sum(x => x.Sum(y => y.Size))
                }
            };
        }

        // 宣言（bootstrap と単位の木）と単位ごとの root の key の正規化した列。長さを前置して区切りを一意にする。
        private static string PlanDigest(string bootstrap, IEnumerable<ContentRevisionIndexUnitFile> units)
        {
            var text = new StringBuilder();
            void Part(string value) => text.Append(value.Length).Append(':').Append(value);
            Part("osm-unit-plan-v1");
            Part(bootstrap);
            foreach (var unit in units)
            {
                Part(unit.name);
                Part(unit.parent);
                foreach (var root in unit.roots) { Part(root.logicalKey); Part(root.kind); Part(root.representation); }
            }
            return ContentTransportPublisher.Sha256(Encoding.UTF8.GetBytes(text.ToString()));
        }

        private static string Key(ContentTransportIndexEntry x) => x.logicalKey + "\n" + x.kind + "\n" + x.representation;
    }
}
