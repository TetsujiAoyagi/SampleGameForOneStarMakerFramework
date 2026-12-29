#nullable enable

using UnityEngine;

namespace SampleGame.InGame.Player
{
    /// <summary>
    /// 参照フライトの経路。飛行の経過時間だけから、区間・位置・向きを返す。
    /// </summary>
    /// <remarks>
    /// 記録どうしを比べる前提なので、座標・速度・時間を変えたら <see cref="Version"/> を上げる。
    /// </remarks>
    internal static class ReferenceFlightRoute
    {
        internal const string Version = "rf-1";

        private const float Height = 28f;
        private const float CruiseSpeed = 42f;
        private const float BoostSpeed = 100.8f;

        private static readonly Leg[] s_legs =
        {
            Leg.Hold("fill", At(125f, 1125f), 10f),
            Leg.Fly("approach", At(125f, 1125f), At(125f, 750f), CruiseSpeed),
            Leg.Fly("cross", At(125f, 750f), At(2125f, 750f), CruiseSpeed),
            Leg.Fly("boost", At(2125f, 750f), At(125f, 750f), BoostSpeed),
            Leg.Hold("teleport", At(2125f, 125f), 10f),
            Leg.Hold("still", At(125f, 1125f), 20f),
        };

        internal static int LegCount => s_legs.Length;

        internal static Leg GetLeg(int index) => s_legs[index];

        /// <summary>経過時間の区間の番号と、区間の中の経過時間。経路が終わっていれば番号は <see cref="LegCount"/>。</summary>
        internal static int FindLeg(double elapsedSeconds, out double secondsInLeg)
        {
            secondsInLeg = elapsedSeconds;
            for (var i = 0; i < s_legs.Length; i++)
            {
                if (secondsInLeg < s_legs[i].Seconds)
                {
                    return i;
                }

                secondsInLeg -= s_legs[i].Seconds;
            }

            return s_legs.Length;
        }

        private static Vector3 At(float x, float z) => new(x, Height, z);

        internal readonly struct Leg
        {
            private Leg(string name, Vector3 start, Vector3 end, double seconds, Vector3 forward)
            {
                Name = name;
                Start = start;
                End = end;
                Seconds = seconds;
                Forward = forward;
            }

            internal string Name { get; }
            internal Vector3 Start { get; }
            internal Vector3 End { get; }
            internal double Seconds { get; }
            internal Vector3 Forward { get; }

            internal static Leg Hold(string name, Vector3 position, float seconds)
                => new(name, position, position, seconds, Vector3.forward);

            internal static Leg Fly(string name, Vector3 start, Vector3 end, float speed)
                => new(name, start, end, Vector3.Distance(start, end) / (double)speed, (end - start).normalized);

            internal Vector3 PositionAt(double secondsInLeg)
                => Vector3.Lerp(Start, End, (float)(secondsInLeg / Seconds));
        }
    }
}
