#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.ContentResolution;
using OneStarMaker.Tests.ContentUnitProbes;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;
using F = OneStarMaker.Tests.Editor.ContentUnits.ContentUnitFixture;

namespace OneStarMaker.Tests.Editor.ContentUnits
{
    /// <summary>
    /// 単位に分けた revision を起動の key から始める Play の検証の case（S4-4b-3 の AC-P1）。driver（tools/s44b3-content-unit-entry.ps1）が
    /// 1 case ずつ別の Unity process で呼ぶ。通常の回帰に混ぜないので [Explicit]。各 case は観測を record に書くだけで合否を決めない。
    /// </summary>
    /// <remarks>
    /// Start は D-10 の形の key を test が Build の record の値で作り、製品の <see cref="ContentUnitStartup.Decide"/> と
    /// <see cref="ContentUnitStartup.Install"/> を通す（この assembly は Foundation を参照しないので、<c>AppConfig</c> は
    /// <see cref="ContentUnitStartup.DecideFromValues"/> が key と値から作る。入口が返す key がこの形であることは SampleGame の offline の接続の test が示す）。
    /// native は実の口を記録の包みで包み、供給は製品の constructor に、製品が key から作った取得元の列を記録の包みで包んで渡す。
    /// </remarks>
    public sealed class ContentUnitEntryCases
    {
        private const string Prefix = "S44B3";
        private const string Mark = "[osm-mark] ";
        private const long Budget = 1L << 32;

        private static string Target => BuildContentCoordinator.TargetName;

