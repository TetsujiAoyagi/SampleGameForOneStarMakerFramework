#nullable enable

using System;

namespace OneStarMaker.Foundation.UpdateSystem
{
    /// <summary>
    /// managed fallback path の基準実装。
    /// native path が未接続でも deterministic contract を保つための最小 backend であり、
    /// phase ごとに順番通り mirror を呼ぶだけの単純な実装にしている。
    /// </summary>
    public sealed class SequentialUpdateExecutionBackend : IUpdateExecutionBackend
    {
        public static readonly SequentialUpdateExecutionBackend Instance = new();

        private SequentialUpdateExecutionBackend()
        {
        }

        public void ExecuteManaged(in ManagedExecutionBatch batch)
        {
            if (batch.Phase != UpdateExecutionPhase.Update && batch.Phase != UpdateExecutionPhase.LateUpdate)
            {
                throw new ArgumentOutOfRangeException(nameof(batch.Phase), batch.Phase, null);
            }

            var context = batch.Context;
            for (var i = 0; i < batch.Elements.Count; i++)
            {
                var element = batch.Elements[i];

                // AGENTS.md の常時契約: 1 つの Element の例外で、他の Element の Tick を止めない。
                // 例外は Element ごとに捕まえてログへ出し、同じ batch の残りと後の Layer・フェーズを続ける。
                // 投げ続ける Element も RequestUnregister すれば、そのフレームの ApplyStructuralChanges で外れる。
                try
                {
                    if (batch.Phase == UpdateExecutionPhase.Update)
                    {
                        element.OnElementUpdate(in context);
                    }
                    else
                    {
                        element.OnElementLateUpdate(in context);
                    }
                }
                catch (Exception exception)
                {
                    ReportElementException(batch.Phase, element, exception);
                }
            }
        }

        private static void ReportElementException(UpdateExecutionPhase phase, IUpdateElement element, Exception exception)
        {
            UnityEngine.Debug.LogError(
                $"[UpdateSystem] {element.GetType().FullName} threw in {phase}; the other elements continue. {exception}");
        }

        public void ExecuteNative<TState>(NativeExecutionBatch<TState> batch)
            where TState : unmanaged
        {
            throw new NotSupportedException(
                "Native execution backend is not connected yet. Use a dedicated native backend for TState pipelines.");
        }
    }
}
