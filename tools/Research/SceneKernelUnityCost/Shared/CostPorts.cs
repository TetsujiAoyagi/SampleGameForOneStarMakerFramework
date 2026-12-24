#nullable enable

using System.Collections.Generic;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.SceneKernelCost
{
    internal readonly struct HeldStage
    {
        internal readonly KernelInstance Instance;
        internal readonly KernelStage Stage;

        internal HeldStage(KernelInstance instance, KernelStage stage)
        {
            Instance = instance;
            Stage = stage;
        }
    }

    /// <summary>
    /// 段を開始の中で終える port（KernelCostChecks の SyncPort と同じ形）。HoldMask に在る段だけは、終わらせずに握る。
    /// </summary>
    internal abstract class CostPort : IKernelPort
    {
        internal SceneKernel Kernel = null!;
        /// <summary>握る段（1 &lt;&lt; KernelStage の和）。</summary>
        internal int HoldMask;
        internal readonly List<HeldStage> Held = new List<HeldStage>(256);

        protected void Take(KernelInstance instance, KernelStage stage)
        {
            if ((HoldMask & (1 << (int)stage)) != 0)
            {
                Held.Add(new HeldStage(instance, stage));
                return;
            }

            Kernel.Complete(instance, stage, KernelStageResult.Succeeded);
        }

        public abstract void StartStage(KernelInstance instance, KernelStage stage);
        public abstract void RequestCancel(KernelInstance instance, KernelStage stage);
        public abstract void Receive(in KernelEffect effect);
    }

    /// <summary>所要の run の port。Receive は何もしない。</summary>
    internal sealed class SilentPort : CostPort
    {
        public override void StartStage(KernelInstance instance, KernelStage stage) => Take(instance, stage);

        public override void RequestCancel(KernelInstance instance, KernelStage stage)
        {
        }

        public override void Receive(in KernelEffect effect)
        {
        }
    }

    /// <summary>正しさの run の port。中核が渡した物を、整数の列の hash（FNV-1a 64 bit）にする。</summary>
    internal sealed class RecordingPort : CostPort
    {
        private const int StageMark = -3;
        private const int CancelMark = -4;

        internal ulong Hash = 14695981039346656037UL;
        internal int Effects;

        internal void Write(int value)
        {
            unchecked
            {
                uint v = (uint)value;
                for (int i = 0; i < 4; i++)
                {
                    Hash = (Hash ^ (v & 0xFF)) * 1099511628211UL;
                    v >>= 8;
                }
            }
        }

        public override void StartStage(KernelInstance instance, KernelStage stage)
        {
            Effects++;
            Write(StageMark);
            Write(instance.Id);
            Write((int)stage);
            Take(instance, stage);
        }

        public override void RequestCancel(KernelInstance instance, KernelStage stage)
        {
            Effects++;
            Write(CancelMark);
            Write(instance.Id);
            Write((int)stage);
        }

        public override void Receive(in KernelEffect effect)
        {
            Effects++;
            Write((int)effect.Kind);
            Write(effect.InstanceId);
            Write((int)effect.Stage);
            Write((int)effect.State);
            Write((int)effect.CloseReason);
            Write((int)effect.EndReason);
            Write(effect.ClosureRootId);
            if (effect.Request != null)
            {
                KernelRequestOutcome o = effect.Request.Outcome;
                Write((int)o.Kind);
                Write((int)o.Reason);
                Write((o.ReleaseFailed ? 1 : 0) + (o.Abandoned ? 2 : 0));
            }

            if (effect.Removal != null)
            {
                KernelRemovalOutcome o = effect.Removal.Outcome;
                Write((int)o.End);
                Write((effect.Removal.IsSettled ? 1 : 0) + (o.SubtreeReleaseFailed ? 2 : 0) + (o.Abandoned ? 4 : 0));
            }
        }
    }
}