        /// <summary>操作 1: S4-4b-1 と同じ製品の経路で単位に分けて build・publish し、版 2 の head を書き、索引と head の生の bytes を複製する。</summary>
        [Test, Explicit, Timeout(3600000)]
        public void Build()
        {
            var run = ContentUnitRun.FromEnvironment(Prefix);
            var record = new ContentUnitEntryBuildRecord { runId = run.RunId, process = run.Process, head = Head(), fixturePath = F.Root, originRoot = run.Origin,
                cacheRoot = run.CacheA };
            record.build = new ContentUnitBuildRecord { runId = run.RunId, process = run.Process, contentSet = ContentUnitRun.ContentSet,
                target = Target, unityVersion = Application.unityVersion, texCommonGuid = F.Guids[F.TexCommonPath] };
            var created = new List<UnityEngine.Object>();
            try
            {
                ContentUnitCases.BuildCore(run, record.build, created);
                if (record.build.succeeded)
                {
                    var indexPath = Path.Combine(run.Origin, record.build.indexRelativePath.Replace('/', Path.DirectorySeparatorChar));
                    var published = new ContentUnitPublishResult(record.build.revision, indexPath, record.build.indexSha256,
                        record.build.units.Select(x => new ContentUnitPublishedUnit(x.name, x.identity, Path.Combine(run.Origin, x.identity), x.manifestSha256)).ToArray());
                    var written = ContentOriginHeadWriter.WriteUnits(published);
                    record.headPath = written.HeadPath;
                    record.headDiagnostics = written.Diagnostics.ToList();
                    Directory.CreateDirectory(run.Records);
                    File.Copy(indexPath, Path.Combine(run.Records, "revision.json"), true);
                    File.Copy(written.HeadPath, Path.Combine(run.Records, "head.json"), true);
                    record.indexCopy = "revision.json";
                    record.headCopy = "head.json";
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

        /// <summary>
        /// 操作 3: Build の record から公開の取得で bootstrap の組を cache root A に取り、遮断を確かめ、Play の中で key から製品の起動の口を通し、
        /// SceneU2・TexU1 の順に要求して 3 つの時点の観測を書く。
        /// </summary>
        [UnityTest, Explicit, Timeout(1800000)]
        public IEnumerator Start()
        {
            var run = ContentUnitRun.FromEnvironment(Prefix);
            var record = new ContentUnitEntryStartRecord { runId = run.RunId, process = run.Process, head = Head(), fixturePath = F.Root, cacheRoot = run.CacheA,
                originRoot = run.Origin };
            var seq = new DemandSequence(record.events);
            ContentUnitBuildRecord? build = null;
            try
            {
                build = run.Read<ContentUnitEntryBuildRecord>("build").build;
                record.revision = build.revision;
                record.indexSha256 = build.indexSha256;
                ContentUnitCases.RecordCutoff(record.cutoff);
            }
            catch (Exception ex) { record.problems.Add("before the acquisition: " + ex); }
            if (build != null)
                yield return UniTask.ToCoroutine(async () =>
                {
                    try
                    {
                        var acquired = await ContentUnitAcquisition.AcquireAsync(new ContentUnitAcquisitionRequest(ContentUnitRun.ContentSet, Target,
                                Application.unityVersion, ContentUnitRun.RootSchemaVersion, build.revision, build.indexSha256, new[] { F.Boot }, Budget),
                            new LocalContentArtifactSource(run.Origin),
                            new[] { new ContentAcquisitionOrigin(ContentOrigins.Directory("o", run.Origin), ContentOriginTrust.AcceptDeclared) },
                            new ContentCacheStore(run.CacheA), CancellationToken.None);
                        record.acquireState = acquired.State.ToString();
                        record.acquireReason = acquired.Reason;
                        record.installedBeforePlay = ContentUnitRun.InstalledIdentities(run.CacheA).Select(ContentUnitRun.UnitOf).ToList();
                    }
                    catch (Exception ex) { record.problems.Add("acquire: " + ex); }
                });
            run.Write("start", record);

            var quiet = ContentUnitCases.QuietGameBootstrap(record.problems);
            ContentUnitLogCapture? log = null;
            try
            {
                yield return new EnterPlayMode(false);
                log = ContentUnitLogCapture.Start();
                Debug.Log(Mark + "start start");
                if (build != null && record.acquireState == nameof(ContentUnitAcquisitionState.Acquired))
                    yield return UniTask.ToCoroutine(async () =>
                    {
                        try { await PlayAsync(run, build, record, seq); }
                        catch (Exception ex) { record.problems.Add("play: " + ex); }
                    });
                Debug.Log(Mark + "end start");
                yield return new ExitPlayMode();
            }
            finally
            {
                if (log != null)
                {
                    log.Stop();
                    record.window = new ContentUnitDemandWindow { index = 1, errors = log.Errors, exceptions = log.Exceptions,
                        startMarkers = log.Marks(Mark + "start "), endMarkers = log.Marks(Mark + "end "), messages = log.Messages.ToList() };
                }
                quiet.Restore();
                record.completed = !EditorApplication.isPlaying;
                run.Write("start", record);
            }
            Assert.That(File.Exists(run.RecordPath("start")), Is.True, "the start record was not written");
        }

        private static async UniTask PlayAsync(ContentUnitRun run, ContentUnitBuildRecord build, ContentUnitEntryStartRecord record, DemandSequence seq)
        {
            // D-10 の形の key（値は Build の record と cache root A と固定の予算）。
            var keys = new Dictionary<string, string>
            {
                ["content:runtimeMode"] = "directory", ["content:buildIdentity"] = build.revision, ["content:representation"] = ContentUnitRun.Representation,
                ["content:unitCacheRoot"] = run.CacheA, ["content:unitContentSet"] = ContentUnitRun.ContentSet,
                ["content:unitRevisionIndexSha256"] = build.indexSha256, ["content:unitDiskBudgetBytes"] = Budget.ToString(),
                ["content:unitOriginDirectory"] = run.Origin,
            };
            record.keys = keys.Select(x => x.Key + "=" + x.Value).ToList();
            var decision = ContentUnitStartup.DecideFromValues(keys, Application.isEditor && Application.isPlaying, false);
            record.decision = decision.Kind.ToString();
            record.decisionReason = decision.Reason;
            if (decision.Kind != ContentUnitStartupKind.Units) return;

            var assets = new AssetManagement();
            ContentUnitSupply? supply = null;
            var handles = new List<IAssetHandle>();
            var session = await ContentUnitStartup.Install(decision.Settings!, Target, assets, unit => new RecordingNative(unit, seq),
                (s, origins, store, digest, budget) => supply = new ContentUnitSupply(s,
                    origins.Select(x => new ContentAcquisitionOrigin(new DemandOrigin(x.Origin, seq), x.Trust)).ToArray(), store, digest, budget));
            try
            {
                record.registeredLine = ContentUnitStartup.FormatRegistered(session);
                record.supplyOrigins = string.Join(",", ContentUnitStartup.Origins(decision.Settings!).Select(x => x.Origin.Id));
                if (!RegisteredDirectoryRoute.TryCreate(session, assets, out var route, out var reason))
                {
                    record.problems.Add("the units route was not created: " + reason);
                    return;
                }
                record.wiredLine = AbstractApplicationInitializer.FormatWired(route!);
                UnitProbe.Lookup = async key =>
                {
                    var handle = await assets.LoadContentAssetAsync<ProbeState>(key, ContentUnitRun.Representation, AssetOwner.Manual);
                    handles.Add(handle);
                    return handle.Value;
                };
                record.points.Add(Point("t0", record, run, supply, null));

                var scene = new ContentUnitEntryRequest { label = "SceneU2", key = F.U2, kind = "Scene", seqStart = seq.Add("request-start", "SceneU2") };
                try
                {
                    var outcome = await route!.Loader.LoadSceneAsync(new ContentRequest(F.U2, ContentKind.Scene, ContentUnitRun.Representation));
                    Fill(scene, outcome.Record);
                    scene.succeeded = outcome.Handle.GetRootGameObjects().Length > 0;
                }
                catch (Exception ex) { scene.failure = ex.GetType().FullName + ": " + ex.Message; }
                finally { scene.seqEnd = seq.Add("request-end", "SceneU2"); }
                record.points.Add(Point("t1", record, run, supply, scene));

                var texture = new ContentUnitEntryRequest { label = "TexU1", key = F.TexU1Key, kind = "Object", seqStart = seq.Add("request-start", "TexU1") };
                try
                {
                    var outcome = await route!.Loader.LoadAssetAsync<Texture2D>(new ContentRequest(F.TexU1Key, ContentKind.Object, ContentUnitRun.Representation),
                        AssetOwner.Manual);
                    handles.Add(outcome.Handle);
                    Fill(texture, outcome.Record);
                    texture.succeeded = outcome.Handle.Value != null;
                }
                catch (Exception ex) { texture.failure = ex.GetType().FullName + ": " + ex.Message; }
                finally { texture.seqEnd = seq.Add("request-end", "TexU1"); }
                record.points.Add(Point("t2", record, run, supply, texture));
            }
            finally
            {
                UnitProbe.Lookup = null;
                foreach (var handle in handles)
                {
                    try { assets.Release(handle); }
                    catch (Exception ex) { record.problems.Add("release: " + ex.Message); }
                }
                await assets.CloseContentDirectoryAsync();
                record.closed = session.IsClosed;
            }
        }

        // 時点ごとの観測: 登録の列（通し番号つき）・供給の組の記録の全件・取得元の open の列・cache の読み口の installed の単位。
        private static ContentUnitEntryPoint Point(string name, ContentUnitEntryStartRecord record, ContentUnitRun run, ContentUnitSupply? supply,
            ContentUnitEntryRequest? request)
        {
            List<string> events;
            lock (record.events) events = record.events.ToList();
            return new ContentUnitEntryPoint
            {
                point = name,
                eventCount = events.Count,
                registers = events.Where(x => x.Contains("|native|") && x.EndsWith(" register", StringComparison.Ordinal)).ToList(),
                originOpens = events.Where(x => x.Contains("|open|")).ToList(),
                batches = supply == null ? new List<ContentUnitDemandBatch>() : supply.Records.Select(x => new ContentUnitDemandBatch { number = x.Number,
                    units = x.Units.ToList(), state = x.State.ToString(), sectionEntries = x.SectionEntries, registerCalls = x.RegisterCalls,
                    failure = x.Failure ?? "" }).ToList(),
                installed = ContentUnitRun.InstalledIdentities(run.CacheA).Select(ContentUnitRun.UnitOf).ToList(),
                request = request,
            };
        }

        private static void Fill(ContentUnitEntryRequest entry, ContentLoadRecord record)
        {
            entry.providerId = record.Candidate.ProviderId;
            entry.candidateRevision = record.Candidate.Identity.Revision;
            entry.candidateDigest = record.Candidate.Identity.Digest;
        }

        // driver の checkout の commit（record の間の照合に使う）。
        internal static string Head()
        {
            try
            {
                var info = new ProcessStartInfo("git", "rev-parse HEAD")
                {
                    WorkingDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "..")), RedirectStandardOutput = true, UseShellExecute = false,
                    CreateNoWindow = true,
                };
                using var process = Process.Start(info)!;
                var output = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit();
                return output;
            }
            catch (Exception ex) { return "unavailable: " + ex.Message; }
        }
    }

