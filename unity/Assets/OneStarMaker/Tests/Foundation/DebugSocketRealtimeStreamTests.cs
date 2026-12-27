#nullable enable

using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Net.WebSockets;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using NUnit.Framework;
using OneStarMaker.Foundation.DebugSocket;
using OneStarMaker.Runtime.DebugSocketServices;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStarMaker.Tests.Foundation
{
    /// <summary>
    /// <see cref="DebugSocketRealtimeStream"/> が、書き込みの区切りに依らず
    /// 「1 メッセージ = 長さの前置きつき 1 フレーム」で送信キューへ積む契約を固定する。
    /// 退行時の障害: 受信側が束の 2 件目以降を捨て、log が無言で欠ける。
    /// </summary>
    [TestFixture]
    public sealed class DebugSocketRealtimeStreamTests
    {
        private DebugSocketService _service = null!;
        private DebugSocketClientSession _session = null!;
        private ClientWebSocket _socket = null!;

        [SetUp]
        public void SetUp()
        {
            _service = new DebugSocketService(new DebugSocketOptions(), NullDebugCommandDispatcher.Instance);
            _socket = new ClientWebSocket();
            Connect(maxQueueLength: 16);
        }

        [TearDown]
        public void TearDown()
        {
            SetCurrentSession(null);
            _service.Dispose();
            _socket.Dispose();
        }

        [Test]
        public void Write_SingleFrame_IsQueuedAsIs()
        {
            var frame = Frame(5, seed: 1);

            _service.RealtimeStream.Write(frame, 0, frame.Length);

            AssertQueued(frame);
        }

        [Test]
        public void Write_SeveralFramesAtOnce_AreQueuedSeparately()
        {
            var frames = new[] { Frame(5, 1), Frame(300, 2), Frame(1, 3) };
            var batch = Concat(frames);

            _service.RealtimeStream.Write(batch, 0, batch.Length);

            AssertQueued(frames);
        }

        [TestCase(1, TestName = "Write_FrameSplitInsidePrefix_IsCarriedOver")]
        [TestCase(4, TestName = "Write_FrameSplitAfterPrefix_IsCarriedOver")]
        [TestCase(7, TestName = "Write_FrameSplitInsidePayload_IsCarriedOver")]
        [TestCase(16, TestName = "Write_SecondFrameSplitInsidePrefix_IsCarriedOver")]
        public void Write_SplitAt(int splitAt)
        {
            var frames = new[] { Frame(10, 1), Frame(20, 2) };
            var batch = Concat(frames);

            _service.RealtimeStream.Write(batch, 0, splitAt);
            _service.RealtimeStream.Write(batch, splitAt, batch.Length - splitAt);

            AssertQueued(frames);
        }

        [Test]
        public void Write_OneByteAtATime_IsReassembled()
        {
            var frames = new[] { Frame(3, 1), Frame(6, 2) };
            var batch = Concat(frames);

            for (var i = 0; i < batch.Length; i++)
            {
                _service.RealtimeStream.Write(batch, i, 1);
            }

            AssertQueued(frames);
        }

        [Test]
        public void Write_NonZeroOffset_ReadsOnlyTheGivenRange()
        {
            var frame = Frame(8, 1);
            var padded = Concat(new[] { new byte[] { 0xEE, 0xEE, 0xEE }, frame, new byte[] { 0xEE, 0xEE } });

            _service.RealtimeStream.Write(padded, 3, frame.Length);

            AssertQueued(frame);
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(16 * 1024 * 1024 + 1)]
        public void Write_InvalidLength_DropsTheRestAndRecoversOnNextWrite(int invalidLength)
        {
            var before = Frame(4, 1);
            var after = Frame(6, 2);
            var broken = new byte[12];
            BinaryPrimitives.WriteInt32LittleEndian(broken, invalidLength);
            var batch = Concat(new[] { before, broken });
            LogAssert.Expect(LogType.Error, new Regex("長さの前置きが不正"));

            Assert.DoesNotThrow(() => _service.RealtimeStream.Write(batch, 0, batch.Length));
            // 報告は一度だけ。2 度目の LogError は LogAssert が未処理の error として落とす。
            Assert.DoesNotThrow(() => _service.RealtimeStream.Write(broken, 0, broken.Length));
            _service.RealtimeStream.Write(after, 0, after.Length);

            AssertQueued(before, after);
        }

        [Test]
        public void Write_AfterDispose_IsIgnored()
        {
            var frame = Frame(5, 1);
            var stream = _service.RealtimeStream;
            stream.Dispose();

            Assert.DoesNotThrow(() => stream.Write(frame, 0, frame.Length));

            AssertQueued();
        }

        [Test]
        public void Write_WithoutSession_ReturnsTheRentedBufferOnce()
        {
            SetCurrentSession(null);
            var frame = Frame(100, 1);

            AssertRentedBufferIsReturnedOnce(frame.Length, () => _service.RealtimeStream.Write(frame, 0, frame.Length));

            Assert.That(_service.GetRuntimeDiagnosticsSnapshot().DroppedBeforeSessionCount, Is.EqualTo(1));
        }

        [Test]
        public void Write_QueueOverflow_ReturnsTheDroppedBufferOnceAndCountsIt()
        {
            Connect(maxQueueLength: 1);
            var first = Frame(100, 1);
            // 別の大きさの区分から借りさせ、1 件目の返却だけを見る。
            var second = Frame(5000, 2);

            AssertRentedBufferIsReturnedOnce(first.Length, () =>
            {
                _service.RealtimeStream.Write(first, 0, first.Length);
                _service.RealtimeStream.Write(second, 0, second.Length);
            });

            AssertQueued(second);
            Assert.That(_service.GetRuntimeDiagnosticsSnapshot().DroppedQueueOverflowCount, Is.EqualTo(1));
        }

        [Test]
        public void Dispose_WithPartialFrame_ReturnsTheRentedBufferOnce()
        {
            var frame = Frame(100, 1);

            AssertRentedBufferIsReturnedOnce(frame.Length, () =>
            {
                _service.RealtimeStream.Write(frame, 0, 50);
                _service.RealtimeStream.Dispose();
                _service.RealtimeStream.Dispose();
            });
        }

        /// <summary>
        /// 共有の pool は、同じ thread が最後に返した配列を次に貸す。二重に返すと、続けて借りた 2 本が同じ配列になる。
        /// </summary>
        private static void AssertRentedBufferIsReturnedOnce(int size, Action action)
        {
            var known = ArrayPool<byte>.Shared.Rent(size);
            ArrayPool<byte>.Shared.Return(known);

            action();

            var first = ArrayPool<byte>.Shared.Rent(size);
            var second = ArrayPool<byte>.Shared.Rent(size);
            try
            {
                Assert.That(ReferenceEquals(first, known), Is.True, "借りた配列が返っていない");
                Assert.That(ReferenceEquals(second, known), Is.False, "借りた配列が二重に返っている");
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(first);
                if (!ReferenceEquals(first, second))
                {
                    ArrayPool<byte>.Shared.Return(second);
                }
            }
        }

        private void Connect(int maxQueueLength)
        {
            _session = new DebugSocketClientSession(
                _service, _socket, maxQueueLength, CancellationToken.None);
            SetCurrentSession(_session);
        }

        private void SetCurrentSession(DebugSocketClientSession? session)
        {
            typeof(DebugSocketService)
                .GetField("_currentSession", BindingFlags.Instance | BindingFlags.NonPublic)!
                .SetValue(_service, session);
        }

        private void AssertQueued(params byte[][] expected)
        {
            var queue = (Queue<DebugSocketOutgoingFrame>)typeof(DebugSocketClientSession)
                .GetField("_outgoingMessages", BindingFlags.Instance | BindingFlags.NonPublic)!
                .GetValue(_session);
            Assert.That(queue.Select(frame => frame.AsSegment().ToArray()).ToArray(), Is.EqualTo(expected));
        }

        private static byte[] Frame(int payloadLength, byte seed)
        {
            var frame = new byte[4 + payloadLength];
            BinaryPrimitives.WriteInt32LittleEndian(frame, payloadLength);
            for (var i = 0; i < payloadLength; i++)
            {
                frame[4 + i] = (byte)(seed * 31 + i);
            }

            return frame;
        }

        private static byte[] Concat(IEnumerable<byte[]> parts) => parts.SelectMany(part => part).ToArray();
    }
}
