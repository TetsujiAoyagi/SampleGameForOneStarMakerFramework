#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.ContentResolution;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 実体の供給元の口（<see cref="ISceneBodySource"/>）と、段の実行の間の約束。供給元はこの test の中で書いた物で、load ごとに別の
    /// 実体を返す。Director は、供給元の種類を知らずに、読めた実体へ返す。
    /// </summary>
    [TestFixture]
    public sealed class SceneBodySourceTests : SceneDirectorTestBase
    {
        private BodySource _source = null!;
        private SceneDirector _director = null!;

        private IScenes Scenes => _director;

        [SetUp]
        public void SetUpDirector()
        {
            _source = new BodySource();
            var resource = SceneTestHelper.CreateSceneResource("A");
            CreatedSOs.Add(resource);
            Map = SceneTestHelper.CreateSceneResourceMap(resource);
            CreatedSOs.Add(Map);
            _director = new SceneDirector(Factory, UICommon, Map, new FakeLoadingDisplay(), AssetManagement, string.Empty, false, _source);
        }

        [TearDown]
        public void DisposeDirector() => _director.Dispose();

        [UnityTest]
        public IEnumerator Unload_GoesToTheBodyOfItsOwnLoad_AlsoOnRetry() => UniTask.ToCoroutine(async () =>
        {
            var first = await Scenes.Add("A");
            var firstBody = _source.Bodies[0];
            firstBody.UnloadFailure = new InvalidOperationException("body unload fault");
            LogAssert.Expect(LogType.Exception, new Regex("body unload fault"));

            Exception? removal = null;
            try
            {
                await Scenes.Remove(first);
            }
            catch (Exception ex)
            {
                removal = ex;
            }

            Assert.That(removal, Is.InstanceOf<SceneReleaseFailedException>());
            Assert.That(firstBody.Unloads, Is.EqualTo(1));

            firstBody.UnloadFailure = null;
            Assert.That(await Scenes.RetryRelease(first), Is.True);
            Assert.That(firstBody.Unloads, Is.EqualTo(2), "やり直しも、読んだ時と同じ実体を返す");

            var second = await Scenes.Add("A");
            Assert.That(_source.Bodies, Has.Count.EqualTo(2), "次の個体は、自分の実体を読む");
            var secondBody = _source.Bodies[1];
            Assert.That(secondBody.Unloads, Is.Zero);

            await Scenes.Remove(second);
            Assert.That((firstBody.Unloads, secondBody.Unloads), Is.EqualTo((2, 1)), "前の個体の実体には触れない");
        });

        /// <summary>閉鎖は実体を返さない（直後の AssetManagement.ReleaseAll が片付ける）。</summary>
        [UnityTest]
        public IEnumerator ClosingAfterReady_DoesNotUnloadTheBody() => UniTask.ToCoroutine(async () =>
        {
            var instance = await Scenes.Add("A");

            _director.Dispose();

            Assert.That((await instance.WhenEnded).Reason, Is.EqualTo(SceneEndReason.DirectorClosed));
            for (var frame = 0; frame < 3; frame++)
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            Assert.That(_source.Bodies[0].Unloads, Is.Zero);
        });

        [UnityTest]
        public IEnumerator RootsFailure_ReturnsTheBodyOnce_WithItsRecord([Values(false, true)] bool canceled) => UniTask.ToCoroutine(async () =>
        {
            Exception fault = canceled ? new OperationCanceledException("roots fault") : new InvalidOperationException("roots fault");
            var record = NewRecord();
            ContentLoadRecord? seenWhileUnloading = null;
            _source.OnCreated = body =>
            {
                body.Record = record;
                body.RootsFailure = fault;
                body.OnUnload = () => seenWhileUnloading = _director.GetContentLoadRecord("A");
            };
            LogAssert.Expect(LogType.Exception, new Regex("roots fault"));

            var failure = await NotReadyAsync(Scenes.Add("A"));

            Assert.That(failure.End.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(failure.End.Failure, Is.SameAs(fault), "取消の例外でも、作り直さずに元の例外を渡す");
            Assert.That(_source.Bodies, Has.Count.EqualTo(1));
            Assert.That(_source.Bodies[0].Unloads, Is.EqualTo(1));
            Assert.That(seenWhileUnloading, Is.SameAs(record), "返している間も、読んだ時の記録が読める");
        });

        /// <summary>load と根の取得の間、根の取得と次の段の間で frame を待たない。Add が戻った時に、次の段が済んでいる事で見る。</summary>
        [UnityTest]
        public IEnumerator SynchronousLoad_StartsTheNextStageWithoutWaiting() => UniTask.ToCoroutine(async () =>
        {
            var request = Scenes.Add("A");

            Assert.That(_source.Bodies, Has.Count.EqualTo(1));
            Assert.That(Factory.GetCreated("A").LoadedCalled, Is.True, "Add が戻った時に、OnLoaded が済んでいる");
            await request;
        });

        private static ContentLoadRecord NewRecord()
        {
            const string provider = "body-source-test";
            var identity = new ContentIdentity("set", "r1", "StandaloneWindows64-Player", new string('d', 64));
            var candidate = new ContentCandidate(provider, ContentSourceKind.ContentDirectory, "A", ContentKind.Scene, "Full", identity,
                null, ContentAcceptanceBasis.VerifiedDigest, ContentLoadPath.ContentDirectory);
            return new ContentLoadRecord(new ContentRequest("A", ContentKind.Scene, "Full"), candidate, Array.Empty<ProviderProbe>(),
                "Scene(A)", ContentTraceability.Traceable, sourceBindingVerified: true);
        }

        /// <summary>load のたびに新しい実体を作り、同期に返す。</summary>
        private sealed class BodySource : ISceneBodySource
        {
            internal List<Body> Bodies { get; } = new();

            internal Action<Body>? OnCreated { get; set; }

            public UniTask<ISceneBody> Load(string identity, SceneResource resource, int priority)
            {
                var body = new Body();
                OnCreated?.Invoke(body);
                Bodies.Add(body);
                return UniTask.FromResult<ISceneBody>(body);
            }
        }

        private sealed class Body : ISceneBody
        {
            public ContentLoadRecord? Record { get; internal set; }

            internal Exception? RootsFailure { get; set; }

            internal Exception? UnloadFailure { get; set; }

            internal Action? OnUnload { get; set; }

            internal int Unloads { get; private set; }

            public GameObject[] GetRoots() => RootsFailure != null ? throw RootsFailure : Array.Empty<GameObject>();

            public UniTask Unload()
            {
                Unloads++;
                OnUnload?.Invoke();
                return UnloadFailure != null ? UniTask.FromException(UnloadFailure) : UniTask.CompletedTask;
            }
        }
    }
}
