#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;
using ContentEntryMatch = OneStarMaker.Runtime.BuildContent.ContentEntryMatch;

namespace OneStarMaker.Editor.Build.Content
{
    /// <summary>
    /// install した base の manifest と手元の file だけから、開発者の入力なしに上書きの計画を決める入口。
    /// 編集を検出し、root を「上書きに入れる」「他の供給元が届ける」「作り直せない」に分け、上書きの入力の鍵を計算する。
    /// build を起こさず、file を書かない（利用者の source、installed cache、base の directory を含む）。
    /// </summary>
    /// <remarks>
    /// 呼び手の順は「欠けを許す materialize（<see cref="SceneResourceContentMaterializer.MaterializeAllowingAbsentSources"/>）→ 選択 →
    /// 合成 → <see cref="Plan"/>」。合成は欠けの記録（<see cref="BuildMaterializationSnapshot.Absences"/>）を引き継ぐ。引き継がない合成は、
    /// 閉包の無い selected の root で例外になる。計画は disk の file の内容で決めるので、保存していない編集を file に書き、
    /// import を済ませる（<c>AssetDatabase.Refresh</c>）のは呼び手の前提である。計画から build が終わるまで source を変えないことも前提で、
    /// build は Unity の後に閉包の file を hash し直し、計画の時と違えば失敗にする。
    /// 閉包が持たない依存（script、<c>Packages/</c>、import 時の依存）、削除（消した asset は未 checkout と区別できず source の欠けになる）、
    /// 記録の無い base で依存の file だけが欠けて Unity がその path を返さない root は、検出に現れない。
    /// </remarks>
    /// <summary>
    /// 単位に分けて publish した revision を上書きの base にする時の指定（<see cref="ContentOverlayPlanner.Plan(ContentUnitOverlayBase, BuildPlan, BuildMaterializationSnapshot, IEnumerable{string}, string, string, BuildPurposeDeclaration?, IReadOnlyList{BuildPurposeRequirement}?)"/>）。
    /// 値は単位の候補（取得の記録）から写す。
    /// </summary>
    public sealed class ContentUnitOverlayBase
    {
        /// <param name="revision">revision（<c>.u.</c> の無い名前）。</param>
        /// <param name="indexSha256">索引（<c>revision.json</c>）の SHA-256。</param>
        public ContentUnitOverlayBase(string cacheRoot, string contentSet, string target, string revision, string indexSha256)
        {
            CacheRoot = string.IsNullOrWhiteSpace(cacheRoot) ? throw new ArgumentException("A cache root is required.", nameof(cacheRoot)) : cacheRoot;
            ContentSet = ContentOriginQuery.RequireSegment(contentSet, nameof(contentSet));
            Target = ContentOriginQuery.RequireSegment(target, nameof(target));
            Revision = ContentOriginQuery.RequireSegment(revision, nameof(revision));
            if (ContentRevisionIndex.IsUnitIdentity(revision)) throw new ArgumentException("The revision must not be a unit identity.", nameof(revision));
            IndexSha256 = ContentManifestValidation.Hash(indexSha256) ? indexSha256
                : throw new ArgumentException("The index digest must be 64 lowercase hex characters.", nameof(indexSha256));
        }

        public string CacheRoot { get; }
        public string ContentSet { get; }
        public string Target { get; }
        public string Revision { get; }
        public string IndexSha256 { get; }
    }

    public static class ContentOverlayPlanner
    {
        private const string SceneKind = "Scene";
        private const string ObjectKind = "Object";

        /// <param name="baseInstall">上書きを重ねる base（install と検証を終えた revision）。その <c>transport.json</c> を 1 回読む。</param>
        /// <param name="plan">宣言から作った手元の選択の成功 plan（合成の後）。</param>
        /// <param name="snapshot"><paramref name="plan"/> と対の snapshot（欠けを許す materialize の結果を合成した物）。</param>
        /// <param name="suppliedSceneKeys">他の供給元（開いている Scene を届ける snapshot など）が届ける Scene の node の logical key。</param>
        /// <param name="overlayContentSet">上書きの contentSet（base と別の名前）。</param>
        /// <param name="artifactsRoot">上書きを build する成果物の root。再利用の記録もこの下に置く。</param>
        /// <param name="declaration">手元の選択を作った宣言（合成だけの build では null）。base の宣言と違ってよい（<see cref="ContentOverlayPlan.AliasedBaseProblems"/>）。</param>
        /// <param name="requirements">到達経路（preflight の記録専用）。</param>
        /// <exception cref="InvalidOperationException">
        /// base の manifest が上限を超える・digest が install と違う・JSON として読めない、contentSet・revision・target が install と違う。
        /// 閉包の記録の「壊れている」には読み替えない（<c>sourceFiles</c> も使わない）。
        /// </exception>
        /// <exception cref="ArgumentException">selected の root に閉包も欠けの記録も無い（欠けの記録を落とした合成など）。</exception>
        public static ContentOverlayPlan Plan(ContentInstallResult baseInstall, BuildPlan plan, BuildMaterializationSnapshot snapshot,
            IEnumerable<string> suppliedSceneKeys, string overlayContentSet, string artifactsRoot,
            BuildPurposeDeclaration? declaration, IReadOnlyList<BuildPurposeRequirement>? requirements)
        {
            if (baseInstall == null) throw new ArgumentNullException(nameof(baseInstall));
            var bytes = File.ReadAllBytes(Path.Combine(baseInstall.RevisionRoot, "transport.json"));
            return Plan(bytes, baseInstall.ManifestSha256, baseInstall.ContentSet, baseInstall.Revision, baseInstall.Target,
                Input(plan, snapshot, suppliedSceneKeys, overlayContentSet, artifactsRoot, declaration, requirements),
                new UnityContentOverlayLocalSource());
        }

