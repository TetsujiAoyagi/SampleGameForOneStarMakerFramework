#nullable enable

using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 親の定義の循環。どの名前への Add も循環を挙げて拒み、定義を直せば、次の Add から正しい個体が出る。
    /// 循環に入らない Solo を表の先頭に置き、読みかけの表が残って番号がずれる誤りも見えるようにする。
    /// </summary>
    [TestFixture]
    public sealed class SceneDefinitionCycleTests : SceneDirectorTestBase
    {
        public enum Cycle
        {
            /// <summary>A の親が A。</summary>
            Self,

            /// <summary>A → B → A。</summary>
            Two,

            /// <summary>A → B → C → A。</summary>
            Three,

            /// <summary>A → B → 表に載らない別の object の A（親なし）。object としては閉じない。表の順は A、B。</summary>
            AnotherObject,

            /// <summary><see cref="AnotherObject"/> と同じ鎖で、表の順が B、A。</summary>
            AnotherObjectReadFirst,
        }

        [UnityTest]
        public IEnumerator EveryAddIsRefused_UntilTheParentsAreFixed([Values] Cycle cycle) => UniTask.ToCoroutine(async () =>
        {
            var (expected, last) = Build(cycle);

            foreach (var name in new[] { "A", "A", "Solo" })
            {
                var refused = Assert.Throws<InvalidOperationException>(() => Director.Add(name), name);
                Assert.That(refused!.Message, Does.Contain(expected), name + " への Add");
            }

            Assert.That(Factory.WasCreated("Solo") || Factory.WasCreated("A"), Is.False, "一部だけで動き出さない");

            last.Parent = null;

            var fixedInstance = await Director.Add("A");
            Assert.That(fixedInstance.Identity, Is.EqualTo("A"), "求めた名前の個体が Ready になる");
            var solo = await Director.Add("Solo");
            Assert.That(solo.Identity, Is.EqualTo("Solo"));
        });

        /// <summary>同じ identity の別の object が親に居ても、鎖が循環しなければ拒まない。</summary>
        [UnityTest]
        public IEnumerator AnotherObjectWithTheSameIdentity_WithoutACycle_IsNotRefused() => UniTask.ToCoroutine(async () =>
        {
            var registered = Resource("A");
            var b = Resource("B");
            b.Parent = Resource("A");
            Install(Resource("Solo"), registered, b);

            var instance = await Director.Add("B");

            Assert.That(instance.Identity, Is.EqualTo("B"));
            Assert.That(Director.IsSceneStable("A"), Is.True);
        });

        /// <summary>循環を組む。返すのは、message に出る循環と、親を外せば循環が解ける SceneResource。</summary>
        private (string Expected, SceneResource Last) Build(Cycle cycle)
        {
            var solo = Resource("Solo");
            var a = Resource("A");
            if (cycle == Cycle.Self)
            {
                a.Parent = a;
                Install(solo, a);
                return ("A → A", a);
            }

            var b = Resource("B");
            a.Parent = b;
            switch (cycle)
            {
                case Cycle.Two:
                    b.Parent = a;
                    Install(solo, a, b);
                    return ("A → B → A", b);

                case Cycle.Three:
                    var c = Resource("C");
                    b.Parent = c;
                    c.Parent = a;
                    Install(solo, a, b, c);
                    return ("A → B → C → A", c);

                case Cycle.AnotherObject:
                    b.Parent = Resource("A");
                    Install(solo, a, b);
                    return ("A → B → A", b);

                case Cycle.AnotherObjectReadFirst:
                    b.Parent = Resource("A");
                    Install(solo, b, a);
                    return ("A → B → A", b);

                default:
                    throw new ArgumentOutOfRangeException(nameof(cycle), cycle, null);
            }
        }

        private SceneResource Resource(string identity)
        {
            var resource = SceneTestHelper.CreateSceneResource(identity);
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
