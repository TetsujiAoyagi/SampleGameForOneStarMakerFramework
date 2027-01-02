#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Tests.AssetManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Bootstrap
{
    /// <summary>
    /// 1 回の起動の Content Directory の持ち主: 構成の決定と同時の封じ、登録の失敗の後始末、Play 停止の後の終端。
    /// native は偽物で、登録・解除の回数を数える。AssetManagement と revision の予約は実物。
    /// </summary>
    public sealed class ContentDirectoryStartupTests
    {
        private const string Target = "StandaloneWindows64-Player";

        private string _path = "";
        private string _identity = "";
        private BuildContentRoot _root = null!;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), "osm-cds", Guid.NewGuid().ToString("N").Substring(0, 10));
            Directory.CreateDirectory(_path);
            // test ごとに変える: 解除に失敗した登録は identity の OS の lease を持ち続けるので、同じ identity だと後の test の予約の検査が偽の失敗になる。
            _identity = "startup-" + Guid.NewGuid().ToString("N");
            _root = ScriptableObject.CreateInstance<BuildContentRoot>();
            _root.Initialize(_identity, Target, Array.Empty<BuildContentEntry>());
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_root);
            Directory.Delete(_path, true);
        }

        [Test]
        public void Begin_Directory_SealsAddressables()
        {
            var assets = new Runtime.AssetManagement.AssetManagement(new FakeAssetBackend());
            var startup = Begin(assets, new Dictionary<string, string>
            {
                ["content:runtimeMode"] = "directory", ["content:directoryPath"] = _path,
                ["content:buildIdentity"] = _identity, ["content:representation"] = "Full", ["content:firstScene"] = "Title",
            });

            Assert.That(startup.IsDirectory, Is.True);
            Assert.That(startup.BuildIdentity, Is.EqualTo(_identity));
            Assert.That(startup.Representation, Is.EqualTo("Full"));
            Assert.That(startup.FirstScene, Is.EqualTo("Title"));
            Assert.That(startup.Session, Is.Null, "登録はまだしない");
            Assert.Throws<InvalidOperationException>(() => assets.LoadAppAssetSync<TextAsset>(AssetKey.FromAddress("sealed")));
        }

        [Test]
        public void Begin_Addressables_LeavesAddressablesOpen()
        {
            var asset = new TextAsset("open");
            try
            {
                var assets = new Runtime.AssetManagement.AssetManagement(new LifetimeBackend { SyncLoad = () => new LifetimeAsset(asset) });
                var startup = Begin(assets, new Dictionary<string, string> { ["content:runtimeMode"] = "addressables" });

                Assert.That(startup.IsDirectory, Is.False);
                Assert.That(assets.LoadAppAssetSync<TextAsset>(AssetKey.FromAddress("open")).Value, Is.SameAs(asset));
                assets.ReleaseAll();
            }
            finally { UnityEngine.Object.DestroyImmediate(asset); }
        }

        [Test]
        public async Task Register_Success_OwnsTheSessionAndCloseReleasesIt()
        {
            var native = new CountingNative(_root);
            var assets = new Runtime.AssetManagement.AssetManagement(new FakeAssetBackend());
            var startup = CreateStartup();

            await RegisterAsync(startup, assets, native);
            Assert.That(assets.IsInstalledContentDirectory(startup.Session!), Is.True);

            await startup.CloseAsync(assets);
            Assert.That(startup.Session, Is.Null);
            Assert.That(native.Unregisters, Is.EqualTo(1));
            AssertNotReserved();
        }

        [Test]
        public async Task Register_InstallFailure_UnregistersAndKeepsTheOriginal()
        {
            var native = new CountingNative(_root);
            var startup = CreateStartup();

            var failure = await CatchAsync(RegisterAsync(startup, await AssetsWithAnotherDirectoryAsync(), native));

            Assert.That(failure, Is.TypeOf<InvalidOperationException>());
            Assert.That(failure!.Message, Is.EqualTo("A content directory session is already installed."));
            Assert.That(native.Registers, Is.EqualTo(1));
            Assert.That(native.Unregisters, Is.EqualTo(1));
            Assert.That(startup.Session, Is.Null);
            AssertNotReserved();
        }

        [Test]
        public async Task Register_InstallAndCloseFailure_KeepsTheOriginalAndLogs()
        {
            var native = new CountingNative(_root) { FailUnregister = true };
            var startup = CreateStartup();
            var assets = await AssetsWithAnotherDirectoryAsync();
            LogAssert.Expect(LogType.Error, new Regex(@"^\[AppInit\] Content directory cleanup after install failure failed: "));
            try
            {
                var failure = await CatchAsync(RegisterAsync(startup, assets, native));

                Assert.That(failure, Is.TypeOf<InvalidOperationException>());
                Assert.That(failure!.Message, Is.EqualTo("A content directory session is already installed."));
                Assert.That(native.Unregisters, Is.EqualTo(1));
                Assert.That(startup.Session, Is.Null);
            }
            finally { ForgetReservation(); }
        }

        [Test]
        public async Task Register_AfterPlayStop_DoesNotTouchNative()
        {
            var native = new CountingNative(_root);
            var assets = new Runtime.AssetManagement.AssetManagement(new FakeAssetBackend());
            var startup = CreateStartup();
            startup.CompletePlayStop(assets);
            try
            {
                var failure = await CatchAsync(RegisterAsync(startup, assets, native));

                Assert.That(failure, Is.InstanceOf<OperationCanceledException>());
                Assert.That(native.Registers, Is.Zero);
                Assert.That(startup.Session, Is.Null);
                AssertNotReserved();
            }
            finally { assets.CompleteContentDirectoryPlayStop(); }
        }

        private static ContentDirectoryStartup Begin(Runtime.AssetManagement.AssetManagement assets, Dictionary<string, string> values)
            => ContentDirectoryStartup.Begin(new AppConfig(new IConfigProvider[] { new Values(values) }),
                new ContentDirectoryStartupContext(true, false, null, Path.GetTempPath()), assets);

        private ContentDirectoryStartup CreateStartup()
            => new(new ContentDirectoryStartupConfiguration(_path, _identity, "Full", string.Empty, _ => null));

        private static UniTask RegisterAsync(ContentDirectoryStartup startup, IAssetManagement assets, IContentNativeDirectory native)
            => startup.RegisterAsync(assets, _ => native, (_, _, _, _, _) => throw new NotSupportedException(), CancellationToken.None);

        /// <summary>install を失敗させる AssetManagement。別の directory を持ったままにし、その登録の予約だけを返しておく（予約は process に 1 つ）。</summary>
        private async Task<Runtime.AssetManagement.AssetManagement> AssetsWithAnotherDirectoryAsync()
        {
            var assets = new Runtime.AssetManagement.AssetManagement(new FakeAssetBackend());
            var other = CreateStartup();
            await RegisterAsync(other, assets, new CountingNative(_root));
            other.Session!.CompletePlayStop();
            return assets;
        }

        private void AssertNotReserved()
        {
            Assert.That(ContentRevisionGate.TryAcquireDelete(_identity, Target, _path, out var lease, out var rejection), Is.True,
                "revision の予約が残っている: " + rejection);
            lease!.Dispose();
        }

        /// <summary>解除に失敗した登録は予約を持ち続ける契約で、この test からは session に届かない。後の test の登録を塞がないように台帳から外す。</summary>
        private static void ForgetReservation()
            => typeof(ContentRevisionGate).GetField("_registration", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, null);

        private static async Task<Exception?> CatchAsync(UniTask task)
        {
            try { await task; }
            catch (Exception exception) { return exception; }
            return null;
        }

        private sealed class Values : IConfigProvider
        {
            private readonly Dictionary<string, string> _values;
            internal Values(Dictionary<string, string> values) => _values = values;
            public void Load(Dictionary<string, string> store) { foreach (var pair in _values) store[pair.Key] = pair.Value; }
        }

        private sealed class CountingNative : IContentNativeDirectory
        {
            private readonly BuildContentRoot _root;
            internal CountingNative(BuildContentRoot root) => _root = root;
            internal int Registers { get; private set; }
            internal int Unregisters { get; private set; }
            internal bool FailUnregister { get; set; }

            public bool Register(string path)
            {
                Registers++;
                return true;
            }

            public BuildContentRoot[] GetRoots() => new[] { _root };

            public void Unregister()
            {
                Unregisters++;
                if (FailUnregister) throw new InvalidOperationException("startup: unregister failed");
            }

            public UniTask<IContentAssetToken> LoadObjectAsync<T>(BuildContentEntry entry) where T : UnityEngine.Object
                => throw new NotSupportedException();
            public UniTask<IContentSceneToken> LoadSceneAsync(BuildContentEntry entry, LoadSceneMode mode) => throw new NotSupportedException();
            public UniTask UnloadSceneAsync(IContentSceneToken scene) => throw new NotSupportedException();
            public UniTask<IContentInstanceToken> InstantiateAsync(BuildContentEntry entry, Transform? parent, bool worldSpace)
                => throw new NotSupportedException();
            public void Release(IContentAssetToken asset) => throw new NotSupportedException();
        }
    }
}
