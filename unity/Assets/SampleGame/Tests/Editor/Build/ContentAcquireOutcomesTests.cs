#nullable enable

using OneStarMaker.Editor.Play;
using System;
using NUnit.Framework;
using SampleGame.DependOnAll.Editor.Build;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>id ごとの取得の結果の保持。保存先の口を差し替え、件数と読めない値の扱いを見る。</summary>
    public sealed class ContentAcquireOutcomesTests
    {
        private string _stored = "";

        [SetUp]
        public void SetUp() => _stored = "";

        private ContentAcquireOutcomes Store() => new(() => _stored, json => _stored = json);

        private static ContentAcquireOutcome Outcome(int operation, string state = "Acquired") =>
            new() { operation = operation, operationId = "id-" + operation, state = state, trigger = ContentAcquireTriggers.Request };

        [Test]
        public void AnEarlierId_IsReadableAfterALaterOperationWroteItsOutcome()
        {
            var store = Store();
            store.Save(Outcome(1));
            store.Save(Outcome(2, "NotFound"));
            Assert.That(store.TryGet("id-1", out var first), Is.True);
            Assert.That((first.operation, first.state, first.trigger), Is.EqualTo((1, "Acquired", ContentAcquireTriggers.Request)));
            Assert.That(Store().TryGet("id-2", out var second), Is.True, "別の読み手も同じ保存先から読む");
            Assert.That(second.state, Is.EqualTo("NotFound"));
        }

        [Test]
        public void TheNinthOutcome_PushesOutTheOldest()
        {
            var store = Store();
            for (var i = 1; i <= ContentAcquireOutcomes.Capacity + 1; i++) store.Save(Outcome(i));
            Assert.That(store.TryGet("id-1", out _), Is.False);
            for (var i = 2; i <= ContentAcquireOutcomes.Capacity + 1; i++) Assert.That(store.TryGet("id-" + i, out _), Is.True, "id-" + i);
        }

        [Test]
        public void TheSameId_IsReplacedNotDuplicated()
        {
            var store = Store();
            store.Save(Outcome(1));
            for (var i = 0; i < ContentAcquireOutcomes.Capacity; i++) store.Save(Outcome(1, "Canceled"));
            store.Save(Outcome(2));
            Assert.That(store.TryGet("id-1", out var replaced), Is.True);
            Assert.That(replaced.state, Is.EqualTo("Canceled"));
        }

        [Test]
        public void UnreadableOrMissingValues_ReadAsNoOutcome()
        {
            Assert.That(Store().TryGet("id-1", out _), Is.False);
            _stored = "{ not json";
            Assert.That(Store().TryGet("id-1", out _), Is.False);
            Assert.That(Store().TryGet("", out _), Is.False);
            var throwing = new ContentAcquireOutcomes(() => throw new InvalidOperationException("fixture"), _ => { });
            Assert.That(throwing.TryGet("id-1", out _), Is.False);
            _stored = "{ not json";
            Store().Save(Outcome(3));
            Assert.That(Store().TryGet("id-3", out _), Is.True, "読めない値の上にも書ける");
        }

        [Test]
        public void AnOutcomeWithoutAnId_IsNotSaved()
        {
            Assert.Throws<ArgumentException>(() => Store().Save(new ContentAcquireOutcome { operation = 1 }));
        }
    }
}
