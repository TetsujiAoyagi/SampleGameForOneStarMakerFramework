#nullable enable

using System;
using System.IO;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>
    /// 何を壊れと確定してよいかの policy（HANDOFF S4-3c-2 の §2.1・A1-1・§5 の単体テスト）。Unity も file system の状態も使わない表の test
    /// （不在の確定だけは列挙の関数を差し替えて渡す）。期待は表の値で、製品の method から算出しない。
    /// </summary>
    public sealed class ContentCacheDamageTests
    {
        private const string Digest = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
        private const string Other = "fedcba9876543210fedcba9876543210fedcba9876543210fedcba9876543210";

        private static IOException Sharing(int code) => new("sharing violation", unchecked((int)0x80070000) | code);

        private static ContentDeliveryException Wrap(ContentDeliveryFailureCode code, Exception? inner) => new(code, "wrapped", inner);

        // AC7 (e): 包んだ側の code が破損に見えても、inner が取消・access denied・共有違反なら判定できない。表に無い code と例外型、
        // 列挙で確かめていない「file が無い」も判定できない（分類できない物は判定できないに倒す）。
        [Test]
        public void WrappedAndUnknownFailures_AreUndetermined()
        {
            var undetermined = new Exception[]
            {
                Wrap(ContentDeliveryFailureCode.IntegrityMismatch, new OperationCanceledException()),
                Wrap(ContentDeliveryFailureCode.InvalidManifest, new OperationCanceledException()),
                Wrap(ContentDeliveryFailureCode.IntegrityMismatch, new UnauthorizedAccessException()),
                Wrap(ContentDeliveryFailureCode.InvalidManifest, new UnauthorizedAccessException()),
                Wrap(ContentDeliveryFailureCode.IntegrityMismatch, Sharing(32)),
                Wrap(ContentDeliveryFailureCode.InvalidManifest, Sharing(33)),
                Wrap(ContentDeliveryFailureCode.InvalidManifest, new IOException("other I/O")),
                Wrap(ContentDeliveryFailureCode.IoFailure, Wrap(ContentDeliveryFailureCode.IntegrityMismatch, Sharing(32))),
                Wrap(ContentDeliveryFailureCode.IntegrityMismatch, new ContentReparsePointException("x")),
                Wrap(ContentDeliveryFailureCode.InstallConflict, new ContentReparsePointException("x")),
                Wrap(ContentDeliveryFailureCode.Busy, null),
                Wrap(ContentDeliveryFailureCode.LockUnavailable, null),
                Wrap(ContentDeliveryFailureCode.IoFailure, null),
                Wrap(ContentDeliveryFailureCode.TransportFailure, null),
                Wrap((ContentDeliveryFailureCode)999, null),
                Wrap(ContentDeliveryFailureCode.Busy, new ContentDirectoryException(ContentDirectoryFailureCode.RevisionBusy, "busy", "r", "t")),
                new NotSupportedException(),
                new InvalidOperationException(),
                // 包まれていない構文の誤りに見える型も、どこで起きたか分からないので判定できない（構文の誤りを読んだ所は InvalidManifest に包む）。
                new FormatException(),
                new ArgumentException("path"),
                new InvalidDataException(),
                new OperationCanceledException(),
                new FileNotFoundException(),
                new DirectoryNotFoundException(),
                Wrap(ContentDeliveryFailureCode.IoFailure, new FileNotFoundException()),
            };
            foreach (var failure in undetermined)
                Assert.That(ContentCacheDamage.ClassifyFailure(failure), Is.EqualTo(ContentCacheVerdict.Undetermined), Describe(failure));
            // 不在を列挙で確かめられない（列挙が失敗した）時も判定できない。
            Assert.That(ContentCacheDamage.ClassifyFailure(new FileNotFoundException(), () => throw new UnauthorizedAccessException()),
                Is.EqualTo(ContentCacheVerdict.Undetermined));
            Assert.That(ContentCacheDamage.ClassifyFailure(new FileNotFoundException(), () => false), Is.EqualTo(ContentCacheVerdict.Undetermined));
        }

        // bytes を読めた上の不一致と、親の列挙で確かめた不在だけが確定した破損。
        [Test]
        public void ReadMismatchesAndListedAbsence_AreConfirmed()
        {
            var confirmed = new Exception[]
            {
                Wrap(ContentDeliveryFailureCode.InvalidManifest, null),
                Wrap(ContentDeliveryFailureCode.IntegrityMismatch, null),
                Wrap(ContentDeliveryFailureCode.MissingFile, null),
                Wrap(ContentDeliveryFailureCode.IdentityMismatch, null),
                Wrap(ContentDeliveryFailureCode.InvalidManifest, new FormatException()),
                Wrap(ContentDeliveryFailureCode.InvalidManifest, new ArgumentException("json")),
            };
            foreach (var failure in confirmed)
                Assert.That(ContentCacheDamage.ClassifyFailure(failure), Is.EqualTo(ContentCacheVerdict.Confirmed), Describe(failure));
            Assert.That(ContentCacheDamage.ClassifyFailure(new FileNotFoundException(), () => true), Is.EqualTo(ContentCacheVerdict.Confirmed));
            Assert.That(ContentCacheDamage.ClassifyFailure(Wrap(ContentDeliveryFailureCode.IoFailure, new DirectoryNotFoundException()), () => true),
                Is.EqualTo(ContentCacheVerdict.Confirmed));
            // manifest の互換の不一致は別の版。
            Assert.That(ContentCacheDamage.ClassifyFailure(Wrap(ContentDeliveryFailureCode.CompatibilityMismatch, null)), Is.EqualTo(ContentCacheVerdict.Foreign));
            Assert.That(ContentCacheDamage.ClassifyFailure(Wrap(ContentDeliveryFailureCode.TargetMismatch, null)), Is.EqualTo(ContentCacheVerdict.Foreign));
        }

        [Test]
        public void ReceiptTable()
        {
            ContentInstallReceipt Receipt(Action<ContentInstallReceipt>? change = null)
            {
                var value = new ContentInstallReceipt
                {
                    version = 1, manifestSha256 = Digest, contentSet = "set", revision = "r1", target = "StandaloneWindows64-Player",
                    installedUtc = "2026-12-09T00:00:00.0000000Z",
                };
                change?.Invoke(value);
                return value;
            }

            Assert.That(ContentCacheDamage.ClassifyReceipt(Receipt(), "set", "r1"), Is.EqualTo(ContentCacheVerdict.Valid));
            Assert.That(ContentCacheDamage.ClassifyReceipt(Receipt(x => x.version = 2), "set", "r1"), Is.EqualTo(ContentCacheVerdict.Foreign));
            Assert.That(ContentCacheDamage.ClassifyReceipt(Receipt(x => x.target = "Android-Player"), "set", "r1"), Is.EqualTo(ContentCacheVerdict.Foreign));
            Assert.That(ContentCacheDamage.ClassifyReceipt(Receipt(x => x.version = 0), "set", "r1"), Is.EqualTo(ContentCacheVerdict.Confirmed));
            Assert.That(ContentCacheDamage.ClassifyReceipt(Receipt(x => x.target = ""), "set", "r1"), Is.EqualTo(ContentCacheVerdict.Confirmed));
            Assert.That(ContentCacheDamage.ClassifyReceipt(Receipt(x => x.manifestSha256 = ""), "set", "r1"), Is.EqualTo(ContentCacheVerdict.Confirmed));
            Assert.That(ContentCacheDamage.ClassifyReceipt(Receipt(x => x.installedUtc = "not a time"), "set", "r1"), Is.EqualTo(ContentCacheVerdict.Confirmed));
            Assert.That(ContentCacheDamage.ClassifyReceipt(Receipt(x => x.revision = "r2"), "set", "r1"), Is.EqualTo(ContentCacheVerdict.Confirmed));
            Assert.That(ContentCacheDamage.ClassifyReceipt(Receipt(x => x.contentSet = "other"), "set", "r1"), Is.EqualTo(ContentCacheVerdict.Confirmed));
            Assert.That(ContentCacheDamage.ClassifyReceipt(null, "set", "r1"), Is.EqualTo(ContentCacheVerdict.Confirmed));

            // 判定の順: 自己一致の後に期待と比べる。自己一致しなければ破損、自己一致して期待と違えば衝突。
            Assert.That(ContentCacheDamage.ClassifyDigests(Digest, Digest, null), Is.EqualTo(ContentCacheVerdict.Valid));
            Assert.That(ContentCacheDamage.ClassifyDigests(Digest, Digest, Digest), Is.EqualTo(ContentCacheVerdict.Valid));
            Assert.That(ContentCacheDamage.ClassifyDigests(Digest, Digest, Other), Is.EqualTo(ContentCacheVerdict.IdentityCollision));
            Assert.That(ContentCacheDamage.ClassifyDigests(Digest, Other, Other), Is.EqualTo(ContentCacheVerdict.Confirmed));
            Assert.That(ContentCacheDamage.ClassifyDigests(Digest, Other, null), Is.EqualTo(ContentCacheVerdict.Confirmed));
        }

        [Test]
        public void ControlRecordTable()
        {
            Assert.That(ContentCacheDamage.ClassifyRecord(1, true), Is.EqualTo(ContentCacheVerdict.Valid));
            Assert.That(ContentCacheDamage.ClassifyRecord(1, false), Is.EqualTo(ContentCacheVerdict.Confirmed));
            Assert.That(ContentCacheDamage.ClassifyRecord(0, true), Is.EqualTo(ContentCacheVerdict.Confirmed));
            Assert.That(ContentCacheDamage.ClassifyRecord(2, false), Is.EqualTo(ContentCacheVerdict.Foreign));
            // 保持の記録 3 つと、この版が退役させた名前（前の版の保護の記録）。知らない名前は別の版の物として消さない。
            Assert.That(ContentCacheDamage.ClassifyControlName("roots.json"), Is.EqualTo(ContentControlFile.Roots));
            Assert.That(ContentCacheDamage.ClassifyControlName("usage.json"), Is.EqualTo(ContentControlFile.Usage));
            Assert.That(ContentCacheDamage.ClassifyControlName("budget.json"), Is.EqualTo(ContentControlFile.Budget));
            Assert.That(ContentCacheDamage.ClassifyControlName("known-good.json"), Is.EqualTo(ContentControlFile.Retired));
            Assert.That(ContentCacheDamage.ClassifyControlName("last-sweep.json"), Is.EqualTo(ContentControlFile.LastSweep));
            Assert.That(ContentCacheDamage.ClassifyControlName("transaction.lock"), Is.EqualTo(ContentControlFile.Lock));
            Assert.That(ContentCacheDamage.ClassifyControlName("roots.json.0a.tmp"), Is.EqualTo(ContentControlFile.Temporary));
            Assert.That(ContentCacheDamage.ClassifyControlName("pins.json"), Is.EqualTo(ContentControlFile.Foreign));
        }

        private static string Describe(Exception failure)
        {
            var text = failure.GetType().Name;
            for (var inner = failure.InnerException; inner != null; inner = inner.InnerException) text += " <- " + inner.GetType().Name;
            return failure is ContentDeliveryException delivery ? delivery.Code + ": " + text : text;
        }
    }
}
