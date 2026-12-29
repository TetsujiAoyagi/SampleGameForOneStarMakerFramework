#nullable enable

using System;
using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using OneStarMaker.Tests.SceneSystem.Helpers;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>個体が控える例外。解放をやり直して失敗し続けても、段の元の原因と、直近の失敗を取り違えない。</summary>
    [TestFixture]
    public sealed class SceneNodeFailureTests
    {
        [Test]
        public void RepeatedFailures_KeepTheFirstOfEachStage_AndTheLast([Values(false, true)] bool withAnotherStageBetween)
        {
            var resource = SceneTestHelper.CreateSceneResource("A");
            try
            {
                var owner = new KernelIdentity();
                var facts = new KernelInstance(owner, 0, 0, 0, null, false, 0, null, false);
                var node = new SceneNode(facts, new SceneInstance(owner, "A", 1), resource);
                Assert.That(node.FailureOf(KernelStage.PhysicalUnload), Is.Null);
                Assert.That(node.LastFailure, Is.Null);

                var first = new InvalidOperationException("first");
                var third = new InvalidOperationException("third");
                var other = new InvalidOperationException("other stage");
                node.StoreFailure(KernelStage.PhysicalUnload, first);
                node.StoreFailure(KernelStage.PhysicalUnload, new InvalidOperationException("second"));
                if (withAnotherStageBetween)
                {
                    node.StoreFailure(KernelStage.ScopeRelease, other);
                    Assert.That(node.LastFailure, Is.SameAs(other), "最後の例外は段を問わない");
                }

                node.StoreFailure(KernelStage.PhysicalUnload, third);

                Assert.That(node.FailureOf(KernelStage.PhysicalUnload), Is.SameAs(first));
                Assert.That(node.FailureOf(KernelStage.ScopeRelease), Is.SameAs(withAnotherStageBetween ? other : null));
                Assert.That(node.LastFailure, Is.SameAs(third));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(resource);
            }
        }
    }
}
