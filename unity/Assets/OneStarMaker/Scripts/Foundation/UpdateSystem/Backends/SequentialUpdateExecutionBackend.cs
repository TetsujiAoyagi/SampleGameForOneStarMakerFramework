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
            // try は callback 1 件だけを囲む。loop や switch ごと囲むと、残りの Element が飛び、
            // 不正な phase という配線の誤りまで飲み込む。Element の取得も囲まない。
            // 取得の失敗と null の要素は batch を渡した側の誤りで、どの Element の失敗でもない。
            // 例外の種類は分けない。同期の callback から抜けた例外は、OperationCanceledException でも
            // 他の Element を止める理由にならない。
            var context = batch.Context;
            for (var i = 0; i < batch.Elements.Count; i++)
            {
                switch (batch.Phase)
                {
                    case UpdateExecutionPhase.Update:
                    {
                        var element = GetElement(in batch, i);
                        try
                        {
                            element.OnElementUpdate(in context);
                        }
                        catch (Exception exception)
                        {
                            batch.ReportElementFailure(i, exception);
                        }

                        break;
                    }

                    case UpdateExecutionPhase.LateUpdate:
                    {
                        var element = GetElement(in batch, i);
                        try
                        {
                            element.OnElementLateUpdate(in context);
                        }
                        catch (Exception exception)
                        {
                            batch.ReportElementFailure(i, exception);
                        }

                        break;
                    }

                    default:
                        throw new ArgumentOutOfRangeException(nameof(batch.Phase), batch.Phase, null);
                }
            }
        }

        private static IUpdateElement GetElement(in ManagedExecutionBatch batch, int index)
        {
            var element = batch.Elements[index];
            // interface の == は参照の比較なので、破棄済みの Unity object が実装する Element は null にならず、呼ばれる。
            if (element == null)
                throw new NullReferenceException($"ManagedExecutionBatch.Elements[{index}] が null です。");
            return element;
        }

        public void ExecuteNative<TState>(NativeExecutionBatch<TState> batch)
            where TState : unmanaged
        {
            throw new NotSupportedException(
                "Native execution backend is not connected yet. Use a dedicated native backend for TState pipelines.");
        }
    }
}
