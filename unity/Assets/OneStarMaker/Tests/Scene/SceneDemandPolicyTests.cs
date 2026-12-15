#nullable enable

using NUnit.Framework;
using OneStarMaker.Runtime.SceneSystem;

namespace OneStarMaker.Tests.SceneSystem
{
    /// <summary>
    /// 需要・締切・回収の予約の判定（SceneDemandPolicy）が、SS-1 の HANDOFF §4.4 の表（正本）と行ごとに合う事を見る。
    /// 各行と、その行の入力を 1 つ外した組を並べる。表が正しいかは実 Director の test（SceneDemandTests ほか）が示す。
    /// </summary>
    [TestFixture]
    public sealed class SceneDemandPolicyTests
    {
        //        閉鎖   失敗   締切   Ready  需要 印     予約   出力
        [TestCase(true, false, false, false, 1, false, false, "EndClosed", TestName = "Row1_Closed")]
        [TestCase(false, false, false, false, 1, false, false, "Continue", TestName = "Row1_WithoutClosed_IsRow5")]
        [TestCase(true, true, true, true, 0, true, true, "EndClosed", TestName = "Row1_ClosedWinsOverEverything")]
        [TestCase(false, true, false, false, 1, false, false, "Reclaim", TestName = "Row2_FailedBeforeReady")]
        [TestCase(false, true, true, false, 0, true, true, "Reclaim", TestName = "Row2_FailedWinsOverMarkAndReserve")]
        [TestCase(false, true, true, true, 0, false, false, "StayLoaded", TestName = "Row2_WithReady_IsRow10")]
        [TestCase(false, false, false, false, 1, true, false, "CancelNow", TestName = "Row3_MarkedBeforeDeadline")]
        [TestCase(false, false, false, false, 1, false, false, "Continue", TestName = "Row3_WithoutMark_IsRow5")]
        [TestCase(false, false, false, false, 0, false, false, "CancelNow", TestName = "Row4_NoDemandBeforeDeadline")]
        [TestCase(false, false, false, false, 1, false, true, "Continue", TestName = "Row4_WithDemand_IsRow5")]
        [TestCase(false, false, false, false, 2, false, false, "Continue", TestName = "Row5_DemandBeforeDeadline")]
        [TestCase(false, false, true, false, 0, false, false, "Reserve", TestName = "Row6_NoDemandAfterDeadline")]
        [TestCase(false, false, false, false, 0, false, false, "CancelNow", TestName = "Row6_BeforeDeadline_IsRow4")]
        [TestCase(false, false, true, false, 1, false, true, "Unreserve", TestName = "Row7_NewDemandUnreserves")]
        [TestCase(false, false, true, false, 1, false, false, "Continue", TestName = "Row7_WithoutReserve_IsRow11")]
        [TestCase(false, false, true, false, 0, true, false, "Continue", TestName = "Row8_MarkedAfterDeadline")]
        [TestCase(false, false, true, false, 0, false, false, "Reserve", TestName = "Row8_WithoutMark_IsRow6")]
        [TestCase(false, false, true, true, 0, true, false, "RemoveAfterReady", TestName = "Row9_ReadyWithMark")]
        [TestCase(false, false, true, true, 0, false, true, "RemoveAfterReady", TestName = "Row9_ReadyWithReserve")]
        [TestCase(false, false, true, true, 3, false, false, "StayLoaded", TestName = "Row10_ReadyWithoutMarkOrReserve")]
        [TestCase(false, false, true, true, 0, false, false, "StayLoaded", TestName = "Row10_DemandMeaninglessAfterReady")]
        [TestCase(false, false, true, false, 0, false, true, "Continue", TestName = "Row11_NoDemandAlreadyReserved")]
        [TestCase(false, false, true, false, 2, true, true, "Continue", TestName = "Row11_MarkedAndReserved")]
        public void Table_AllRows(
            bool closed,
            bool failed,
            bool deadlinePassed,
            bool rootReady,
            int demand,
            bool removalMarked,
            bool reserved,
            string expected)
        {
            // 判定の型は internal なので、期待値は名前で渡す（public な test method の引数に internal の型を置けない）。
            var input = new SceneDemandPolicy.Input(closed, failed, deadlinePassed, rootReady, demand, removalMarked, reserved);
            Assert.That(SceneDemandPolicy.Decide(input).ToString(), Is.EqualTo(expected), input.ToString());
        }
    }
}
