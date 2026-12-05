#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.ContentResolution;
using UnityEngine;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>
    /// 要求の時点の追加の単体 test の組み立て: 単位の列の session（fake の native）、実物の AssetManagement、取得元の包み、供給、route。
    /// boot の native だけは Scene の load を signal で止められる（追加の待ちと発行中の native の処理を作るため）。
    /// </summary>
    internal sealed class UnitDemandHarness
    {
        private readonly List<UnityEngine.Object> _textures = new();

        private UnitDemandHarness(UnitRegistrationFixture fixture) { Fixture = fixture; Origin = new GatedOrigin(ContentOrigins.Directory("o", fixture.Origin)); }

        internal UnitRegistrationFixture Fixture { get; }
        internal GatedOrigin Origin { get; }
        internal GatedNative Boot { get; private set; } = null!;
        internal ContentDirectorySession Session { get; private set; } = null!;
        internal AssetManagement Assets { get; private set; } = null!;
        internal ContentUnitSupply Supply { get; private set; } = null!;
        internal RegisteredDirectoryRoute Route { get; private set; } = null!;
        internal List<string> Log => Fixture.Log;

        /// <summary>fixture の後に呼ぶ: textures の factory を付ける（loader の load が Texture を返すため）。</summary>
        internal static UnitDemandHarness For(UnitRegistrationFixture fixture)
        {
            var harness = new UnitDemandHarness(fixture);
            foreach (var native in fixture.Natives.Values)
                native.TextureFactory = () => { var texture = new Texture2D(1, 1); harness._textures.Add(texture); return texture; };
            harness.Boot = new GatedNative(fixture.Natives["boot"]);
            return harness;
        }

        internal IContentNativeDirectory BackendFor(string name) => name == "boot" ? Boot : Fixture.Natives[name];

        /// <summary>組を登録して AssetManagement に install し、供給を付けて route を組む。</summary>
        internal void Start(string[] bootstrap, Action<Action>? postToMain = null, bool attachSupply = true, long budget = 1024 * 1024)
        {
            Session = ContentDirectorySession.RegisterVerifiedUnits(Fixture.Verify(bootstrap), BackendFor);
            Assets = new AssetManagement();
            Assets.InstallContentDirectory(Session);
            if (attachSupply)
            {
                Supply = new ContentUnitSupply(Session, new[] { new ContentAcquisitionOrigin(Origin, ContentOriginTrust.AcceptDeclared) },
                    Fixture.Store, Fixture.IndexSha, budget, postToMain);
                Session.AttachUnitSupply(Supply);
            }
            Assert.That(RegisteredDirectoryRoute.TryCreate(Session, Assets, out var route, out var reason), Is.True, reason);
            Route = route!;
        }

        internal ContentRequestLoader Loader => Route.Loader;

        internal static ContentRequest Scene(string key) => new(key, ContentKind.Scene, "Full");
        internal static ContentRequest Asset(string key) => new(key, ContentKind.Object, "Full");

        internal async Task<ContentCandidate> CandidateAsync(ContentRequest request)
        {
            var found = await Route.UnitsProvider!.FindAsync(request, CancellationToken.None);
            Assert.That(found.Status, Is.EqualTo(ContentAvailabilityStatus.Available), found.Reason);
            return found.Candidate!;
        }

        internal Task PrepareAsync(ContentCandidate candidate, CancellationToken token = default)
            => Route.UnitsProvider!.PrepareAsync(candidate, Assets, token).AsTask();

        internal bool CanDelete(string unit)
        {
            var content = Path.Combine(Fixture.UnitRoot(unit), "content");
            if (!ContentRevisionGate.TryAcquireDelete(UnitRegistrationFixture.Identity(unit), UnitRegistrationFixture.Target, content, out var lease, out _))
                return false;
            lease!.Dispose();
            return true;
        }

        internal int Count(string line) => Log.Count(x => x == line);

        /// <summary>session を close する（明示 close。止めた session でも層の解除まで進む）。</summary>
        internal async Task CloseAsync()
        {
            if (Assets != null && Assets.IsInstalledContentDirectory(Session)) await Assets.CloseContentDirectoryAsync();
        }

        internal void DestroyTextures()
        {
            foreach (var texture in _textures) if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
        }

        internal static async Task WithAsync(Func<UnitDemandHarness, Task> body, IReadOnlyList<string>? acquire = null)
        {
            await UnitRegistrationFixture.WithAsync(async fixture =>
            {
                var harness = For(fixture);
                try { await body(harness); }
                finally
                {
                    harness.Origin.ReleaseAll();
                    harness.Boot.Release();
                    try { await harness.CloseAsync(); }
                    catch (Exception) { /* 失敗の経路の test は自分で後始末の結果を確かめる。 */ }
                    // 途中で落ちた test が token を残しても、次の test の登録を塞がない（Play 停止と同じく token を待たずに解除する）。
                    if (harness.Session != null && !harness.Session.IsClosed) harness.Session.CompletePlayStop();
                    harness.DestroyTextures();
                }
            }, acquire);
        }
    }

    /// <summary>boot の native。Scene の load を <see cref="Hold"/> の後は signal（<see cref="Release"/>）まで終えない（発行中の native の処理を作る）。</summary>
    internal sealed class GatedNative : IContentNativeDirectory
    {
        private readonly OverlayRegistrationFixture.LayerNative _inner;
        private UniTaskCompletionSource? _gate;

        internal GatedNative(OverlayRegistrationFixture.LayerNative inner) => _inner = inner;

        internal void Hold() => _gate = new UniTaskCompletionSource();
        internal void Release() { var gate = _gate; _gate = null; gate?.TrySetResult(); }

        public bool Register(string path) => _inner.Register(path);
        public BuildContentRoot[] GetRoots() => _inner.GetRoots();
        public void Unregister() => _inner.Unregister();
        public UniTask<IBackendAsset> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object => _inner.LoadObjectAsync<T>(entry);
        public UniTask<IBackendInstance> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace) => _inner.InstantiateAsync(entry, parent, worldSpace);
        public void Release(IBackendAsset asset) => _inner.Release(asset);
        public UniTask UnloadSceneAsync(IBackendScene scene) => _inner.UnloadSceneAsync(scene);

        public UniTask<IBackendScene> LoadSceneAsync(BuildContentEntry entry, SceneLoadOptions options)
        {
            var gate = _gate;
            return gate == null ? _inner.LoadSceneAsync(entry, options) : WaitThenLoad(gate, entry, options);
        }

        private async UniTask<IBackendScene> WaitThenLoad(UniTaskCompletionSource gate, BuildContentEntry entry, SceneLoadOptions options)
        {
            await gate.Task;
            return await _inner.LoadSceneAsync(entry, options);
        }
    }

    /// <summary>
    /// 照会（単位の identity）と開いた相対 path（`&lt;identity&gt;/&lt;path&gt;`）を記録し、条件に当たる最初の open を signal まで止める取得元の包み。
    /// 止めた open は取得の token の取消でも抜ける（供給の停止で取得が止まる経路を通すため）。
    /// </summary>
    internal sealed class GatedOrigin : IContentOrigin
    {
        private readonly IContentOrigin _inner;
        private readonly object _sync = new();
        private Func<string, bool>? _match;
        private TaskCompletionSource<bool>? _blocked;
        private TaskCompletionSource<bool>? _release;

        internal GatedOrigin(IContentOrigin inner) => _inner = inner;

        public string Id => _inner.Id;
        internal List<string> Queries { get; } = new();
        internal List<string> Opened { get; } = new();

        internal string[] OpenedSnapshot() { lock (_sync) return Opened.ToArray(); }

        /// <summary>条件に当たる次の open を止める。返す task はその open が止まった時に終わる。</summary>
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
            lock (_sync) Queries.Add(query.Revision ?? "(head)");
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
            private readonly GatedOrigin _owner;
            private readonly string _prefix;
            private readonly IContentArtifactSource _inner;
            internal Source(GatedOrigin owner, string prefix, IContentArtifactSource inner) { _owner = owner; _prefix = prefix; _inner = inner; }

            public async Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                var path = _prefix + "/" + relativePath;
                lock (_owner._sync) _owner.Opened.Add(path);
                await _owner.WaitIfBlocked(path, cancellationToken);
                return await _inner.OpenReadAsync(relativePath, cancellationToken);
            }

            public void Dispose() => _inner.Dispose();
        }
    }
}
