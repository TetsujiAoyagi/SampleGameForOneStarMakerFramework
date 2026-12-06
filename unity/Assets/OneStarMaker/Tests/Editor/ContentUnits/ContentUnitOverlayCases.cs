#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Editor.ContentOverlay;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.ContentResolution;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.ContentUnitProbes;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;
using F = OneStarMaker.Tests.Editor.ContentUnits.ContentUnitFixture;

namespace OneStarMaker.Tests.Editor.ContentUnits
{
    /// <summary>
    /// 単位に分けた base に手元の上書きを重ねる Play の検証の case（S4-4b-4 の E1〜E4）。driver（tools/s44b4-content-unit-overlay.ps1）が 1 case ずつ
    /// 別の Unity process で呼ぶ。通常の回帰に混ぜないので [Explicit]。各 case は観測を record に書くだけで合否を決めない。
    /// </summary>
    /// <remarks>
    /// <para>
    /// Build は同じ source の状態から、単位に分けた revision と目的 build（単位に分けない）の両方を製品の coordinator で build・publish する。
    /// 合成の map は TexCommon を Boot の root にした形（<see cref="F.CreateMap(List{UnityEngine.Object}, bool)"/>）。
    /// </para>
    /// <para>
    /// E1〜E4 は driver が手元の編集の固定 patch を当てた checkout で走る。case ごとの cache root に bootstrap の組を公開の取得で取り、
    /// 単位の記録の写しを置き（<see cref="ContentUnitAcquisition.StoreUnitRecordsAsync"/>）、目的 build を別の cache root に install する。
    /// 計画は製品の <see cref="ContentOverlayPlanner"/> の単位の overload と目的 build の overload、上書きは製品の coordinator で build する。
    /// 起動は製品の <see cref="ContentUnitStartup.DecideFromValues"/> と <see cref="ContentUnitStartup.Install(ContentUnitStartupSettings, string, AssetManagement, Func{string, IContentNativeDirectory}, Func{ContentDirectorySession, IReadOnlyList{ContentAcquisitionOrigin}, ContentCacheStore, string, long, ContentUnitSupply}, Action{ContentDirectorySession}?, CancellationToken)"/>
    /// を通し、<c>content:unitOverlayBaseUnits</c> は計画の <see cref="ContentOverlayPlan.UnitOverlayBaseUnitsValue"/> を読む（値を写し直さない。
    /// E1 の (c) だけは計画が出さない値なので、計画の値の末尾に <c>,U2</c> を足す）。
    /// </para>
    /// <para>
    /// record は JSON Lines（<c>rec/&lt;case&gt;.jsonl</c>）で、通し番号つきの行を 1 行ずつ追記する。要求の開始の行はその時点で file に残るので、
    /// 要求の途中で Unity が異常終了しても「開始の行があり結果の行が無い」と読める（終わりにまとめて書く形にしない）。
    /// </para>
    /// </remarks>
    public sealed class ContentUnitOverlayCases
    {
        private const string Prefix = "S44B4";
        private const string Mark = "[osm-mark] ";
        private const long Budget = 1L << 32;
        private const string OverlaySet = "s44b4-overlay";

