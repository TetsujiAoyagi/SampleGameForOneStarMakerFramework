#nullable enable

using System;
using System.Buffers;
using System.Buffers.Binary;
using System.IO;
using UnityEngine;

namespace OneStarMaker.Runtime.DebugSocketServices
{
    /// <summary>
    /// logging infrastructure へ渡す realtime stream。
    ///
    /// <para>
    /// ここは「本物のネットワーク Stream」ではなく、
    /// logger が書いたフレームを service の送信キューへ橋渡しするための adapter。
    /// これにより logger 側は Stream だけ知っていればよく、
    /// WebSocket の接続切替・単一クライアント制御は service 側へ閉じ込められる。
    /// </para>
    ///
    /// <para>
    /// logger は溜まった entry をまとめて 1 回で書くので、1 回の <see cref="Write"/> と 1 フレームは対応しない。
    /// 受信側は 1 メッセージ = 1 フレームしか受け取らないため、長さの前置きで切り分け、
    /// 途中で終わったフレームは次の <see cref="Write"/> へ持ち越す。
    /// </para>
    /// </summary>
    internal sealed class DebugSocketRealtimeStream : Stream
    {
        private const int LengthPrefixSize = 4;
        private const int MaxPayloadLength = 16 * 1024 * 1024;

        private readonly object _gate = new();
        private readonly DebugSocketService _owner;
        private readonly byte[] _prefix = new byte[LengthPrefixSize];
        private int _prefixFilled;
        private byte[]? _frame;
        private int _frameLength;
        private int _frameFilled;
        private bool _failureReported;
        private bool _disposed;

        public DebugSocketRealtimeStream(DebugSocketService owner)
        {
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        }

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => !_disposed;
        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
            // 実際の送信順制御は service 側の queue / send loop が担う。
            // ここでは即時 flush の概念を持たせない。
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        /// <summary>
        /// 例外を呼び出し側へ出さない。logger は例外を受けると同じ束を送り直すため、
        /// 送れたフレームが重複し、送れないフレームで止まり続ける。
        /// </summary>
        public override void Write(byte[] buffer, int offset, int count)
        {
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                try
                {
                    SplitIntoFrames(buffer, offset, count);
                }
                catch (Exception exception)
                {
                    DiscardPartialFrame();
                    ReportFailureOnce($"realtime log の切り分けに失敗したため、この書き込みの残りを捨てます。 {exception}");
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            lock (_gate)
            {
                _disposed = true;
                DiscardPartialFrame();
            }

            base.Dispose(disposing);
        }

        private void SplitIntoFrames(byte[] buffer, int offset, int count)
        {
            var end = offset + count;
            while (offset < end)
            {
                if (_frame == null)
                {
                    var prefixBytes = Math.Min(LengthPrefixSize - _prefixFilled, end - offset);
                    Buffer.BlockCopy(buffer, offset, _prefix, _prefixFilled, prefixBytes);
                    _prefixFilled += prefixBytes;
                    offset += prefixBytes;
                    if (_prefixFilled < LengthPrefixSize)
                    {
                        return;
                    }

                    var payloadLength = BinaryPrimitives.ReadInt32LittleEndian(_prefix);
                    if (payloadLength <= 0 || payloadLength > MaxPayloadLength)
                    {
                        // 次のフレームの先頭が分からないので残りを捨て、次の書き込みを先頭とみなして戻る。
                        DiscardPartialFrame();
                        ReportFailureOnce($"realtime log の長さの前置きが不正なため、この書き込みの残りを捨てます。 length={payloadLength}");
                        return;
                    }

                    // realtime log は頻度が高いので、フレームごとに配列を作らず ArrayPool から借りる。
                    _frameLength = LengthPrefixSize + payloadLength;
                    _frame = ArrayPool<byte>.Shared.Rent(_frameLength);
                    Buffer.BlockCopy(_prefix, 0, _frame, 0, LengthPrefixSize);
                    _frameFilled = LengthPrefixSize;
                }

                var frameBytes = Math.Min(_frameLength - _frameFilled, end - offset);
                Buffer.BlockCopy(buffer, offset, _frame, _frameFilled, frameBytes);
                _frameFilled += frameBytes;
                offset += frameBytes;
                if (_frameFilled < _frameLength)
                {
                    return;
                }

                // 渡した時点で返却の責任は service 側へ移る。先に手放し、例外が出ても二重に返さない。
                var completed = _frame;
                _frame = null;
                _prefixFilled = 0;
                _owner.EnqueueRealtimeLogFrame(completed, _frameLength);
            }
        }

        private void DiscardPartialFrame()
        {
            var partial = _frame;
            _frame = null;
            _prefixFilled = 0;
            if (partial != null)
            {
                ArrayPool<byte>.Shared.Return(partial);
            }
        }

        private void ReportFailureOnce(string message)
        {
            if (_failureReported)
            {
                return;
            }

            _failureReported = true;
            Debug.LogError($"[DebugSocketRealtimeStream] {message}");
        }
    }
}
