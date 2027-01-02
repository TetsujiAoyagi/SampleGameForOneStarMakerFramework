#nullable enable

using System;
using System.IO;
using System.Linq;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Editor.Build.Content
{
    // Unity 固有の build 操作を coordinator から隔離する境界。
    // fake 実装を使うと publish 失敗経路を実 Content Directory build なしで確認できる。
    internal sealed class ContentDirectoryBuild
    {
        public ContentDirectoryBuild(string summary, string manifestPointer, string metadataPath)
        { Summary = summary; ManifestPointer = manifestPointer; MetadataPath = metadataPath; }
        public string Summary { get; }
        public string ManifestPointer { get; }
        public string MetadataPath { get; }
    }

    internal interface IContentDirectoryAdapter
    {
        void ValidateTarget();
        // declaration は root に写す宣言。無ければ root は宣言無しで作る（合成 fixture・旧経路）。
        // overlayBase は上書きの build の時だけ渡す base の記録で、root に上書きの印として写す（contentSet は上書き自身の値）。
        // 上書きでない build では null で、root は記録無しで作る。
        ContentDirectoryBuild Build(BuildContentProjectionResult projection, string identity, string workspace,
            OneStarMaker.Build.Selection.BuildPurposeDeclaration? declaration, ContentOverlayBaseIdentity? overlayBase, string contentSet);
    }

    // 1回の build の所有者。入力検証、preflight、Unity build、公開、outcome の順序を固定する。
    // Runtime の登録や選択 policy には立ち入らず、成功した directory を次段へ渡す。
    public sealed class BuildContentCoordinator
    {
        /// <summary>build が作る content の target の名前。取得の要求など、target を書く所はこの値を使う。</summary>
        public const string TargetName = "StandaloneWindows64-Player";
        private readonly IContentDirectoryAdapter _adapter;
        private readonly Action? _beforeClaim;
        private readonly TimeSpan _exclusionTimeout;
        private readonly Func<BuildEnvironmentCapture>? _environment;
        public BuildContentCoordinator() : this(new UnityContentDirectoryAdapter(), environment: UnityBuildEnvironment.Capture) { }
        // beforeClaim は、出力先の所有を確かめる直前に呼ぶ。test が、別の project が先に取った順序を固定するために使う。
        // environment は、build の前後の環境（script・package・設定）を取る。省くと取らず、記録も理由も警告も残さない。
        internal BuildContentCoordinator(IContentDirectoryAdapter adapter, Action? beforeClaim = null, TimeSpan? exclusionTimeout = null,
            Func<BuildEnvironmentCapture>? environment = null)
        {
            _environment = environment;
            _adapter = adapter;
            _beforeClaim = beforeClaim;
            _exclusionTimeout = exclusionTimeout ?? BuildOutputRoot.ExclusionTimeout;
        }

        public BuildContentResult Build(BuildContentRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            // 出力先は、規約の 2 か所か、印の規則（BuildOutputRoot）を通る folder だけ。contentSet は path segment としても使うため先に検証する。
            // work は同じ target/contentSet で再利用し、content/{identity} は成功ごとに別名で残す。
            ValidateSegment(request.ContentSet);
            if (request.Overlay != null) ValidateOverlay(request);
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var root = Path.GetFullPath(request.ArtifactsRoot);
            // 末尾の区切りを残すと、Path.GetDirectoryName が親でなく自分自身を返し、自分の印を上の階層の印と読み違える。
            if (root.Length > Path.GetPathRoot(root)!.Length) root = root.TrimEnd(Path.DirectorySeparatorChar);
            var conventional = ConventionalBoundary(projectRoot, root);
            var boundary = conventional ?? root;
            if (conventional == null && (request.Mode != BuildContentMode.Full || request.Units != null))
                throw new ArgumentException("Output root '" + root + "' accepts only a Full build into one directory and overlay builds. " +
                                            "Use artifacts/bs2b or TestResults/bs3-fixture for an Incremental build or a build divided into units.");
            var identity = DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ") + "-" + Guid.NewGuid().ToString("N");
            var reportDirectory = Child(root, "reports", identity);
            var preflight = Path.Combine(reportDirectory, "preflight.json");
            var outcome = Path.Combine(reportDirectory, "outcome.json");
            var workspace = Child(root, "work", TargetName, request.ContentSet);
            var staging = Child(root, "staging", identity);
            var final = Child(root, "content", identity);
            // Unity I/O の前に plan と snapshot を照合し、失敗でも preflight を残す。
            // ここで止めた場合は成功 directory を作らず、構造化 issue を outcome に記録する。
            var projection = BuildContentProjection.Create(request.Plan, request.Snapshot);
            // 閉包の file と .meta を build の前に hash する。publish の sourceFiles と閉包の記録はこの値を書き、Unity の build の後に
            // 取り直した値と違う build は成功にしない（hash の後から Unity が読むまでに変わった source が記録と食い違うので）。
            // hash の時点で無い file は「無い」と記録し、前後とも「無い」なら等しい（上書きでない build は今までどおり失敗にしない）。
            var sourceHashes = ContentSourceHashes.Capture(projectRoot, projection.Files.Select(x => x.Path));
            _beforeClaim?.Invoke();
            // 出力先の所有の確認と最初の書き込みを、他の project の build と重ねずに続けて行う。間が空くと、規約の出力先として印なしで使う側と、
            // 同じ空の folder を選んで印を置く側が、どちらも相手を見ずに進み、後の掃除で相手の物を消す。ここを抜けた後は、印か報告が
            // 必ず在るので、後から来た側が止まる。
            BuildOutputRoot.Exclusively(_exclusionTimeout, () =>
            {
                if (conventional != null) BuildOutputRoot.RejectForeignMark(projectRoot, root);
                else BuildOutputRoot.RequireUsable(projectRoot, root);
                // リンクを通って書かない。隣の出力先を指すリンクだと、その出力先の印も見えないまま中の記録を置き換えてしまう。
                // 規約の出力先でも同じに調べ、最初の書き込み（印・報告）より前に失敗する。
                foreach (var folder in new[] { "reports", "staging", "content" }) CheckPathSegments(boundary, Child(root, folder));
                if (request.Overlay != null)
                    CheckPathSegments(boundary, Path.GetDirectoryName(ContentOverlayReuse.RecordPath(root, request.ContentSet))!);
                if (conventional == null) BuildOutputRoot.PlaceMark(projectRoot, root);
                BuildContentReport.WritePreflight(preflight, identity, TargetName, request.ContentSet, request.Plan, projection,
                    request.Requirements, request.Overlay, sourceHashes);
            });
            var isOverlay = request.Overlay != null;
            var overlayPlan = request.Overlay?.Plan;
            if (!projection.IsValid)
            {
                var failure = new BuildContentResult(identity, preflight, outcome, null, null, null,
                    "Preflight failed", projection.Issues.ToArray(), request.Declaration, request.Mode);
                BuildContentReport.WriteOutcome(outcome, failure, isOverlay);
                return failure;
            }
            // 単位の宣言のある build だけが単位の build へ進む。宣言の無い build は下の 1 directory の経路をそのまま通る。
            if (request.Units != null)
                return new BuildContentUnits(_adapter, request, projection, identity, root, boundary, projectRoot, preflight, outcome,
                    sourceHashes).Build();
            var published = false;
            BuildContentResult success;
            try
            {
                _adapter.ValidateTarget();
                if (overlayPlan != null)
                {
                    // 計画から作った上書きは、手元に無い source を Unity の build に渡さない（計画が欠けた root を外した後に消えた file も含む）。
                    var missing = projection.Files.Select(x => x.Path).Where(x => sourceHashes[x] == null).ToArray();
                    if (missing.Length != 0)
                        throw new BuildIssueException(new BuildContentIssue(BuildContentIssueCode.SourceFileMissing, missing[0],
                            missing.Length + " closure file(s) of the overlay are missing locally: " + string.Join(", ", missing)));
                }
                // どの mode でも、workspace の作成・掃除・Unity の build より先に検査する（リンクの先へ書かず、別の出力先を消さない）。
                // Full は中身を消してから Unity を呼ぶ。検査に落ちるか、消せなければ（他 process の lock）Unity の build を始めずに
                // 下の失敗として記録する。workspace 自体は残す。
                VerifyWorkspace(root, boundary, workspace);
                if (request.Mode == BuildContentMode.Full) ClearWorkspace(workspace);
                Directory.CreateDirectory(workspace);
                // 環境を取るのは、publish できる Full の build（記録のため）と、検査つきの計画の上書き（計画の値との照合のため）だけ。
                // 日常の Incremental の build の所要は変えない。出力先の順番待ちの外で取り、他の build を待たせない。
                var plannedEnvironment = overlayPlan?.Environment;
                var recordsEnvironment = _environment != null && !isOverlay && request.Mode == BuildContentMode.Full;
                var environment = recordsEnvironment ? _environment!() : null;
                if (plannedEnvironment != null) RequireEnvironment(plannedEnvironment, "before");
                var built = _adapter.Build(projection, identity, workspace, request.Declaration, request.Overlay?.BaseIdentity, request.ContentSet);
                var after = ContentSourceHashes.Capture(projectRoot, projection.Files.Select(x => x.Path));
                var changed = ContentSourceHashes.Differences(sourceHashes, after);
                if (changed.Count == 0 && overlayPlan != null) changed = ContentSourceHashes.Differences(overlayPlan.PlanHashes, after);
                if (changed.Count != 0)
                    throw new BuildIssueException(new BuildContentIssue(BuildContentIssueCode.SourceChangedDuringBuild, changed[0],
                        changed.Count + " source file(s) changed during the build: " + string.Join(", ", changed)));
                if (plannedEnvironment != null) RequireEnvironment(plannedEnvironment, "after");
                if (environment?.Value != null) environment = Unchanged(environment.Value, _environment!());
                // Unity report が成功でも、manifest と metadata が所定 workspace に無ければ公開しない。
                // adapter から返る path の包含も調べ、別の directory を誤って配布しない。
                if (!Directory.Exists(workspace) || !File.Exists(built.ManifestPointer) ||
                    !Directory.Exists(built.MetadataPath) || !Contained(workspace, built.ManifestPointer) ||
                    (!SamePath(workspace, built.MetadataPath) && !Contained(workspace, built.MetadataPath)))
                    throw new InvalidOperationException("Unity build report or manifest metadata is missing.");
                if (Directory.Exists(staging) || Directory.Exists(final))
                    throw new IOException("Build identity output already exists.");
                // Unity の出力一式を staging に複写し、検証後に同じ volume 内で final へ移す。
                // 既存の成功 directory は上書きしない。manifest と metadata は移設後の path に読み替える。
                CopyDirectory(workspace, staging);
                var manifest = Path.Combine(staging, Path.GetRelativePath(workspace, built.ManifestPointer));
                var metadata = Path.Combine(staging, Path.GetRelativePath(workspace, built.MetadataPath));
                if (!File.Exists(manifest) || !Directory.Exists(metadata))
                    throw new IOException("Staging copy missed Unity metadata.");
                Directory.CreateDirectory(Path.GetDirectoryName(final)!);
                ContentStagingMove.Move(staging, final);
                published = true;
                // publish の索引は、adapter が root に entry を書いたのと同じ関数で projection の root から作る。
                // 記録するのは成功した build だけで、失敗の result は記録なし（null）のまま。
                var indexEntries = projection.Roots.Select(BuildContentRootKeys.Describe)
                    .Select(x => new ContentTransportIndexEntry
                        { logicalKey = x.LogicalKey, kind = x.Kind.ToString(), representation = x.Representation })
                    .ToArray();
                success = new BuildContentResult(identity, preflight, outcome, final,
                    Path.Combine(final, Path.GetRelativePath(workspace, built.ManifestPointer)),
                    Path.Combine(final, Path.GetRelativePath(workspace, built.MetadataPath)), built.Summary,
                    Array.Empty<BuildContentIssue>(), request.Declaration, request.Mode, indexEntries, overlayPlan?.Key);
                BuildContentReport.WriteOutcome(outcome, success, isOverlay, environment);
                if (overlayPlan == null) return success;
            }
            catch (BuildIssueException ex)
            {
                if (Directory.Exists(staging)) Directory.Delete(staging, true);
                if (published && Directory.Exists(final)) Directory.Delete(final, true);
                var failure = new BuildContentResult(identity, preflight, outcome, null, null, null,
                    ex.Issue.Detail, new[] { ex.Issue }, request.Declaration, request.Mode);
                BuildContentReport.WriteOutcome(outcome, failure, isOverlay);
                return failure;
            }
            catch (Exception ex)
            {
                // 失敗 workspace は診断・再試行用に保持し、公開途中の staging/final だけを片付ける。
                // result の ContentPath は null として、途中成果物を成功として渡さない。
                if (Directory.Exists(staging)) Directory.Delete(staging, true);
                if (published && Directory.Exists(final)) Directory.Delete(final, true);
                var failure = new BuildContentResult(identity, preflight, outcome, null, null, null,
                    ex.ToString(), new[] { new BuildContentIssue(BuildContentIssueCode.BuildFailure, identity, ex.Message) }, request.Declaration, request.Mode);
                BuildContentReport.WriteOutcome(outcome, failure, isOverlay);
                return failure;
            }

            // 成功した計画の上書きだけを再利用の記録に残す（失敗した build と、計画を通さない上書きは記録を変えない）。
            // 成功の outcome を書いた後の別の試みなので、ここの失敗は build を失敗にしない。上の catch に入れると final を消し、
            // outcome を失敗で上書きして、成功した上書きを捨てる。理由を結果に写し、呼び手が示す。
            // 次の同じ鍵の計画は、記録が無いか古い鍵を指すので build し直す。
            try
            {
                ContentOverlayReuse.Write(root, request.ContentSet, overlayPlan!.Key!, success);
                return success;
            }
            catch (Exception ex)
            {
                return success.WithReuseRecordFailure("The overlay reuse record could not be written: " + ex.Message);
            }
        }

        // 検査つきの計画の上書きは、計画が違いを調べた時の環境のまま build する。前後を互いに比べるのでなく、どちらも計画の値と比べる
        // （計画の後、build の前に変わった条件も見つける）。取れない時も、同じと言えないので失敗にする。
        private void RequireEnvironment(BuildEnvironment planned, string when)
        {
            var current = _environment == null ? BuildEnvironmentCapture.Failed("this coordinator does not read the environment.") : _environment();
            var detail = current.Unavailable;
            if (current.Value != null)
            {
                var differences = BuildEnvironmentRecord.Differences(planned, current.Value);
                if (differences.Count == 0) return;
                detail = "it differs from the plan: " + string.Join(", ", differences.Select(x => x.Kind + " " + x.Target));
            }
            throw new BuildIssueException(new BuildContentIssue(BuildContentIssueCode.EnvironmentChangedDuringBuild, when,
                "The build environment " + when + " the overlay build cannot be used: " + detail));
        }

        // Full の build の記録に使う環境。build の間に変わった条件は、どちらの値で作られたかを言えないので記録しない（build は成功のまま）。
        private static BuildEnvironmentCapture Unchanged(BuildEnvironment before, BuildEnvironmentCapture after)
        {
            if (after.Value == null) return after;
            var differences = BuildEnvironmentRecord.Differences(before, after.Value);
            return differences.Count == 0 ? after : BuildEnvironmentCapture.Failed("The build environment changed during the build: " +
                string.Join(", ", differences.Select(x => x.Kind + " " + x.Target)));
        }

        // 構造化した issue で build を止める（文言でなく code で分岐できる失敗）。Unity の例外の BuildFailure と分ける。
        private sealed class BuildIssueException : Exception
        {
            public BuildIssueException(BuildContentIssue issue) : base(issue.Detail) => Issue = issue;
            public BuildContentIssue Issue { get; }
        }

        // 上書きの build を、report を書く前に拒む条件。
        // (1) base と同じ contentSet は同じ workspace を使い、Full の build が base の workspace を空にする。Windows では
        //     大文字小文字だけ違う名前も同じ folder になる（ValidateSegment は両方を通す）ので、大小を無視して比べる。
        // (2) base の宣言の名前は、呼び手が明示した名前（無ければ上書きの宣言の名前）と一致しなければならない。取り違えた base に重ねる上書きを
        //     作らないためで、Runtime の登録は宣言の名前の違いを拒まない。宣言付きの base に宣言なしの上書き（その逆も）も不一致として拒む。
        //     target が base の記録と違う上書きは、登録で重ねられない物になるので作らない。
        // (3) base の digest が transport manifest の SHA-256 の形（小文字 16 進 64 字）でない上書きは、root に写しても
        //     登録の照合（install した base の receipt の値と ordinal 比較）で必ず落ちるので作らない。
        private static void ValidateOverlay(BuildContentRequest request)
        {
            var b = request.Overlay!.BaseIdentity;
            if (string.Equals(b.ContentSet, request.ContentSet, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("An overlay must not use the base content set '" + b.ContentSet + "' (case-insensitive).");
            var expectedBase = request.BaseDeclarationName ?? request.Declaration?.Name;
            if (!string.Equals(b.DeclarationName, expectedBase, StringComparison.Ordinal))
                throw new ArgumentException((request.BaseDeclarationName == null ? "The overlay declaration '" : "The expected base declaration '") + (expectedBase ?? "(none)") +
                                            "' does not match the base declaration '" + (b.DeclarationName ?? "(none)") + "'.");
            if (!string.Equals(b.Target, TargetName, StringComparison.Ordinal))
                throw new ArgumentException("The base target '" + b.Target + "' does not match the build target '" + TargetName + "'.");
            if (!OneStarMaker.Runtime.BuildContent.BuildContentOverlayBase.IsManifestSha256(b.ManifestDigest))
                throw new ArgumentException("The base manifest digest must be the SHA-256 of the transport manifest bytes (64 lowercase hexadecimal characters).");
        }

        /// <summary>Validates a content output destination before preparing, building, reusing, or publishing content.</summary>
        public static void PreflightOutput(string outputRoot, string destination)
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var root = Path.GetFullPath(outputRoot);
            var boundary = OutputBoundary(projectRoot, root);
            if (!SamePath(root, destination) && !Contained(root, destination))
                throw new IOException("Destination escapes the approved output root.");
            CheckPathSegments(boundary, Path.GetFullPath(destination));
        }

        // 規約の 2 か所だけを通す（Play の入口の判定）。印の在る folder も通さない。
        private static string OutputBoundary(string projectRoot, string root) => ConventionalBoundary(projectRoot, root)
            ?? throw new ArgumentException("Output root must be inside artifacts/bs2b or TestResults/bs3-fixture.");

        // root を含む規約の出力先。規約の外なら null。
        private static string? ConventionalBoundary(string projectRoot, string root)
        {
            var approved = Path.GetFullPath(Path.Combine(projectRoot, "..", "artifacts", "bs2b"));
            var test = Path.GetFullPath(Path.Combine(projectRoot, "..", "TestResults", "bs3-fixture"));
            return SamePath(approved, root) || Contained(approved, root) ? approved
                : SamePath(test, root) || Contained(test, root) ? test
                : null;
        }

        private static void CheckPathSegments(string boundary, string path)
        {
            if (!SamePath(boundary, path) && !Contained(boundary, path))
                throw new IOException("Path escapes the approved root.");
            var segment = Path.GetFullPath(boundary).TrimEnd(Path.DirectorySeparatorChar);
            RejectReparsePoint(segment);
            foreach (var part in Path.GetRelativePath(boundary, path).Split(Path.DirectorySeparatorChar))
            {
                // Path.Combine は drive の root（末尾の区切りを除いた "X:"）を相対 path にしてしまう。
                segment += Path.DirectorySeparatorChar + part;
                RejectReparsePoint(segment);
            }
        }

        // workspace を Unity に渡す前の検査。字句上の包含（Child）だけでは、途中の segment や中の folder・file が
        // junction・symbolic link の場合に、リンク先（root の外でありうる）へ書くか、リンク先を消してしまう。そこで boundary から
        // workspace までの各 segment と workspace の中の全ての folder と file を調べ、リンクか別の出力先の印が 1 つでもあれば失敗する。
        // 読むだけで、リンクの中は辿らない。掃除をしない mode でも、単位の build でも、最初の掃除の前に全ての workspace へ掛ける。
        internal static void VerifyWorkspace(string root, string boundary, string workspace)
        {
            CheckPathSegments(boundary, workspace);
            BuildOutputRoot.RejectMarkOnWorkspacePath(root, workspace);
            if (!Directory.Exists(workspace)) return;
            var pending = new System.Collections.Generic.Stack<string>();
            pending.Push(workspace);
            while (pending.Count > 0)
            {
                var current = pending.Pop();
                foreach (var file in Directory.GetFiles(current))
                {
                    RejectReparsePoint(file);
                    BuildOutputRoot.RejectMark(file);
                }
                foreach (var child in Directory.GetDirectories(current))
                {
                    RejectReparsePoint(child);
                    pending.Push(child);
                }
            }
        }

        // workspace の中身だけを消す。呼び手は先に VerifyWorkspace を通す。
        internal static void ClearWorkspace(string workspace)
        {
            if (!Directory.Exists(workspace)) return;
            // ここでの lock による失敗は途中まで消えた workspace を残すが、
            // workspace は再利用の cache であり、次の Full が改めて空にする。
            foreach (var file in Directory.GetFiles(workspace)) File.Delete(file);
            foreach (var directory in Directory.GetDirectories(workspace)) Directory.Delete(directory, true);
        }

        private static void RejectReparsePoint(string path)
        {
            if (BuildOutputRoot.IsLink(path))
                throw new IOException("Output path contains a link and is not used: " + path);
        }

        private static void ValidateSegment(string segment)
        {
            // file system の予約文字や相対移動を受け付けないため、安定した ASCII 識別子に限定する。
            if (string.IsNullOrEmpty(segment) || segment.Length > 64 ||
                segment.Any(c => !(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') &&
                                 !(c >= '0' && c <= '9') && c != '-' && c != '_'))
                throw new ArgumentException("Content set must be a safe ASCII path segment.");
        }
        internal static string Child(string root, params string[] parts)
        {
            var result = Path.GetFullPath(Path.Combine(new[] { root }.Concat(parts).ToArray()));
            if (!Contained(root, result)) throw new IOException("Output escapes artifacts root.");
            return result;
        }
        internal static bool Contained(string root, string path) =>
            // 区切り文字を含めて比較し、"artifacts/bs2b-other" を子として誤認しない。
            Path.GetFullPath(path).StartsWith(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) +
                Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        internal static bool SamePath(string a, string b) =>
            string.Equals(Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar),
                Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);

        internal static void CopyDirectory(string source, string target)
        {
            // Unity が作った内部 file の形式や一覧を解釈せず、directory 全体を成果物として複写する。
            Directory.CreateDirectory(target);
            foreach (var directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
                Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, directory)));
            foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
                File.Copy(file, Path.Combine(target, Path.GetRelativePath(source, file)));
        }
    }
}
