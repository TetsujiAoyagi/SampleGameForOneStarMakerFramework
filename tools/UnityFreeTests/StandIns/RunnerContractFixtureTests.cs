#nullable enable

using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.UnityFreeTests.StandIns
{
    /// <summary>
    /// Fixed test names for tools/unity-free-tests.tests.ps1, which checks how the runner script selects
    /// tests and reports counts. Renaming anything here means updating that script.
    /// </summary>
    public sealed class RunnerContractFixtureTests
    {
        [Test]
        public void Plain() => Assert.Pass();

        [TestCase(1, 2)]
        [TestCase(2, 3)]
        public void Parameterized(int a, int b) => Assert.That(b, Is.EqualTo(a + 1));
    }

    /// <summary>
    /// Tests that must FAIL when the real NUnit runner executes them. They are explicit, so a normal run of
    /// the suite never executes them; tools/unity-free-tests.tests.ps1 selects them by name and checks that
    /// the run goes red. They show that the log rules and the default timeout act through the runner,
    /// not only when the stand-in is called directly.
    /// </summary>
    [Explicit("Negative controls. Selected by name from tools/unity-free-tests.tests.ps1.")]
    public sealed class RunnerNegativeControls
    {
        [Test]
        public void UnexpectedErrorLog_MustFail() => Debug.LogError("negative control: unexpected error log");

        [Test]
        public void ExpectedLogThatNeverAppears_MustFail() => LogAssert.Expect(LogType.Error, "negative control: never logged");

        [Test]
        public Task Hang_MustBeCutByTheDefaultTimeout() => new TaskCompletionSource<bool>().Task;

        // Not a negative control itself: it shows that the run goes on after the hang above was cut.
        // It sits here because the test adapter runs explicit tests only when every selected test is explicit.
        [Test]
        public void RunsAfterTheHang_MustPass() => Assert.Pass();
    }
}
