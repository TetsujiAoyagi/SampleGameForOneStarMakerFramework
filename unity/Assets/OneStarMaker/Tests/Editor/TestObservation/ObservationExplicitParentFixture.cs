#nullable enable
using NUnit.Framework;

namespace OneStarMaker.Tests.Editor.TestObservation
{
    public sealed class ObservationExplicitParentFixture
    {
        [Test] public void Sentinel() { Assert.Pass(); }

        [TestCase(1)]
        [TestCase(2)]
        [Explicit]
        public void ParameterizedExplicit(int value) { Assert.That(value, Is.GreaterThan(0)); }

        [Test, Explicit]
        public void IntentionallyInconclusive() { Assert.Inconclusive("Intentional observation fixture"); }
    }
}
