#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Tests.Editor.Build.Units;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneStarMaker.Tests.Editor.Build
{
    /// <summary>
    /// AssetManagement と BuildSystem の登録の間の変換（<see cref="ContentDirectoryAssetBackend"/>）を、偽の native の上で確かめる。
    /// 変換は数と状態を持たないので、ここで見るのは「写し落とすと黙って壊れる」所（instance の解放、native の区間の通知、key の書式、
    /// Play 停止の口、拒む順）と、それを通した時の session の数である。
    /// </summary>
    public sealed class ContentDirectoryAssetBackendTests
    {
        private const string ObjectKey = "ProbeState";
        private const string SceneKey = "Boot";
        private const string BaseGuid = "a1000000000000000000000000000001";
        private const string OverlayGuid = "a1000000000000000000000000000002";
        private const string SceneGuid = "a1000000000000000000000000000003";
        private const long LocalId = 1001;

        // ─── 計測の通知 ───

        [Test]
        public Task SceneLoad_ReportsNativeIntervalOnce() => WithSceneAsync(async (assets, native, log) =>
        {
            var handle = await assets.LoadContentSceneAsync(SceneKey, "Full", new SceneLoadOptions(LoadSceneMode.Single));

            Assert.That(handle, Is.Not.Null);
            Assert.That(native.LastSceneMode, Is.EqualTo(LoadSceneMode.Single), "要求の load mode が native へ届いていない");
            Assert.That(log.Where(IsNativeInterval), Is.EqualTo(new[] { "observe native-started", "base load-scene", "observe native-ended" }));
            Assert.That(log.Last(), Is.EqualTo("observe completed " + SceneKey + " Completed"));
        });

        [Test]
        public Task SceneLoad_FailedInNative_StillReportsNativeEnd() => WithSceneAsync(async (assets, native, log) =>
        {
            native.SceneFailure = new InvalidOperationException("fake scene failure");

            var error = await CatchAsync(async () => await assets.LoadContentSceneAsync(SceneKey, "Full"));

            Assert.That(error, Is.TypeOf<ContentDirectoryException>());
            Assert.That(((ContentDirectoryException)error!).Code, Is.EqualTo(ContentDirectoryFailureCode.OperationFailed));
            Assert.That(log.Where(IsNativeInterval), Is.EqualTo(new[] { "observe native-started", "base load-scene", "observe native-ended" }));
            Assert.That(log.Last(), Is.EqualTo("observe completed " + SceneKey + " Failed"));
        });

        [Test]
        public Task SceneLoad_CallerCanceledFirst_DoesNotReportNativeEnd() => WithSceneAsync(async (assets, native, log) =>
        {
            var held = native.HoldScene();
            using var cts = new CancellationTokenSource();
            var pending = assets.LoadContentSceneAsync(SceneKey, "Full", ct: cts.Token).AsTask();
            Assert.That(pending.IsCompleted, Is.False);

            cts.Cancel();
            var error = await CatchAsync(() => pending);

            Assert.That(error, Is.InstanceOf<OperationCanceledException>());
            Assert.That(log.Last(), Is.EqualTo("observe completed " + SceneKey + " Canceled"));

            // native はこの後に終わる。終わった load の観測へ、遅れた終わりを書き足さない。
            held.Complete();
            Assert.That(log.Where(IsNativeInterval), Is.EqualTo(new[] { "observe native-started", "base load-scene" }));
            Assert.That(log.Count(x => x == "base unload-scene"), Is.EqualTo(1), "渡せなかった Scene が回収されていない");
        });

        // ─── instance の解放 ───

        [Test]
        public Task Instance_ReleasedThroughAssetManagement_ReturnsToItsLayerOnce() => OverlayRegistrationFixture.WithAsync(async fx =>
        {
            using var natives = new Natives(fx);
            var session = natives.Register();
            var assets = NewAssets();
            assets.InstallContentDirectory(session);

            // 同じ表現の key は上書きが勝つので、層ごとに別の key で作る。
            var fromBase = await assets.InstantiateContentAsync("OnlyBase", "Full");
            var fromOverlay = await assets.InstantiateContentAsync(ObjectKey, "Full");
            var baseId = AssetOwner.Bind(fromBase).GameObjectId;
            var overlayId = AssetOwner.Bind(fromOverlay).GameObjectId;
            Assert.That(session.CaptureRetention().LiveTokens, Is.EqualTo(2));

            // EditMode では破棄の component の通知が来ないので、その通知の先を直接呼ぶ。
            assets.NotifyGameObjectDestroyed(overlayId);
            Assert.That(Releases(fx.Log), Is.EqualTo(new[] { "overlay release" }));
            assets.NotifyGameObjectDestroyed(overlayId);
            Assert.That(Releases(fx.Log), Is.EqualTo(new[] { "overlay release" }), "同じ実体の 2 回目の通知で native を呼んだ");
            assets.NotifyGameObjectDestroyed(baseId);
            Assert.That(Releases(fx.Log), Is.EqualTo(new[] { "overlay release", "base release" }));
            Assert.That(session.CaptureRetention().LiveTokens, Is.Zero);

            await assets.CloseContentDirectoryAsync();
            Assert.That(session.IsClosed, Is.True);
            Assert.That(fx.ReservationHeld(), Is.False);
        });

        [Test]
        public Task Instance_ReleasedTwice_StillAllowsClose() => OverlayRegistrationFixture.WithAsync(async fx =>
        {
            using var natives = new Natives(fx);
            var session = natives.Register();
            var backend = new ContentDirectoryAssetBackend(session);
            var instance = (IBackendAsset)await backend.InstantiateAsync(ObjectKey, "Full", null, false, CancellationToken.None);

            backend.Release(instance);
            backend.Release(instance);

            Assert.That(Releases(fx.Log), Is.EqualTo(new[] { "overlay release" }));
            // native の回数だけでは、生存数が負になる誤りを見逃す。負の数は以後の close を全て拒む。
            Assert.That(session.CaptureRetention().LiveTokens, Is.Zero);
            await session.CloseAsync();
            Assert.That(session.IsClosed, Is.True);
            Assert.That(fx.ReservationHeld(), Is.False);
        });

        [Test]
        public Task FailedRelease_KeepsRegistrationUntilCloseRetry() => OverlayRegistrationFixture.WithAsync(async fx =>
        {
            using var natives = new Natives(fx);
            var session = natives.Register();
            var assets = NewAssets();
            assets.InstallContentDirectory(session);
            await assets.InstantiateContentAsync(ObjectKey, "Full");
            // 最初の解放と、1 回目の close の中の再試行が失敗する。
            natives.Overlay.FailReleaseCount = 2;

            assets.ReleaseAll();
            Assert.That(session.CaptureRetention().FailedCleanups, Is.EqualTo(1));

            var error = await CatchAsync(async () => await assets.CloseContentDirectoryAsync());
            Assert.That(error, Is.TypeOf<ContentDirectoryException>());
            Assert.That(((ContentDirectoryException)error!).Code, Is.EqualTo(ContentDirectoryFailureCode.OperationFailed));
            Assert.That(session.IsClosed, Is.False);
            Assert.That(assets.IsInstalledContentDirectory(session), Is.True, "close が失敗した登録を AssetManagement が捨てた");
            Assert.That(fx.Log.Any(x => x.EndsWith(" unregister", StringComparison.Ordinal)), Is.False, "解放が済む前に解除した");
            Assert.That(fx.ReservationHeld(), Is.True);

            await assets.CloseContentDirectoryAsync();
            Assert.That(Releases(fx.Log), Is.EqualTo(new[] { "overlay release" }));
            Assert.That(fx.Log.Where(x => x.EndsWith(" unregister", StringComparison.Ordinal)), Is.EqualTo(new[] { "overlay unregister", "base unregister" }));
            Assert.That(session.IsClosed, Is.True);
            Assert.That(assets.IsInstalledContentDirectory(session), Is.False);
            Assert.That(fx.ReservationHeld(), Is.False);
        });

        // ─── cache の key ───

        // 期待値は製品の key を作る処理から取らず、記録した書式（字は UTF-8 の Base64）を定数で置く。埋めるのは、実行ごとに変わる
        // directory の path・索引の digest と、Unity が決める LoadableObjectId の文字列だけ。
        private const string BasePrefixFormat = "directory:{0}:czMycmV2:U3RhbmRhbG9uZVdpbmRvd3M2NC1QbGF5ZXI=:";
        private const string OverlayPartFormat = "~overlay:{0}:czMyb3ZlcmxheS1idWlsZA==:";
        private const string UnitsPrefixFormat = "units:MjAyNjEyMDRUMDAwMDAwMDAwWi0wMTIzNDU2Nzg5YWJjZGVmMDEyMzQ1Njc4OWFiY2RlZg==:{0}:U3RhbmRhbG9uZVdpbmRvd3M2NC1QbGF5ZXI=:";
        private const string UnitPartFormat = "~unit:{0}:MjAyNjEyMDRUMDAwMDAwMDAwWi0wMTIzNDU2Nzg5YWJjZGVmMDEyMzQ1Njc4OWFiY2RlZi51LmNvbW1vbg==:";
        // logical key "ProbeState"、表現 "Full"、file の guid a1…01、local id 1001。
        private const string EntryFormat = "UHJvYmVTdGF0ZQ==:RnVsbA==:Object:YTEwMDAwMDAwMDAwMDAwMDAwMDAwMDAwMDAwMDAwMDE=:1001:{0}";

        [Test]
        public async Task ObjectKeyAndPrefix_MatchRecordedFormat()
        {
            var entry = OverlayRegistrationFixture.ObjectEntry(ObjectKey, "Full", BaseGuid, LocalId);
            var entryPart = string.Format(EntryFormat, Base64(entry.Object!.LoadableObjectId.ToString()));

            // 検証済みの base の path は、検証が持つ字のまま key に入る。大文字に畳むのは上書きと単位の path だけ。
            await OverlayRegistrationFixture.WithAsync(fx =>
            {
                var prefix = string.Format(BasePrefixFormat, Base64(fx.Verified.ContentPath));
                var baseNative = new ScriptedNative("base", fx.Log) { Root = fx.Root(OverlayRegistrationFixture.Revision, new[] { entry }) };
                var session = ContentDirectorySession.RegisterVerified(fx.Verified, baseNative);
                AssertKey(session, prefix, prefix + entryPart);
                return Task.CompletedTask;
            });

            await OverlayRegistrationFixture.WithAsync(fx =>
            {
                fx.Arrange(Array.Empty<BuildContentEntry>(), new[] { entry });
                var session = fx.Register();
                var prefix = string.Format(BasePrefixFormat, Base64(fx.Verified.ContentPath));
                AssertKey(session, prefix, prefix + string.Format(OverlayPartFormat, PathPart(fx.OverlayPath)) + entryPart);
                return Task.CompletedTask;
            });

            await UnitRegistrationFixture.WithAsync(fx =>
            {
                var session = fx.Register("common", "boot");
                var prefix = string.Format(UnitsPrefixFormat, Base64(fx.IndexSha));
                AssertKey(session, prefix,
                    prefix + string.Format(UnitPartFormat, PathPart(Path.Combine(fx.UnitRoot("common"), "content"))) + entryPart);
                return Task.CompletedTask;
            });
        }

        private static void AssertKey(ContentDirectorySession session, string prefix, string key)
        {
            try
            {
                var backend = new ContentDirectoryAssetBackend(session);
                Assert.That(backend.CachePrefix, Is.EqualTo(prefix));
                var actual = backend.GetObjectKey(ObjectKey, "Full");
                Assert.That(actual.Canonical, Is.EqualTo(key));
                Assert.That(actual.Type, Is.EqualTo(AssetType.Texture));
            }
            finally { DropRegistration(session); }
        }

        private static string Base64(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));

        // 上書きと単位の登録は path を full path にし、Windows では大文字に畳む（大小文字だけ違う別名を同じ登録と見るため）。
        private static string PathPart(string path)
        {
            var full = Path.GetFullPath(path);
            return Base64(Path.DirectorySeparatorChar == '\\' ? full.ToUpperInvariant() : full);
        }

        // ─── 停止と拒む順 ───

        [Test]
        public Task PlayStop_DoesNotWaitForPendingLoad() => OverlayRegistrationFixture.WithAsync(async fx =>
        {
            using var natives = new Natives(fx);
            var session = natives.Register();
            var assets = NewAssets();
            assets.InstallContentDirectory(session);
            var held = natives.Base.HoldScene();
            var pending = assets.LoadContentSceneAsync(SceneKey, "Full").AsTask();
            Assert.That(pending.IsCompleted, Is.False);

            // Application.quitting と同じ並び。native はまだ終わっていないので、待つ実装ならここから戻らないか、解除が済まない。
            assets.ReleaseAll();
            assets.CompleteContentDirectoryPlayStop();

            Assert.That(pending.IsCompleted, Is.False, "native の終わりより先に load が終わった");
            Assert.That(fx.Log.Where(x => x.EndsWith(" unregister", StringComparison.Ordinal)), Is.EqualTo(new[] { "overlay unregister", "base unregister" }));
            Assert.That(session.IsClosed, Is.True);
            Assert.That(assets.IsInstalledContentDirectory(session), Is.False);
            Assert.That(fx.ReservationHeld(), Is.False);

            held.Complete();
            Assert.That(await CatchAsync(() => pending), Is.TypeOf<ObjectDisposedException>());
            Assert.That(fx.Log.Contains("base unload-scene"), Is.False, "Play 停止の後に native の unload を起こした");
        });

        [Test]
        public Task DeferredActivation_StopAndCancellationComeFirst() => OverlayRegistrationFixture.WithAsync(async fx =>
        {
            using var natives = new Natives(fx);
            var session = natives.Register();
            var backend = new ContentDirectoryAssetBackend(session);
            var deferred = new SceneLoadOptions(activateOnLoad: false);
            var canceled = new CancellationToken(true);

            var invalid = await CatchAsync(async () => await backend.LoadSceneAsync(SceneKey, "Full", deferred, CancellationToken.None));
            Assert.That((invalid as ContentDirectoryException)?.Code, Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration));

            var canceledFirst = await CatchAsync(async () => await backend.LoadSceneAsync(SceneKey, "Full", deferred, canceled));
            Assert.That(canceledFirst, Is.InstanceOf<OperationCanceledException>());

            await session.CloseAsync();
            // 受付の停止は取消よりも先に出る。
            var stopped = await CatchAsync(async () => await backend.LoadSceneAsync(SceneKey, "Full", deferred, canceled));
            Assert.That((stopped as ContentDirectoryException)?.Code, Is.EqualTo(ContentDirectoryFailureCode.DirectoryNotRegistered));

            Assert.That(fx.Log.Any(x => x.EndsWith(" load-scene", StringComparison.Ordinal)), Is.False, "拒む要求で native を呼んだ");
        });

        // ─── 組み立て ───

        private static Runtime.AssetManagement.AssetManagement NewAssets(IContentSceneLoadObserver? observer = null)
            => new(new UnusedAddressables(), null, observer);

        // base に Scene を 1 つ持つ登録を install した AssetManagement。後始末の close まで成功する事も、全ての計測の test で見る。
        private static Task WithSceneAsync(Func<Runtime.AssetManagement.AssetManagement, ScriptedNative, List<string>, Task> body)
            => OverlayRegistrationFixture.WithAsync(async fx =>
            {
                using var natives = new Natives(fx);
                var session = natives.Register();
                var assets = NewAssets(new LogObserver(fx.Log));
                assets.InstallContentDirectory(session);

                await body(assets, natives.Base, fx.Log);

                await assets.CloseContentDirectoryAsync();
                Assert.That(session.IsClosed, Is.True);
                Assert.That(fx.ReservationHeld(), Is.False);
            });

        // 登録は process に 1 つなので、途中で落ちた test が残すと、後の test の登録が全て RevisionBusy になり、本当の失敗が埋もれる。
        // 生きている token や終わらない load が残っていても待たない口で外す。
        private static void DropRegistration(ContentDirectorySession session)
        {
            if (!session.IsClosed) session.CompletePlayStop();
        }

        private static bool IsNativeInterval(string line)
            => line == "base load-scene" || line.StartsWith("observe native-", StringComparison.Ordinal);

        private static IEnumerable<string> Releases(IEnumerable<string> log) => log.Where(x => x.EndsWith(" release", StringComparison.Ordinal));

        private static async Task<Exception?> CatchAsync(Func<Task> action)
        {
            try { await action(); }
            catch (Exception ex) { return ex; }
            return null;
        }

        /// <summary>base と上書きの 2 層の native と、その登録。残った登録と、作った GameObject は test の終わりに片付ける。</summary>
        private sealed class Natives : IDisposable
        {
            private readonly OverlayRegistrationFixture _fixture;
            private ContentDirectorySession? _session;

            internal Natives(OverlayRegistrationFixture fixture)
            {
                _fixture = fixture;
                Base = new ScriptedNative("base", fixture.Log)
                {
                    Root = fixture.Root(OverlayRegistrationFixture.Revision, new[]
                    {
                        OverlayRegistrationFixture.ObjectEntry("OnlyBase", "Full", BaseGuid, LocalId),
                        OverlayRegistrationFixture.SceneEntry(SceneKey, "Full", SceneGuid),
                    })
                };
                Overlay = new ScriptedNative("overlay", fixture.Log)
                {
                    Root = fixture.Root(OverlayRegistrationFixture.OverlayIdentity, new[]
                    {
                        OverlayRegistrationFixture.ObjectEntry(ObjectKey, "Full", OverlayGuid, LocalId),
                    }, fixture.Record())
                };
            }

            internal ScriptedNative Base { get; }
            internal ScriptedNative Overlay { get; }

            internal ContentDirectorySession Register()
                => _session = ContentDirectorySession.RegisterVerifiedWithOverlay(_fixture.Verified, Base, _fixture.OverlayPath,
                    OverlayRegistrationFixture.OverlayIdentity, Overlay);

            public void Dispose()
            {
                if (_session != null) DropRegistration(_session);
                Base.DestroyInstances();
                Overlay.DestroyInstances();
            }
        }

        /// <summary>解放の失敗・Scene の load の保留と失敗を test が決められる native。呼ばれた事を共通の log に「層 操作」で書く。</summary>
        private sealed class ScriptedNative : IContentNativeDirectory
        {
            private readonly string _name;
            private readonly List<string> _log;
            private readonly List<GameObject> _instances = new();
            private HeldScene? _held;

            internal ScriptedNative(string name, List<string> log) { _name = name; _log = log; }

            internal BuildContentRoot? Root { get; set; }
            internal int FailReleaseCount { get; set; }
            internal Exception? SceneFailure { get; set; }
            internal LoadSceneMode? LastSceneMode { get; private set; }

            /// <summary>以後の Scene の load を、返した物の <see cref="HeldScene.Complete"/> まで終わらせない。</summary>
            internal HeldScene HoldScene() => _held = new HeldScene();

            public bool Register(string path) { _log.Add(_name + " register"); return true; }
            public BuildContentRoot[] GetRoots() => new[] { Root! };
            public void Unregister() => _log.Add(_name + " unregister");

            public UniTask<IContentAssetToken> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object
                => throw new NotSupportedException();

            public UniTask<IContentSceneToken> LoadSceneAsync(BuildContentEntry entry, LoadSceneMode mode)
            {
                _log.Add(_name + " load-scene");
                LastSceneMode = mode;
                if (SceneFailure != null) return UniTask.FromException<IContentSceneToken>(SceneFailure);
                return _held != null ? _held.Task : UniTask.FromResult<IContentSceneToken>(new SceneToken());
            }

            public UniTask<IContentInstanceToken> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace)
            {
                var instance = new GameObject(_name + "-instance");
                _instances.Add(instance);
                return UniTask.FromResult<IContentInstanceToken>(new InstanceToken(instance));
            }

            public void Release(IContentAssetToken asset)
            {
                if (FailReleaseCount > 0)
                {
                    FailReleaseCount--;
                    _log.Add(_name + " release-failed");
                    throw new InvalidOperationException("fake release failure");
                }
                _log.Add(_name + " release");
            }

            public UniTask UnloadSceneAsync(IContentSceneToken scene)
            {
                _log.Add(_name + " unload-scene");
                ((SceneToken)scene).IsLoaded = false;
                return UniTask.CompletedTask;
            }

            internal void DestroyInstances()
            {
                foreach (var instance in _instances)
                    if (instance != null) UnityEngine.Object.DestroyImmediate(instance);
            }

            internal sealed class HeldScene
            {
                private readonly UniTaskCompletionSource<IContentSceneToken> _source = new();
                internal UniTask<IContentSceneToken> Task => _source.Task;
                internal void Complete() => _source.TrySetResult(new SceneToken());
            }

            private sealed class SceneToken : IContentSceneToken
            {
                public bool IsLoaded { get; internal set; } = true;
                public string Name => "scripted-scene";
                public GameObject[] GetRootGameObjects() => Array.Empty<GameObject>();
            }

            private sealed class InstanceToken : IContentInstanceToken
            {
                internal InstanceToken(GameObject instance) => Instance = instance;
                public GameObject? Instance { get; }
                public UnityEngine.Object? Asset => Instance;
                public bool IsValid => Instance != null;
            }
        }

        private sealed class LogObserver : IContentSceneLoadObserver, IContentSceneLoadObservation
        {
            private readonly List<string> _log;
            internal LogObserver(List<string> log) => _log = log;
            public IContentSceneLoadObservation? Begin() => this;
            public void GateAcquired() => _log.Add("observe gate");
            public void NativeStarted() => _log.Add("observe native-started");
            public void NativeEnded() => _log.Add("observe native-ended");
            public void Ended() => _log.Add("observe ended");
            public void Completed(string sceneIdentity, ContentSceneLoadOutcome outcome) => _log.Add("observe completed " + sceneIdentity + " " + outcome);
        }

        // この test の load は全て directory を通る。Addressables へ落ちたら、その場で失敗させる。
        private sealed class UnusedAddressables : IAssetBackend
        {
            public UniTask<IBackendAsset> LoadAssetAsync<T>(string address, CancellationToken ct) where T : UnityEngine.Object => throw new NotSupportedException();
            public IBackendAsset LoadAssetSync<T>(string address) where T : UnityEngine.Object => throw new NotSupportedException();
            public UniTask<IBackendScene> LoadSceneAsync(string address, SceneLoadOptions options, CancellationToken ct) => throw new NotSupportedException();
            public UniTask UnloadSceneAsync(IBackendScene scene, CancellationToken ct) => throw new NotSupportedException();
            public UniTask<IBackendInstance> InstantiateAsync(string address, Transform? parent, bool worldSpace, CancellationToken ct) => throw new NotSupportedException();
            public void Release(IBackendAsset asset) => throw new NotSupportedException();
        }
    }
}
