#nullable enable

using System;
using System.Collections.Generic;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.SceneKernelCost
{
    /// <summary>
    /// 場面 1 回ぶんの中核と、frame ごとの操作。Prepare は計らない準備（握った段の写しを取り、次の操作を決める）、
    /// Execute が計る区間の中身（中核の API の呼び出しだけ）。
    /// </summary>
    internal sealed class CostSample
    {
        private const int CallMark = -1;
        private const int FrameMark = -2;

        private enum Operation
        {
            Start,
            CompleteHeld,
            RemoveAdded,
        }

        internal readonly CostScene Scene;
        internal readonly SceneKernel Kernel;
        internal readonly CostPort Port;
        private readonly RecordingPort? _recorder;
        private readonly KernelInstance[] _targets;
        private readonly KernelRequest?[] _requests;
        private readonly KernelRemoval?[] _removals;
        private int _removalCount;
        private HeldStage[] _due = Array.Empty<HeldStage>();
        private Operation _next;

        internal CostSample(CostScene scene, CostPort port, bool scanBackward = false)
        {
            Scene = scene;
            Port = port;
            _recorder = port as RecordingPort;
            Kernel = new SceneKernel(scene.Definitions, port, scanBackward);
            port.Kernel = Kernel;
            foreach (string name in scene.Population)
            {
                _recorder?.Write(CallMark);
                Kernel.Add(name);
            }

            _targets = new KernelInstance[scene.Removes.Length];
            for (int i = 0; i < _targets.Length; i++) _targets[i] = Find(scene.Removes[i]);
            _requests = new KernelRequest?[scene.Adds.Length];
            _removals = new KernelRemoval?[_targets.Length + (scene.RemoveFirstAdded ? 1 : 0) + (scene.RemoveAddedLater ? scene.Adds.Length : 0)];
            port.HoldMask = scene.HoldMask;
        }

        private KernelInstance Find(string name)
        {
            foreach (KernelInstance x in Kernel.Instances)
            {
                if (Kernel.Definitions.NameOf(x.Name) == name) return x;
            }

            throw new InvalidOperationException("始めの個体に無い: " + name);
        }

        internal int Alive => Kernel.Instances.Count;

        /// <summary>Ready で、閉じていない個体の数。</summary>
        internal int CountReady()
        {
            int n = 0;
            foreach (KernelInstance x in Kernel.Instances)
            {
                if (x.Ready && !x.IsClosed) n++;
            }

            return n;
        }

        internal void Prepare(int frame)
        {
            _recorder?.Write(FrameMark);
            _recorder?.Write(frame);
            if (frame == 0)
            {
                _next = Operation.Start;
                return;
            }

            _due = Port.Held.ToArray();
            Port.Held.Clear();
            _next = _due.Length > 0 ? Operation.CompleteHeld : Operation.RemoveAdded;
            if (_next == Operation.CompleteHeld && Scene.CompleteMask != CostScenes.AllStages)
            {
                _due = Array.FindAll(_due, x =>
                {
                    if ((Scene.CompleteMask & (1 << (int)x.Stage)) != 0) return true;
                    Port.Held.Add(x);
                    return false;
                });
            }
        }

        internal void Execute()
        {
            switch (_next)
            {
                case Operation.Start:
                    for (int i = 0; i < _targets.Length; i++) Remove(_targets[i]);
                    string[] adds = Scene.Adds;
                    for (int i = 0; i < adds.Length; i++)
                    {
                        _recorder?.Write(CallMark);
                        _requests[i] = Kernel.Add(adds[i]).Request;
                    }

                    if (Scene.RemoveFirstAdded) Remove(_requests[0]!.Instance);
                    break;
                case Operation.CompleteHeld:
                    for (int i = 0; i < _due.Length; i++)
                    {
                        _recorder?.Write(CallMark);
                        Kernel.Complete(_due[i].Instance, _due[i].Stage, KernelStageResult.Succeeded);
                    }

                    break;
                default:
                    for (int i = 0; i < _requests.Length; i++) Remove(_requests[i]!.Instance);
                    break;
            }
        }

        private void Remove(KernelInstance instance)
        {
            _recorder?.Write(CallMark);
            _removals[_removalCount++] = Kernel.Remove(instance);
        }

        /// <summary>全部の frame の後の、Remove の決着の数（「外された」で決着し、解放の失敗が無い物だけ）。</summary>
        internal int CountSettled()
        {
            int n = 0;
            for (int i = 0; i < _removalCount; i++)
            {
                KernelRemoval r = _removals[i]!;
                if (r.IsSettled && r.Outcome.End == KernelEndReason.Removed && !r.Outcome.SubtreeReleaseFailed && !r.Outcome.Abandoned) n++;
            }

            return n;
        }

        /// <summary>場面の Remove が全部呼ばれて、待ち手の数がそろった時の数。</summary>
        internal int ExpectedRemovals => _removals.Length;

        internal int RemovalCount => _removalCount;

        /// <summary>期待した結果の要求の数（全部そろえば Scene.Adds の数）。</summary>
        internal int CountExpectedRequests()
        {
            int n = 0;
            foreach (KernelRequest? r in _requests)
            {
                if (r != null && r.Outcome.Kind == Scene.RequestsEnd) n++;
            }

            return n;
        }

        /// <summary>全部の frame の後の状態が、場面の表のとおりか。違えば、違いの名前。</summary>
        internal string EndError()
        {
            var errors = new List<string>();
            if (Alive != Scene.AliveAfter) errors.Add("alive=" + Alive);
            int settled = CountSettled();
            if (_removalCount != ExpectedRemovals) errors.Add("removals=" + _removalCount);
            if (settled != (Scene.RemovalsSettle ? ExpectedRemovals : 0)) errors.Add("settled=" + settled);
            if (Port.Held.Count != Scene.HeldAfter) errors.Add("held=" + Port.Held.Count);
            if (CountExpectedRequests() != Scene.Adds.Length) errors.Add("requests=" + CountExpectedRequests());
            return string.Join(" ", errors);
        }
    }
}