        /// <summary>
        /// 検査つきの計画: 共有版と手元の違いを全て挙げ、違いが無いか、挙がった違いの全てを呼び手が認めた時だけ計画を渡す。
        /// 検査なしの <see cref="Plan(ContentInstallResult, BuildPlan, BuildMaterializationSnapshot, IEnumerable{string}, string, string, BuildPurposeDeclaration?, IReadOnlyList{BuildPurposeRequirement}?)"/> が
        /// 見ない条件（script・package・設定・Unity の版）と、消えた asset も比べる。
        /// </summary>
        /// <remarks>
        /// 違いを認めると、手元に無い asset を使っていた root は手元の版で作り直される。取得していないだけの asset は認めずに取得する
        /// （認めると、無い物として作り直す）。環境の違いを認めても、上書きに入る root は違いが無い時と同じで、入らない root には反映されない。
        /// 完全な checkout と、保存と <c>AssetDatabase.Refresh</c> を済ませた状態を前提にする。計画から build・前回の上書きの受け取りまでに
        /// 条件を変えた時は、計画を作り直す。
        /// </remarks>
        /// <param name="snapshot">欠けの記録を持たない snapshot（完全な checkout の materialize の結果）。</param>
        /// <param name="accepted">認めた違い。今回の違いの集合と、両側の値まで完全に一致する時だけ効く。前回認めた集合をそのまま渡してよい。</param>
        /// <exception cref="ArgumentException"><paramref name="snapshot"/> が欠けの記録を持つ。</exception>
        /// <exception cref="InvalidOperationException">base の manifest が install の結果と合わない（検査なしの計画と同じ）。</exception>
        public static ContentOverlayCheckedPlan PlanChecked(ContentInstallResult baseInstall, BuildPlan plan, BuildMaterializationSnapshot snapshot,
            string overlayContentSet, string artifactsRoot, BuildPurposeDeclaration? declaration, IEnumerable<ContentOverlayDifference>? accepted)
        {
            if (baseInstall == null) throw new ArgumentNullException(nameof(baseInstall));
            return PlanChecked(File.ReadAllBytes(Path.Combine(baseInstall.RevisionRoot, "transport.json")), baseInstall.ManifestSha256,
                baseInstall.ContentSet, baseInstall.Revision, baseInstall.Target,
                Input(plan, snapshot, Array.Empty<string>(), overlayContentSet, artifactsRoot, declaration, null),
                new UnityContentOverlayLocalSource(requireSameGuid: true), UnityBuildEnvironment.Capture, accepted);
        }

        internal static ContentOverlayCheckedPlan PlanChecked(byte[] manifestBytes, string digest, string contentSet, string revision, string target,
            ContentOverlayPlanInput input, IContentOverlayLocalSource local, Func<BuildEnvironmentCapture> environment,
            IEnumerable<ContentOverlayDifference>? accepted)
        {
            if (input.Snapshot.Absences.Count != 0)
                throw new ArgumentException("A checked plan needs a complete checkout, but the snapshot has " + input.Snapshot.Absences.Count +
                                            " absence record(s): " + string.Join(", ", input.Snapshot.Absences.Select(x => x.StableKey)), nameof(input));
            var (manifest, index) = ReadBase(manifestBytes, digest, contentSet, revision, target);
            var record = ContentSourceClosureRecord.Read(manifest);
            var shared = BuildEnvironmentRecord.Read(manifest);
            // 記録の無い base を path の比較で続けない。編集を見落として「上書き不要」と答えうる。
            var blockers = new List<string>();
            if (record.State != ContentSourceClosureState.Present) blockers.Add(NoClosureRecord(record));
            if (shared.Value == null) blockers.Add("The shared build cannot be compared with this project: " + shared.Unavailable + ".");
            if (blockers.Count != 0) return new ContentOverlayCheckedPlan(blockers, Array.Empty<ContentOverlayDifference>(), null);
            var current = environment();
            if (current.Value == null)
                return new ContentOverlayCheckedPlan(new[] { "This project cannot be compared with the shared build: " + current.Unavailable },
                    Array.Empty<ContentOverlayDifference>(), null);

            var roots = LocalRoots(input, record);
            var check = ContentOverlayCheck.Collect(manifest, shared.Value!, current.Value, roots, local);
            blockers.AddRange(HidingRoots(input, record, roots));
            if (blockers.Count != 0 || !check.IsAcceptedBy(accepted)) return new ContentOverlayCheckedPlan(blockers, check.Differences, null);
            return new ContentOverlayCheckedPlan(blockers, check.Differences,
                Core(manifest, record, index.State == ContentPurposeIndexState.Indexed ? index.Entries : null,
                    BaseIdentity(manifest, contentSet, revision, target, digest), input, local, check));
        }

