#nullable enable

using NUnit.Framework.Interfaces;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Tests.SceneSystem.KernelWiring;
using UnityEngine.TestRunner;

[assembly: TestRunCallback(typeof(KernelWiringRunMark))]

namespace OneStarMaker.Tests.SceneSystem.KernelWiring
{
    /// <summary>
    /// K2b の仮配線の記録の file へ、run の全部の test（他の assembly の test も）の始めと終わりの印を書く。
    /// 終わりの印の無い test が「始まって終わらなかった test」である。path が渡されていなければ何も書かない。
    /// </summary>
    public sealed class KernelWiringRunMark : ITestRunCallback
    {
        public void RunStarted(ITest testsToRun) => KernelWiringRecord.Write("RUN", testsToRun.TestCaseCount);

        public void RunFinished(ITestResult testResults) => KernelWiringRecord.Write("RUN_END", testResults.ResultState);

        public void TestStarted(ITest test)
        {
            if (test.IsSuite) return;
            Continued.Begin(test.FullName);
            KernelWiringRecord.Write("TEST", test.FullName);
        }

        public void TestFinished(ITestResult result)
        {
            if (!result.Test.IsSuite) KernelWiringRecord.Write("END", result.Test.FullName, result.ResultState);
        }
    }
}
