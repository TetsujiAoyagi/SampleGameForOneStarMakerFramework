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
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.ContentResolution;
using OneStarMaker.Tests.ContentUnitProbes;
using Unity.Loading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using F = OneStarMaker.Tests.Editor.ContentUnits.ContentUnitFixture;

namespace OneStarMaker.Tests.Editor.ContentUnits
{
    /// <summary>
    /// まだ取っていない単位を Play の途中の要求で取得して足す Play の検証の case（docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md「要求の時点で単位を取得して足す」）。driver
    /// （tools/s44b2-content-unit-demand.ps1）が 1 case ずつ別の Unity process で呼ぶ。通常の回帰に混ぜないので [Explicit]。
    /// 各 case は観測を record に書くだけで合否を決めない。test が失敗するのは record を書けなかった時だけ。
    /// </summary>
    /// <remarks>
    /// 製品の経路（単位の publish・取得・単位の口の登録・供給・要求時解決の route と loader・AssetManagement）だけで載せる。
    /// 起動の配線（S4-4b-3 で起動が持つ）の代わりに、test が internal の口で bootstrap の組を登録し、供給を付け、route を組む。
    /// R3 の Play の停止は、起動の配線が Application.quitting で行うのと同じ呼び出し（ReleaseAll と Play 停止の完了）を test が付ける。
    /// </remarks>
    public sealed class ContentUnitDemandCases
    {
        private const string Prefix = "S44B2";
        /// <summary>Play の窓の始めと終わりに出す印の log の行の頭（log の捕捉の陽性の対照）。</summary>
        private const string Mark = "[osm-mark] ";
        private const int FrameLimit = 1800;

        private static string Target => OneStarMaker.Editor.Build.Content.BuildContentCoordinator.TargetName;

