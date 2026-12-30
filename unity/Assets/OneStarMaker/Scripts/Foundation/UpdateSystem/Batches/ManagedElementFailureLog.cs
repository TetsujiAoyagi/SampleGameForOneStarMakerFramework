#nullable enable

using System;
using Microsoft.Extensions.Logging;

namespace OneStarMaker.Foundation.UpdateSystem
{
    /// <summary>
    /// managed Element が投げた例外を、どの Element かが分かる形で Unity のログと <see cref="ILogger"/> へ 1 件ずつ出す。
    /// </summary>
    /// <remarks>
    /// 呼び出し元は Element の loop の中に居る。ここから例外が出ると後続の Element が止まるので、
    /// <see cref="Report"/> は、識別情報を集める所も含めて決して投げない。
    /// logger は借りているだけで、破棄しない。
    /// </remarks>
    internal sealed class ManagedElementFailureLog
    {
        /// <summary>logger を持つ Coordinator を通さない batch のための記録先。Unity のログにだけ出す。</summary>
        public static readonly ManagedElementFailureLog UnityOnly = new();

        private const string Unknown = "unknown";

        private ILogger? _logger;

        public void SetLogger(ILogger logger)
        {
            _logger = logger;
        }

        public void Report(in ManagedExecutionBatch batch, int index, Exception exception)
        {
            var elementType = DescribeElementType(in batch, index);
            var handle = DescribeHandle(in batch, index);
            var phase = batch.Phase.ToString();
            var layer = batch.LayerId ?? Unknown;
            var frame = batch.Context.FrameIndex;

            // 2 つの出力先は別々に守る。片方の失敗で、もう片方の記録まで失わないため。
            try
            {
                // Architecture 10.7 は Debug.LogError の直接使用を禁じるが、ここは例外とする。
                // ILogger は Console と Player.log に出ないので、ILogger だけにすると、捕まえる前は
                // Unity が出していた失敗が開発者から見えなくなり、Unity の test も失敗に気付けない。
                UnityEngine.Debug.LogError(
                    $"[UpdateSystem] Element の例外を捕まえました。type={elementType} handle={handle} phase={phase} layer={layer} frame={frame}\n{DescribeException(exception)}");
            }
            catch
            {
            }

            try
            {
                // 値は文字列にして渡す。Type や独自の型のままだと JSON への変換が失敗し、行ごと捨てられうる。
                _logger?.LogError(
                    exception,
                    "[UpdateSystem] Element の例外を捕まえました。type={ElementType} handle={Handle} phase={Phase} layer={Layer} frame={Frame}",
                    elementType,
                    handle,
                    phase,
                    layer,
                    frame);
            }
            catch
            {
            }
        }

        private static string DescribeElementType(in ManagedExecutionBatch batch, int index)
        {
            try
            {
                var type = batch.Elements[index].GetType();
                return type.FullName ?? type.Name;
            }
            catch
            {
                return Unknown;
            }
        }

        // 公開 ctor の batch は handle の件数を検査しないので、Element に対応する handle が無い事がある。
        private static string DescribeHandle(in ManagedExecutionBatch batch, int index)
        {
            try
            {
                return batch.Handles[index].ToString();
            }
            catch
            {
                return $"{Unknown} index={index}";
            }
        }

        // ToString は利用者の型が override できるので、投げる事がある。
        private static string DescribeException(Exception exception)
        {
            try
            {
                return exception.ToString();
            }
            catch
            {
                return $"{exception.GetType().FullName}（例外の文字列化に失敗）";
            }
        }
    }
}