        internal static ContentOverlayPlanInput Input(BuildPlan plan, BuildMaterializationSnapshot snapshot, IEnumerable<string> suppliedSceneKeys,
            string overlayContentSet, string artifactsRoot, BuildPurposeDeclaration? declaration, IReadOnlyList<BuildPurposeRequirement>? requirements)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (suppliedSceneKeys == null) throw new ArgumentNullException(nameof(suppliedSceneKeys));
            if (string.IsNullOrWhiteSpace(overlayContentSet)) throw new ArgumentException("An overlay content set is required.", nameof(overlayContentSet));
            if (string.IsNullOrWhiteSpace(artifactsRoot)) throw new ArgumentException("An artifacts root is required.", nameof(artifactsRoot));
            return new ContentOverlayPlanInput(plan, snapshot, suppliedSceneKeys, overlayContentSet, artifactsRoot, declaration, requirements);
        }

        internal static ContentOverlayPlan Plan(byte[] manifestBytes, string digest, string contentSet, string revision, string target,
            ContentOverlayPlanInput input, IContentOverlayLocalSource local)
        {
            var (manifest, index) = ReadBase(manifestBytes, digest, contentSet, revision, target);
            // base の root の一覧は版 1 の索引の時だけ。索引なし（欄なし・版 0）と未対応の版は「一覧なし」で、空の一覧（どの root も base に無い）と区別する。
            var baseRoots = index.State == ContentPurposeIndexState.Indexed ? index.Entries : null;
            return Core(manifest, ContentSourceClosureRecord.Read(manifest), baseRoots, BaseIdentity(manifest, contentSet, revision, target, digest), input, local);
        }

        private static ContentOverlayBaseIdentity BaseIdentity(ContentTransportManifest manifest, string contentSet, string revision, string target, string digest)
            => new(contentSet, revision, target, digest, string.IsNullOrEmpty(manifest.declaration?.name) ? null : manifest.declaration!.name);