        /// <summary>操作 1: S4-4b-1 と同じ製品の経路で build して publish し、遮断の前の source から fixture の固定値を観測する。</summary>
        [Test, Explicit, Timeout(3600000)]
        public void Build()
        {
            var run = ContentUnitRun.FromEnvironment(Prefix);
            var record = new ContentUnitDemandBuildRecord();
            record.build = new ContentUnitBuildRecord { runId = run.RunId, process = run.Process, contentSet = ContentUnitRun.ContentSet,
                target = Target, unityVersion = Application.unityVersion, texCommonGuid = F.Guids[F.TexCommonPath] };
            var created = new List<UnityEngine.Object>();
            try
            {
                ContentUnitCases.BuildCore(run, record.build, created);
                ObserveFixed(record);
                if (record.build.succeeded)
                    foreach (var unit in record.build.units)
                    {
                        var directory = Path.Combine(run.Origin, unit.identity);
                        foreach (var file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
                            record.unitFiles.Add(unit.name + "|" + unit.identity + "/" + Path.GetRelativePath(directory, file).Replace('\\', '/'));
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

        // fixture の固定値: 各 texture の asset と、各 Scene の probe と material の texture を source から読む（Scene は追加で開いて閉じる）。
        private static void ObserveFixed(ContentUnitDemandBuildRecord record)
        {
            foreach (var (path, _, _, _) in F.Textures)
                record.fixedTextures.Add(ContentUnitCases.TextureOf(path, AssetDatabase.LoadAssetAtPath<Texture2D>(path)));
            foreach (var (key, path) in new[] { (F.Boot, F.BootPath), (F.U1, F.SceneU1Path), (F.U2, F.SceneU2Path) })
            {
                var entry = new ContentUnitScene { key = key };
                record.fixedScenes.Add(entry);
                try
                {
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    try
                    {
                        var roots = scene.GetRootGameObjects();
                        entry.loaded = scene.isLoaded;
                        var probe = roots.SelectMany(x => x.GetComponentsInChildren<UnitProbe>(true)).FirstOrDefault();
                        if (probe != null) { entry.probeType = probe.GetType().FullName ?? ""; entry.tag = probe.Tag; entry.value = probe.Value; }
                        var texture = ContentUnitCases.MaterialTexture(roots);
                        if (texture != null) record.fixedTextures.Add(ContentUnitCases.TextureOf(key + ".material", texture));
                    }
                    finally { EditorSceneManager.CloseScene(scene, true); }
                }
                catch (Exception ex) { entry.failure = ContentUnitCases.Describe(ex); }
            }
        }

        /// <summary>操作 3: build の索引の digest を pin にして、cache root A と C に Boot（祖先の common は自動）、cache root B に全単位を取る。</summary>
        [UnityTest, Explicit, Timeout(1800000)]
        public IEnumerator Acquire()
        {
            var run = ContentUnitRun.FromEnvironment(Prefix);
            var build = run.Read<ContentUnitDemandBuildRecord>("build").build;
            var record = new ContentUnitDemandAcquireRecord { runId = run.RunId, process = run.Process, revision = build.revision, indexSha256 = build.indexSha256 };
            yield return UniTask.ToCoroutine(async () =>
            {
                try
                {
                    record.a = await ContentUnitCases.AcquireSide(run, build, run.CacheA, new[] { F.Boot });
                    record.c = await ContentUnitCases.AcquireSide(run, build, run.CacheC, new[] { F.Boot });
                    record.b = await ContentUnitCases.AcquireSide(run, build, run.CacheB, F.Units);
                }
                catch (Exception ex) { record.problems.Add("acquire case failed: " + ex); }
            });
            run.Write("acquire", record);
            Assert.That(File.Exists(run.RecordPath("acquire")), Is.True, "the acquire record was not written");
        }

        /// <summary>R1（cache root A）: bootstrap の組だけで始め、要求で単位を足す。(c) は取得の途中に Scene の要求 2 つを合流させる。</summary>
        [UnityTest, Explicit, Timeout(1800000)]
        public IEnumerator R1() => Round("r1", run => run.CacheA, false);

        /// <summary>R2（cache root B、対照）: 全単位を起動の時に登録し、R1 と同じ要求の列を出す。</summary>
        [UnityTest, Explicit, Timeout(1800000)]
        public IEnumerator R2() => Round("r2", run => run.CacheB, true);

        private static IEnumerator Round(string name, Func<ContentUnitRun, string> cacheOf, bool control)
        {
            var round = Prepare(name, cacheOf);
            var quiet = ContentUnitCases.QuietGameBootstrap(round.Record.problems);
            ContentUnitLogCapture? log = null;
            try
            {
                yield return new EnterPlayMode(false);
                log = ContentUnitLogCapture.Start();
                Debug.Log(Mark + "start " + name);
                if (round.Index != null)
                    yield return UniTask.ToCoroutine(async () =>
                    {
                        try { await ObserveAsync(round, control); }
                        catch (Exception ex) { round.Record.problems.Add("observe: " + ex); }
                    });
                Debug.Log(Mark + "end " + name);
                yield return new ExitPlayMode();
            }
            finally
            {
                CloseWindow(round.Record, log, 1);
                quiet.Restore();
                round.Record.completed = !EditorApplication.isPlaying;
                AfterPlay(round);
                round.Run.Write(name, round.Record);
            }
            Assert.That(File.Exists(round.Run.RecordPath(name)), Is.True, "the round record was not written");
        }

        /// <summary>R3（cache root C、実 Play の停止）: 取得の途中（供給の保留点）で明示 close をせずに Play を出て、後から worker を進め、同じ process でもう一度 Play に入る。</summary>
        [UnityTest, Explicit, Timeout(1800000)]
        public IEnumerator R3()
        {
            var round = Prepare("r3", run => run.CacheC);
            var record = round.Record;
            var quiet = ContentUnitCases.QuietGameBootstrap(record.problems);
            ContentUnitLogCapture? log = null;
            ContentUnitSupplyHold? hold = null;
            Task<ContentUnitDemandRequest>? texU2 = null;
            Action? quit = null;
            try
            {
                yield return new EnterPlayMode(false);
                log = ContentUnitLogCapture.Start();
                Debug.Log(Mark + "start r3 1");
                if (round.Index != null)
                    yield return UniTask.ToCoroutine(async () =>
                    {
                        try
                        {
                            Start(round, round.Index.WithAncestors(new[] { F.Boot }).ToArray());
                            var assets = round.Assets!;
                            // 起動の配線が Play の停止で行うのと同じ呼び出し（AbstractApplicationInitializer の ReleaseAll）。
                            quit = () => { assets.ReleaseAll(); assets.CompleteContentDirectoryPlayStop(); };
                            Application.quitting += quit;
                            Count(round, "after-bootstrap");
                            hold = round.Supply!.InstallHoldForTest();
                            texU2 = AssetAsync<Texture2D>(round, "r3.TexU2", F.TexU2Key).AsTask();
                            var frames = 0;
                            for (; frames < FrameLimit && !hold.Reached.IsCompleted; frames++) await UniTask.Yield();
                            record.stop.holdReached = hold.Reached.IsCompleted;
                            record.stop.holdFrames = frames;
                            round.Seq.Add("observation", "hold reached=" + record.stop.holdReached);
                            Count(round, "at-hold");
                            Delete(round, "at-hold", F.U2);
                        }
                        catch (Exception ex) { record.problems.Add("observe: " + ex); }
                    });
                Debug.Log(Mark + "end r3 1");
                yield return new ExitPlayMode();
            }
            finally
            {
                if (quit != null) Application.quitting -= quit;
                CloseWindow(record, log, 1);
            }

            // Play を出た後: 保留点を放し、worker の終わりを frame の上限つきで待つ。
            hold?.Release();
            var workerFrames = 0;
            var worker = round.Supply?.WhenWorkerDoneAsync().AsTask();
            for (; worker != null && workerFrames < FrameLimit && !worker.IsCompleted; workerFrames++) yield return null;
            record.stop.workerEnded = worker != null && worker.IsCompleted;
            record.stop.workerLimitReached = workerFrames >= FrameLimit;
            record.stop.workerFrames = workerFrames;
            for (var frames = 0; texU2 != null && !texU2.IsCompleted && frames < FrameLimit; frames++) yield return null;
            // 要求の entry は AssetAsync が始めに record に足した物で、終わりの値もその entry に入る（ここで足し直さない）。
            if (texU2 == null || !texU2.IsCompleted) record.problems.Add("the TexU2 request did not end");
            Batches(round);
            Count(round, "after-stop");
            foreach (var unit in F.Units) Delete(round, "after-stop", unit);
            record.stop.registrationLeft = record.deletes.Where(x => x.point == "after-stop" && (x.unit == "common" || x.unit == F.Boot)).Any(x => !x.allowed);
            record.stop.pendingRollback = ContentDirectoryLayers.HasPendingRollback;
            round.Run.Write("r3", record);

            // 同じ process・同じ test の中で、もう一度 Play に入る。
            var second = new RoundContext(round.Run, round.Build, record, round.Cache, round.Index, round.Seq);
            ContentUnitLogCapture? log2 = null;
            try
            {
                yield return new EnterPlayMode(false);
                log2 = ContentUnitLogCapture.Start();
                Debug.Log(Mark + "start r3 2");
                if (round.Index != null)
                    yield return UniTask.ToCoroutine(async () =>
                    {
                        try
                        {
                            Start(second, round.Index.WithAncestors(new[] { F.Boot }).ToArray());
                            var (entry, _) = await SceneAsync(second, "r3.second.U2", F.U2);
                            record.stop.secondPlay = entry;
                            await second.Assets!.CloseContentDirectoryAsync();
                            record.stop.secondPlayNativeAfterClose = ContentLoadManager.GetContentDirectories().Length;
                        }
                        catch (Exception ex) { record.problems.Add("second play: " + ex); }
                        finally { UnitProbe.Lookup = null; }
                    });
                Debug.Log(Mark + "end r3 2");
                yield return new ExitPlayMode();
            }
            finally
            {
                CloseWindow(record, log2, 2);
                quiet.Restore();
                record.completed = !EditorApplication.isPlaying;
                AfterPlay(round);
                round.Run.Write("r3", record);
            }
            Assert.That(File.Exists(round.Run.RecordPath("r3")), Is.True, "the round record was not written");
        }

        private static RoundContext Prepare(string name, Func<ContentUnitRun, string> cacheOf)
        {
            var run = ContentUnitRun.FromEnvironment(Prefix);
            var build = run.Read<ContentUnitDemandBuildRecord>("build");
            var cache = cacheOf(run);
            var record = new ContentUnitDemandRoundRecord { runId = run.RunId, process = run.Process, round = name, revision = build.build.revision,
                indexSha256 = build.build.indexSha256, cacheRoot = cache };
            ContentRevisionIndex? index = null;
            try
            {
                ContentUnitCases.RecordCutoff(record.cutoff);
                record.installedBefore = ContentUnitRun.InstalledIdentities(cache).Select(ContentUnitRun.UnitOf).ToList();
                var copy = new ContentCacheStore(cache).RevisionIndexPath(ContentUnitRun.ContentSet, build.build.revision);
                index = ContentRevisionIndex.Read(File.ReadAllBytes(copy), build.build.indexSha256);
                if (!index.IsValid) { record.problems.Add("the cached revision index does not read: " + index.Detail); index = null; }
            }
            catch (Exception ex) { record.problems.Add("before the round: " + ex); }
            run.Write(name, record);
            return new RoundContext(run, build, record, cache, index, new DemandSequence(record.events));
        }

        private static void AfterPlay(RoundContext round)
        {
            try
            {
                round.Record.installedAfter = ContentUnitRun.InstalledIdentities(round.Cache).Select(ContentUnitRun.UnitOf).ToList();
                foreach (var unit in F.Units) Delete(round, "after-play", unit);
            }
            catch (Exception ex) { round.Record.problems.Add("after play: " + ex); }
        }

        private static void CloseWindow(ContentUnitDemandRoundRecord record, ContentUnitLogCapture? log, int index)
        {
            if (log == null) return;
            log.Stop();
            record.windows.Add(new ContentUnitDemandWindow { index = index, errors = log.Errors, exceptions = log.Exceptions,
                startMarkers = log.Marks(Mark + "start "), endMarkers = log.Marks(Mark + "end "), messages = log.Messages.ToList() });
        }

        // R1・R2 の要求の列。R1 は bootstrap の組、R2 は全単位を起動の時に登録する。
        private static async UniTask ObserveAsync(RoundContext round, bool control)
        {
            var record = round.Record;
            var index = round.Index!;
            Start(round, index.WithAncestors(control ? F.Units : new[] { F.Boot }).ToArray());
            try
            {
                Count(round, "after-start");
                var (_, bootRoots) = await SceneAsync(round, "Boot", F.Boot);
                var bootProbe = await ResolvedProbe(bootRoots);
                Probe(round, "before-add", bootProbe);
                // 最初の追加の前に ProbeState を key で読んで保持する（DR-1）。handle は close まで round.Handles が持つ。
                var held = await HoldStateAsync(round);

                // (a) SceneU1（R1 では欠けた祖先 Group を足す）。
                var (_, u1Roots) = await SceneAsync(round, "a.U1", F.U1);
                var u1Probe = await ResolvedProbe(u1Roots);

                // (b) GroupData と TexU1 を key で要求し、状態を持つ物の同一性を見る。
                ProbeState? bDriver = null;
                record.sameState.Add(await SameStateAsync(round, "b.ProbeState", F.ProbeStateKey, u1Probe, u1Probe != null ? u1Probe.State : null, 7001,
                    bootProbe != null ? bootProbe.State : null, value => bDriver = value));
                record.sameState.Add(await SameStateAsync(round, "b.GroupData", F.GroupDataKey, u1Probe, u1Probe != null ? u1Probe.Group : null, 7002, null));
                await AssetAsync<Texture2D>(round, "b.TexU1", F.TexU1Key);

                // (c) U2: TexU2 の要求が取得を始め、取得の途中に SceneU2 の要求 2 つを出す（R1）。R2 は順に出す。
                if (control)
                {
                    await AssetAsync<Texture2D>(round, "c.TexU2", F.TexU2Key);
                    await SceneAsync(round, "c.U2.1", F.U2);
                    await SceneAsync(round, "c.U2.2", F.U2);
                }
                else await ConcurrentU2Async(round);

                Probe(round, "after-add", bootProbe);
                HeldAfter(round, held, bDriver, u1Probe != null ? u1Probe.State : null);
                Count(round, "before-close");
                Delete(round, "registered", F.U2);
            }
            finally
            {
                UnitProbe.Lookup = null;
                foreach (var handle in round.Handles)
                {
                    try { round.Assets!.Release(handle); }
                    catch (Exception ex) { record.problems.Add("release: " + ex.Message); }
                }
                await round.Assets!.CloseContentDirectoryAsync();
                Count(round, "after-close");
                Batches(round);
            }
        }

        private static async UniTask ConcurrentU2Async(RoundContext round)
        {
            var mid = round.Record.mid;
            var store = new ContentCacheStore(round.Cache);
            mid.u2RegisteredBefore = round.Session!.HasUnit(F.U2);
            mid.u2InCacheBefore = ContentUnitAcquisition.Inspect(store, round.Index!).IsInstalled(F.U2);
            var u2Identity = round.Index!.FindUnit(F.U2)!.Identity;
            var blocked = round.Origin!.BlockNextOpen(path => path.StartsWith(u2Identity + "/content/", StringComparison.Ordinal));
            var texU2 = AssetAsync<Texture2D>(round, "c.TexU2", F.TexU2Key).AsTask();
            var frames = 0;
            for (; frames < FrameLimit && !blocked.IsCompleted; frames++) await UniTask.Yield();
            mid.framesWaited = frames;
            var sceneA = SceneAsync(round, "c.U2.1", F.U2).AsTask();
            var sceneB = SceneAsync(round, "c.U2.2", F.U2).AsTask();
            mid.originBlocked = blocked.IsCompleted;
            mid.anyRequestCompleted = texU2.IsCompleted || sceneA.IsCompleted || sceneB.IsCompleted;
            mid.u2Registered = round.Session.HasUnit(F.U2);
            mid.seq = round.Seq.Add("observation", "blocked=" + mid.originBlocked + " anyCompleted=" + mid.anyRequestCompleted + " u2Registered=" + mid.u2Registered);
            round.Origin.ReleaseAll();
            await Task.WhenAll(texU2, sceneA, sceneB);
        }

        // bootstrap（または全単位）の組を登録し、AssetManagement に install し、供給を付けて route を組む。native は登録と解除を記録する包み。
        private static void Start(RoundContext round, string[] names)
        {
            var build = round.Build.build;
            var store = new ContentCacheStore(round.Cache);
            var verified = InstalledRevisionUnits.Verify(store, ContentUnitRun.ContentSet, build.revision, build.indexSha256, names, build.target);
            var session = ContentDirectorySession.RegisterVerifiedUnits(verified, unit => new RecordingNative(unit, round.Seq));
            round.Record.registeredAtStart = verified.UnitNames.ToList();
            var assets = new AssetManagement();
            assets.InstallContentDirectory(session);
            var origin = new DemandOrigin(ContentOrigins.Directory("o", round.Run.Origin), round.Seq);
            var supply = new ContentUnitSupply(session, new[] { new ContentAcquisitionOrigin(origin, ContentOriginTrust.AcceptDeclared) },
                store, build.indexSha256, 1L << 32);
            session.AttachUnitSupply(supply);
            if (!RegisteredDirectoryRoute.TryCreate(session, assets, out var route, out var reason))
                throw new InvalidOperationException("the units route was not created: " + reason);
            round.Session = session; round.Assets = assets; round.Origin = origin; round.Supply = supply; round.Route = route;
            var handles = round.Handles;
            UnitProbe.Lookup = async key =>
            {
                var handle = await assets.LoadContentAssetAsync<ProbeState>(key, ContentUnitRun.Representation, AssetOwner.Manual);
                handles.Add(handle);
                return handle.Value;
            };
        }

        private static async UniTask<(ContentUnitDemandRequest, GameObject[]?)> SceneAsync(RoundContext round, string label, string key)
        {
            var entry = new ContentUnitDemandRequest { label = label, key = key, kind = "Scene", seqStart = round.Seq.Add("request-start", label) };
            round.Record.requests.Add(entry);
            try
            {
                var outcome = await round.Route!.Loader.LoadSceneAsync(new ContentRequest(key, ContentKind.Scene, ContentUnitRun.Representation));
                Fill(entry, outcome.Record);
                var roots = outcome.Handle.GetRootGameObjects();
                var probe = roots.SelectMany(x => x.GetComponentsInChildren<UnitProbe>(true)).FirstOrDefault();
                if (probe != null) { entry.probeTag = probe.Tag; entry.probeValue = probe.Value; }
                var texture = ContentUnitCases.MaterialTexture(roots);
                if (texture != null) entry.texture = ContentUnitCases.TextureOf(key + ".material", texture);
                entry.succeeded = true;
                return (entry, roots);
            }
            catch (Exception ex) { Fail(entry, ex); return (entry, null); }
            finally { entry.seqEnd = round.Seq.Add("request-end", label); }
        }

        private static async UniTask<ContentUnitDemandRequest> AssetAsync<T>(RoundContext round, string label, string key, Action<T>? onValue = null)
            where T : UnityEngine.Object
        {
            var entry = new ContentUnitDemandRequest { label = label, key = key, kind = "Object", seqStart = round.Seq.Add("request-start", label) };
            round.Record.requests.Add(entry);
            try
            {
                var outcome = await round.Route!.Loader.LoadAssetAsync<T>(new ContentRequest(key, ContentKind.Object, ContentUnitRun.Representation), AssetOwner.Manual);
                round.Handles.Add(outcome.Handle);
                Fill(entry, outcome.Record);
                var value = outcome.Handle.Value;
                if (value != null) onValue?.Invoke(value);
                entry.assetType = value == null ? "" : value.GetType().FullName ?? "";
                if (value is ProbeState state) { entry.probeTag = state.Tag; entry.probeValue = state.Value; }
                if (value is Texture texture) entry.texture = ContentUnitCases.TextureOf(key, texture);
                entry.succeeded = true;
            }
            catch (Exception ex) { Fail(entry, ex); }
            finally { entry.seqEnd = round.Seq.Add("request-end", label); }
            return entry;
        }

        private static async UniTask<ProbeState?> HoldStateAsync(RoundContext round)
        {
            var held = round.Record.heldState;
            ProbeState? state = null;
            var request = await AssetAsync<ProbeState>(round, "held.ProbeState", F.ProbeStateKey, value => state = value);
            held.seqBefore = round.Seq.Add("observation", "held ProbeState before-add");
            held.loaded = state != null;
            if (state != null)
            {
                Identity(round, "held.before", state);
                held.entityIdBefore = EntityId.ToULong(state.GetEntityId());
                held.tagBefore = state.Tag;
                held.valueBefore = state.Value;
                held.runtimeBefore = state.Runtime;
            }
            else held.failure = request.succeeded ? "the request returned no ProbeState" : request.exceptionType + ": " + request.message;
            return state;
        }

        private static void HeldAfter(RoundContext round, ProbeState? state, ProbeState? driver, ProbeState? throughProbe)
        {
            var held = round.Record.heldState;
            held.seqAfter = round.Seq.Add("observation", "held ProbeState after-add");
            // 破棄されうる UnityEngine.Object なので == null で読む（偽 null を生きていると読まない）。
            held.aliveAfter = state != null;
            if (state != null)
            {
                Identity(round, "held.after", state);
                held.entityIdAfter = EntityId.ToULong(state.GetEntityId());
                held.tagAfter = state.Tag;
                held.valueAfter = state.Value;
                held.runtimeAfter = state.Runtime;
            }
            if (driver != null) held.driverEntityId = EntityId.ToULong(driver.GetEntityId());
            if (throughProbe != null) held.probeEntityId = EntityId.ToULong(throughProbe.GetEntityId());
            // 同一性も Unity の == で読む。state が生きている時、== は相手も生きていて同じ実体の時だけ真になるので、
            // 破棄済みの物を同じ実体として記録しない（ReferenceEquals は偽 null を迂回する）。
            held.sameAsDriver = state != null && state == driver;
            held.sameAsProbe = state != null && state == throughProbe;
        }

        private static async UniTask<ContentUnitSameState> SameStateAsync(RoundContext round, string label, string key, UnitProbe? probe, ProbeState? throughProbe,
            int written, ProbeState? throughBoot, Action<ProbeState>? onDriver = null)
        {
            var entry = new ContentUnitSameState { key = key, probeLoaded = throughProbe != null, written = written };
            if (probe == null) entry.failure = "no probe in SceneU1";
            else if (probe.Failure != null) entry.failure = "probe: " + probe.Failure;
            ProbeState? driver = null;
            var request = await AssetAsync<ProbeState>(round, label, key, value => { driver = value; onDriver?.Invoke(value); });
            entry.driverLoaded = driver != null;
            if (driver != null)
            {
                Identity(round, label + ".driver", driver);
                if (throughProbe != null) Identity(round, label + ".probe", throughProbe);
                if (throughBoot != null) Identity(round, label + ".boot", throughBoot);
            }
            if (driver != null && throughProbe != null)
            {
                // driver と throughProbe はこの if で生きていると確かめた。同一性は Unity の == で読み、偽 null を迂回しない
                // （throughBoot が破棄済みなら == null で「比べない」側に入り、同じ実体とは記録しない）。
                entry.sameInstance = driver == throughProbe && (throughBoot == null || driver == throughBoot);
                driver.Runtime = written;
                entry.readThroughProbe = throughProbe.Runtime;
            }
            if (!request.succeeded) entry.failure = (entry.failure.Length == 0 ? "" : entry.failure + "; ") + request.exceptionType + ": " + request.message;
            return entry;
        }

        private static async UniTask<UnitProbe?> ResolvedProbe(GameObject[]? roots)
        {
            var probe = roots?.SelectMany(x => x.GetComponentsInChildren<UnitProbe>(true)).FirstOrDefault();
            for (var frame = 0; frame < 600 && probe != null && !probe.Resolved; frame++) await UniTask.Yield();
            return probe;
        }

        private static void Probe(RoundContext round, string point, UnitProbe? probe)
        {
            var entry = new ContentUnitDemandProbe { point = point, seq = round.Seq.Add("observation", "boot probe " + point), alive = probe != null };
            if (probe != null)
            {
                entry.tag = probe.Tag;
                entry.value = probe.Value;
                if (probe.State != null) { entry.stateEntityId = EntityId.ToULong(probe.State.GetEntityId()); entry.stateRuntime = probe.State.Runtime; }
            }
            round.Record.bootProbe.Add(entry);
        }

        private static void Identity(RoundContext round, string label, UnityEngine.Object value)
            => round.Record.identities.Add(new ContentUnitDemandIdentity { seq = round.Seq.Add("observation", "identity " + label), label = label,
                entityId = EntityId.ToULong(value.GetEntityId()) });

        private static void Count(RoundContext round, string point)
            => round.Record.nativeCounts.Add(new ContentUnitDemandCount { point = point, seq = round.Seq.Add("observation", "native " + point),
                count = ContentLoadManager.GetContentDirectories().Length });

        private static void Delete(RoundContext round, string point, string unit)
        {
            var entry = new ContentUnitDemandDelete { point = point, unit = unit, seq = round.Seq.Add("observation", "delete " + point + " " + unit) };
            var found = round.Index?.FindUnit(unit);
            if (found == null) { entry.rejection = "no such unit"; round.Record.deletes.Add(entry); return; }
            var content = Path.Combine(round.Cache, "installed", ContentUnitRun.ContentSet, found.Identity, "content");
            entry.allowed = ContentRevisionGate.TryAcquireDelete(found.Identity, round.Build.build.target, content, out var lease, out var rejection);
            lease?.Dispose();
            entry.rejection = entry.allowed ? "" : rejection.ToString();
            round.Record.deletes.Add(entry);
        }

        private static void Batches(RoundContext round)
        {
            if (round.Supply == null) return;
            round.Record.batches = round.Supply.Records.Select(x => new ContentUnitDemandBatch { number = x.Number, units = x.Units.ToList(),
                state = x.State.ToString(), sectionEntries = x.SectionEntries, registerCalls = x.RegisterCalls, failure = x.Failure ?? "" }).ToList();
        }

        private static void Fill(ContentUnitDemandRequest entry, ContentLoadRecord record)
        {
            var candidate = record.Candidate;
            entry.providerId = candidate.ProviderId;
            entry.candidateContentSet = candidate.Identity.ContentSet;
            entry.candidateRevision = candidate.Identity.Revision;
            entry.candidateTarget = candidate.Identity.Target;
            entry.candidateDigest = candidate.Identity.Digest;
            entry.candidateRepresentation = candidate.Representation;
            entry.unitRevisionIndexSha256 = candidate.Facts.TryGetValue(ContentCompatibilityFactKeys.UnitRevisionIndexSha256, out var sha) ? sha : "";
            entry.owner = record.OwnerLabel;
            entry.sourceBindingVerified = record.SourceBindingVerified;
        }

        private static void Fail(ContentUnitDemandRequest entry, Exception ex)
        {
            entry.exceptionType = ex.GetType().FullName ?? "";
            entry.message = ex.Message;
            if (ex is ContentResolutionException resolution) entry.rejection = resolution.Rejection.ToString();
            if (ex.InnerException != null)
            {
                entry.innerType = ex.InnerException.GetType().FullName ?? "";
                entry.innerMessage = ex.InnerException.Message;
            }
        }

        private sealed class RoundContext
        {
            internal RoundContext(ContentUnitRun run, ContentUnitDemandBuildRecord build, ContentUnitDemandRoundRecord record, string cache,
                ContentRevisionIndex? index, DemandSequence seq)
            { Run = run; Build = build; Record = record; Cache = cache; Index = index; Seq = seq; }

            internal ContentUnitRun Run { get; }
            internal ContentUnitDemandBuildRecord Build { get; }
            internal ContentUnitDemandRoundRecord Record { get; }
            internal string Cache { get; }
            internal ContentRevisionIndex? Index { get; }
            internal DemandSequence Seq { get; }
            internal ContentDirectorySession? Session { get; set; }
            internal AssetManagement? Assets { get; set; }
            internal DemandOrigin? Origin { get; set; }
            internal ContentUnitSupply? Supply { get; set; }
            internal RegisteredDirectoryRoute? Route { get; set; }
            internal List<IAssetHandle> Handles { get; } = new();
        }
    }

    /// <summary>round の中の共通の通し番号（取得元の包み・native の包み・要求・観測が同じ列に書く。thread をまたぐので lock）。</summary>
    internal sealed class DemandSequence
    {
        private readonly List<string> _events;
        private int _next;
        internal DemandSequence(List<string> events) => _events = events;

        internal int Add(string kind, string detail)
        {
            lock (_events)
            {
                var seq = ++_next;
                _events.Add(seq + "|" + kind + "|" + detail);
                return seq;
            }
        }
    }

    /// <summary>native の登録と解除を通し番号つきで記録する包み（製品の native の口の呼び出しを観測する）。</summary>
    internal sealed class RecordingNative : IContentNativeDirectory
    {
        private readonly IContentNativeDirectory _inner = new UnityContentDirectoryBackend();
        private readonly string _unit;
        private readonly DemandSequence _seq;
        internal RecordingNative(string unit, DemandSequence seq) { _unit = unit; _seq = seq; }

        public bool Register(string path) { _seq.Add("native", _unit + " register"); return _inner.Register(path); }
        public BuildContentRoot[] GetRoots() => _inner.GetRoots();
        public void Unregister() { _inner.Unregister(); _seq.Add("native", _unit + " unregister"); }
        public UniTask<IContentAssetToken> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object => _inner.LoadObjectAsync<T>(entry);
        public UniTask<IContentSceneToken> LoadSceneAsync(BuildContentEntry entry, LoadSceneMode mode) => _inner.LoadSceneAsync(entry, mode);
        public UniTask<IContentInstanceToken> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace) => _inner.InstantiateAsync(entry, parent, worldSpace);
        public void Release(IContentAssetToken asset) => _inner.Release(asset);
        public UniTask UnloadSceneAsync(IContentSceneToken scene) => _inner.UnloadSceneAsync(scene);
    }

    /// <summary>
    /// 照会と open を通し番号つきで記録し、条件に当たる最初の open を test の signal まで止める取得元の包み（取得の token の取消でも抜ける）。
    /// </summary>
    internal sealed class DemandOrigin : IContentOrigin
    {
        private readonly IContentOrigin _inner;
        private readonly DemandSequence _seq;
        private readonly object _sync = new();
        private Func<string, bool>? _match;
        private TaskCompletionSource<bool>? _blocked;
        private TaskCompletionSource<bool>? _release;

        internal DemandOrigin(IContentOrigin inner, DemandSequence seq) { _inner = inner; _seq = seq; }

        public string Id => _inner.Id;

        internal Task BlockNextOpen(Func<string, bool> match)
        {
            lock (_sync)
            {
                _match = match;
                _blocked = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                _release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                return _blocked.Task;
            }
        }

        internal void ReleaseAll() { lock (_sync) { _match = null; _release?.TrySetResult(true); } }

        public Task<ContentOriginAnswer> FindAsync(ContentOriginQuery query, CancellationToken cancellationToken)
        {
            _seq.Add("query", query.Revision ?? "(head)");
            return _inner.FindAsync(query, cancellationToken);
        }

        public IContentArtifactSource OpenArtifacts(ContentOriginEntry entry) => new Source(this, entry.Revision, _inner.OpenArtifacts(entry));

        private async Task WaitIfBlocked(string path, CancellationToken token)
        {
            Task release;
            lock (_sync)
            {
                if (_match == null || !_match(path)) return;
                _match = null;
                _seq.Add("blocked", path);
                _blocked!.TrySetResult(true);
                release = _release!.Task;
            }
            var wait = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using (token.Register(() => wait.TrySetCanceled(token)))
            {
                _ = release.ContinueWith(_ => wait.TrySetResult(true), TaskScheduler.Default);
                await wait.Task;
            }
        }

        private sealed class Source : IContentArtifactSource
        {
            private readonly DemandOrigin _owner;
            private readonly string _prefix;
            private readonly IContentArtifactSource _inner;
            internal Source(DemandOrigin owner, string prefix, IContentArtifactSource inner) { _owner = owner; _prefix = prefix; _inner = inner; }

            public async Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                var path = _prefix + "/" + relativePath;
                _owner._seq.Add("open", path);
                await _owner.WaitIfBlocked(path, cancellationToken);
                return await _inner.OpenReadAsync(relativePath, cancellationToken);
            }

            public void Dispose() => _inner.Dispose();
        }
    }
}
