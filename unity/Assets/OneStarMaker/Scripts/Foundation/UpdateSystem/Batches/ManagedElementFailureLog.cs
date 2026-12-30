#nullable enable

using System;
using System.Collections.Generic;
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

        // 例外の全文は内側を再帰で読むので、極端に深いと stack が溢れ、process ごと落ちる（catch できない）。
        // Unity 同梱の Mono の単体・1 MiB の stack では、12,000 段は 6 秒以上掛かり、24,000 段で落ちた。
        // 1,500 段でも 0.1 秒を超えうるので、stack にも 1 フレームの時間にも余裕の在る値にする。
        private const int MaxExceptionsInFullText = 256;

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

            // formatter は例外を logger の worker で読む。そこで投げると、下の try では守れず、行が丸ごと消える。
            // 今の thread で読めても worker で読めるとは限らないので、どの thread でも読めると言える例外の他は、
            // ここで読んだ文字列だけを渡す。
            var isBounded = IsBounded(exception);
            var originalText = isBounded ? ReadOrNull(exception, static source => source.ToString()) : null;
            var loggedException = originalText != null && UsesOnlyBaseMembers(exception)
                ? exception
                : CopyReadableParts(exception, originalText, isBounded, MaxExceptionDepth);
            var exceptionText = originalText ?? loggedException.ToString();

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
                    loggedException,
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

        // 内側の例外を再帰なしで数える。AggregateException の 2 件目以降も、全文と Message が再帰で読む。
        private static bool IsBounded(Exception exception)
        {
            var pending = new Stack<Exception>();
            pending.Push(exception);
            for (var count = 1; pending.Count > 0; count++)
            {
                if (count > MaxExceptionsInFullText)
                    return false;
                var current = pending.Pop();
                if (current is AggregateException aggregate)
                {
                    foreach (var inner in aggregate.InnerExceptions)
                        pending.Push(inner);
                }
                else if (current.InnerException != null)
                {
                    pending.Push(current.InnerException);
                }
            }

            return true;
        }

        // formatter が読む物を、InnerException の連なりのどれも override していないか。
        // BCL の例外も、Message の中で利用者の code を呼ぶ物が在る（ArgumentOutOfRangeException、AggregateException）ので、
        // 型の出所では分けない。調べられない時は、していると扱う。
        private static bool UsesOnlyBaseMembers(Exception exception)
        {
            var depth = 0;
            for (var current = exception; current != null; current = current.InnerException)
            {
                var type = current.GetType();
                if (++depth > MaxExceptionDepth ||
                    !IsDeclaredByException(type, "get_Message") ||
                    !IsDeclaredByException(type, "get_StackTrace") ||
                    !IsDeclaredByException(type, nameof(ToString)))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsDeclaredByException(Type type, string methodName)
        {
            try
            {
                return type.GetMethod(methodName, Type.EmptyTypes)?.DeclaringType == typeof(Exception);
            }
            catch
            {
                return false;
            }
        }

        // isBounded が偽なら、内側を再帰で読みうる物（ToString と、override された Message・StackTrace）を呼ばない。
        private static Exception CopyReadableParts(Exception source, string? text, bool isBounded, int remainingDepth)
        {
            var type = source.GetType();
            var message = isBounded || IsDeclaredByException(type, "get_Message")
                ? ReadOrNull(source, static exception => exception.Message) ?? "（Message を読めません）"
                : "（内側の例外が多すぎるので Message は省略）";
            var stackTrace = isBounded || IsDeclaredByException(type, "get_StackTrace")
                ? ReadOrNull(source, static exception => exception.StackTrace)
                : null;
            var inner = source.InnerException;
            Exception? innerCopy = null;
            if (inner != null && remainingDepth > 1)
            {
                // 外側の全文は内側も含むので、内側の全文が要るのは外側を読めない時だけ。
                var innerText = isBounded && text == null
                    ? ReadOrNull(inner, static exception => exception.ToString())
                    : null;
                innerCopy = CopyReadableParts(inner, innerText, isBounded, remainingDepth - 1);
            }
            else if (inner != null)
            {
                message += "（これより内側の InnerException は省略）";
            }

            return new ReadableExceptionCopy($"{type.FullName}: {message}", stackTrace, text, innerCopy);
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

        /// <summary>元の例外の代わり。読めた文字列だけを持つので、どの thread で読んでも投げない。</summary>
        private sealed class ReadableExceptionCopy : Exception
        {
            private readonly string? _text;

            public ReadableExceptionCopy(string message, string? stackTrace, string? text, Exception? inner)
                : base(message, inner)
            {
                StackTrace = stackTrace;
                _text = text;
            }

            public override string? StackTrace { get; }

            public override string ToString()
            {
                if (_text != null)
                    return _text;
                var inner = InnerException == null ? string.Empty : $"\n ---> {InnerException}";
                return $"{Message}{inner}\n{StackTrace}";
            }
        }
    }
}
