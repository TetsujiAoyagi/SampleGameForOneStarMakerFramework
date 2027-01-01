#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 読めた Scene の定義がどう動くか: 子の種類（LoadType と、子が指す親の一覧）、作られる順、破棄済みの親、逐次の子の失敗の log。
    /// 定義を読む型を直接呼ばず、全部を Add から通す。何を循環として拒むかは <see cref="SceneDefinitionCycleTests"/> が見る。
    /// </summary>
    [TestFixture]
    public sealed class SceneDefinitionReadTests : SceneOperationTestBase
    {
        public enum ChildDefinition
        {
            RequiredListed,
            IncrementalListed,
            OnDemandListed,

            /// <summary>C は P を親に持つが、P の一覧に無い。</summary>
            RequiredNotListed,
            IncrementalNotListed,
            OnDemandNotListed,

            /// <summary>P の一覧に在るのは、C と同じ identity の別の object だけ。</summary>
            AnotherObjectListed,

            /// <summary>登録した P の一覧には無く、C が指す別の object の P の一覧に在る。</summary>
            ListedByAnotherParentObject,
        }

        private enum ChildBehavior
        {
            /// <summary>P と一緒に作られ、P の Ready を止める。</summary>
            Required,

            /// <summary>P と一緒に作られ、P の Ready を止めない。</summary>
            Incremental,

            /// <summary>求められるまで作られない。</summary>
            OnDemand,
        }

        /// <summary>
        /// 子の種類は、LoadType と、その子が指す親の一覧で決まる。自動で作られない子も定義からは消えず、後の Add で同じ P の子として動く。
        /// </summary>
        [UnityTest]
        public IEnumerator ChildKind_FollowsTheLoadTypeAndTheParentsList([Values] ChildDefinition definition) => UniTask.ToCoroutine(async () =>
        {
            var (p, c, expected) = DefineChild(definition);
            Install(p, c);
            var childLoad = new UniTaskCompletionSource();
            Director.SceneLoadGates["C"] = childLoad;

            var request = Director.Add("P");
            ISceneInstance parent;
            ISceneInstance child;
            switch (expected)
            {
                case ChildBehavior.Required:
                    await WaitAsync("C starts loading", ChildIsLoading);
                    await HoldAsync("P waits for C", () => request.Status == SceneRequestStatus.Pending && !Director.IsSceneStable("P"));
                    childLoad.TrySetResult();
                    parent = await Within(request);
                    child = Director.Find("C")!;
                    Assert.That(child.HasReachedReady, Is.True, "P は C の後に Ready になる");
                    break;

                case ChildBehavior.Incremental:
                    parent = await Within(request);
                    await WaitAsync("C starts loading", ChildIsLoading);
                    child = Director.Find("C")!;
                    Assert.That(child.HasReachedReady, Is.False, "P は C を待たない");
                    childLoad.TrySetResult();
                    Assert.That(await Within(child.WhenReady), Is.True);
                    break;

                default:
                    parent = await Within(request);
                    await HoldAsync("C is not created", () => !Factory.WasCreated("C") && Director.Find("C") == null);
                    childLoad.TrySetResult();
                    child = await Within(Director.Add("C"));
                    break;
            }

            Assert.That(Factory.GetCreated("P").SceneResource, Is.SameAs(p), "登録した P で動く");
            Assert.That(Factory.GetCreated("C").SceneResource, Is.SameAs(c), "登録した C で動く");
            Assert.That(child.Parent, Is.SameAs(parent), "C は、Ready になった P の個体の子である");
            Assert.That(parent.IsAvailable && child.IsAvailable, Is.True);

            bool ChildIsLoading() => Director.UnitySceneLoadCallCounts.ContainsKey("C");
        });

        /// <summary>親を先に、兄弟は登録の順に作る。親の一覧の順（X、Y）ではない。</summary>
        [UnityTest]
        public IEnumerator Siblings_AreCreatedInRegistrationOrder() => UniTask.ToCoroutine(async () =>
        {
            var p = Resource("P");
            var x = Resource("X", LoadType.NecessaryAlways);
            var y = Resource("Y", LoadType.NecessaryAlways);
            SceneTestHelper.AddChild(p, x);
            SceneTestHelper.AddChild(p, y);
            Install(y, p, x);
            var created = new List<string>();
            Factory.OnCreated = scene => created.Add(scene.SceneResource.Identity);

            await Within(Director.Add("P"));

            Assert.That(created, Is.EqualTo(new[] { "P", "Y", "X" }));
        });

        /// <summary>
        /// 破棄済みの親は無い物とする。破棄の前は循環として拒まれる定義なので、破棄済みの親をたどれば、その Add も拒まれる。
        /// </summary>
        [UnityTest]
        public IEnumerator DestroyedParent_IsTreatedAsNone([Values] bool destroyed) => UniTask.ToCoroutine(async () =>
        {
            var p = Resource("P");
            var c = Resource("C");
            c.Parent = p;
            p.Parent = c;
            Install(p, c);

            if (!destroyed)
            {
                var refused = Assert.Throws<InvalidOperationException>(() => Director.Add("C"));
                Assert.That(refused!.Message, Does.Contain("P → C → P"));
                return;
            }

            UnityEngine.Object.DestroyImmediate(p);

            var instance = await Within(Director.Add("C"));

            Assert.That(instance.Identity, Is.EqualTo("C"));
            Assert.That(instance.Parent, Is.Null);
            Assert.That(Factory.GetCreated("C").SceneResource, Is.SameAs(c));
            Assert.That(Factory.WasCreated("P"), Is.False);
        });

        /// <summary>
        /// 名前で求めた逐次の子の失敗は、その例外だけを 1 回 log に出す。Incremental load failed は、親が自動で作った子だけに出す
        /// （求めた側は、要求の結果で失敗を受け取る）。
        /// </summary>
        [UnityTest]
        public IEnumerator RequestedIncrementalChildFailure_LogsTheExceptionOnly() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("I", "P", LoadType.IncrementalAlways));
            var fault = new InvalidOperationException("requested incremental preload fault");
            Factory.OnCreated = scene =>
            {
                if (scene.SceneResource.Identity == "I")
                {
                    scene.PreLoadAction = _ => UniTask.FromException(fault);
                }
            };
            LogAssert.Expect(LogType.Exception, new Regex("requested incremental preload fault"));

            var failure = await CaptureAsync(Director.Add("I").AsUniTask());

            Assert.That(failure, Is.InstanceOf<SceneNotReadyException>());
            Assert.That(((SceneNotReadyException)failure!).End.Failure, Is.SameAs(fault));
            await WaitAsync("everything is reclaimed", () => Director.LiveGenerationCount == 0);
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>
        /// 逐次の子かどうかを、失敗した時点の LoadType で見る。ロードの間に OnDemand へ書き換わった子の失敗は log に出ない
        /// （Editor の Generate は、既存の SceneResource を書き換える）。
        /// </summary>
        [UnityTest]
        public IEnumerator IncrementalChildChangedToOnDemandWhileLoading_FailsWithoutTheLog() => UniTask.ToCoroutine(async () =>
        {
            BuildTree(("P", null, LoadType.OnDemand), ("I", "P", LoadType.IncrementalAlways));
            var fault = new InvalidOperationException("incremental load fault after the change");
            var childLoad = new UniTaskCompletionSource();
            Director.SceneLoadGates["I"] = childLoad;
            var parent = await Within(Director.Add("P"));
            await WaitAsync("I starts loading", () => Director.UnitySceneLoadCallCounts.ContainsKey("I"));
            var child = Director.Find("I")!;

            var resource = Map.GetSceneResource("I")!;
            typeof(SceneAssetDescription)
                .GetField("_loadType", BindingFlags.NonPublic | BindingFlags.Instance)!
                .SetValue(resource.SceneAssetDescription, LoadType.OnDemand);
            Assert.That(resource.LoadType, Is.EqualTo(LoadType.OnDemand));
            childLoad.TrySetException(fault);

            var end = await Within(child.WhenEnded);
            Assert.That(end.Reason, Is.EqualTo(SceneEndReason.Failed));
            Assert.That(end.Failure, Is.SameAs(fault));
            await HoldAsync("P stays", () => parent.IsAvailable && !Director.ContainsScene("I"));
            LogAssert.NoUnexpectedReceived();
        });

        /// <summary>P と C の定義を組む。返すのは、登録する 2 つと、期待する C の動き。</summary>
        private (SceneResource P, SceneResource C, ChildBehavior Expected) DefineChild(ChildDefinition definition)
        {
            var p = Resource("P");
            var c = Resource("C", definition switch
            {
                ChildDefinition.IncrementalListed or ChildDefinition.IncrementalNotListed => LoadType.IncrementalAlways,
                ChildDefinition.OnDemandListed or ChildDefinition.OnDemandNotListed => LoadType.OnDemand,
                _ => LoadType.NecessaryAlways,
            });
            c.Parent = p;
            switch (definition)
            {
                case ChildDefinition.RequiredListed:
                    SceneTestHelper.AddChild(p, c);
                    return (p, c, ChildBehavior.Required);

                case ChildDefinition.IncrementalListed:
                    SceneTestHelper.AddChild(p, c);
                    return (p, c, ChildBehavior.Incremental);

                case ChildDefinition.OnDemandListed:
                    SceneTestHelper.AddChild(p, c);
                    return (p, c, ChildBehavior.OnDemand);

                case ChildDefinition.RequiredNotListed:
                case ChildDefinition.IncrementalNotListed:
                case ChildDefinition.OnDemandNotListed:
                    return (p, c, ChildBehavior.OnDemand);

                case ChildDefinition.AnotherObjectListed:
                    SceneTestHelper.AddChild(p, Resource("C", LoadType.NecessaryAlways));
                    Assert.That(c.Parent, Is.SameAs(p));
                    return (p, c, ChildBehavior.OnDemand);

                case ChildDefinition.ListedByAnotherParentObject:
                    var otherP = Resource("P");
                    SceneTestHelper.AddChild(otherP, c);
                    Assert.That(c.Parent, Is.SameAs(otherP));
                    return (p, c, ChildBehavior.Required);

                default:
                    throw new ArgumentOutOfRangeException(nameof(definition), definition, null);
            }
        }

        private SceneResource Resource(string identity, LoadType loadType = LoadType.OnDemand)
        {
            var resource = SceneTestHelper.CreateSceneResource(identity, loadType);
            CreatedSOs.Add(resource);
            return resource;
        }

        private void Install(params SceneResource[] resources)
        {
            Map = SceneTestHelper.CreateSceneResourceMap(resources);
            CreatedSOs.Add(Map);
            Director = new TestableSceneDirector(Factory, UICommon, Map, AssetManagement);
        }
    }
}