        /// <summary>
        /// 単位に分けて publish した revision を base にした計画。cache の索引の写しと、全ての単位の記録（取得の操作が置いた写しか
        /// installed の <c>transport.json</c>）の和を 1 つの base の記録として、目的 build の計画と同じ規則で分類する。
        /// 結果の <see cref="ContentOverlayPlan.RequiredBaseUnits"/> に、上書きより先に登録する単位（起動の組）を持たせる。
        /// </summary>
        /// <remarks>
        /// base の identity は（contentSet、revision（<c>.u.</c> の無い名前）、target、索引の digest、宣言の名前）で、上書きの build はこの値を
        /// root の記録に書き、登録は単位の session の値と照合する。目的 build の base の記録を持つ上書きとは digest の欄で区別される。
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        /// 索引の写しが無い・索引の digest と違う・contentSet・revision・target が違う。記録の無い単位がある（理由に単位の名前。取得のやり直しで回復する）。
        /// </exception>
        public static ContentOverlayPlan Plan(ContentUnitOverlayBase unitBase, BuildPlan plan, BuildMaterializationSnapshot snapshot,
            IEnumerable<string> suppliedSceneKeys, string overlayContentSet, string artifactsRoot,
            BuildPurposeDeclaration? declaration, IReadOnlyList<BuildPurposeRequirement>? requirements)
        {
            if (unitBase == null) throw new ArgumentNullException(nameof(unitBase));
            var store = new ContentCacheStore(unitBase.CacheRoot);
            byte[] indexBytes;
            try { indexBytes = File.ReadAllBytes(store.RevisionIndexPath(unitBase.ContentSet, unitBase.Revision)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ContentDeliveryException)
            { throw new InvalidOperationException("The revision index copy of " + unitBase.Revision + " cannot be read: " + ex.Message, ex); }
            var index = ContentRevisionIndex.Read(indexBytes, unitBase.IndexSha256);
            if (!index.IsValid) throw new InvalidOperationException("The revision index copy is not usable (" + index.Failure + "): " + index.Detail);
            if (!string.Equals(index.ContentSet, unitBase.ContentSet, StringComparison.Ordinal) || !string.Equals(index.Revision, unitBase.Revision, StringComparison.Ordinal)
                || !string.Equals(index.Target, unitBase.Target, StringComparison.Ordinal))
                throw new InvalidOperationException("The revision index identity does not match the unit base.");
            IReadOnlyList<KeyValuePair<string, byte[]?>> records;
            try { records = ContentUnitAcquisition.ReadUnitRecords(store, index); }
            catch (ContentDeliveryException ex) { throw new InvalidOperationException("The unit records cannot be read: " + ex.Message, ex); }
            return Plan(index, records, Input(plan, snapshot, suppliedSceneKeys, overlayContentSet, artifactsRoot, declaration, requirements),
                new UnityContentOverlayLocalSource());
        }

        internal static ContentOverlayPlan Plan(ContentRevisionIndex index, IReadOnlyList<KeyValuePair<string, byte[]?>> records,
            ContentOverlayPlanInput input, IContentOverlayLocalSource local)
        {
            var record = ContentUnitBaseRecord.Create(index, records);
            var baseIdentity = new ContentOverlayBaseIdentity(index.ContentSet, index.Revision, index.Target, index.Sha256!, record.DeclarationName);
            // base の root の一覧は revision の索引（digest で照合済み）の単位ごとの root の和。単位の記録の index の和は、記録の和が「あり」でない
            // 時に索引と照合されないので使わない（ContentUnitBaseRecord.Create は記録の状態の早期の return の後にだけ照合する）。
            var baseRoots = index.Units.SelectMany(x => x.Roots).ToArray();
            var result = Core(record.Manifest, record.Closure, baseRoots, baseIdentity, input, local);
            var required = ContentUnitOverlayRequirement.Derive(record, result);
            return required == null ? result : result.WithRequiredBaseUnits(required);
        }

        // manifest を照合し終えた後の芯。目的 build と単位の base で同じ分類・逆引き・再利用の key の規則を通す。
        // baseRoots は base の root の一覧（null は「一覧なし」）。閉包の記録が「あり」でない base の分類にだけ使い、編集の検出には渡さない。
        // check は検査つきの計画だけが渡す。null なら、検出・分類・鍵は検査を足す前と同じに答える。
        private static ContentOverlayPlan Core(ContentTransportManifest manifest, ContentSourceClosureReadResult record,
            IReadOnlyList<ContentTransportIndexEntry>? baseRoots, ContentOverlayBaseIdentity baseIdentity, ContentOverlayPlanInput input, IContentOverlayLocalSource local,
            ContentOverlayCheck? check = null)
        {
            var roots = LocalRoots(input, record);
            var detection = ContentOverlayEditDetection.Detect(manifest, record, roots, local, check?.MissingGuids);
            return Classify(input, baseIdentity, record, baseRoots, roots, detection, local, check);
        }

        // 手元の root 1 つに当たる編集。手元に無い asset（Removed）は、GUID が同じ記録の root の閉包にその GUID が在る時だけ当てる。
        // path では当てない: 同じ path に別の asset を置いた時、それを使うだけの root を「消えた asset を使っていた」と答えてしまう。
        internal static List<ContentOverlayEdit> EditsOf(ContentOverlayEditDetection detection, LocalRoot root) =>
            detection.Edits.Where(x => x.Kind == ContentOverlayEditKind.Removed
                ? detection.HitsRecord(x, root.RecordOfSameGuid)
                : detection.HitsLocal(x, root.Closure) || detection.HitsRecord(x, root.Record)).ToList();

        // base の manifest を照合してから読む。照合に落ちた bytes は記録の「壊れている」に読み替えず、計画ごと止める
        // （記録だけが壊れていると読むと sourceFiles で比べ始め、install と違う base の値で編集を決めてしまう）。
        private static (ContentTransportManifest Manifest, ContentPurposeIndex Index) ReadBase(byte[] bytes, string digest, string contentSet, string revision, string target)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            // 上限・digest・UTF-8 の JSON の object かは、選択の読み口と同じ規則で見る（install と同じ上限）。
            var check = ContentPurposeIndex.Read(bytes, digest ?? "");
            if (check.State == ContentPurposeIndexState.Invalid)
                throw new InvalidOperationException("The base manifest does not match the install (" + check.Failure + "): " + check.Detail);
            ContentTransportManifest? manifest;
            try { manifest = JsonUtility.FromJson<ContentTransportManifest>(new System.Text.UTF8Encoding(false, true).GetString(bytes)); }
            catch (Exception ex) { throw new InvalidOperationException("The base manifest cannot be read: " + ex.Message, ex); }
            if (manifest == null) throw new InvalidOperationException("The base manifest cannot be read.");
            if (!string.Equals(manifest.contentSet, contentSet, StringComparison.Ordinal) || !string.Equals(manifest.revision, revision, StringComparison.Ordinal)
                || !string.Equals(manifest.target, target, StringComparison.Ordinal))
                throw new InvalidOperationException("The base manifest identity does not match the install result.");
            return (manifest, check);
        }

