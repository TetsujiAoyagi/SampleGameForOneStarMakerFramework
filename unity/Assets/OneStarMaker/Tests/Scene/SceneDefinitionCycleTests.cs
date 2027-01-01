#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.Helpers;
using OneStarMaker.Tests.SceneSystem.TestDoubles;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 何を親の定義の循環とするか。循環があれば、どの名前への Add も循環を挙げて拒み、定義を直せば、次の Add から正しい個体が出る。
    /// 循環でない定義は、別々の鎖に同じ identity が在っても、親が登録に無くても受け入れる。定義を読むのは最初の Add の 1 回だけである。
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

        /// <summary>
        /// 登録に無い object だけで閉じる循環も拒む。文は循環だけを挙げ、そこへ着くまでの X を入れない。始点の X には戻らないので、
        /// 始点に戻った時だけを循環とすると見落とす。
        /// </summary>
        [Test]
        public void Message_ListsOnlyTheCycle()
        {
            var x = Resource("X");
            var a = Resource("A");
            var b = Resource("B");
            x.Parent = a;
            a.Parent = b;
            b.Parent = Resource("A");
            Install(Resource("Solo"), x);

            AssertRefused("A → B → A", "X", "Solo");
        }

        /// <summary>循環が 2 つあれば、先に登録された方だけを挙げる。</summary>
        [Test]
        public void Message_NamesTheFirstRegisteredCycle()
        {
            var c = Resource("C");
            var d = Resource("D");
            var a = Resource("A");
            var b = Resource("B");
            c.Parent = d;
            d.Parent = c;
            a.Parent = b;
            b.Parent = a;
            Install(c, d, a, b);

            AssertRefused("C → D → C", "C", "A");
        }

        /// <summary>
        /// 2 本の鎖が互いの identity を親に持っても、どちらの鎖も循環しなければ受け入れる。先に登録された鎖の object が、両方の名前を決める。
        /// 登録をまたいで名前で親をたどると循環に見え、登録済みの object を優先すると別の object の Scene ができる。
        /// </summary>
        [UnityTest]
        public IEnumerator SameIdentityInDifferentChains_IsAccepted([Values] bool aIsRegisteredFirst) => UniTask.ToCoroutine(async () =>
        {
            var a = Resource("A");
            var b = Resource("B");
            var otherA = Resource("A");
            var otherB = Resource("B");
            a.Parent = otherB;
            b.Parent = otherA;
            Install(aIsRegisteredFirst ? new[] { a, b } : new[] { b, a });
            var (root, child) = aIsRegisteredFirst ? (otherB, a) : (otherA, b);
            var created = RecordCreated();

            var instance = await Director.Add(child.Identity);

            Assert.That(instance.Identity, Is.EqualTo(child.Identity));
            Assert.That(Factory.GetCreated(child.Identity).SceneResource, Is.SameAs(child), "子の SceneResource");
            Assert.That(Factory.GetCreated(root.Identity).SceneResource, Is.SameAs(root), "根の SceneResource");
            Assert.That(created, Has.Count.EqualTo(2), "作られる Scene は 2 つだけ");
            Assert.That(Director.Find(child.Identity), Is.SameAs(instance));
            var parent = Director.Find(root.Identity);
            Assert.That(parent, Is.Not.Null);
            Assert.That(instance.Parent, Is.SameAs(parent));
            Assert.That(parent!.Parent, Is.Null);
            Assert.That(Director.IsSceneStable(root.Identity) && Director.IsSceneStable(child.Identity), Is.True);
        });

        /// <summary>親が登録に無い定義は誤りではない。子が指す親の object が根になる。</summary>
        [UnityTest]
        public IEnumerator UnregisteredParent_BecomesTheRoot() => UniTask.ToCoroutine(async () =>
        {
            var c = Resource("C");
            var p = Resource("P");
            c.Parent = p;
            Install(c);

            var instance = await Director.Add("C");

            Assert.That(instance.Identity, Is.EqualTo("C"));
            Assert.That(Factory.GetCreated("C").SceneResource, Is.SameAs(c));
            Assert.That(Factory.GetCreated("P").SceneResource, Is.SameAs(p));
            Assert.That(instance.Parent, Is.Not.Null);
            Assert.That(instance.Parent!.Identity, Is.EqualTo("P"));
            Assert.That(instance.Parent.Parent, Is.Null);
            Assert.That(Director.IsSceneStable("P"), Is.True);
        });

        /// <summary>
        /// 最初の Add の前の問い合わせは定義を読まない。循環した定義でも例外を投げず、循環していない定義で問い合わせた後に循環させると、
        /// 最初の Add が拒む（問い合わせの時点の定義で表が固まっていない）。
        /// </summary>
        [UnityTest]
        public IEnumerator QueriesBeforeTheFirstAdd_DoNotReadTheDefinitions([Values] bool cyclicWhenQueried) => UniTask.ToCoroutine(async () =>
        {
            var a = Resource("A");
            var b = Resource("B");
            a.Parent = b;
            if (cyclicWhenQueried)
            {
                b.Parent = a;
            }

            Install(Resource("Solo"), a, b);

            foreach (var name in new[] { "A", "Solo" })
            {
                Assert.That(Director.Find(name), Is.Null, name);
                var end = await Director.Remove(name);
                Assert.That(end.Reason, Is.EqualTo(SceneEndReason.None), name);
            }

            b.Parent = a;

            AssertRefused("A → B → A", "A", "Solo");
        });

        /// <summary>一度読めた定義は読み直さない。後から循環させても、次の Add は受理される。</summary>
        [UnityTest]
        public IEnumerator DefinitionsAreNotReadAgain_AfterTheFirstSuccess() => UniTask.ToCoroutine(async () =>
        {
            var a = Resource("A");
            var b = Resource("B");
            a.Parent = b;
            Install(Resource("Solo"), a, b);
            await Director.Add("Solo");

            b.Parent = a;

            var instance = await Director.Add("A");
            Assert.That(instance.Identity, Is.EqualTo("A"));
            Assert.That(instance.Parent!.Identity, Is.EqualTo("B"));
            Assert.That(instance.Parent.Parent, Is.Null);
        });

        /// <summary>どの名前への Add も、循環だけを挙げた同じ文で拒み、Scene を 1 つも作らない。</summary>
        private void AssertRefused(string cycle, params string[] names)
        {
            var created = RecordCreated();
            foreach (var name in names)
            {
                var refused = Assert.Throws<InvalidOperationException>(() => Director.Add(name), name);
                Assert.That(
                    refused!.Message,
                    Is.EqualTo("The parents of the scene definitions form a cycle: " + cycle
                        + ". No scene can be added until the parents are fixed."),
                    name + " への Add");
            }

            Assert.That(created, Is.Empty, "一部だけで動き出さない");
        }

        /// <summary>これから作られる Scene の SceneResource を、作られた順に貯める。</summary>
        private List<SceneResource> RecordCreated()
        {
            var created = new List<SceneResource>();
            Factory.OnCreated = scene => created.Add(scene.SceneResource);
            return created;
        }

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
