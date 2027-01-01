#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Editor.Build.Content
{
    // 単位の build の記録（report の directory の units.json）。計画（単位、root の key、複製の表、issue）と、build の後の単位ごとの成果物。
    // 単位に分けない build の preflight と outcome の形と bytes を変えないため、同じ report の directory の別の file に置く。
    // publisher は単位の publish の時にこの file を正として読む（outcome を正とする今の publish と同じ考え方）。
    [Serializable] internal sealed class ContentUnitReportFile
    {
        public string revision = "";
        public string contentSet = "";
        public string target = "";
        public string bootstrapUnit = "";
        // Planned（計画の後）、Succeeded、Failed。
        public string state = "";
        public ContentUnitReportUnit[] units = Array.Empty<ContentUnitReportUnit>();
        public ContentRevisionDuplicatedSourceFile[] duplications = Array.Empty<ContentRevisionDuplicatedSourceFile>();
        public string[] issues = Array.Empty<string>();
        public string[] leftBehind = Array.Empty<string>();
    }

    [Serializable] internal sealed class ContentUnitReportUnit
    {
        public string name = "";
        public string parent = "";
        public string identity = "";
        public ContentTransportIndexEntry[] roots = Array.Empty<ContentTransportIndexEntry>();
        public string[] closure = Array.Empty<string>();
        public bool built;
        public string contentPath = "";
        public string manifestPointer = "";
        public string metadataPath = "";
        public long buildMilliseconds;
    }

    /// <summary>
    /// 単位に分けた build の手順: 単位の計画（配置の検査）、単位ごとの workspace・identity・adapter の呼び出し・公開と、失敗の時の全体の巻き戻し。
    /// 1 つの単位の失敗は revision 全体の失敗で、先に公開した単位の directory を消し、成功の path を返さない。
    /// </summary>
    /// <remarks>
    /// 単位の directory は今の 1 directory の build と同じ形（生成 root 1 つと Unity の出力）で、違うのは build 名と root の identity が
    /// 単位の identity（<c>&lt;revision&gt;.u.&lt;unit&gt;</c>）で、root がその単位の root だけを持つこと。workspace は単位ごとに分ける
    /// （同じ workspace だと単位どうしが Unity の出力を上書きし合う）。source の hash は revision 全体の閉包で、全ての単位の build の後に取り直す。
    /// </remarks>
    internal sealed class BuildContentUnits
    {
        /// <summary>単位の workspace の target の directory 名の接尾辞（`work/&lt;target&gt;.units/&lt;contentSet&gt;/&lt;unit&gt;`）。</summary>
        internal const string UnitWorkspaceSuffix = ".units";

        private readonly IContentDirectoryAdapter _adapter;
        private readonly BuildContentRequest _request;
        private readonly BuildContentProjectionResult _projection;
        private readonly string _identity;
        private readonly string _root;
        private readonly string _boundary;
        private readonly string _projectRoot;
        private readonly string _preflight;
        private readonly string _outcome;
        private readonly IReadOnlyDictionary<string, string?> _sourceHashes;
        private readonly TimeSpan _exclusionTimeout;

        internal BuildContentUnits(IContentDirectoryAdapter adapter, BuildContentRequest request, BuildContentProjectionResult projection,
            string identity, string root, string boundary, string projectRoot, string preflight, string outcome,
            IReadOnlyDictionary<string, string?> sourceHashes, TimeSpan exclusionTimeout)
        {
            _exclusionTimeout = exclusionTimeout;
            _adapter = adapter; _request = request; _projection = projection; _identity = identity; _root = root; _boundary = boundary;
            _projectRoot = projectRoot; _preflight = preflight; _outcome = outcome; _sourceHashes = sourceHashes;
        }

        internal const string ReportFileName = "units.json";

        public BuildContentResult Build()
        {
            var reportPath = Path.Combine(Path.GetDirectoryName(_outcome)!, ReportFileName);
            var byGuid = _projection.Roots.ToDictionary(x => x.Candidate.PhysicalKey, StringComparer.Ordinal);
            var plan = BuildUnitPlanner.Plan(_projection.Roots.Select(Input), _request.Units!);
            var report = new ContentUnitReportFile
            {
                revision = _identity, contentSet = _request.ContentSet, target = BuildContentCoordinator.TargetName,
                bootstrapUnit = _request.Units!.BootstrapUnit, state = "Planned",
                units = plan.Units.Select(u => new ContentUnitReportUnit
                {
                    name = u.Name, parent = u.Parent ?? "", identity = ContentRevisionIndex.UnitIdentity(_identity, u.Name),
                    roots = u.Roots.Select(r => Entry(byGuid[r.Guid])).ToArray(),
                    closure = u.ClosureGuids.ToArray()
                }).ToArray(),
                duplications = plan.Duplications.Select(d => new ContentRevisionDuplicatedSourceFile
                    { guid = d.Guid, path = d.Path, units = d.Units.ToArray() }).ToArray(),
                issues = plan.Issues.Select(x => x.ToString()).ToArray()
            };
            Write(reportPath, report);
            if (!plan.IsValid)
            {
                report.state = "Failed";
                Write(reportPath, report);
                return Fail(reportPath, "Unit layout is invalid",
                    plan.Issues.Select(x => new BuildContentIssue(BuildContentIssueCode.UnitLayoutInvalid, x.Unit, x.ToString())).ToArray());
            }

            var published = new List<string>();
            var results = new List<BuildContentUnitResult>();
            string? staging = null;
            try
            {
                _adapter.ValidateTarget();
                // 掃除と build は単位ごとに続けて行うので、loop の中で検査すると、後の単位のリンクや別の出力先の印を見つける前に
                // 先の単位の workspace を消して build してしまう。全ての単位を先に検査する。掃除の時には、その単位をもう一度検査する
                // （先の単位の build の間に、別の project がその中を出力先に選びうる）。
                foreach (var unit in plan.Units) BuildContentCoordinator.VerifyWorkspace(_root, _boundary, Workspace(unit.Name));
                foreach (var unit in plan.Units)
                {
                    var unitIdentity = ContentRevisionIndex.UnitIdentity(_identity, unit.Name);
                    var workspace = Workspace(unit.Name);
                    staging = BuildContentCoordinator.Child(_root, "staging", unitIdentity);
                    var final = BuildContentCoordinator.Child(_root, "content", unitIdentity);
                    var roots = unit.Roots.Select(r => byGuid[r.Guid]).ToArray();
                    var files = roots.SelectMany(r => r.Closure).GroupBy(x => x.Path, StringComparer.Ordinal)
                        .Select(x => new BuildDependencyEntry(x.First().Guid, x.Key)).OrderBy(x => x.Path, StringComparer.Ordinal).ToArray();
                    var projection = new BuildContentProjectionResult(roots, files, Array.Empty<BuildContentIssue>());
                    if (_request.Mode == BuildContentMode.Full) BuildContentCoordinator.ClearWorkspace(_root, _boundary, workspace, _exclusionTimeout);
                    Directory.CreateDirectory(workspace);
                    var watch = Stopwatch.StartNew();
                    var built = _adapter.Build(projection, unitIdentity, workspace, _request.Declaration, null, _request.ContentSet);
                    watch.Stop();
                    // 1 directory の build と同じく、adapter が返した path が所定の workspace の中にあるものだけを公開する。
                    if (!File.Exists(built.ManifestPointer) || !Directory.Exists(built.MetadataPath) ||
                        !BuildContentCoordinator.Contained(workspace, built.ManifestPointer) ||
                        (!BuildContentCoordinator.SamePath(workspace, built.MetadataPath) && !BuildContentCoordinator.Contained(workspace, built.MetadataPath)))
                        throw new InvalidOperationException("Unity build report or manifest metadata is missing for unit " + unit.Name + ".");
                    if (Directory.Exists(staging) || Directory.Exists(final))
                        throw new IOException("Unit build output already exists: " + unitIdentity);
                    BuildContentCoordinator.CopyDirectory(workspace, staging);
                    Directory.CreateDirectory(Path.GetDirectoryName(final)!);
                    ContentStagingMove.Move(staging, final);
                    staging = null;
                    published.Add(final);
                    results.Add(new BuildContentUnitResult(unit.Name, unit.Parent, unitIdentity, final,
                        Path.Combine(final, Path.GetRelativePath(workspace, built.ManifestPointer)),
                        Path.Combine(final, Path.GetRelativePath(workspace, built.MetadataPath)),
                        roots.Select(Entry).ToArray(), watch.ElapsedMilliseconds));
                }
                var after = ContentSourceHashes.Capture(_projectRoot, _projection.Files.Select(x => x.Path));
                var changed = ContentSourceHashes.Differences(_sourceHashes, after);
                if (changed.Count != 0)
                    throw new UnitBuildException(new BuildContentIssue(BuildContentIssueCode.SourceChangedDuringBuild, changed[0],
                        changed.Count + " source file(s) changed during the build: " + string.Join(", ", changed)));
            }
            catch (Exception ex)
            {
                if (staging != null && Directory.Exists(staging)) Directory.Delete(staging, true);
                var issues = new List<BuildContentIssue>
                {
                    ex is UnitBuildException issue ? issue.Issue : new BuildContentIssue(BuildContentIssueCode.BuildFailure, _identity, ex.Message)
                };
                // 先に公開した単位を消し、消せなかった path は outcome の issue と units.json に残す（revision の一部の単位を成功に見せない）。
                var left = new List<string>();
                foreach (var final in published)
                {
                    try { Directory.Delete(final, true); }
                    catch (Exception) when (Directory.Exists(final)) { left.Add(final); }
                }
                issues.AddRange(left.Select(x => new BuildContentIssue(BuildContentIssueCode.UnitContentLeftBehind, x,
                    "A published unit directory could not be removed after the build failed.")));
                report.state = "Failed";
                report.issues = issues.Select(x => x.Code + "|" + x.Key + "|" + x.Detail).ToArray();
                report.leftBehind = left.ToArray();
                Write(reportPath, report);
                return Fail(reportPath, ex is UnitBuildException ? issues[0].Detail : ex.ToString(), issues.ToArray());
            }

            foreach (var unit in report.units)
            {
                var built = results.Single(x => x.Name == unit.name);
                unit.built = true;
                unit.contentPath = built.ContentPath;
                unit.manifestPointer = built.ManifestPointer;
                unit.metadataPath = built.MetadataPath;
                unit.buildMilliseconds = built.BuildMilliseconds;
            }
            report.state = "Succeeded";
            Write(reportPath, report);
            var success = BuildContentResult.ForUnits(_identity, _preflight, _outcome, reportPath, results.Count + " unit(s) built",
                Array.Empty<BuildContentIssue>(), _request.Declaration, _request.Mode, results, _request.Units!.BootstrapUnit);
            BuildContentReport.WriteOutcome(_outcome, success, false);
            return success;
        }

        // 宣言の無い build の workspace（work/<target>/<contentSet>）の外に置く。中に置くと、同じ contentSet の宣言の無い
        // Incremental の build が workspace を丸ごと写す時に、単位の workspace まで自分の出力へ写す。
        private string Workspace(string unit) => BuildContentCoordinator.Child(_root, "work",
            BuildContentCoordinator.TargetName + UnitWorkspaceSuffix, _request.ContentSet, unit);

        private BuildContentResult Fail(string reportPath, string summary, BuildContentIssue[] issues)
        {
            var failure = BuildContentResult.ForUnits(_identity, _preflight, _outcome, reportPath, summary, issues,
                _request.Declaration, _request.Mode, null, null);
            BuildContentReport.WriteOutcome(_outcome, failure, false);
            return failure;
        }

        private static BuildUnitRootInput Input(ProjectedContent root)
        {
            var key = BuildContentRootKeys.Describe(root);
            return new BuildUnitRootInput(key.LogicalKey, key.Kind.ToString(), key.Representation, root.Candidate.PhysicalKey,
                root.Closure.Select(e => new BuildUnitClosureEntry(e.Guid, e.Path)));
        }

        // directory の root に adapter が書く entry と同じ関数（BuildContentRootKeys.Describe）から作る。
        private static ContentTransportIndexEntry Entry(ProjectedContent root)
        {
            var key = BuildContentRootKeys.Describe(root);
            return new ContentTransportIndexEntry { logicalKey = key.LogicalKey, kind = key.Kind.ToString(), representation = key.Representation };
        }

        private static void Write(string path, ContentUnitReportFile file)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonUtility.ToJson(file, true));
        }

        private sealed class UnitBuildException : Exception
        {
            public UnitBuildException(BuildContentIssue issue) : base(issue.Detail) => Issue = issue;
            public BuildContentIssue Issue { get; }
        }
    }
}