        // 手元の選択の selected の root と、その閉包か欠けの記録、閉包の記録の対応する root。
        internal static IReadOnlyList<LocalRoot> LocalRoots(ContentOverlayPlanInput input, ContentSourceClosureReadResult record)
        {
            var snapshot = input.Snapshot;
            var result = new List<LocalRoot>();
            foreach (var candidate in input.Plan.SelectedContent.OrderBy(x => x.StableKey, StringComparer.Ordinal))
            {
                var closures = snapshot.Dependencies.Where(x => string.Equals(x.RootGuid, candidate.PhysicalKey, StringComparison.Ordinal)).ToArray();
                var absences = snapshot.Absences.Where(x => string.Equals(x.StableKey, candidate.StableKey, StringComparison.Ordinal)).ToArray();
                if (closures.Length + absences.Length != 1)
                    throw new ArgumentException("Selected candidate '" + candidate.StableKey + "' has " + closures.Length + " closures and " + absences.Length +
                                                " absence records; pass the snapshot that pairs with the plan and keeps the absence records.", nameof(input));
                var closure = closures.SingleOrDefault();
                var absence = absences.SingleOrDefault();
                var tags = snapshot.TagProviders.SelectMany(x => x.GetTags(candidate))
                    .Where(x => x.Dimension == BuildRepresentationSelection.Dimension).Select(x => x.Value).Distinct(StringComparer.Ordinal).ToArray();
                var representation = tags.Length == 1 ? tags[0] ?? "" : "";
                var path = closure?.RootPath ?? absence?.RootPath;
                // 表現が複数ある node で別の表現の閉包を当てないよう、記録の root は logical key・表現・root の GUID で引く。
                var matches = record.Roots.Where(x => string.Equals(x.Guid, candidate.PhysicalKey, StringComparison.Ordinal)
                    && string.Equals(x.LogicalKey, candidate.LogicalKey, StringComparison.Ordinal)
                    && string.Equals(x.Representation, representation, StringComparison.Ordinal)
                    && (path == null || string.Equals(x.Kind, KindOf(path), StringComparison.Ordinal))).ToArray();
                var matched = matches.Length == 1 ? matches[0] : null;
                // root の path が手元で分からない（GUID が解決しない）時、kind は記録から取る。記録にも無ければ不明（空）のまま。
                var kind = path != null ? KindOf(path) : matched?.Kind ?? "";
                result.Add(new LocalRoot(candidate, new ContentOverlayRootIdentity(candidate.LogicalKey, kind, representation, candidate.PhysicalKey,
                    candidate.StableKey), closure, absence, matched,
                    record.Roots.FirstOrDefault(x => string.Equals(x.Guid, candidate.PhysicalKey, StringComparison.Ordinal))));
            }
            return result;
        }

