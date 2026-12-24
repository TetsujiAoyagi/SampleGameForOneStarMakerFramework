#nullable enable

using System.Diagnostics;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// 費用の計時の口（実験の branch だけ。HANDOFF §2.5）。撤去の要求から対象自身の unload の発行までの、frame の待ちを除いた時間を測る。
    /// 今の Director の 2 回の待ちの直前で止め、再開の直後に動かす。始めていない間は何もしない。main thread だけから呼ぶ。
    /// 自己検査は呼び手が読む: 呼び出しの戻りと frame の終わりに IsRunning が残れば、数えていない待ちが在る。
    /// </summary>
    internal static class KernelWiringClock
    {
        private static bool s_active;
        private static long s_from;

        internal static bool IsRunning { get; private set; }
        internal static long Ticks { get; private set; }
        internal static int Pauses { get; private set; }
        internal static int Resumes { get; private set; }

        internal static void Begin()
        {
            Ticks = 0;
            Pauses = 0;
            Resumes = 0;
            s_active = true;
            IsRunning = true;
            s_from = Stopwatch.GetTimestamp();
        }

        internal static void Pause()
        {
            if (!s_active)
            {
                return;
            }

            Stop();
            Pauses++;
        }

        internal static void Resume()
        {
            if (!s_active)
            {
                return;
            }

            Resumes++;
            IsRunning = true;
            s_from = Stopwatch.GetTimestamp();
        }

        /// <summary>対象自身の unload の発行に入った。</summary>
        internal static void End()
        {
            Stop();
            s_active = false;
        }

        private static void Stop()
        {
            if (IsRunning)
            {
                Ticks += Stopwatch.GetTimestamp() - s_from;
                IsRunning = false;
            }
        }
    }
}
