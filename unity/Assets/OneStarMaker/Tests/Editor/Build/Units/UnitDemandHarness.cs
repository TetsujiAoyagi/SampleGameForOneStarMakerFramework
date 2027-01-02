#nullable enable

using System;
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
using UnityEngine;
using UnityEngine.SceneManagement;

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

        /// <summary>boot 以外の単位の native の登録の時に、単位の名前で呼ぶ（区間の中で時計を進めるため）。</summary>
        internal Action<string>? OnRegister { get; set; }

        internal IContentNativeDirectory BackendFor(string name)
            => name == "boot" ? Boot : new HookedNative(Fixture.Natives[name], () => OnRegister?.Invoke(name));

        /// <summary>組を登録して AssetManagement に install し、供給を付けて route を組む。</summary>
        /// <param name="clock">供給の段の時刻の時計（ms）。null なら製品の既定（Stopwatch）。</param>
        /// <param name="origins">供給の取得元の列。null なら <see cref="Origin"/> だけ。</param>
        internal void Start(string[] bootstrap, Action<Action>? postToMain = null, bool attachSupply = true, long budget = 1024 * 1024,
            Func<long>? clock = null, IReadOnlyList<IContentOrigin>? origins = null)
        {
            Session = ContentDirectorySession.RegisterVerifiedUnits(Fixture.Verify(bootstrap), BackendFor);
            Assets = new AssetManagement();
            Assets.InstallContentDirectory(Session);
            if (attachSupply)
            {
                Supply = new ContentUnitSupply(Session, (origins ?? new IContentOrigin[] { Origin })
                        .Select(x => new ContentAcquisitionOrigin(x, ContentOriginTrust.AcceptDeclared)).ToArray(),
                    Fixture.Store, Fixture.IndexSha, budget, postToMain, clock);
                Session.AttachUnitSupply(Supply);
            }
            Assert.That(RegisteredDirectoryRoute.TryCreate(Session, Assets, out var route, out var reason), Is.True, reason);
            Route = route!;
        }

        internal ContentRequestLoader Loader => Route.Loader;

        /// <summary>
        /// 要求の組の失敗が書く人が読む行（error。HANDOFF S4-3b-4 の S1）を、test の中で <paramref name="count"/> 回だけ予期する
        /// （予期しない error は test runner が失敗にする）。
        /// </summary>
        /// <summary>進まない時計（供給の進みの行を出さない。main thread への渡しの数を test が数える時に使う）。</summary>
        internal static readonly Func<long> FrozenClock = () => 1000;

        /// <summary>
        /// 供給の main thread への渡し口の包み。最初の 1 回（最初の要求の組の始まりの行）は作った thread の context へそのまま渡し、
        /// 以後を <paramref name="handler"/> へ渡す（区間の受け渡しを数える test が、始まりの行を区間と取り違えないため）。
        /// 進みの行を出さないよう <see cref="FrozenClock"/> と組で使い、先読みはしない。
        /// </summary>
        internal static Action<Action> AfterStartLine(Action<Action> handler)
        {
            var context = SynchronizationContext.Current!;
            var seen = 0;
            return action =>
            {
                if (Interlocked.Increment(ref seen) == 1) { context.Post(_ => action(), null); return; }
                handler(action);
            };
        }

        internal static Task FlushMainAsync()
        {
            // 先に main thread の context へ渡した継続（供給の log の行）は、この印より前に走る。
            var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            SynchronizationContext.Current!.Post(_ => done.TrySetResult(true), null);
            return done.Task;
        }

        internal static void ExpectRequestFailureLine(int count = 1)
        {
            for (var i = 0; i < count; i++)
                UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(@"^\[ContentUnits\] Unit request failed \(batch "));
        }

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

        internal static async Task WithAsync(Func<UnitDemandHarness, Task> body, IReadOnlyList<string>? acquire = null, bool withU3 = false,
            bool withPair = false)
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
            }, acquire, null, withU3, withPair);
        }
    }

    /// <summary>単位の native の包み。登録の時に hook を呼んでから中身へ渡す（他は中身のまま）。</summary>
    internal sealed class HookedNative : IContentNativeDirectory
    {
        private readonly IContentNativeDirectory _inner;
        private readonly Action _onRegister;

        internal HookedNative(IContentNativeDirectory inner, Action onRegister) { _inner = inner; _onRegister = onRegister; }

        public bool Register(string path) { _onRegister(); return _inner.Register(path); }
        public BuildContentRoot[] GetRoots() => _inner.GetRoots();
        public void Unregister() => _inner.Unregister();
        public UniTask<IContentAssetToken> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object => _inner.LoadObjectAsync<T>(entry);
        public UniTask<IContentInstanceToken> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace) => _inner.InstantiateAsync(entry, parent, worldSpace);
        public void Release(IContentAssetToken asset) => _inner.Release(asset);
        public UniTask UnloadSceneAsync(IContentSceneToken scene) => _inner.UnloadSceneAsync(scene);
        public UniTask<IContentSceneToken> LoadSceneAsync(BuildContentEntry entry, LoadSceneMode mode) => _inner.LoadSceneAsync(entry, mode);
    }

    /// <summary>test が進める時計（ms）。worker の thread からも読む。</summary>
    internal sealed class ManualClock
    {
        private long _now = 1000;
        internal long Now => Interlocked.Read(ref _now);
        internal void Advance(long ms) => Interlocked.Add(ref _now, ms);
    }

    /// <summary>
    /// 供給の log を、どの thread で書かれても受けて、書かれた thread が main thread かと一緒に残す。既定は組の終わりの機械の行
    /// （<c>[ContentUnits] supply batch=</c>）だけで、始まり・待ち・進みの行（<c>supply start</c>・<c>supply wait</c>・<c>supply progress</c>）と
    /// 人が読む失敗の行（<c>[ContentUnits] Unit </c>）は、頭の印を渡した時だけ受ける。行の数を待つ口は signal で起きる（時間で待たない）。
    /// </summary>
    internal sealed class SupplyLogCapture : IDisposable
    {
        internal const string Prefix = "[ContentUnits] supply ";
        internal const string EndPrefix = Prefix + "batch=";
        private readonly object _sync = new();
        private readonly string[] _prefixes;
        private readonly int _mainThread = Thread.CurrentThread.ManagedThreadId;
        private readonly List<(string Line, LogType Type, bool OnMain)> _lines = new();
        private readonly List<(int Count, TaskCompletionSource<bool> Reached)> _waits = new();

        internal SupplyLogCapture(params string[] prefixes)
        {
            _prefixes = prefixes.Length == 0 ? new[] { EndPrefix } : prefixes;
            Application.logMessageReceivedThreaded += OnLog;
        }

        internal IReadOnlyList<(string Line, LogType Type, bool OnMain)> Lines { get { lock (_sync) return _lines.ToArray(); } }

        /// <summary>行が <paramref name="count"/> 行以上になった時に終わる。</summary>
        internal Task WaitForAsync(int count)
        {
            lock (_sync)
            {
                if (_lines.Count >= count) return Task.CompletedTask;
                var reached = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                _waits.Add((count, reached));
                return reached.Task;
            }
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (!_prefixes.Any(x => condition.StartsWith(x, StringComparison.Ordinal))) return;
            List<TaskCompletionSource<bool>> done;
            lock (_sync)
            {
                _lines.Add((condition, type, Thread.CurrentThread.ManagedThreadId == _mainThread));
                done = _waits.Where(x => _lines.Count >= x.Count).Select(x => x.Reached).ToList();
                _waits.RemoveAll(x => _lines.Count >= x.Count);
            }
            foreach (var reached in done) reached.TrySetResult(true);
        }

        public void Dispose() => Application.logMessageReceivedThreaded -= OnLog;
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
        public UniTask<IContentAssetToken> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object => _inner.LoadObjectAsync<T>(entry);
        public UniTask<IContentInstanceToken> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace) => _inner.InstantiateAsync(entry, parent, worldSpace);
        public void Release(IContentAssetToken asset) => _inner.Release(asset);
        public UniTask UnloadSceneAsync(IContentSceneToken scene) => _inner.UnloadSceneAsync(scene);

        public UniTask<IContentSceneToken> LoadSceneAsync(BuildContentEntry entry, LoadSceneMode mode)
        {
            var gate = _gate;
            return gate == null ? _inner.LoadSceneAsync(entry, mode) : WaitThenLoad(gate, entry, mode);
        }

        private async UniTask<IContentSceneToken> WaitThenLoad(UniTaskCompletionSource gate, BuildContentEntry entry, LoadSceneMode mode)
        {
            await gate.Task;
            return await _inner.LoadSceneAsync(entry, mode);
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

        internal void ReleaseAll()
        {
            lock (_sync)
            {
                _match = null;
                _release?.TrySetResult(true);
                foreach (var gate in _gates) gate.Release();
            }
        }

        private readonly List<OpenGate> _gates = new();

        /// <summary>
        /// 条件に当たる最初の open を、返す gate の <see cref="OpenGate.Release"/> まで止める（他の gate と独立に、いくつでも置ける）。
        /// 止めた open は取得の token の取消でも抜ける。
        /// </summary>
        internal OpenGate Gate(Func<string, bool> match)
        {
            var gate = new OpenGate(match);
            lock (_sync) _gates.Add(gate);
            return gate;
        }

        /// <summary>独立に止めて放せる open の gate 1 つ。</summary>
        internal sealed class OpenGate
        {
            private readonly TaskCompletionSource<bool> _blocked = new(TaskCreationOptions.RunContinuationsAsynchronously);
            private readonly TaskCompletionSource<bool> _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

            internal OpenGate(Func<string, bool> match) => Match = match;

            internal Func<string, bool> Match { get; }
            internal bool Used { get; set; }
            /// <summary>当たった open が止まった時に終わる。</summary>
            internal Task Blocked => _blocked.Task;
            internal bool IsBlocked => _blocked.Task.IsCompleted;
            internal Task ReleaseTask => _release.Task;
            internal void MarkBlocked() => _blocked.TrySetResult(true);
            internal void Release() => _release.TrySetResult(true);
        }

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
                var gate = _gates.FirstOrDefault(x => !x.Used && x.Match(path));
                if (gate != null)
                {
                    gate.Used = true;
                    gate.MarkBlocked();
                    release = gate.ReleaseTask;
                }
                else
                {
                    if (_match == null || !_match(path)) return;
                    _match = null;
                    _blocked!.TrySetResult(true);
                    release = _release!.Task;
                }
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