        private static ContentOverlayPlan Classify(ContentOverlayPlanInput input, ContentOverlayBaseIdentity baseIdentity, ContentSourceClosureReadResult record,
            IReadOnlyList<ContentTransportIndexEntry>? baseRoots, IReadOnlyList<LocalRoot> roots, ContentOverlayEditDetection detection, IContentOverlayLocalSource local,
            ContentOverlayCheck? check)
        {
            var present = record.State == ContentSourceClosureState.Present;
            var overlay = new List<(LocalRoot Root, List<ContentOverlayEdit> Edits, bool NotInBase)>();
            var supplied = new List<ContentOverlaySuppliedRoot>();
            var unbuildable = new List<ContentOverlayUnbuildableRoot>();
            var hit = new HashSet<ContentOverlayEdit>();
            var matchedRecordRoots = new HashSet<ContentSourceClosureRootRecord>();
            // 記録の無い base の一覧のどの entry にも当たらない（Absent）作り直せない root の、unbuildable の中の位置。理由 NotInBase は loop の後に確定する。
            var absentFromBaseList = new List<int>();

            foreach (var root in roots)
            {
                if (root.Record != null) matchedRecordRoots.Add(root.Record);
                var edits = EditsOf(detection, root);
                var unresolved = root.Record?.Assets.Where(x => detection.Unresolved.Contains(x.Guid)).Select(x => x.Path).ToArray() ?? Array.Empty<string>();
                var sourceAbsent = root.Absence != null || unresolved.Length != 0;
                var rootFilePresent = root.Absence == null || root.Absence.Reason == BuildMaterializationAbsenceReason.DependencyMissing;
                // 記録が「あり」で集合に無い root は手元で足した root で、編集が無くても上書きに入れる（source が欠ければ作り直せない）。
                // 記録の「あり」では GUID まで比べる記録の集合で決め、一覧（GUID を持たない）は使わない。
                // 記録が無い・未対応・壊れている base では、欠けた selected の root を、編集が 0 件に見えても全て影響ありとする
                // （記録の閉包が無いので、欠けた file に当たる編集を見分けられない）。加えて base の root の一覧が読めれば、一覧に完全一致の
                // entry が無い root を記録の「あり」の手元で足した root と同じに扱う（source が揃えば編集が 0 件でも上書きに入れる）。
                var listed = present || baseRoots == null ? (BaseListMatch?)null : MatchBaseList(baseRoots, root.Identity);
                var notInBase = present ? root.Record == null : listed is BaseListMatch.FullFallbackOnly or BaseListMatch.Absent;
                var affected = edits.Count != 0 || notInBase || (!present && sourceAbsent);
                // 欠けた root の理由 NotInBase は「要求すると解決の失敗になる」の意味なので、記録の無い base では一覧のどの entry にも
                // 実行時の規則（完全一致と Full への fallback）で当たらない root に印だけを付け、今回の上書きに入る root との突き合わせは loop の後に行う。
                // fallback で base から載る root は記録の無いことによる理由のまま。
                var reason = Reason(record.State, root.Record != null);
                if (!affected) continue;
                hit.UnionWith(edits);
                var paths = edits.Select(x => x.Path);
                var missing = (root.Absence?.MissingPaths ?? Array.Empty<string>()).Concat(unresolved);
                if (!rootFilePresent)
                {
                    if (listed == BaseListMatch.Absent) absentFromBaseList.Add(unbuildable.Count);
                    unbuildable.Add(new ContentOverlayUnbuildableRoot(root.Identity, reason, paths, missing));
                }
                // 開いている Scene は依存が欠けていても snapshot が手元の版で届けるので、root の file があれば他の供給元に入れる。
                else if (root.Identity.Kind == SceneKind && input.SuppliedSceneKeys.Contains(root.Identity.LogicalKey))
                    supplied.Add(new ContentOverlaySuppliedRoot(root.Identity, paths));
                else if (sourceAbsent)
                {
                    if (listed == BaseListMatch.Absent) absentFromBaseList.Add(unbuildable.Count);
                    unbuildable.Add(new ContentOverlayUnbuildableRoot(root.Identity, reason, paths, missing));
                }
                else overlay.Add((root, edits, notInBase));
            }

            // 一覧に当たらない欠けた root の理由は、上書きに入る root の集合が決まった後に確定する。上書きを重ねた解決は要求の表現の次に
            // 上書きの Full を base の Full より先に引く（ContentDirectoryLayers）ので、今回の上書きの root に同じ規則で当たる root は上書きの版で
            // 載りうる。記録の無いことによる理由のまま残し、どれにも当たらない root だけを NotInBase にする。上書きの集合は理由に依らないので
            // 1 回の確定で足り、loop の途中で見ると LocalRoots の順（stable key の ordinal）で同じ key の Full より先に来た root を見落とす。
            if (absentFromBaseList.Count != 0)
            {
                var overlayRoots = overlay.Select(x => x.Root.Identity).ToArray();
                foreach (var index in absentFromBaseList)
                {
                    var missingRoot = unbuildable[index];
                    if (Match(overlayRoots.Select(x => (x.LogicalKey, x.Kind, x.Representation)), missingRoot.Root) != BaseListMatch.Absent) continue;
                    unbuildable[index] = new ContentOverlayUnbuildableRoot(missingRoot.Root, ContentOverlayUnbuildableReason.NotInBase,
                        missingRoot.Edits, missingRoot.MissingFiles);
                }
            }

            // 閉包の記録にあって手元の選択に無い root（手元の map が古い、選択の規則が違う）。記録の閉包に編集を含めば黙って base の版で
            // 動くので、作り直せない root にする。認めた「手元に無い asset」（Removed）は数えない: この root は共有版の版で動き、手元の削除は
            // この root を変える意図を表さない（手元に置かない root の asset を消すたびに、別の認めを求める事になる）。
            foreach (var recordRoot in record.Roots.Where(x => !matchedRecordRoots.Contains(x)))
            {
                var edits = detection.Edits.Where(x => x.Kind != ContentOverlayEditKind.Removed && detection.HitsRecord(x, recordRoot)).ToList();
                if (edits.Count == 0) continue;
                hit.UnionWith(edits);
                var identity = new ContentOverlayRootIdentity(recordRoot.LogicalKey, recordRoot.Kind, recordRoot.Representation, recordRoot.Guid, null);
                if (recordRoot.Kind == SceneKind && local.ResolveGuid(recordRoot.Guid) != null && input.SuppliedSceneKeys.Contains(recordRoot.LogicalKey))
                    supplied.Add(new ContentOverlaySuppliedRoot(identity, edits.Select(x => x.Path)));
                else
                    unbuildable.Add(new ContentOverlayUnbuildableRoot(identity, ContentOverlayUnbuildableReason.NotInLocalSelection,
                        edits.Select(x => x.Path), recordRoot.Assets.Where(x => detection.Unresolved.Contains(x.Guid)).Select(x => x.Path)));
            }
            var unmatched = detection.Edits.Where(x => !hit.Contains(x)).ToArray();
            var aliasedBaseProblems = AliasedBaseProblems(input, record, roots);

            if (overlay.Count == 0)
                return new ContentOverlayPlan(input, baseIdentity, detection.Edits, Array.Empty<ContentOverlayPlannedRoot>(), supplied, unbuildable, unmatched,
                    null, null, new SortedDictionary<string, string?>(StringComparer.Ordinal), null, aliasedBaseProblems, check);

            var overlayPlan = input.Plan.WithSelectedSubset(overlay.Select(x => x.Root.Candidate.StableKey));
            var scope = roots.Where(x => x.Closure != null).Select(x => x.Candidate).ToArray();
            var selection = ContentOverlaySelection.Result(overlayPlan, input.Snapshot, detection.Edits.Select(x => x.Path),
                overlay.Select(x => new ContentOverlayRootReason(x.Root.Candidate, x.Edits.Select(e => e.Path).Distinct(StringComparer.Ordinal))),
                unmatched.Select(x => new ContentOverlayUnmatchedEdit(x.Path, ContentOverlayUnmatchedReason.NotInAnyClosure)), scope);
            var closureEntries = overlay.SelectMany(x => x.Root.Closure!.Entries).GroupBy(x => x.Path, StringComparer.Ordinal).Select(x => x.First())
                .OrderBy(x => x.Path, StringComparer.Ordinal).ToArray();
            var hashes = ContentSourceHashes.Capture(closureEntries.Select(x => x.Path), local.Sha256);
            var key = ContentOverlayReuse.ComputeKey(baseIdentity, input.OverlayContentSet, BuildContentCoordinator.TargetName, Application.unityVersion,
                input.Declaration, overlay.Select(x => (x.Root.Candidate, x.Root.Identity.Representation, x.Root.Closure!.RootPath)), closureEntries, hashes,
                check?.Differences);
            return new ContentOverlayPlan(input, baseIdentity, detection.Edits,
                overlay.Select(x => new ContentOverlayPlannedRoot(x.Root.Candidate, x.Edits.Select(e => e.Path), x.NotInBase)),
                supplied, unbuildable, unmatched, overlayPlan, selection, hashes, key, aliasedBaseProblems, check);
        }

