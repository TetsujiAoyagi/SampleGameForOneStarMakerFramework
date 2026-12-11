#nullable enable

using System.Text.RegularExpressions;
using NUnit.Framework;
using NUnit.Framework.Internal;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.UnityFreeTests.StandIns
{
    /// <summary>
    /// The log rules of Unity Test Framework that the stand-in keeps: an error-level log that was not
    /// expected fails the test, and so does an expected log that never appears.
    /// </summary>
    public sealed class UnityLogRulesTests
    {
        [Test]
        public void InfoAndWarning_DoNotFail()
        {
            Debug.Log("info");
            Debug.LogWarning("warning");
            Assert.That(Outcome(), Is.Null);
        }

        [TestCase(LogType.Error)]
        [TestCase(LogType.Assert)]
        [TestCase(LogType.Exception)]
        public void UnexpectedErrorLevelLog_Fails(LogType type)
        {
            Log(type, "boom");
            Assert.That(Outcome(), Does.Contain("Unhandled log message").And.Contain("boom"));
        }

        [Test]
        public void ExpectedErrorLog_DoesNotFail()
        {
            LogAssert.Expect(LogType.Error, "boom");
            LogAssert.Expect(LogType.Error, new Regex("^pattern [0-9]+$"));
            Debug.LogError("boom");
            Debug.LogError("pattern 42");
            Assert.That(Outcome(), Is.Null);
        }

        [Test]
        public void ExpectedLogThatNeverAppears_Fails()
        {
            LogAssert.Expect(LogType.Error, "never");
            Assert.That(Outcome(), Does.Contain("Expected log did not appear").And.Contain("never"));
        }

        [Test]
        public void IgnoreFailingMessages_SuppressesTheFailure_AndIsResetForTheNextTest()
        {
            LogAssert.ignoreFailingMessages = true;
            Debug.LogError("ignored");
            Assert.That(Outcome(), Is.Null);
            UnityLogRecorder.Reset();
            Assert.That(LogAssert.ignoreFailingMessages, Is.False);
        }

        private static void Log(LogType type, string message)
        {
            switch (type)
            {
                case LogType.Error: Debug.LogError(message); break;
                case LogType.Assert: Debug.LogAssertion(message); break;
                default: Debug.LogException(new System.InvalidOperationException(message)); break;
            }
        }

        // Runs the end-of-test check in an isolated NUnit context, so that its failure is observed here
        // instead of failing this test. Returns the failure message, or null when the check passed.
        private static string? Outcome()
        {
            using (new TestExecutionContext.IsolatedContext())
            {
                try { UnityLogRecorder.AssertClean(); return null; }
                catch (AssertionException e) { return e.Message; }
            }
        }
    }
}
