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

        // ZLogger の JSON formatter は InnerException を再帰で書き、Utf8JsonWriter の上限（既定 1000 段）で失敗する。
        // 読む側の JsonDocument の既定の上限は 64 段なので、それより十分に浅くする。
        private const int MaxExceptionDepth = 32;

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
            if (!TryReadAll(exception, out var exceptionText))
            {
                exception = CopyReadableParts(exception, MaxExceptionDepth);
                exceptionText = exception.ToString();
            }

            // 2 つの出力先は別々に守る。片方の失敗で、もう片方の記録まで失わないため。
            try
            {
                // Architecture 10.7 は Debug.LogError の直接使用を禁じるが、ここは例外とする。
                // ILogger は Console と Player.log に出ないので、ILogger だけにすると、捕まえる前は
                // Unity が出していた失敗が開発者から見えなくなり、Unity の test も失敗に気付けない。
                UnityEngine.Debug.LogError(
                    $"[UpdateSystem] Element の例外を捕まえました。type={elementType} handle={handle} phase={phase} layer={layer} frame={frame}\n{exceptionText}");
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

        // ILogger の先の formatter は、例外を logger の worker で読む。そこで投げると、下の try では守れず、
        // 行が丸ごと消える。formatter が読む物（Message・StackTrace・InnerException・ToString）を、渡す前に読んでみる。
        // InnerException の他は利用者の型が override できるので、投げる事がある。
        private static bool TryReadAll(Exception exception, out string text)
        {
            text = string.Empty;
            try
            {
                var depth = 0;
                for (var current = exception; current != null; current = current.InnerException)
                {
                    // ToString も InnerException を再帰で読むので、深さを確かめてから呼ぶ。
                    if (++depth > MaxExceptionDepth)
                        return false;
                    _ = current.Message;
                    _ = current.StackTrace;
                }

                text = exception.ToString();
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static Exception CopyReadableParts(Exception source, int remainingDepth)
        {
            var message = ReadOrNull(source, static exception => exception.Message) ?? "（Message を読めません）";
            var stackTrace = ReadOrNull(source, static exception => exception.StackTrace);
            var inner = source.InnerException;
            return new ReadableExceptionCopy(
                $"{source.GetType().FullName}: {message}",
                stackTrace,
                inner == null || remainingDepth <= 1 ? null : CopyReadableParts(inner, remainingDepth - 1));
        }

        private static string? ReadOrNull(Exception exception, Func<Exception, string?> read)
        {
            try
            {
                return read(exception);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>そのままでは読めない例外の代わり。読めた文字列だけを持つので、どの thread で読んでも投げない。</summary>
        private sealed class ReadableExceptionCopy : Exception
        {
            public ReadableExceptionCopy(string message, string? stackTrace, Exception? inner)
                : base(message, inner)
            {
                StackTrace = stackTrace;
            }

            public override string? StackTrace { get; }

            public override string ToString()
            {
                var inner = InnerException == null ? string.Empty : $"\n ---> {InnerException}";
                return $"{Message}{inner}\n{StackTrace}";
            }
        }
    }
}