        // 計画の宣言と違う宣言の base として使えない理由。分類（どの root を上書きに入れるか）は変えず、同じ入力から別に答える。
        private static IReadOnlyList<string> AliasedBaseProblems(ContentOverlayPlanInput input, ContentSourceClosureReadResult record, IReadOnlyList<LocalRoot> roots)
        {
            if (record.State != ContentSourceClosureState.Present) return new[] { NoClosureRecord(record) };
            return HidingRoots(input, record, roots);
        }

        private static string NoClosureRecord(ContentSourceClosureReadResult record) =>
            "The shared build has no usable closure record (" + record.State + "), so it cannot tell which roots your edits affect.";

        // base だけが持つ主値の表現が、手元の選択の Full を隠す組。検査つきの計画では続けられない理由になる。
        private static IReadOnlyList<string> HidingRoots(ContentOverlayPlanInput input, ContentSourceClosureReadResult record, IReadOnlyList<LocalRoot> roots)
        {
            var primary = input.Declaration?.Representation.Primary;
            if (string.IsNullOrEmpty(primary) || primary == ContentEntryMatch.Full) return Array.Empty<string>();
            // 実行時の解決（ContentDirectoryLayers）は、要求の表現を上書き → base の順に引き、その後で Full を上書き → base の順に引く。
            // 手元が主値の表現を持たず Full で答える key でも、base に主値の表現が残っていれば、手元の Full より先にそれが当たる。
            // 編集が無くても成り立つので、編集の有無は見ない。kind の分からない手元の root（file も記録も無い）は kind を比べない。
            bool Local(ContentSourceClosureRootRecord x, string representation) => roots.Any(r =>
                string.Equals(r.Identity.LogicalKey, x.LogicalKey, StringComparison.Ordinal) &&
                (r.Identity.Kind.Length == 0 || string.Equals(r.Identity.Kind, x.Kind, StringComparison.Ordinal)) &&
                string.Equals(ContentEntryMatch.EffectiveRepresentation(r.Identity.Representation), representation, StringComparison.Ordinal));
            return record.Roots
                .Where(x => string.Equals(ContentEntryMatch.EffectiveRepresentation(x.Representation), primary, StringComparison.Ordinal)
                            && !Local(x, primary!) && Local(x, ContentEntryMatch.Full))
                .Select(x => "The shared build still has '" + x.LogicalKey + "' (" + x.Kind + ") as " + primary +
                             ", which would hide the Full version your checkout selects.")
                .Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        }

