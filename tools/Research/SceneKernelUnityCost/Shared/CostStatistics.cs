#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace OneStarMaker.SceneKernelCost
{
    /// <summary>1 回の起動の、1 つの場面の統計（§2.4 の「統計」）。</summary>
    internal sealed class CostSummary
    {
        internal double MedianMs;
        internal int MedianFrame;
        internal double P95Ms;
        internal int P95Frame;
        internal double MaxMs;
        internal double FirstMs;
        /// <summary>線を超えた frame を持つ標本の数。</summary>
        internal int OverLine;
        /// <summary>計る区間の中で GC が起きた標本の数。</summary>
        internal int WithCollection;
        internal int Samples;
    }

    internal readonly struct CostPoint
    {
        internal readonly int Sample;
        internal readonly int Frame;
        internal readonly double Ms;
        internal readonly int Collections;

        internal CostPoint(int sample, int frame, double ms, int collections)
        {
            Sample = sample;
            Frame = frame;
            Ms = ms;
            Collections = collections;
        }
    }

    internal static class CostStatistics
    {
        /// <summary>昇順の ⌈p × n⌉ 番目（1 始まり。補間しない）。p は百分率の整数で受け、整数で切り上げる。</summary>
        internal static double Rank(IEnumerable<double> values, int percent)
        {
            double[] sorted = values.OrderBy(x => x).ToArray();
            return sorted[(sorted.Length * percent + 99) / 100 - 1];
        }

        /// <summary>
        /// frame を持つ場面は、同じ番号の frame ごとに統計を取り、一番大きい frame の値を使う。points は暖機を除いた標本。
        /// </summary>
        internal static CostSummary Summarize(List<CostPoint> points, double lineMs)
        {
            var s = new CostSummary { MedianMs = -1, P95Ms = -1 };
            foreach (IGrouping<int, CostPoint> frame in points.GroupBy(p => p.Frame).OrderBy(g => g.Key))
            {
                double median = Rank(frame.Select(p => p.Ms), 50);
                double p95 = Rank(frame.Select(p => p.Ms), 95);
                if (median > s.MedianMs) (s.MedianMs, s.MedianFrame) = (median, frame.Key);
                if (p95 > s.P95Ms) (s.P95Ms, s.P95Frame) = (p95, frame.Key);
            }

            s.MaxMs = points.Max(p => p.Ms);
            s.FirstMs = points.Where(p => p.Sample == 0).Max(p => p.Ms);
            s.Samples = points.Select(p => p.Sample).Distinct().Count();
            s.OverLine = lineMs <= 0 ? 0 : points.Where(p => p.Ms > lineMs).Select(p => p.Sample).Distinct().Count();
            s.WithCollection = points.Where(p => p.Collections != 0).Select(p => p.Sample).Distinct().Count();
            return s;
        }
    }
}
