#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Tests.BuildContent.Distribution
{
    /// <summary>止まる規則の表（AC2）。installer の失敗は 13 個の code（S4-3c-2 で UsageUnknown を足した）と未知の例外を、証拠と読み直しの全ての組で表の行に 1 つずつ割り当てる。</summary>
    public sealed class ContentAcquisitionRulesTests
    {
        private static IEnumerable<TestCaseData> InstallFailureCases()
        {
            var codes = Enum.GetValues(typeof(ContentDeliveryFailureCode)).Cast<ContentDeliveryFailureCode?>().Append(null).ToArray();
            Assert.That(codes, Has.Length.EqualTo(14));
            foreach (var code in codes)
            foreach (var source in new[] { false, true })
            foreach (var delivered in new[] { false, true })
            foreach (var present in new[] { false, true })
                yield return new TestCaseData(code, source, delivered, present)
                    .SetName("InstallFailure(" + (code?.ToString() ?? "UnknownException") + ",i=" + source + ",ii=" + delivered + ",present=" + present + ")");
        }

        [TestCaseSource(nameof(InstallFailureCases))]
        public void InstallFailure_IsDecidedByEvidenceAndTheReRead_NotByTheCode(ContentDeliveryFailureCode? code, bool source, bool delivered, bool present)
        {
            var decision = ContentAcquisitionRules.ForInstallFailure(code, source, delivered, present);
            if (present)
                Assert.That(decision.Action, Is.EqualTo(ContentAcquisitionAction.ReapplyArrival), "到着点に現れた対象は code に依らず到着点の側");
            else if (delivered)
                Assert.That((decision.Action, decision.Kind), Is.EqualTo((ContentAcquisitionAction.NextOrigin, ContentOriginFailureKind.Integrity)));
            else if (source)
                Assert.That((decision.Action, decision.Kind), Is.EqualTo((ContentAcquisitionAction.NextOrigin, ContentOriginFailureKind.Unreachable)));
            else
                Assert.That((decision.Action, decision.State), Is.EqualTo((ContentAcquisitionAction.End, ContentAcquisitionState.ArrivalFailure)),
                    "証拠の無い失敗は取得元を替えても直らない");
        }

        // 規則の型は internal なので、test の引数は名前で受ける（public の test method に internal の型を出さない）。
        // 確定した破損は installed を変えてよい取得（要求。evict が真）だけが段 3 へ進んで取り直し、先読み（偽）は諦める。
        // 判定できない・別の版の entry はどちらでも消さずに止める。
        [TestCase("Absent", true, "Proceed", null)]
        [TestCase("SameDigestVerified", true, "End", "AlreadyInstalled")]
        [TestCase("DifferentDigest", true, "End", "ArrivalDigestConflict")]
        [TestCase("ConfirmedCorrupt", true, "Proceed", null)]
        [TestCase("ConfirmedCorrupt", false, "End", "ArrivalFailure")]
        [TestCase("Unverified", true, "End", "ArrivalFailure")]
        [TestCase("Unverified", false, "End", "ArrivalFailure")]
        [TestCase("CacheUnreadable", true, "End", "ArrivalFailure")]
        [TestCase("Absent", false, "Proceed", null)]
        [TestCase("DifferentDigest", false, "End", "ArrivalDigestConflict")]
        public void Arrival(string observation, bool evict, string action, string? state)
        {
            var decision = ContentAcquisitionRules.ForArrival(Parse<ContentArrivalObservation>(observation),
                evict ? ContentAcquisitionIntent.Demand : ContentAcquisitionIntent.Speculative);
            Assert.That(decision.Action.ToString(), Is.EqualTo(action));
            if (state != null) Assert.That(decision.State.ToString(), Is.EqualTo(state));
        }

        [TestCase("Matched", "Proceed", null, "None")]
        [TestCase("Unreachable", "NextOrigin", null, "Unreachable")]
        [TestCase("DigestMismatch", "NextOrigin", null, "Integrity")]
        [TestCase("TooLarge", "NextOrigin", null, "Integrity")]
        [TestCase("ManifestInvalid", "End", "TargetUnusable", "None")]
        [TestCase("IdentityMismatch", "End", "TargetUnusable", "None")]
        [TestCase("TargetMismatch", "End", "TargetUnusable", "None")]
        [TestCase("Incompatible", "End", "TargetUnusable", "None")]
        [TestCase("OverBudget", "End", "ArrivalFailure", "None")]
        [TestCase("HashUnavailable", "End", "ArrivalFailure", "None")]
        public void PreRead(string outcome, string action, string? state, string kind)
        {
            var decision = ContentAcquisitionRules.ForPreRead(Parse<ContentPreReadOutcome>(outcome));
            Assert.That(decision.Action.ToString() + "/" + decision.Kind, Is.EqualTo(action + "/" + kind));
            if (state != null) Assert.That(decision.State.ToString(), Is.EqualTo(state));
        }

        [Test]
        public void EveryArrivalAndPreReadValueIsInTheTable()
        {
            // S4-3c-2 で CorruptOrUnverified を ConfirmedCorrupt と Unverified に分けた。
            Assert.That(Enum.GetNames(typeof(ContentArrivalObservation)), Has.Length.EqualTo(6));
            // S4-3c-4 で到着点の側の hash の失敗（HashUnavailable）を足した。
            Assert.That(Enum.GetNames(typeof(ContentPreReadOutcome)), Has.Length.EqualTo(10));
        }

        private static T Parse<T>(string name) where T : struct => (T)Enum.Parse(typeof(T), name);

        [Test]
        public void Query_OnlyFoundProceeds()
        {
            foreach (ContentQueryOutcome outcome in Enum.GetValues(typeof(ContentQueryOutcome)))
                Assert.That(ContentAcquisitionRules.ForQuery(outcome).Action,
                    Is.EqualTo(outcome == ContentQueryOutcome.Found ? ContentAcquisitionAction.Proceed : ContentAcquisitionAction.NextOrigin), outcome.ToString());
        }

        // 照会の答えの種類（取得元が尽きた時の分類だけに使う。行動は上の Query_OnlyFoundProceeds）。
        [TestCase("NotFound", "Absent")]
        [TestCase("Unavailable", "Unreachable")]
        [TestCase("Threw", "Unanswered")]
        [TestCase("MismatchedEntry", "Unanswered")]
        [TestCase("MissingDigest", "Unanswered")]
        public void Query_KindSeparatesAbsentFromUnreachable(string outcome, string kind)
            => Assert.That(ContentAcquisitionRules.ForQuery(Parse<ContentQueryOutcome>(outcome)).Kind.ToString(), Is.EqualTo(kind));

        // 取得元が尽きた時の分類の許可の列（HANDOFF S4-3b-4 の I1）。引数は取得元ごとの最後の試行の種類。
        // 状態の NotFound だけで分類すると全て 404 を「届かない」と読む（P1）。整合性は届かない取得元と混ざっても整合性（P2）。
        [TestCase("Unreachable", "Unreachable")]
        [TestCase("Unreachable,Unreachable", "Unreachable")]
        [TestCase("Absent,Absent", "Absent")]
        [TestCase("Absent", "Absent")]
        [TestCase("Absent,Unreachable", "Unreachable")]
        [TestCase("Unreachable,Absent", "Unreachable")]
        [TestCase("Integrity,Unreachable", "Integrity")]
        [TestCase("Unreachable,Integrity,Absent", "Integrity")]
        [TestCase("Integrity", "Integrity")]
        [TestCase("Unanswered,Unreachable", "Settled")]
        [TestCase("Absent,Unanswered", "Settled")]
        [TestCase("Integrity,Unanswered", "Integrity")]
        [TestCase("None,Unreachable", "Settled")]
        [TestCase("", "Settled")]
        public void ExhaustedClassification_FollowsThePermitList(string kinds, string expected)
        {
            var parsed = kinds.Length == 0 ? Array.Empty<ContentOriginFailureKind>() : kinds.Split(',').Select(Parse<ContentOriginFailureKind>).ToArray();
            Assert.That(ContentAcquisitionRules.ClassifyExhausted(parsed).ToString(), Is.EqualTo(expected));
        }

        [Test]
        public void SuccessAndExhaustion()
        {
            Assert.That(ContentAcquisitionRules.ForInstallSuccess(false).State, Is.EqualTo(ContentAcquisitionState.Acquired));
            Assert.That(ContentAcquisitionRules.ForInstallSuccess(true).State, Is.EqualTo(ContentAcquisitionState.AlreadyInstalled));
            Assert.That(ContentAcquisitionRules.ForExhausted(true).State, Is.EqualTo(ContentAcquisitionState.IntegrityFailure));
            Assert.That(ContentAcquisitionRules.ForExhausted(false).State, Is.EqualTo(ContentAcquisitionState.NotFound));
        }
    }
}
