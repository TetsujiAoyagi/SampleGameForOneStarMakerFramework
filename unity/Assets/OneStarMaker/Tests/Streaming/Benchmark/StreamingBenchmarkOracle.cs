#nullable enable

using System;
using System.Collections.Generic;
using OneStarMaker.Runtime.Streaming;
using UnityEngine;

namespace OneStarMaker.Tests.Streaming.Benchmark
{
    /// <summary>Controller の距離実装を共有せず、候補中心から期待集合を求める。</summary>
    internal static class StreamingBenchmarkOracle
    {
        internal sealed class Result
        {
            public readonly HashSet<string> Desired = new(StringComparer.Ordinal);
            public readonly HashSet<string> Retain = new(StringComparer.Ordinal);
            public readonly Dictionary<string, double> DistanceSquared = new(StringComparer.Ordinal);
        }

        public static Result Calculate(StreamingCandidateSet candidates, IReadOnlyList<Vector3> focuses,
            float loadRadius, float unloadRadius)
        {
            if (focuses == null || focuses.Count == 0) throw new ArgumentException("注視点が必要です。", nameof(focuses));
            if (!Finite(loadRadius) || !Finite(unloadRadius) || loadRadius < 0 || unloadRadius < loadRadius)
                throw new ArgumentException("半径は有限で、retain は desired 以上である必要があります。");
            var result = new Result();
            foreach (var candidate in candidates.Candidates)
            {
                var center = candidate.Volume.center;
                if (!Finite(center.x) || !Finite(center.y) || !Finite(center.z))
                    throw new ArgumentException("候補座標は有限値に限ります。", nameof(candidates));
                var nearest = double.PositiveInfinity;
                foreach (var focus in focuses)
                {
                    if (!Finite(focus.x) || !Finite(focus.y) || !Finite(focus.z))
                        throw new ArgumentException("注視点は有限値に限ります。", nameof(focuses));
                    // float の距離 helper を使うと Controller と同じ丸め誤りを共有する。
                    // 引き算より前に double へ変換し、平方根を取らず境界を含めて比較する。
                    var dx = (double)center.x - focus.x;
                    var dz = (double)center.z - focus.z;
                    nearest = Math.Min(nearest, dx * dx + dz * dz);
                }
                result.DistanceSquared.Add(candidate.Identity, nearest);
                if (nearest <= (double)loadRadius * loadRadius) result.Desired.Add(candidate.Identity);
                if (nearest <= (double)unloadRadius * unloadRadius) result.Retain.Add(candidate.Identity);
            }
            return result;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