        private static string Target => BuildContentCoordinator.TargetName;
        // build の出力先は coordinator が許す test 用の root（TestResults/bs3-fixture）の下に置く。それ以外の root は coordinator が
        // 例外で拒む（BuildContentCoordinator.Build の出力先の検査）。単位・目的 build・上書きで work を共有しないよう子の folder を分ける。
        private static string Artifacts(string name) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "TestResults", "bs3-fixture", name));

        /// <summary>patch が当てる上書きの版の値（版の見分け。base の版は <see cref="F.Textures"/> と probe の定数）。</summary>
        internal static readonly (string Path, int Width, int Height, Func<int, int, Color32> Pixel)[] EditedTextures =
        {
            (F.TexU1Path, 8, 4, (x, y) => new Color32((byte)(x * 30), 200, (byte)(y * 60), 255)),
            (F.TexCommonPath, 16, 4, (x, y) => new Color32((byte)(250 - x * 15), (byte)(y * 60), 40, 255)),
        };
        internal const string EditedGroupDataTag = "group-data-v2";
        internal const int EditedGroupDataValue = 222;

        // ─── 操作 1: 同じ source から単位の revision と目的 build を作る ───

        [Test, Explicit, Timeout(3600000)]
        public void Build()
        {
            var run = ContentUnitRun.FromEnvironment(Prefix);
            var record = new ContentUnitOverlayBuildRecord { runId = run.RunId, process = run.Process, head = ContentUnitEntryCases.Head(), originRoot = run.Origin };
            var created = new List<UnityEngine.Object>();
            try
            {
                var (plan, snapshot, _) = Select(created, allowAbsent: false, record.problems);
                if (plan != null && snapshot != null)
                {
                    var layout = SceneResourceUnitLayout.Create(plan, snapshot, F.LayoutInput());
                    record.problems.AddRange(layout.Issues.Select(x => "layout: " + x));
                    if (layout.Layout != null)
                    {
                        var units = new BuildContentCoordinator().Build(new BuildContentRequest(plan, snapshot, ContentUnitRun.ContentSet, Artifacts("bs4-units"),
                            null, null, BuildContentMode.Full, layout.Layout));
                        record.problems.AddRange(units.Issues.Select(x => "units build: " + x.Code + "|" + x.Key + "|" + x.Detail));
                        if (units.IsSuccess)
                        {
                            var published = ContentUnitPublisher.Publish(units, run.Origin);
                            record.revision = published.Revision;
                            record.indexSha256 = published.IndexSha256;
                            record.indexRelativePath = Path.GetRelativePath(run.Origin, published.IndexPath).Replace('\\', '/');
                            var index = ContentRevisionIndex.Read(File.ReadAllBytes(published.IndexPath), published.IndexSha256);
                            if (!index.IsValid) record.problems.Add("the published index does not read back: " + index.Detail);
                            else
                            {
                                record.bootstrapUnits = index.WithAncestors(new[] { index.BootstrapUnit }).ToList();
                                record.units = index.Units.Select(x => x.Name + "|" + x.Identity + "|" + x.ManifestSha256 + "|" +
                                    string.Join(";", x.Roots.Select(r => r.kind + ":" + r.logicalKey))).ToList();
                            }
                        }
                    }
                    var whole = new BuildContentCoordinator().Build(new BuildContentRequest(plan, snapshot, ContentUnitRun.ContentSet, Artifacts("bs4-whole"),
                        null, null, BuildContentMode.Full));
                    record.problems.AddRange(whole.Issues.Select(x => "whole build: " + x.Code + "|" + x.Key + "|" + x.Detail));
                    if (whole.IsSuccess)
                    {
                        var path = ContentTransportPublisher.Publish(whole, Path.Combine(run.Root, "w"));
                        record.wholeRevision = whole.Identity;
                        record.wholePublished = path;
                        record.wholeManifestSha256 = ContentDeliveryFiles.Sha256(File.ReadAllBytes(Path.Combine(path, "transport.json")));
                    }
                    record.succeeded = record.indexSha256.Length != 0 && record.wholeManifestSha256.Length != 0 && record.problems.Count == 0;
                }
            }
            catch (Exception ex) { record.problems.Add("build case failed: " + ex); }
            finally
            {
                foreach (var value in created) if (value != null) UnityEngine.Object.DestroyImmediate(value);
                run.Write("build", record);
            }
            Assert.That(File.Exists(run.RecordPath("build")), Is.True, "the build record was not written");
        }

        // ─── E1〜E4 ───

        /// <summary>E1（patch: TexU1 と GroupData の値）。同じ上書きで (a) 対照・(b) 主・(c) 後退先の診断の 3 つの Play を同じ process で取る。</summary>
        [UnityTest, Explicit, Timeout(3600000)]
        public IEnumerator E1() => RunCase("E1", new[]
        {
            new PlaySpec("a", false, new[] { Tex("TexU1", F.TexU1Key), Probe("GroupData", F.GroupDataKey) }),
            new PlaySpec("b", false, new[] { Scene("SceneU2", F.U2), Tex("TexU1", F.TexU1Key), Probe("GroupData", F.GroupDataKey), Tex("TexU2", F.TexU2Key) }),
            new PlaySpec("c", true, new[] { Tex("TexU1", F.TexU1Key), Probe("GroupData", F.GroupDataKey) }),
        });

        /// <summary>E2（patch: TexCommon）。起動の組は全単位で、Play の途中の追加は無い。</summary>
        [UnityTest, Explicit, Timeout(3600000)]
        public IEnumerator E2() => RunCase("E2", new[]
        {
            new PlaySpec("main", false, new[] { Tex("TexCommon", F.TexCommonKey), Scene("SceneU1", F.U1), Scene("SceneU2", F.U2) }),
        });

        /// <summary>E3（patch: TexCommon と U2 の folder の source の遮断）。SceneU2 は作り直せない root で base の版のまま。</summary>
        [UnityTest, Explicit, Timeout(3600000)]
        public IEnumerator E3() => RunCase("E3", new[]
        {
            new PlaySpec("main", false, new[] { Scene("SceneU2", F.U2), Tex("TexCommon", F.TexCommonKey) }),
        });

        /// <summary>E4（patch なし）。計画は NotRequired で上書きの key を置かず、単位の Play で SceneU1 を要求すると Group・U1 が足される。</summary>
        [UnityTest, Explicit, Timeout(3600000)]
        public IEnumerator E4() => RunCase("E4", new[]
        {
            new PlaySpec("main", false, new[] { Scene("SceneU1", F.U1) }),
        });

        private static RequestSpec Tex(string label, string key) => new(label, key, "Texture");
        private static RequestSpec Probe(string label, string key) => new(label, key, "Probe");
        private static RequestSpec Scene(string label, string key) => new(label, key, "Scene");

        private sealed class RequestSpec
        {
            internal RequestSpec(string label, string key, string type) { Label = label; Key = key; Type = type; }
            internal string Label { get; }
            internal string Key { get; }
            internal string Type { get; }
        }

        private sealed class PlaySpec
        {
            internal PlaySpec(string name, bool addU2ToBaseUnits, RequestSpec[] requests) { Name = name; AddU2 = addU2ToBaseUnits; Requests = requests; }
            internal string Name { get; }
            internal bool AddU2 { get; }
            internal RequestSpec[] Requests { get; }
        }

        // case の準備（Edit mode）で決まる物。
        private sealed class Prepared
        {
            internal ContentUnitOverlayBuildRecord Build = null!;
            internal string CacheRoot = "";
            internal ContentOverlayPlan? UnitPlan;
            internal string OverlayIdentity = "";
            internal string OverlayPath = "";
            internal string OverlayDigest = "";
        }

        private static IEnumerator RunCase(string name, PlaySpec[] plays)
        {
            var run = ContentUnitRun.FromEnvironment(Prefix);
            var log = new CaseLog(Path.Combine(run.Records, name + ".jsonl"), name);
            log.Add("", "case-start", "", "runId=" + run.RunId, "process=" + run.Process, "head=" + ContentUnitEntryCases.Head());
            Prepared? prepared = null;
            yield return UniTask.ToCoroutine(async () =>
            {
                try { prepared = await PrepareAsync(run, name, log); }
                catch (Exception ex) { log.Add("", "problem", "prepare", "failure=" + ex); }
            });

            var problems = new List<string>();
            var quiet = ContentUnitCases.QuietGameBootstrap(problems);
            try
            {
                foreach (var play in plays)
                {
                    if (prepared == null) break;
                    ContentUnitLogCapture? capture = null;
                    yield return new EnterPlayMode(false);
                    capture = ContentUnitLogCapture.Start();
                    Debug.Log(Mark + "start " + play.Name);
                    log.Add(play.Name, "play-start", "");
                    yield return UniTask.ToCoroutine(async () =>
                    {
                        try { await PlayAsync(run, prepared, play, log); }
                        catch (Exception ex) { log.Add(play.Name, "problem", "play", "failure=" + ex); }
                    });
                    Debug.Log(Mark + "end " + play.Name);
                    yield return new ExitPlayMode();
                    capture.Stop();
                    log.Add(play.Name, "play-end", "", "errors=" + capture.Errors, "exceptions=" + capture.Exceptions,
                        "startMarks=" + capture.Marks(Mark + "start "), "endMarks=" + capture.Marks(Mark + "end "));
                }
            }
            finally
            {
                quiet.Restore();
                foreach (var problem in problems) log.Add("", "problem", "quiet", "failure=" + problem);
                log.Add("", "case-end", "", "completed=" + !EditorApplication.isPlaying);
            }
            Assert.That(File.Exists(log.Path), Is.True, "the case record was not written");
        }

        // 取得・記録の写し・目的 build の install・計画 2 つ・上書きの build（Edit mode）。
        private static async UniTask<Prepared?> PrepareAsync(ContentUnitRun run, string name, CaseLog log)
        {
            var build = run.Read<ContentUnitOverlayBuildRecord>("build");
            log.Add("", "build-record", "", "succeeded=" + build.succeeded, "revision=" + build.revision, "indexSha256=" + build.indexSha256,
                "wholeRevision=" + build.wholeRevision, "wholeManifestSha256=" + build.wholeManifestSha256, "head=" + build.head);
            if (!build.succeeded) return null;
            var cutoff = new List<ContentUnitCutoff>();
            ContentUnitCases.RecordCutoff(cutoff);
            log.Add("", "source", "", cutoff.Select(x => "cutoff=" + x.path + "|" + x.guid + "|" + x.assetPathFromGuid + "|" + x.existingAssetGuid).ToArray());

            var cacheRoot = Path.Combine(run.Root, "c-" + name);
            var store = new ContentCacheStore(cacheRoot);
            var acquired = await ContentUnitAcquisition.AcquireAsync(new ContentUnitAcquisitionRequest(ContentUnitRun.ContentSet, Target,
                    Application.unityVersion, ContentUnitRun.RootSchemaVersion, build.revision, build.indexSha256, new[] { F.Boot }, Budget),
                new LocalContentArtifactSource(run.Origin),
                new[] { new ContentAcquisitionOrigin(ContentOrigins.Directory("o", run.Origin), ContentOriginTrust.AcceptDeclared) },
                store, CancellationToken.None);
            log.Add("", "acquire", "", "state=" + acquired.State, "reason=" + acquired.Reason,
                "installed=" + string.Join(",", ContentUnitRun.InstalledIdentities(cacheRoot).Select(ContentUnitRun.UnitOf)));
            if (acquired.State != ContentUnitAcquisitionState.Acquired) return null;
            var index = ContentRevisionIndex.Read(File.ReadAllBytes(Path.Combine(run.Origin, build.indexRelativePath)), build.indexSha256);
            using (var source = new LocalContentArtifactSource(run.Origin))
            {
                var records = await ContentUnitAcquisition.StoreUnitRecordsAsync(new IContentArtifactSource[] { source }, store, index, Budget,
                    build.bootstrapUnits, CancellationToken.None);
                log.Add("", "unit-records", "", new[] { "state=" + records.State, "reason=" + records.Reason }
                    .Concat(records.Units.Select(x => "unit=" + x.Unit + "|" + (x.Stored ? "stored" : "failed:" + x.Reason))).ToArray());
            }

            ContentInstallResult whole;
            using (var source = new LocalContentArtifactSource(build.wholePublished))
                whole = await new ContentInstaller(new ContentCacheStore(Path.Combine(run.Root, "w-" + name))).InstallAsync(
                    new ContentInstallRequest(build.wholeManifestSha256, ContentUnitRun.ContentSet, build.wholeRevision, Target, Application.unityVersion,
                        ContentUnitRun.RootSchemaVersion, long.MaxValue), source, CancellationToken.None);
            log.Add("", "whole-install", "", "revisionRoot=" + whole.RevisionRoot);

            var created = new List<UnityEngine.Object>();
            var prepared = new Prepared { Build = build, CacheRoot = cacheRoot };
            try
            {
                var selectionProblems = new List<string>();
                var (plan, snapshot, _) = Select(created, allowAbsent: true, selectionProblems);
                foreach (var problem in selectionProblems) log.Add("", "problem", "selection", "failure=" + problem);
                if (plan == null || snapshot == null) return null;
                var none = Array.Empty<string>();
                ContentOverlayPlan? unitPlan = null;
                try
                {
                    unitPlan = ContentOverlayPlanner.Plan(new ContentUnitOverlayBase(cacheRoot, ContentUnitRun.ContentSet, Target, build.revision, build.indexSha256),
                        plan, snapshot, none, OverlaySet, Artifacts("bs4-overlay"), null, null);
                    LogPlan(log, "units", unitPlan);
                }
                catch (Exception ex) { log.Add("", "plan", "units", "failure=" + ex.GetType().FullName + ": " + ex.Message); }
                try { LogPlan(log, "whole", ContentOverlayPlanner.Plan(whole, plan, snapshot, none, OverlaySet, Artifacts("bs4-overlay"), null, null)); }
                catch (Exception ex) { log.Add("", "plan", "whole", "failure=" + ex.GetType().FullName + ": " + ex.Message); }
                if (unitPlan == null) return null;
                prepared.UnitPlan = unitPlan;

                if (unitPlan.State == ContentOverlayPlanState.BuildRequired)
                {
                    var result = new BuildContentCoordinator().Build(new BuildContentRequest(unitPlan.Acknowledge(unitPlan.Unbuildable.Select(x => x.Root))));
                    log.Add("", "overlay-build", "", "succeeded=" + result.IsSuccess, "identity=" + result.Identity, "contentPath=" + (result.ContentPath ?? ""),
                        "summary=" + result.Summary);
                    if (!result.IsSuccess || result.ContentPath == null) return null;
                    prepared.OverlayIdentity = result.Identity;
                    prepared.OverlayPath = result.ContentPath;
                    prepared.OverlayDigest = ContentOverlayPlayConfig.ComputeOverlayDigest(result.ContentPath);
                }
                return prepared;
            }
            finally
            {
                foreach (var value in created) if (value != null) UnityEngine.Object.DestroyImmediate(value);
            }
        }

        private static void LogPlan(CaseLog log, string label, ContentOverlayPlan plan)
        {
            var values = new List<string> { "state=" + plan.State, "requiredBaseUnits=" + (plan.RequiredBaseUnits == null ? "(null)" : string.Join(",", plan.RequiredBaseUnits)),
                "unitOverlayBaseUnitsValue=" + (plan.UnitOverlayBaseUnitsValue ?? "(null)") };
            values.AddRange(plan.OverlayRoots.Select(x => "overlayRoot=" + x.Root.LogicalKey + (x.NotInBase ? "|NotInBase" : "")));
            values.AddRange(plan.Unbuildable.Select(x => "unbuildable=" + x.Root.LogicalKey + "|" + x.Reason));
            values.AddRange(plan.Edits.Select(x => "edit=" + x.Path + "|" + x.Kind));
            log.Add("", "plan", label, values.ToArray());
        }

        // 1 つの Play: key → 製品の判定と起動 → route → 要求 → close。
        private static async UniTask PlayAsync(ContentUnitRun run, Prepared prepared, PlaySpec play, CaseLog log)
        {
            var build = prepared.Build;
            var keys = new Dictionary<string, string>
            {
                ["content:runtimeMode"] = "directory", ["content:buildIdentity"] = build.revision, ["content:representation"] = ContentUnitRun.Representation,
                ["content:unitCacheRoot"] = prepared.CacheRoot, ["content:unitContentSet"] = ContentUnitRun.ContentSet,
                ["content:unitRevisionIndexSha256"] = build.indexSha256, ["content:unitDiskBudgetBytes"] = Budget.ToString(),
                ["content:unitOriginDirectory"] = run.Origin,
            };
            var value = prepared.UnitPlan?.UnitOverlayBaseUnitsValue;
            if (prepared.OverlayIdentity.Length != 0 && value != null)
            {
                keys[ContentOverlayPlayConfig.OverlayPathKey] = prepared.OverlayPath;
                keys[ContentOverlayPlayConfig.OverlayIdentityKey] = prepared.OverlayIdentity;
                keys[ContentOverlayPlayConfig.UnitOverlayBaseUnitsKey] = play.AddU2 ? value + "," + F.U2 : value;
            }
            log.Add(play.Name, "keys", "", keys.Select(x => x.Key + "=" + x.Value).Append("overlayDigest=" + prepared.OverlayDigest).ToArray());
            var decision = ContentUnitStartup.DecideFromValues(keys, Application.isEditor && Application.isPlaying, false);
            log.Add(play.Name, "decision", "", "kind=" + decision.Kind, "reason=" + decision.Reason);
            if (decision.Kind != ContentUnitStartupKind.Units) return;

            var natives = new List<OverlayRecordingNative>();
            var assets = new AssetManagement();
            ContentUnitSupply? supply = null;
            ContentDirectorySession? owned = null;
            var handles = new List<IAssetHandle>();
            var probes = new List<UnitProbe>();
            var startupBatches = 0;
            try
            {
                var session = await ContentUnitStartup.Install(decision.Settings!, Target, assets,
                    name => { var native = new OverlayRecordingNative(name, play.Name, log); natives.Add(native); return native; },
                    (s, origins, store, digest, budget) => supply = new ContentUnitSupply(s,
                        origins.Select(x => new ContentAcquisitionOrigin(new OverlayRecordingOrigin(x.Origin, play.Name, log), x.Trust)).ToArray(), store, digest, budget),
                    s => { owned = s; log.Add(play.Name, "onInstalled", ""); }, CancellationToken.None);
                owned = session;
                startupBatches = supply?.Records.Count ?? 0;
                var overlayLayer = session.OverlayLayer;
                log.Add(play.Name, "installed", "", "registeredLine=" + ContentUnitStartup.FormatRegistered(session),
                    "ledger=" + string.Join(",", session.LedgerSnapshot()), "overlayRegistered=" + (overlayLayer != null),
                    "overlayIdentity=" + (overlayLayer?.Identity ?? ""), "overlayRootKeys=" + (overlayLayer?.Root == null ? ""
                        : string.Join(",", overlayLayer.Root.Entries.Select(x => x.LogicalKey + "|" + x.Kind + "|" + x.Representation))));
                LogBatches(log, play.Name, "after-startup", supply, 0);
                if (!RegisteredDirectoryRoute.TryCreate(session, assets, out var route, out var reason))
                {
                    log.Add(play.Name, "problem", "route", "failure=" + reason);
                    return;
                }
                log.Add(play.Name, "wired", "", "line=" + AbstractApplicationInitializer.FormatWired(route!));
                UnitProbe.Lookup = async key =>
                {
                    var handle = await assets.LoadContentAssetAsync<ProbeState>(key, ContentUnitRun.Representation, AssetOwner.Manual);
                    handles.Add(handle);
                    return handle.Value;
                };
                foreach (var request in play.Requests) await RequestAsync(route!, request, play.Name, log, handles, probes);
                // load した Scene の probe は Start（async void）で key を引く。後の要求の load の間に走り出すので、後始末の前に引き終わりを待つ。
                // 待たずに release と close へ進むと、引いた handle が release の後に足され、close が live token で失敗する（判定 C の JC-1、E2）。
                var frames = 0;
                for (; frames < 600 && probes.Exists(x => x != null && !x.Resolved); frames++) await UniTask.Yield();
                log.Add(play.Name, "probes", "", new[] { "frames=" + frames }.Concat(probes.Select(x => x == null ? "(destroyed)"
                    : "probe=" + x.Tag + "|resolved=" + x.Resolved + "|failure=" + (x.Failure ?? ""))).ToArray());
                LogBatches(log, play.Name, "after-requests", supply, startupBatches);
            }
            catch (Exception ex) { log.Add(play.Name, "problem", "startup", "failure=" + ex.GetType().FullName + ": " + ex.Message); }
            finally
            {
                UnitProbe.Lookup = null;
                foreach (var handle in handles)
                {
                    try { assets.Release(handle); }
                    catch (Exception ex) { log.Add(play.Name, "problem", "release", "failure=" + ex.Message); }
                }
                try { await assets.CloseContentDirectoryAsync(); }
                catch (Exception ex) { log.Add(play.Name, "problem", "close", "failure=" + ex.GetType().FullName + ": " + ex.Message); }
                if (owned != null && !owned.IsClosed)
                {
                    try { await owned.CloseAsync(); }
                    catch (Exception ex) { log.Add(play.Name, "problem", "close-owned", "failure=" + ex.Message); }
                }
                log.Add(play.Name, "closed", "", "sessionClosed=" + (owned?.IsClosed.ToString() ?? "no-session"),
                    "liveNatives=" + natives.Count(x => x.Live), "pendingRollback=" + ContentDirectoryLayers.HasPendingRollback);
            }
        }

        private static void LogBatches(CaseLog log, string play, string label, ContentUnitSupply? supply, int from)
        {
            IReadOnlyList<ContentUnitSupplyBatchRecord> records = supply == null ? Array.Empty<ContentUnitSupplyBatchRecord>() : supply.Records;
            log.Add(play, "batches", label, new[] { "countFromHere=" + Math.Max(0, records.Count - from), "total=" + records.Count }
                .Concat(records.Skip(from).Select(x => "batch=" + x.Number + "|" + string.Join(",", x.Units) + "|" + x.State + "|" + (x.Failure ?? ""))).ToArray());
        }

        private static async UniTask RequestAsync(RegisteredDirectoryRoute route, RequestSpec spec, string play, CaseLog log, List<IAssetHandle> handles,
            List<UnitProbe> probes)
        {
            var nativeLoadsBefore = log.NativeLoads;
            log.Add(play, "request-start", spec.Label, "key=" + spec.Key, "type=" + spec.Type);
            var values = new List<string>();
            try
            {
                ContentLoadRecord record;
                if (spec.Type == "Scene")
                {
                    var outcome = await route.Loader.LoadSceneAsync(new ContentRequest(spec.Key, ContentKind.Scene, ContentUnitRun.Representation));
                    record = outcome.Record;
                    var roots = outcome.Handle.GetRootGameObjects();
                    values.Add("roots=" + string.Join(",", roots.Select(x => x.name)));
                    foreach (var renderer in roots.SelectMany(x => x.GetComponentsInChildren<MeshRenderer>()))
                    {
                        var material = renderer.sharedMaterial;
                        var texture = material != null ? material.mainTexture as Texture2D : null;
                        values.Add("rendererTexture=" + (texture == null ? "(none)" : TextureValue(texture)));
                    }
                    foreach (var probe in roots.SelectMany(x => x.GetComponentsInChildren<UnitProbe>()))
                    {
                        values.Add("probe=" + probe.Tag + "|" + probe.Value);
                        probes.Add(probe);
                    }
                }
                else if (spec.Type == "Texture")
                {
                    var outcome = await route.Loader.LoadAssetAsync<Texture2D>(new ContentRequest(spec.Key, ContentKind.Object, ContentUnitRun.Representation), AssetOwner.Manual);
                    handles.Add(outcome.Handle);
                    record = outcome.Record;
                    values.Add("texture=" + (outcome.Handle.Value == null ? "(null)" : TextureValue(outcome.Handle.Value)));
                }
                else
                {
                    var outcome = await route.Loader.LoadAssetAsync<UnityEngine.Object>(new ContentRequest(spec.Key, ContentKind.Object, ContentUnitRun.Representation),
                        AssetOwner.Manual);
                    handles.Add(outcome.Handle);
                    record = outcome.Record;
                    var loaded = outcome.Handle.Value;
                    // 破棄されうる UnityEngine.Object は == で判定する（偽 null）。
                    values.Add("type=" + (loaded == null ? "(null)" : loaded.GetType().FullName));
                    if (loaded is ProbeState state && state != null) values.Add("probeState=" + state.Tag + "|" + state.Value + "|" + Entity(state));
                }
                values.Add("providerId=" + record.Candidate.ProviderId);
                values.Add("sourceKind=" + record.Candidate.SourceKind);
                values.Add("candidateIdentity=" + record.Candidate.Identity.ContentSet + "|" + record.Candidate.Identity.Revision + "|" + record.Candidate.Identity.Digest);
                values.Add("wentToNative=" + (log.NativeLoads > nativeLoadsBefore));
                log.Add(play, "request-end", spec.Label, values.ToArray());
            }
            catch (Exception ex)
            {
                values.Add("wentToNative=" + (log.NativeLoads > nativeLoadsBefore));
                values.Add("failure=" + ex.GetType().FullName + ": " + ex.Message);
                log.Add(play, "request-end", spec.Label, values.ToArray());
            }
        }

        private static string TextureValue(Texture2D texture) =>
            texture.width + "x" + texture.height + "|" + F.PixelSha256(texture.GetPixels32()) + "|" + Entity(texture);

        private static string Entity(UnityEngine.Object value) => EntityId.ToULong(value.GetEntityId()).ToString();

        // S4-4b-1 の Build と同じ製品の選択（Full の表現）。materialize は E の case だけ欠けを許す（E3 は U2 の source を遮断する）。
        private static (BuildPlan? Plan, BuildMaterializationSnapshot? Snapshot, object? Selection) Select(List<UnityEngine.Object> created,
            bool allowAbsent, List<string> problems)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 ||
                EditorUserBuildSettings.standaloneBuildSubtarget != StandaloneBuildSubtarget.Player)
            {
                problems.Add("the active build target is not StandaloneWindows64 Player: " + EditorUserBuildSettings.activeBuildTarget);
                return (null, null, null);
            }
            var map = F.CreateMap(created, texCommonIsBootRoot: true);
            var materializer = new SceneResourceContentMaterializer();
            var materialized = allowAbsent ? materializer.MaterializeAllowingAbsentSources(map) : materializer.Materialize(map);
            problems.AddRange(materialized.Issues.Select(x => "materialize: " + x.Code + "|" + x.Subject + "|" + x.SubjectKey + "|" + x.Path));
            var snapshot = materialized.Snapshot;
            if (snapshot == null) return (null, null, null);
            var selection = new BuildTagSelector().Select(new BuildRequest(new[] { new BuildTag(BuildRepresentationSelection.Dimension, ContentUnitRun.Representation) }),
                snapshot.Candidates, snapshot.TagProviders, new BuildSelectionPolicy(new BuildTagSchema(new[]
                {
                    new KeyValuePair<string, IEnumerable<string>>(BuildRepresentationSelection.Dimension, new[] { ContentUnitRun.Representation })
                }), snapshot.Requirements));
            problems.AddRange(selection.Issues.Select(x => "selection: " + x.Code + "|" + x.Subject + "|" + x.SubjectKey));
            return (selection.Plan, snapshot, selection);
        }

        /// <summary>
        /// case の JSON Lines。行は通し番号つきで、Add のたびに file へ追記する（開いて書いて閉じるので、その時点で disk に残る）。
        /// native の load の数を数え、要求が native へ行ったか（cache・台帳から返ったか）を要求の前後の差で読む。
        /// </summary>
        internal sealed class CaseLog
        {
            private readonly object _sync = new();
            private readonly string _case;
            private int _seq;
            private int _nativeLoads;

            internal CaseLog(string path, string caseName)
            {
                Path = path;
                _case = caseName;
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
                if (File.Exists(path)) File.Delete(path);
            }

            internal string Path { get; }
            internal int NativeLoads { get { lock (_sync) return _nativeLoads; } }

            internal int Add(string play, string kind, string label, params string[] values)
            {
                lock (_sync)
                {
                    if (kind == "native" && label.StartsWith("load", StringComparison.Ordinal)) _nativeLoads++;
                    var line = new ContentUnitOverlayLine
                    {
                        seq = ++_seq, utc = DateTime.UtcNow.ToString("o"), caseName = _case, play = play, kind = kind, label = label, values = values.ToList(),
                    };
                    File.AppendAllText(Path, JsonUtility.ToJson(line) + "\n");
                    return line.seq;
                }
            }
        }
    }

    /// <summary>native の登録・解除と load（受けた native の名前と entry の key・kind・表現）を case の record に書く包み。</summary>
    internal sealed class OverlayRecordingNative : IContentNativeDirectory
    {
        private readonly IContentNativeDirectory _inner = new UnityContentDirectoryBackend();
        private readonly string _name;
        private readonly string _play;
        private readonly ContentUnitOverlayCases.CaseLog _log;

        internal OverlayRecordingNative(string name, string play, ContentUnitOverlayCases.CaseLog log) { _name = name; _play = play; _log = log; }

        /// <summary>登録に成功して、まだ解除していない。</summary>
        internal bool Live { get; private set; }

        public bool Register(string path)
        {
            _log.Add(_play, "native", "register", "native=" + _name);
            var registered = _inner.Register(path);
            Live = registered;
            if (!registered) _log.Add(_play, "native", "register-invalid", "native=" + _name);
            return registered;
        }

        public BuildContentRoot[] GetRoots() => _inner.GetRoots();

        public void Unregister()
        {
            _inner.Unregister();
            Live = false;
            _log.Add(_play, "native", "unregister", "native=" + _name);
        }

        public UniTask<IBackendAsset> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object
        {
            _log.Add(_play, "native", "load-object", "native=" + _name, "key=" + entry.LogicalKey, "kind=" + entry.Kind, "representation=" + entry.Representation);
            return _inner.LoadObjectAsync<T>(entry);
        }

        public UniTask<IBackendScene> LoadSceneAsync(BuildContentEntry entry, SceneLoadOptions options)
        {
            _log.Add(_play, "native", "load-scene", "native=" + _name, "key=" + entry.LogicalKey, "kind=" + entry.Kind, "representation=" + entry.Representation);
            return _inner.LoadSceneAsync(entry, options);
        }

        public UniTask<IBackendInstance> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace) => _inner.InstantiateAsync(entry, parent, worldSpace);
        public void Release(IBackendAsset asset) => _inner.Release(asset);
        public UniTask UnloadSceneAsync(IBackendScene scene) => _inner.UnloadSceneAsync(scene);
    }

    /// <summary>供給の取得元の照会と open を case の record に書く包み。</summary>
    internal sealed class OverlayRecordingOrigin : IContentOrigin
    {
        private readonly IContentOrigin _inner;
        private readonly string _play;
        private readonly ContentUnitOverlayCases.CaseLog _log;

        internal OverlayRecordingOrigin(IContentOrigin inner, string play, ContentUnitOverlayCases.CaseLog log) { _inner = inner; _play = play; _log = log; }

        public string Id => _inner.Id;

        public Task<ContentOriginAnswer> FindAsync(ContentOriginQuery query, CancellationToken cancellationToken)
        {
            _log.Add(_play, "origin", "query", "revision=" + (query.Revision ?? "(head)"));
            return _inner.FindAsync(query, cancellationToken);
        }

        public IContentArtifactSource OpenArtifacts(ContentOriginEntry entry) => new Source(this, entry.Revision, _inner.OpenArtifacts(entry));

        private sealed class Source : IContentArtifactSource
        {
            private readonly OverlayRecordingOrigin _owner;
            private readonly string _prefix;
            private readonly IContentArtifactSource _inner;
            internal Source(OverlayRecordingOrigin owner, string prefix, IContentArtifactSource inner) { _owner = owner; _prefix = prefix; _inner = inner; }

            public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                _owner._log.Add(_owner._play, "origin", "open", "path=" + _prefix + "/" + relativePath);
                return _inner.OpenReadAsync(relativePath, cancellationToken);
            }

            public void Dispose() => _inner.Dispose();
        }
    }

    /// <summary>case の record の 1 行（JSON Lines）。値は <c>name=value</c> の列。</summary>
    [Serializable]
    internal sealed class ContentUnitOverlayLine
    {
        public int seq;
        public string utc = "";
        public string caseName = "";
        public string play = "";
        public string kind = "";
        public string label = "";
        public List<string> values = new();
    }

    [Serializable]
    internal sealed class ContentUnitOverlayBuildRecord
    {
        public string runId = "";
        public string process = "";
        public string head = "";
        public string originRoot = "";
        public string revision = "";
        public string indexSha256 = "";
        public string indexRelativePath = "";
        /// <summary>bootstrap の組（bootstrap の単位と祖先。登録の順）。</summary>
        public List<string> bootstrapUnits = new();
        /// <summary>単位ごとの <c>name|identity|manifestSha256|kind:key;...</c>。</summary>
        public List<string> units = new();
        public string wholeRevision = "";
        public string wholePublished = "";
        public string wholeManifestSha256 = "";
        public bool succeeded;
        public List<string> problems = new();
    }
}
