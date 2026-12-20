#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using OneStarMaker.Runtime.Streaming;
using UnityEngine;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    internal static class StreamingPolicyMeasurementFixture
    {
        internal const int Ticks = 160, AddDelay = 2, RemoveDelay = 3, Repeats = 5;
        internal const int Scale54 = 54, Scale1000 = 1000, Scale10000 = 10000;
        internal const int MoveStop = 16, QuietTicks = 50;

        internal static IEnumerable<(string Name, int Count)> Conditions()
        {
            yield return ("scale54", Scale54);
            yield return ("scale1000", Scale1000);
            yield return ("scale10000", Scale10000);
            yield return ("focus2", Scale54);
            yield return ("dense", Scale54);
            yield return ("move", Scale54);
        }

        internal static StreamingCandidateSet Candidates(int count)
        {
            var values = new List<StreamingCandidate>(count);
            for (var i = 0; i < count; i++)
            {
                var x = i < Scale54 ? 4 * (i - 27) : 10000 + 4 * (i - Scale54);
                values.Add(new StreamingCandidate(i.ToString("D5", CultureInfo.InvariantCulture),
                    new Bounds(new Vector3(x, 0, 0), Vector3.one)));
            }
            return new StreamingCandidateSet(values);
        }

        internal static Vector3[] Focus(string condition, int tick)
        {
            var x = condition == "move" ? Math.Min(tick, MoveStop) : 0;
            var focus = new Vector3(x, 0, 0);
            return condition == "focus2" ? new[] { focus, focus } : new[] { focus };
        }

        internal static StreamingPolicySettings Settings(string condition) => condition == "dense"
            ? new StreamingPolicySettings(40.5f, 48.5f, 4)
            : new StreamingPolicySettings(12.5f, 20.5f, 4);

        internal static int Stop(string condition) => condition == "move" ? MoveStop : 0;

        internal static string PhaseForTick(string condition, int tick, long convergence)
        {
            if (tick > convergence && tick <= convergence + QuietTicks) return "quiet-window";
            if (condition == "move") return tick < MoveStop ? "moving" : tick <= convergence ? "converging" : "after-window";
            return tick <= convergence ? "initial" : "after-window";
        }
    }
}
