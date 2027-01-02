#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Cache;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Editor.Build
{
    // 同じ解決済み entry（shared-logical/Low の prefab。Cube に Shared.mat、その mainTexture が Texture.png）を
    // Load の handle・resident cache・Instantiate の copy が同時に持つ時の受け入れ条件を、実 Content Directory と
    // 製品の UnityContentDirectoryBackend で確かめる。case の順は計画で凍結している（誤った実装の patch が
    // どの case で赤になるかがこの順に依る）ので並べ替えない。
    public sealed partial class BuildContentDirectoryIntegrationTests
    {
        private static readonly string[] SameEntryCaseOrder = { "AC3a", "AC3b", "AC1", "AC2a", "AC2b", "AC5", "AC4", "AC2c" };
        // 破棄・解放・追い出し・drain の後、この frame 数だけ進めてから見る（確認点）。
        // 窓が unload に足りることは AC4 と AC2c(3) が陽性の対照として確かめる。
        private const int CheckpointFrames = 10;
        // 終わるはずの待ちの上限。無期限に待たず、超えたら case の失敗にする。
        private const int BoundedWaitFrames = 1800;
        private const string SameEntryKey = "shared-logical";
        private const string SameEntryRepresentation = "Low";

        [UnityTest]
        // Content build 1 回と Play の往復 1 回。既定の 180 秒では Editor の再コンパイルが重なった時に中断する。
        [Timeout(360000)]
        public IEnumerator SameEntryHeldByManyHoldersLoadsAndReleasesIndependently()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 ||
                EditorUserBuildSettings.standaloneBuildSubtarget != StandaloneBuildSubtarget.Player)
                Assert.Ignore("Content Directory fixture requires StandaloneWindows64 Player target.");
            EnsureFolder(FixtureParent);
            _folder = FixtureParent + "/" + Guid.NewGuid().ToString("N");
            EnsureFolder(_folder);
            var previousContentEnv = ContentEnvNames
                .Select(name => Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.Process)).ToArray();
            var previousUserContentEnv = ContentEnvNames
                .Select(name => Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.User)).ToArray();
            foreach (var name in ContentEnvNames)
            {
                Environment.SetEnvironmentVariable(name, null, EnvironmentVariableTarget.Process);
                Environment.SetEnvironmentVariable(name, null, EnvironmentVariableTarget.User);
            }
            try
            {
                var identity = "";
                var previous = EditorSceneManager.GetSceneManagerSetup();
                try
                {
                    var fixture = CreateFixture(composeBootstrap: false);
                    var artifacts = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "TestResults", "bs3-fixture"));
                    var build = new BuildContentCoordinator().Build(new BuildContentRequest(
                        fixture.Plan, fixture.Snapshot, "fixture", artifacts, null, null, BuildContentMode.Full));
                    Assert.That(build.IsSuccess, Is.True, build.Summary);
                    identity = build.Identity;
                    _deliveryRoot = Path.Combine(Path.GetTempPath(), "osm-dist-integration", Guid.NewGuid().ToString("N"));
                    var published = ContentTransportPublisher.Publish(build, Path.Combine(_deliveryRoot, "published"));
                    _manifestDigest = HashFile(Path.Combine(published, "transport.json"));
                    // HTTP の取得元は既存の test が見るので、ここは local の取得元から install するだけにする。
                    StartInstallForTest(async cancellation =>
                    {
                        using var local = new LocalContentArtifactSource(published);
                        var installed = await new ContentInstaller(new ContentCacheStore(Path.Combine(_deliveryRoot, "local-cache")))
                            .InstallAsync(new ContentInstallRequest(_manifestDigest, "fixture", identity,
                                BuildContentCoordinator.TargetName, 2, long.MaxValue), local, cancellation);
                        _installedRoot = installed.RevisionRoot;
                    });
                    yield return new WaitUntil(() => InstallCompletedForTest);
                    ObserveInstallForTest();
                }
                finally
                {
                    // source の asset を消してから Play に入り、AssetDatabase 側で読めた見かけの成功を除く。
                    if (previous.Any(x => x.isActive)) EditorSceneManager.RestoreSceneManagerSetup(previous);
                    else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    if (_folder.Length != 0) { AssetDatabase.DeleteAsset(_folder); _folder = ""; }
                }

                Environment.SetEnvironmentVariable(ContentEnvNames[0], "addressables", EnvironmentVariableTarget.Process);
                yield return new EnterPlayMode();
                var bootstrap = GetBootstrapState();
                for (var frame = 0; frame < BoundedWaitFrames && bootstrap.director.GetValue(bootstrap.initializer) == null; frame++)
                    yield return null;
                Assert.That(bootstrap.director.GetValue(bootstrap.initializer), Is.Not.Null,
                    "明示 addressables mode で SceneDirector が生成されていない");
                var completed = new List<string>();
                // session ごとに登録し直すので、検証も session ごとに取る。
                VerifiedInstalledRevision Verify() => InstalledRevisionVerifier.Verify(_installedRoot, _manifestDigest,
                    "fixture", identity, BuildContentCoordinator.TargetName);
                yield return UniTask.ToCoroutine(async () =>
                {
                    await RunSameEntryWithoutCacheAsync(Verify(), completed);
                    await RunSameEntryWithCacheAsync(Verify(), completed);
                });
                // 途中の skip や早い return を合格と取り違えない。
                Assert.That(completed, Is.EqualTo(SameEntryCaseOrder), "完了した case の記録が計画の順の全ての case と一致しない");
                yield return new ExitPlayMode();
            }
            finally
            {
                for (var i = 0; i < ContentEnvNames.Length; i++)
                {
                    Environment.SetEnvironmentVariable(ContentEnvNames[i], previousContentEnv[i], EnvironmentVariableTarget.Process);
                    Environment.SetEnvironmentVariable(ContentEnvNames[i], previousUserContentEnv[i], EnvironmentVariableTarget.User);
                }
            }
        }

        // session 1: cache なしの AssetManagement。AC4 が最後の解放の後の load し直しと close まで行う。
        private static async UniTask RunSameEntryWithoutCacheAsync(VerifiedInstalledRevision verified, List<string> completed)
        {
            var native = new ObservingNativeDirectory(new UnityContentDirectoryBackend());
            var session = ContentDirectorySession.RegisterVerified(verified, native);
            var assets = new AssetManagement();
            assets.InstallContentDirectory(session);
            var holders = new SameEntryHolders(assets);
            var closed = false;
            Exception? bodyFailure = null;
            try
            {
                await RunCaseAsync("AC3a", holders, completed, async id =>
                {
                    var before = native.EntryRecords.Count;
                    // Instantiate を待たずに始め、同じ frame で Load を始める。2 つ目の委譲の入口で 1 つ目の
                    // 実 backend の task が未完了なら、native の load の途中の再要求である。
                    var instantiate = assets.InstantiateContentAsync(SameEntryKey, SameEntryRepresentation).Preserve();
                    var load = assets.LoadContentAssetAsync<GameObject>(SameEntryKey, SameEntryRepresentation, AssetOwner.Manual).Preserve();
                    await WaitUntilBoundedAsync(id, () => native.EntryRecords.Count >= before + 2, "2 つの load が包みへ委譲されない");
                    Assert.That(native.EntryRecords[before + 1], Is.True,
                        $"[{id}] 2 つ目の委譲の入口で 1 つ目の実 backend の task が終わっていた（load の途中の再要求になっていない）");
                    // 上限なしで待つと、誤った実装で native の待ちが終わらない時に [Timeout] で落ち、message が case の ID を持たない。
                    await WaitUntilBoundedAsync(id, () => instantiate.Status != UniTaskStatus.Pending && load.Status != UniTaskStatus.Pending,
                        "Instantiate と Load が終わらない");
                    var copy = holders.AddCopy(await instantiate);
                    var handle = holders.AddHandle(await load);
                    Assert.That(copy != null, Is.True, $"[{id}] Instantiate の copy が null");
                    Assert.That(handle.Value != null, Is.True, $"[{id}] Load の handle の Value が null");
                    await holders.DestroyCopyAsync(id, copy!);
                    holders.ReleaseHandle(handle);
                });

                await RunCaseAsync("AC3b", holders, completed, async id =>
                {
                    native.ArmHold();
                    using var cancellation = new CancellationTokenSource();
                    var cancelled = assets.LoadContentAssetAsync<GameObject>(SameEntryKey, SameEntryRepresentation,
                        AssetOwner.Manual, cancellation.Token).Preserve();
                    await WaitUntilBoundedAsync(id, () => native.Holding, "包みが実 backend の成功 token を保留しない");
                    cancellation.Cancel();
                    OperationCanceledException? canceledFailure = null;
                    try { holders.AddHandle(await cancelled); }
                    catch (OperationCanceledException exception) { canceledFailure = exception; }
                    Assert.That(canceledFailure, Is.Not.Null, $"[{id}] 取消した load が OperationCanceledException で終わらない");
                    // 先行の token は包みが保留しているので、session は終端していない（遅れた cleanup が未実行）。
                    var drained = session.WaitForOperationsDrainedAsync().Preserve();
                    Assert.That(drained.Status, Is.EqualTo(UniTaskStatus.Pending), $"[{id}] 取消の直後に session の処理が終端している");
                    // 先行の native の参照が載ったままの、同じ entry の 2 回目の load。
                    var handle = holders.AddHandle(await assets.LoadContentAssetAsync<GameObject>(
                        SameEntryKey, SameEntryRepresentation, AssetOwner.Manual));
                    AssertDependenciesAlive(id, handle.Value, "再要求の handle の prefab");
                    // 先行の token を session へ返し、遅れた cleanup にそれを解放させる。
                    native.ReleaseHold();
                    await WaitUntilBoundedAsync(id, () => drained.Status != UniTaskStatus.Pending, "取消した load の cleanup が終わらない");
                    await drained;
                    await CheckpointAsync();
                    AssertDependenciesAlive(id, handle.Value, "遅れた cleanup の後の再要求の handle の prefab");
                    holders.ReleaseHandle(handle);
                });

                await RunCaseAsync("AC1", holders, completed, async id =>
                {
                    var first = holders.AddCopy(await assets.InstantiateContentAsync(SameEntryKey, SameEntryRepresentation));
                    var second = holders.AddCopy(await assets.InstantiateContentAsync(SameEntryKey, SameEntryRepresentation));
                    await holders.DestroyCopyAsync(id, first);
                    await CheckpointAsync();
                    AssertDependenciesAlive(id, second, "2 つ目の copy");
                    await holders.DestroyCopyAsync(id, second);
                });

                await RunCaseAsync("AC2a", holders, completed, async id =>
                {
                    var handle = holders.AddHandle(await assets.LoadContentAssetAsync<GameObject>(
                        SameEntryKey, SameEntryRepresentation, AssetOwner.Manual));
                    var copy = holders.AddCopy(await assets.InstantiateContentAsync(SameEntryKey, SameEntryRepresentation));
                    holders.ReleaseHandle(handle);
                    await CheckpointAsync();
                    AssertDependenciesAlive(id, copy, "handle を離した後の copy");
                    await holders.DestroyCopyAsync(id, copy);
                });

                await RunCaseAsync("AC2b", holders, completed, async id =>
                {
                    var copy = holders.AddCopy(await assets.InstantiateContentAsync(SameEntryKey, SameEntryRepresentation));
                    var handle = holders.AddHandle(await assets.LoadContentAssetAsync<GameObject>(
                        SameEntryKey, SameEntryRepresentation, AssetOwner.Manual));
                    await holders.DestroyCopyAsync(id, copy);
                    await CheckpointAsync();
                    AssertDependenciesAlive(id, handle.Value, "copy を破棄した後の handle の prefab");
                    holders.ReleaseHandle(handle);
                });

                await RunCaseAsync("AC5", holders, completed, async id =>
                {
                    var copy = holders.AddCopy(await assets.InstantiateContentAsync(SameEntryKey, SameEntryRepresentation));
                    ContentDirectoryException? mismatch = null;
                    try
                    {
                        holders.AddHandle(await assets.LoadContentAssetAsync<Texture2D>(
                            SameEntryKey, SameEntryRepresentation, AssetOwner.Manual));
                    }
                    catch (ContentDirectoryException exception) { mismatch = exception; }
                    Assert.That(mismatch?.Code, Is.EqualTo(ContentDirectoryFailureCode.TypeMismatch),
                        $"[{id}] 型の違う要求が TypeMismatch で終わらない: {mismatch}");
                    await CheckpointAsync();
                    AssertDependenciesAlive(id, copy, "型の不一致の後の copy");
                    // 型の不一致で作った個体の漏れは AC4 の unload の観測が捕まえる。
                    await holders.DestroyCopyAsync(id, copy);
                });

                await RunCaseAsync("AC4", holders, completed, async id =>
                {
                    var handle = holders.AddHandle(await assets.LoadContentAssetAsync<GameObject>(
                        SameEntryKey, SameEntryRepresentation, AssetOwner.Manual));
                    var (prefab, material, texture) = CaptureDependencies(id, handle.Value, "handle の prefab");
                    holders.ReleaseHandle(handle);
                    await AssertUnloadedWithinCheckpointAsync(id, prefab, material, texture, "最後の handle を離した後");
                    var reloaded = holders.AddHandle(await assets.LoadContentAssetAsync<GameObject>(
                        SameEntryKey, SameEntryRepresentation, AssetOwner.Manual));
                    Assert.That(reloaded.Value != null, Is.True, $"[{id}] 最後の解放の後の load し直しの Value が null");
                    holders.ReleaseHandle(reloaded);
                    await session.CloseAsync();
                    closed = true;
                });
            }
            catch (Exception exception) { bodyFailure = exception; throw; }
            finally
            {
                if (!closed)
                {
                    var cleanupFailure = await CloseSameEntrySessionAsync(session, native, holders, null);
                    if (cleanupFailure != null && bodyFailure != null)
                        Debug.LogWarning("Same-entry session 1 cleanup failed after a case failure: " + cleanupFailure);
                    else if (cleanupFailure != null) throw cleanupFailure;
                }
            }
        }

        // session 2: 全ての型へ正の予算を持つ resident cache の AssetManagement（MemoryBudgetConfig の既定は予算 0 で、
        // Store が即解放して cache なしと同じ道になるので使わない）。
        private static async UniTask RunSameEntryWithCacheAsync(VerifiedInstalledRevision verified, List<string> completed)
        {
            var native = new ObservingNativeDirectory(new UnityContentDirectoryBackend());
            var session = ContentDirectorySession.RegisterVerified(verified, native);
            // estimateBytes を 1 に固定し、snapshot の常駐 byte の合計を cache の件数として読む
            // （CacheStatsSnapshot は件数を持たない）。Content Directory の token は自分の解放を Store に渡すので、
            // 既定の解放の口は使われない。使われたら経路の取り違えなので例外にする。
            var cache = new AssetResidentCache(new EveryTypeBudget(), 60f,
                _ => throw new InvalidOperationException("Content Directory tokens must be released through their own release."),
                estimateBytes: _ => 1);
            var assets = new AssetManagement(new AddressableBackend(), cache);
            assets.InstallContentDirectory(session);
            var holders = new SameEntryHolders(assets);
            var closed = false;
            Exception? bodyFailure = null;
            try
            {
                await RunCaseAsync("AC2c", holders, completed, async id =>
                {
                    // (1) cache から copy へ。
                    var handle = holders.AddHandle(await assets.LoadContentAssetAsync<GameObject>(
                        SameEntryKey, SameEntryRepresentation, AssetOwner.Manual));
                    holders.ReleaseHandle(handle);
                    Assert.That(CachedCount(cache), Is.EqualTo(1), $"[{id}](1) 離した handle が cache に入っていない");
                    var copy = holders.AddCopy(await assets.InstantiateContentAsync(SameEntryKey, SameEntryRepresentation));
                    cache.EvictByPrefix(session.CachePrefix);
                    await CheckpointAsync();
                    AssertDependenciesAlive(id, copy, "(1) cache を追い出した後の copy");
                    await holders.DestroyCopyAsync(id, copy);

                    // (2) 逆順: copy を持ってから handle を cache へ移す。
                    var reverseCopy = holders.AddCopy(await assets.InstantiateContentAsync(SameEntryKey, SameEntryRepresentation));
                    var cachedHandle = holders.AddHandle(await assets.LoadContentAssetAsync<GameObject>(
                        SameEntryKey, SameEntryRepresentation, AssetOwner.Manual));
                    var (prefab, material, texture) = CaptureDependencies(id, cachedHandle.Value, "(2) handle の prefab");
                    holders.ReleaseHandle(cachedHandle);
                    Assert.That(CachedCount(cache), Is.EqualTo(1), $"[{id}](2) 離した handle が cache に入っていない");
                    await holders.DestroyCopyAsync(id, reverseCopy);
                    await CheckpointAsync();
                    AssertDependenciesAlive(id, prefab, "(2) copy を破棄した後の cache が持つ prefab");

                    // (3) cache の経路の最後の解放で、native の参照が残らない。
                    cache.EvictByPrefix(session.CachePrefix);
                    await AssertUnloadedWithinCheckpointAsync(id, prefab, material, texture, "(3) cache を追い出した後");

                    // (4) 全てを離した後の load し直しと close。
                    var reloaded = holders.AddHandle(await assets.LoadContentAssetAsync<GameObject>(
                        SameEntryKey, SameEntryRepresentation, AssetOwner.Manual));
                    Assert.That(reloaded.Value != null, Is.True, $"[{id}](4) 追い出しの後の load し直しの Value が null");
                    holders.ReleaseHandle(reloaded);
                    cache.EvictByPrefix(session.CachePrefix);
                    await session.CloseAsync();
                    closed = true;
                });
            }
            catch (Exception exception) { bodyFailure = exception; throw; }
            finally
            {
                if (!closed)
                {
                    var cleanupFailure = await CloseSameEntrySessionAsync(session, native, holders, cache);
                    if (cleanupFailure != null && bodyFailure != null)
                        Debug.LogWarning("Same-entry session 2 cleanup failed after a case failure: " + cleanupFailure);
                    else if (cleanupFailure != null) throw cleanupFailure;
                }
            }
        }

        // case の前提（対象の key が台帳に無く、生きている copy が無い）を確かめてから走らせ、終わったら完了を記録する。
        // assert の失敗は message に case の ID を持つ。それ以外の例外も ID を付けて失敗にする。
        private static async UniTask RunCaseAsync(string id, SameEntryHolders holders, List<string> completed, Func<string, UniTask> body)
        {
            Assert.That(holders.Assets.LoadedAssetCountForTests, Is.EqualTo(0), $"[{id}] case の前に台帳が空でない");
            Assert.That(holders.Copies.All(copy => copy == null), Is.True, $"[{id}] case の前に生きている copy がある");
            try { await body(id); }
            catch (AssertionException) { throw; }
            catch (Exception exception) { Assert.Fail($"[{id}] 予期しない例外: {exception}"); }
            completed.Add(id);
        }

        // case の途中で失敗した session の片付け。保留を外し、残った handle と copy を返し、処理の終端を待って close する。
        // 失敗は返すだけで投げない（本体の case の失敗を上書きしない）。
        private static async UniTask<Exception?> CloseSameEntrySessionAsync(ContentDirectorySession session,
            ObservingNativeDirectory native, SameEntryHolders holders, IAssetResidentCache? cache)
        {
            var errors = new List<Exception>();
            native.ReleaseHold();
            foreach (var handle in holders.Handles.ToArray())
            {
                try { holders.ReleaseHandle(handle); }
                catch (Exception exception) { errors.Add(exception); }
            }
            foreach (var copy in holders.Copies)
                if (copy != null) UnityEngine.Object.Destroy(copy);
            for (var frame = 0; frame < BoundedWaitFrames && holders.Copies.Any(copy => copy != null); frame++)
                await UniTask.Yield();
            if (holders.Copies.Any(copy => copy != null)) errors.Add(new TimeoutException("Same-entry copies were not destroyed."));
            try
            {
                var drained = session.WaitForOperationsDrainedAsync().Preserve();
                for (var frame = 0; frame < BoundedWaitFrames && drained.Status == UniTaskStatus.Pending; frame++)
                    await UniTask.Yield();
                if (drained.Status == UniTaskStatus.Pending) throw new TimeoutException("Same-entry session operations did not drain.");
                await drained;
                cache?.EvictByPrefix(session.CachePrefix);
                await session.CloseAsync();
            }
            catch (Exception exception) { errors.Add(exception); }
            return errors.Count switch
            {
                0 => null,
                1 => errors[0],
                _ => new AggregateException("Same-entry session cleanup failed.", errors)
            };
        }

        private static async UniTask CheckpointAsync()
        {
            for (var frame = 0; frame < CheckpointFrames; frame++) await UniTask.Yield();
        }

        private static async UniTask WaitUntilBoundedAsync(string id, Func<bool> done, string failure)
        {
            for (var frame = 0; frame < BoundedWaitFrames && !done(); frame++) await UniTask.Yield();
            Assert.That(done(), Is.True, $"[{id}] {failure}（{BoundedWaitFrames} frame）");
        }

        // 依存の unload の陽性の対照。離してから CheckpointFrames 以内に prefab・material・texture が全て破棄されることで、
        // 確認点の窓が unload に足りること（他の case の「残る」が窓の短さで見かけの合格になっていないこと）を示す。
        private static async UniTask AssertUnloadedWithinCheckpointAsync(string id, GameObject prefab, Material material,
            Texture texture, string when)
        {
            var frames = 0;
            while (frames < CheckpointFrames && (prefab != null || material != null || texture != null))
            {
                await UniTask.Yield();
                frames++;
            }
            Assert.That(prefab == null && material == null && texture == null, Is.True,
                $"[{id}] {when} {CheckpointFrames} frame 以内に unload されない（prefab {prefab == null}、material {material == null}、texture {texture == null}）");
            Debug.Log($"[{id}] {when} {frames} frame で prefab・material・texture が unload された");
        }

        private static (GameObject prefab, Material material, Texture texture) CaptureDependencies(string id, GameObject? holder, string what)
        {
            AssertDependenciesAlive(id, holder, what);
            var material = holder!.GetComponent<Renderer>().sharedMaterial;
            return (holder, material, material.mainTexture);
        }

        // mesh は built-in の Cube なので判別に使わない。material と texture が残ることを見る。
        private static void AssertDependenciesAlive(string id, GameObject? holder, string what)
        {
            Assert.That(holder != null, Is.True, $"[{id}] {what} が破棄されている");
            var renderer = holder!.GetComponent<Renderer>();
            Assert.That(renderer != null, Is.True, $"[{id}] {what} に Renderer が無い");
            var material = renderer!.sharedMaterial;
            Assert.That(material != null, Is.True, $"[{id}] {what} の sharedMaterial が null");
            Assert.That(material!.mainTexture != null, Is.True, $"[{id}] {what} の mainTexture が null");
        }

        private static long CachedCount(IAssetResidentCache cache) => cache.GetSnapshot().ResidentBytes.Values.Sum();

        // case が持った handle と copy。case の前提の確かめと、途中で失敗した時の片付けに使う。
        private sealed class SameEntryHolders
        {
            private readonly List<IAssetHandle> _handles = new();
            private readonly List<GameObject> _copies = new();
            internal SameEntryHolders(AssetManagement assets) => Assets = assets;
            internal AssetManagement Assets { get; }
            internal IReadOnlyList<IAssetHandle> Handles => _handles;
            // 破棄した copy も残す（== null で生死を見る）。
            internal IReadOnlyList<GameObject> Copies => _copies;

            internal IAssetHandle<T> AddHandle<T>(IAssetHandle<T> handle) where T : UnityEngine.Object
            {
                _handles.Add(handle);
                return handle;
            }

            internal GameObject AddCopy(GameObject copy)
            {
                _copies.Add(copy);
                return copy;
            }

            internal void ReleaseHandle(IAssetHandle handle)
            {
                // 二重に返さないよう、先に一覧から外す。
                _handles.Remove(handle);
                Assets.Release(handle);
            }

            // Destroy は frame の末尾で確定し、破棄の通知が copy の token を返す。確認点はそれを待ってから数える。
            internal async UniTask DestroyCopyAsync(string id, GameObject copy)
            {
                UnityEngine.Object.Destroy(copy);
                await WaitUntilBoundedAsync(id, () => copy == null, "copy が破棄されない");
            }
        }

        private sealed class EveryTypeBudget : IBudgetProvider
        {
            public long GetBudgetBytes(AssetType type) => 1024;
        }

        // 実 backend へ全ての呼出しをそのまま渡す包み。load と解放を置き換えない。
        // (i) 委譲した load（LoadObjectAsync・InstantiateAsync）の入口ごとに、先に委譲した load の実 backend の task が
        //     まだ終わっていないかを記録する（native の load の途中の再要求であることの証明）。
        // (ii) 鍵を掛けた時だけ、次の LoadObjectAsync の成功 token を、実 backend が返した後に test が鍵を外すまで
        //     session へ返さない（取消された先行の load の遅れた cleanup を、後続の token の発行の後に起こす）。
        private sealed class ObservingNativeDirectory : IContentNativeDirectory
        {
            private readonly IContentNativeDirectory _inner;
            private readonly List<Func<bool>> _delegatedLoadPending = new();
            private readonly List<bool> _entryRecords = new();
            private bool _holdArmed;
            private UniTaskCompletionSource? _holdRelease;

            internal ObservingNativeDirectory(IContentNativeDirectory inner) => _inner = inner;

            internal IReadOnlyList<bool> EntryRecords => _entryRecords;
            internal bool Holding { get; private set; }

            internal void ArmHold()
            {
                _holdArmed = true;
                Holding = false;
                _holdRelease = new UniTaskCompletionSource();
            }

            internal void ReleaseHold()
            {
                _holdArmed = false;
                _holdRelease?.TrySetResult();
            }

            public bool Register(string path) => _inner.Register(path);
            public BuildContentRoot[] GetRoots() => _inner.GetRoots();
            public void Unregister() => _inner.Unregister();

            public UniTask<IContentAssetToken> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object
            {
                RecordEntry();
                var real = _inner.LoadObjectAsync<T>(entry).Preserve();
                _delegatedLoadPending.Add(() => real.Status == UniTaskStatus.Pending);
                if (!_holdArmed) return real;
                _holdArmed = false;
                return HoldAsync(real, _holdRelease!);
            }

            public UniTask<IContentSceneToken> LoadSceneAsync(BuildContentEntry entry, LoadSceneMode mode)
                => _inner.LoadSceneAsync(entry, mode);

            public UniTask<IContentInstanceToken> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace)
            {
                RecordEntry();
                var real = _inner.InstantiateAsync(entry, parent, worldSpace).Preserve();
                _delegatedLoadPending.Add(() => real.Status == UniTaskStatus.Pending);
                return real;
            }

            public void Release(IContentAssetToken asset) => _inner.Release(asset);
            public UniTask UnloadSceneAsync(IContentSceneToken scene) => _inner.UnloadSceneAsync(scene);

            private void RecordEntry() => _entryRecords.Add(_delegatedLoadPending.Any(pending => pending()));

            private async UniTask<IContentAssetToken> HoldAsync(UniTask<IContentAssetToken> real, UniTaskCompletionSource release)
            {
                // 実 backend の失敗は保留せずにそのまま返す。
                var token = await real;
                Holding = true;
                await release.Task;
                return token;
            }
        }
    }
}
