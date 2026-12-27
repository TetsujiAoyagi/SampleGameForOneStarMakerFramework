#nullable enable

using NUnit.Framework;
using SampleGame.InGame.Player;
using UnityEngine;

namespace OneStarMaker.Tests.Streaming
{
    /// <summary>
    /// 経路の版 rf-1 の座標・速度・時間を固定する。期待値は計画の表から書き、実装の表を読まない。
    /// 退行時の障害: 版を変えずに経路が変わり、別の飛行の値を同じ飛行として比べる。
    /// </summary>
    [TestFixture]
    public sealed class ReferenceFlightRouteTests
    {
        private const double ApproachStart = 10d;
        private const double CrossStart = ApproachStart + 375d / 42d;
        private const double BoostStart = CrossStart + 2000d / 42d;
        private const double TeleportStart = BoostStart + 2000d / 100.8d;
        private const double StillStart = TeleportStart + 10d;
        private const double RouteEnd = StillStart + 20d;

        [TestCase(0d, "fill", 125f, 1125f)]
        [TestCase(9.9d, "fill", 125f, 1125f)]
        [TestCase(ApproachStart + 5d, "approach", 125f, 915f)]
        [TestCase(CrossStart + 10d, "cross", 545f, 750f)]
        [TestCase(CrossStart + 40d, "cross", 1805f, 750f)]
        [TestCase(BoostStart + 10d, "boost", 1117f, 750f)]
        [TestCase(TeleportStart + 5d, "teleport", 2125f, 125f)]
        [TestCase(StillStart + 19.9d, "still", 125f, 1125f)]
        public void Position_FollowsThePlannedRoute(double elapsed, string leg, float x, float z)
        {
            var index = ReferenceFlightRoute.FindLeg(elapsed, out var secondsInLeg);

            Assert.That(index, Is.LessThan(ReferenceFlightRoute.LegCount));
            var actual = ReferenceFlightRoute.GetLeg(index);
            Assert.That(actual.Name, Is.EqualTo(leg));
            var position = actual.PositionAt(secondsInLeg);
            Assert.That(Vector3.Distance(position, new Vector3(x, 28f, z)), Is.LessThan(0.1f), position.ToString());
        }

        [Test]
        public void Route_EndsAfterTheStillLeg()
        {
            Assert.That(ReferenceFlightRoute.FindLeg(RouteEnd - 0.01d, out _), Is.EqualTo(ReferenceFlightRoute.LegCount - 1));
            Assert.That(ReferenceFlightRoute.FindLeg(RouteEnd + 0.01d, out _), Is.EqualTo(ReferenceFlightRoute.LegCount));
        }

        [Test]
        public void Version_IsRf1()
        {
            Assert.That(ReferenceFlightRoute.Version, Is.EqualTo("rf-1"));
        }
    }
}
