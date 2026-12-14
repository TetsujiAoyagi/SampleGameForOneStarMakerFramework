#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;
using UnityEngine.TestTools;
using H = OneStarMaker.Tests.Editor.Build.Units.UnitDemandHarness;
using F = OneStarMaker.Tests.Editor.Build.Units.UnitRegistrationFixture;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>
    /// 要求の組の取得の失敗の報告（HANDOFF S4-3b-4 の AC1・AC5）: 機械の 1 行とは別の人が読む行（error）、分類、取得元ごとの最後の試行、次の操作、
    /// 例外の文の後ろの報告。期待の文は HANDOFF の S1 の文から書く（製品の書式の method を使わない）。
    /// </summary>
    public sealed class ContentUnitSupplyFailureReportTests
    {
        private const int TimeoutMs = 60000;
        private static readonly string[] Bootstrap = { "common", "boot" };
        private static readonly string[] BootOnly = { "boot" };
        internal const string HumanPrefix = "[ContentUnits] Unit ";

        // HANDOFF §2.3 S1 の次の操作の文。
        internal const string UnreachableAction =
            "取得元の設定（OSMContentOrigin.json）の取得元（HTTP の server、または folder）が使えるか、この PC から届くかを確かめる。"
            + "画面が進まない時は Play を止めてやり直す。cache が保たれていれば、既に入った単位は次の Play で取り直さない。";
        private const string AbsentAction = "取得元が配る content の revision と、取得する revision が合っているかを確かめる。";
        private const string IntegrityAction = "取得元の content を配り直す。";

        [Test, Timeout(TimeoutMs)]
        public Task RequestFailure_WritesHumanErrorLineFirst() => H.WithAsync(async h =>
        {
            var origin = new ScriptedUnitOrigin(h.Origin);
            origin.Answers[F.Identity("u2")] = "Unavailable";
            var expected = "[ContentUnits] Unit request failed (batch 1: u2): unreachable — " + UnreachableAction
                           + " | origins: o:Fetch:Unavailable:connection refused";
            LogAssert.Expect(LogType.Error, expected);
            using var logs = new SupplyLogCapture(HumanPrefix, SupplyLogCapture.EndPrefix);
            h.Start(Bootstrap, origins: new IContentOrigin[] { origin });

            var error = await CatchAsync<ContentUnitSupplyException>(h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask());
            await logs.WaitForAsync(2);

            var lines = logs.Lines;
            var human = lines.Single(x => x.Line.StartsWith(HumanPrefix, StringComparison.Ordinal));
            Assert.That(human.Line, Is.EqualTo(expected), "行の頭から 組の番号と単位・分類・次の操作、後ろに取得元ごとの試行（P3・P9）");
            Assert.That(human.Type, Is.EqualTo(LogType.Error), "要求の組の人が読む行は error（P10）");
            Assert.That(human.OnMain, Is.True);
            Assert.That(human.Line, Does.Not.Contain("\n"), "Console の一覧に見える 1 行目に全部ある");
            var machine = lines.Single(x => x.Line.StartsWith(SupplyLogCapture.EndPrefix, StringComparison.Ordinal));
            Assert.That(machine.Type, Is.EqualTo(LogType.Warning), "機械の 1 行は今の水準のまま");
            Assert.That(machine.Line, Does.StartWith("[ContentUnits] supply batch=1 kind=Request units=u2 state=Failed deliveredBytes=0 "));
            Assert.That(error.Message, Does.StartWith("Units u2 were not acquired (UnitFailed): Unit u2 was not acquired (NotFound): "),
                "例外の文の頭は今のまま");
            Assert.That(error.Message, Does.EndWith(" | unreachable — " + UnreachableAction + " | origins: o:Fetch:Unavailable:connection refused"),
                "例外の文の後ろに分類・次の操作・取得元ごとの試行");
        }, BootOnly);

        // I1 の表の行ごと。取得元 o1・o2（同じ取得元の directory を包む）の u2 への振る舞いの組と、期待の分類。
        // MissingFile は directory の取得元の install の途中の file の欠け（1 つの取得元）。
        [TestCase("Unavailable,Unavailable", "unreachable", "NotFound", "Unavailable,Unavailable")]
        [TestCase("NotFound,NotFound", "not-found", "NotFound", "NotFound,NotFound")]
        [TestCase("NotFound,Unavailable", "unreachable", "NotFound", "NotFound,Unavailable")]
        [TestCase("WrongManifest,Unavailable", "integrity", "IntegrityFailure", "DigestMismatch,Unavailable")]
        [TestCase("Threw,Unavailable", "failed(NotFound)", "NotFound", "Threw,Unavailable")]
        [TestCase("MismatchedEntry,Unavailable", "failed(NotFound)", "NotFound", "MismatchedEntry,Unavailable")]
        [TestCase("MissingFile", "unreachable", "NotFound", "Unreachable")]
        [Timeout(TimeoutMs)]
        public Task ClassificationRows_MatchTheTable(string behaviors, string label, string unitState, string outcomes) => H.WithAsync(async h =>
        {
            var origins = behaviors.Split(',').Select((behavior, i) =>
            {
                var origin = new ScriptedUnitOrigin(ContentOrigins.Directory("o" + (i + 1), h.Fixture.Origin));
                if (behavior == "MissingFile") File.Delete(Path.Combine(h.Fixture.Origin, F.Identity("u2"), "content", "payload.bin"));
                else origin.Answers[F.Identity("u2")] = behavior;
                return origin;
            }).ToArray();
            var action = label switch
            {
                "unreachable" => UnreachableAction,
                "not-found" => AbsentAction,
                "integrity" => IntegrityAction,
                // 確定（他）: 状態の名前と理由だけ。
                _ => "No origin could deliver the target " + F.Identity("u2") + ".",
            };
            var head = "[ContentUnits] Unit request failed (batch 1: u2): " + label + " — " + action + " | origins: ";
            LogAssert.Expect(LogType.Error, new Regex("^" + Regex.Escape(head)));
            using var logs = new SupplyLogCapture(HumanPrefix);
            h.Start(Bootstrap, origins: origins);

            var error = await CatchAsync<ContentUnitSupplyException>(h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask());
            await logs.WaitForAsync(1);

            var line = logs.Lines.Single();
            Assert.That(line.Type, Is.EqualTo(LogType.Error));
            Assert.That(line.Line, Does.StartWith(head), "分類と次の操作（P1・P2・P4）");
            var attempts = line.Line.Substring(head.Length).Split(new[] { "; " }, StringSplitOptions.None).Select(x => x.Split(new[] { ':' }, 4)).ToArray();
            Assert.That(attempts.Select(x => x[0]), Is.EqualTo(origins.Select(x => x.Id)), "取得元ごとに 1 件、現れた順（P3）");
            Assert.That(attempts.Select(x => x[1]), Is.All.EqualTo("Fetch"));
            Assert.That(attempts.Select(x => x[2]), Is.EqualTo(outcomes.Split(',')));
            Assert.That(attempts.Select(x => x.Length), Is.All.EqualTo(4), "理由がある");
            Assert.That(error.Message, Does.StartWith("Units u2 were not acquired (UnitFailed): Unit u2 was not acquired (" + unitState + "): "));
            Assert.That(error.Message, Does.Contain(" | " + line.Line.Substring("[ContentUnits] Unit request failed (batch 1: u2): ".Length)),
                "例外の文の後ろは人が読む行と同じ報告");
        }, BootOnly);

        // AC5: 2 単位の組の 1 つ目が入り 2 つ目が届かずに失敗した後、次の session（次の Play）の同じ要求は 1 つ目を取得元から取り直さない。
        [Test, Timeout(TimeoutMs)]
        public Task NextSession_SkipsInstalledUnits() => H.WithAsync(async h =>
        {
            var origin = new ScriptedUnitOrigin(h.Origin);
            origin.Answers[F.Identity("u1")] = "Unavailable";
            LogAssert.Expect(LogType.Error, new Regex("^" + Regex.Escape("[ContentUnits] Unit request failed (batch 1: group,u1): unreachable — ")));
            using (var logs = new SupplyLogCapture(HumanPrefix))
            {
                h.Start(Bootstrap, origins: new IContentOrigin[] { origin });
                await CatchAsync<ContentUnitSupplyException>(h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None).AsTask());
                await logs.WaitForAsync(1);
            }
            var failed = h.Supply.Records.Single();
            Assert.That(string.Join(",", failed.Units) + ":" + failed.State + ":" + failed.DeliveredBytes,
                Is.EqualTo("group,u1:Failed:" + F.PayloadBytes("group")), "前提: group は入り、u1 で失敗した");
            await h.CloseAsync();

            var next = H.For(h.Fixture);
            try
            {
                next.Start(Bootstrap);
                await next.Supply.EnsureRegisteredAsync("u1", CancellationToken.None);
                var record = next.Supply.Records.Single();
                Assert.That(string.Join(",", record.Units) + ":" + record.State, Is.EqualTo("group,u1:Succeeded"));
                Assert.That(record.AlreadyInstalled, Is.EqualTo(1), "group は前の Play で入った物（P11）");
                Assert.That(record.DeliveredBytes, Is.EqualTo(F.PayloadBytes("u1")), "u1 だけを取る");
                Assert.That(next.Origin.OpenedSnapshot().Where(x => x.StartsWith(F.Identity("group") + "/", StringComparison.Ordinal)), Is.Empty,
                    "group の取得元を開かない");
            }
            finally
            {
                await next.CloseAsync();
                next.DestroyTextures();
            }
        }, BootOnly);

        internal static async Task<T> CatchAsync<T>(Task task) where T : Exception
        {
            try { await task; }
            catch (T expected) { return expected; }
            catch (Exception other) { Assert.Fail("Expected " + typeof(T).Name + " but got " + other); }
            Assert.Fail("Expected " + typeof(T).Name + " but the task succeeded.");
            return null!;
        }
    }

    /// <summary>
    /// 単位の identity ごとに振る舞いを決める取得元の包み。照会（<see cref="Answers"/>: Unavailable・NotFound・Threw・MismatchedEntry・WrongManifest）と、
    /// content の file を段ごとに渡す読み（<see cref="Staged"/>）。他の単位と他の file は中身のまま。
    /// </summary>
    internal sealed class ScriptedUnitOrigin : IContentOrigin
    {
        private readonly IContentOrigin _inner;

        internal ScriptedUnitOrigin(IContentOrigin inner) => _inner = inner;

        public string Id => _inner.Id;
        internal Dictionary<string, string> Answers { get; } = new(StringComparer.Ordinal);
        internal Dictionary<string, StagedPayload> Staged { get; } = new(StringComparer.Ordinal);

        public Task<ContentOriginAnswer> FindAsync(ContentOriginQuery query, CancellationToken cancellationToken)
        {
            if (query.Revision != null && Answers.TryGetValue(query.Revision, out var behavior))
            {
                switch (behavior)
                {
                    case "Unavailable": return Task.FromResult(ContentOriginAnswer.Unavailable("connection refused"));
                    case "NotFound": return Task.FromResult(ContentOriginAnswer.NotFound("404 Not Found"));
                    case "Threw": throw new InvalidOperationException("origin bug");
                    case "MismatchedEntry":
                        return Task.FromResult(ContentOriginAnswer.Found(new ContentOriginEntry(query.ContentSet, query.Target, "r9", null, "r9")));
                }
            }
            return _inner.FindAsync(query, cancellationToken);
        }

        public IContentArtifactSource OpenArtifacts(ContentOriginEntry entry) => new Source(this, entry.Revision, _inner.OpenArtifacts(entry));

        private sealed class Source : IContentArtifactSource
        {
            private readonly ScriptedUnitOrigin _owner;
            private readonly string _identity;
            private readonly IContentArtifactSource _inner;

            internal Source(ScriptedUnitOrigin owner, string identity, IContentArtifactSource inner) { _owner = owner; _identity = identity; _inner = inner; }

            public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken)
            {
                if (relativePath == "transport.json" && _owner.Answers.TryGetValue(_identity, out var behavior) && behavior == "WrongManifest")
                    return Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes("{\"other\":true}"), false));
                if (relativePath == "content/payload.bin" && _owner.Staged.TryGetValue(_identity, out var staged))
                    return staged.OpenAsync(_inner, relativePath, cancellationToken);
                return _inner.OpenReadAsync(relativePath, cancellationToken);
            }

            public void Dispose() => _inner.Dispose();
        }
    }

    /// <summary>
    /// content の file を段ごとに渡す読み。段 0 は open、段 k（1 から）は k 回目の読み。各段は入った時に <see cref="Entered"/> が終わり、
    /// <see cref="Allow"/>（か <see cref="AllowAll"/>）まで進まない。読みは 1 回に <c>chunk</c> bytes まで返し、<c>failAtRead</c> 回目の読みは
    /// 取得元の失敗を投げる。段の待ちは取得の token の取消でも抜ける。test は時間で待たず、段の signal で時計を進める。
    /// </summary>
    internal sealed class StagedPayload
    {
        private readonly int _chunk;
        private readonly int _failAtRead;
        private readonly ConcurrentDictionary<int, TaskCompletionSource<bool>> _entered = new();
        private readonly ConcurrentDictionary<int, TaskCompletionSource<bool>> _allowed = new();
        private volatile bool _all;

        internal StagedPayload(int chunk, int failAtRead = -1) { _chunk = chunk; _failAtRead = failAtRead; }

        private static TaskCompletionSource<bool> New(int _) => new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal Task Entered(int step) => _entered.GetOrAdd(step, New).Task;
        internal void Allow(int step) => _allowed.GetOrAdd(step, New).TrySetResult(true);

        internal void AllowAll()
        {
            _all = true;
            foreach (var gate in _allowed.Values) gate.TrySetResult(true);
        }

        private async Task Gate(int step, CancellationToken token)
        {
            _entered.GetOrAdd(step, New).TrySetResult(true);
            var allowed = _allowed.GetOrAdd(step, New);
            if (_all) allowed.TrySetResult(true);
            using (token.Register(() => allowed.TrySetCanceled(token))) await allowed.Task;
        }

        internal async Task<Stream> OpenAsync(IContentArtifactSource inner, string relativePath, CancellationToken token)
        {
            await Gate(0, token);
            using var source = await inner.OpenReadAsync(relativePath, token);
            using var copy = new MemoryStream();
            await source.CopyToAsync(copy);
            return new StepStream(this, copy.ToArray());
        }

        private sealed class StepStream : Stream
        {
            private readonly StagedPayload _owner;
            private readonly byte[] _bytes;
            private int _position;
            private int _reads;

            internal StepStream(StagedPayload owner, byte[] bytes) { _owner = owner; _bytes = bytes; }

            public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                var step = Interlocked.Increment(ref _reads);
                await _owner.Gate(step, cancellationToken);
                if (step == _owner._failAtRead) throw new ContentDeliveryException(ContentDeliveryFailureCode.TransportFailure, "connection reset");
                var n = Math.Min(Math.Min(_owner._chunk, count), _bytes.Length - _position);
                Array.Copy(_bytes, _position, buffer, offset, n);
                _position += n;
                return n;
            }

            public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer, offset, count, CancellationToken.None).GetAwaiter().GetResult();
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }
    }
}