        private static ContentOverlayUnbuildableReason Reason(ContentSourceClosureState state, bool inRecord) => state switch
        {
            ContentSourceClosureState.Present => inRecord ? ContentOverlayUnbuildableReason.SourceAbsent : ContentOverlayUnbuildableReason.NotInBase,
            ContentSourceClosureState.Missing => ContentOverlayUnbuildableReason.RecordMissing,
            ContentSourceClosureState.Unsupported => ContentOverlayUnbuildableReason.RecordUnsupported,
            _ => ContentOverlayUnbuildableReason.RecordInvalid,
        };

        // base の root の一覧と root 1 つの突き合わせ。表現は両側を実行時の解決と同じ実効の表現（未タグの "" は Full）に通して比べる。
        // kind は root の kind が分かる時だけ比べる（root の GUID が手元で解決せず記録も無い root の kind は空。kind まで比べると、
        // base にある root を「無い」と誤る）。
        private static BaseListMatch MatchBaseList(IReadOnlyList<ContentTransportIndexEntry> baseRoots, ContentOverlayRootIdentity root)
            => Match(baseRoots.Select(x => (x.logicalKey, x.kind, x.representation)), root);

        // 一覧の entry と、欠けた root の今回の上書きの root との突き合わせに共通の規則（どちらも実行時の解決と同じ鍵と fallback）。
        private static BaseListMatch Match(IEnumerable<(string LogicalKey, string Kind, string Representation)> entries, ContentOverlayRootIdentity root)
        {
            var representation = ContentEntryMatch.EffectiveRepresentation(root.Representation);
            var candidates = entries.Where(x => string.Equals(x.LogicalKey, root.LogicalKey, StringComparison.Ordinal)
                && (root.Kind.Length == 0 || string.Equals(x.Kind, root.Kind, StringComparison.Ordinal))).ToArray();
            if (candidates.Any(x => string.Equals(ContentEntryMatch.EffectiveRepresentation(x.Representation), representation, StringComparison.Ordinal)))
                return BaseListMatch.Exact;
            // 実行時の解決は要求の表現の entry が無い時だけ Full へ落ちる（ContentEntryTable.TryResolve）。
            if (!string.Equals(representation, ContentEntryMatch.Full, StringComparison.Ordinal)
                && candidates.Any(x => string.Equals(ContentEntryMatch.EffectiveRepresentation(x.Representation), ContentEntryMatch.Full, StringComparison.Ordinal)))
                return BaseListMatch.FullFallbackOnly;
            return BaseListMatch.Absent;
        }

        // 上書きに入れるかは「完全一致が無い」（Exact 以外）で、欠けた時の理由 NotInBase は Absent で、かつ今回の上書きの root にも当たらない時だけにする。2 つを 1 つにまとめると、
        // fallback で base から載る root を「要求で失敗する」と示すか、作れる表現の root を base の Full で済ませて上書きに入れないかのどちらかになる。
        private enum BaseListMatch
        {
            /// <summary>一覧に完全一致（logical key、kind、実効の表現）の entry がある。</summary>
            Exact,
            /// <summary>完全一致は無いが、同じ logical key（と kind）の Full の entry があり、実行時は Full への fallback で base から解決できる。</summary>
            FullFallbackOnly,
            /// <summary>完全一致でも Full への fallback でも当たらない（base からは解決できない。今回の上書きにも当たらなければ要求すると解決の失敗になる）。</summary>
            Absent,
        }

        // directory の entry と同じ規則（root の path の拡張子）。
        private static string KindOf(string path) => path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) ? SceneKind : ObjectKind;

        internal sealed class LocalRoot
        {
            internal LocalRoot(BuildContentCandidate candidate, ContentOverlayRootIdentity identity, BuildDependencySnapshot? closure,
                BuildMaterializationAbsence? absence, ContentSourceClosureRootRecord? record, ContentSourceClosureRootRecord? recordOfSameGuid)
            { Candidate = candidate; Identity = identity; Closure = closure; Absence = absence; Record = record; RecordOfSameGuid = recordOfSameGuid; }
            public BuildContentCandidate Candidate { get; }
            public ContentOverlayRootIdentity Identity { get; }
            public BuildDependencySnapshot? Closure { get; }
            public BuildMaterializationAbsence? Absence { get; }
            /// <summary>logical key・kind・表現・GUID の全てが同じ記録の root。</summary>
            public ContentSourceClosureRootRecord? Record { get; }
            /// <summary>GUID が同じ記録の root（logical key・kind・表現は違ってよい）。手元に無い asset の照合だけに使う。</summary>
            public ContentSourceClosureRootRecord? RecordOfSameGuid { get; }
        }
    }
}