    [Serializable]
    internal sealed class ContentUnitEntryBuildRecord
    {
        public string runId = "";
        public string process = "";
        public string head = "";
        public string fixturePath = "";
        public string originRoot = "";
        public string cacheRoot = "";
        public ContentUnitBuildRecord build = new();
        public string headPath = "";
        public List<string> headDiagnostics = new();
        /// <summary>record の隣に複製した、publish した索引と head の生の bytes の file の名前。</summary>
        public string indexCopy = "";
        public string headCopy = "";
        public List<string> problems = new();
    }

    [Serializable]
    internal sealed class ContentUnitEntryStartRecord
    {
        public string runId = "";
        public string process = "";
        public string head = "";
        public string fixturePath = "";
        public string revision = "";
        public string indexSha256 = "";
        public string cacheRoot = "";
        public string originRoot = "";
        public List<ContentUnitCutoff> cutoff = new();
        public string acquireState = "";
        public string acquireReason = "";
        public List<string> installedBeforePlay = new();
        public List<string> keys = new();
        public string decision = "";
        public string decisionReason = "";
        public string registeredLine = "";
        public string wiredLine = "";
        public string supplyOrigins = "";
        public List<ContentUnitEntryPoint> points = new();
        /// <summary>取得元の包み・native の包み・要求の通し番号つきの列（<c>seq|kind|detail</c>）。</summary>
        public List<string> events = new();
        public ContentUnitDemandWindow? window;
        public bool closed;
        public bool completed;
        public List<string> problems = new();
    }

    [Serializable]
    internal sealed class ContentUnitEntryPoint
    {
        public string point = "";
        public int eventCount;
        public List<string> registers = new();
        public List<string> originOpens = new();
        public List<ContentUnitDemandBatch> batches = new();
        public List<string> installed = new();
        public ContentUnitEntryRequest? request;
    }

    [Serializable]
    internal sealed class ContentUnitEntryRequest
    {
        public string label = "";
        public string key = "";
        public string kind = "";
        public int seqStart;
        public int seqEnd;
        public bool succeeded;
        public string providerId = "";
        public string candidateRevision = "";
        public string candidateDigest = "";
        public string failure = "";
    }
}
