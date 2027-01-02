#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.ContentResolution;
using UnityEngine;
using H = OneStarMaker.Tests.Editor.Build.Units.UnitDemandHarness;
using F = OneStarMaker.Tests.Editor.Build.Units.UnitRegistrationFixture;

namespace OneStarMaker.Tests.Editor.Build.Units
{
    /// <summary>
    /// まだ取っていない単位を、要求の時点で取得して同じ session に足す（fake の native、temp の取得元と cache）。
    /// 答えの同値、組の all-or-nothing と巻き戻し、取得の合流、停止と lease、loader の準備と照合、単位でない経路の拒否。
    /// </summary>
    public sealed class ContentUnitDemandTests
    {
        private static readonly string[] Bootstrap = { "common", "boot" };
        private static readonly string[] BootOnly = { "boot" };
        private static readonly string[] CommonOnly = { "common" };

        // ─── AC-1: 答えは登録の経緯に依らない ───

        [Test]
        public Task AddedUnits_AnswerLikeTheFullRegistration_InEitherOrder() => UnitRegistrationFixture.WithAsync(async f =>
        {
            var fullSession = f.Register("common", "boot", "group", "u1", "u2");
            var full = Answers(fullSession);
            await fullSession.CloseAsync();
            foreach (var order in new[] { new[] { "u2", "u1" }, new[] { "u1", "u2" } })
            {
                var h = H.For(f);
                try
                {
                    h.Start(Bootstrap);
                    var u1Before = h.Session.ResolveEntry("TexU1", BuildContentKind.Object, "Full");
                    Assert.That(u1Before.Entry, Is.Null, "追加の前の u1 の key は別の単位の entry を返さない");
                    Assert.That(u1Before.UnregisteredUnit, Is.EqualTo("u1"));
                    var u1Answers = new List<string>();
                    foreach (var unit in order)
                    {
                        await h.Supply.EnsureRegisteredAsync(unit, CancellationToken.None);
                        if (h.Session.HasUnit("u1")) u1Answers.Add(Answer(h.Session, "TexU1", BuildContentKind.Object, "Full"));
                    }
                    Assert.That(Answers(h.Session), Is.EqualTo(full), "順 " + string.Join(",", order));
                    Assert.That(u1Answers.Distinct().Count(), Is.EqualTo(1), "u1 の key は u2 の追加の前と後で同じ entry");
                }
                finally { await h.CloseAsync(); h.DestroyTextures(); }
            }
        });

        private static List<string> Answers(ContentDirectorySession session)
        {
            var answers = new List<string>();
            foreach (var (_, _, roots) in F.Tree)
                foreach (var (key, kind, _) in roots)
                    foreach (var representation in new[] { "Full", "Whitebox", "" })
                        answers.Add(Answer(session, key, kind, representation));
            return answers;
        }

        private static string Answer(ContentDirectorySession session, string key, BuildContentKind kind, string representation)
        {
            var resolution = session.ResolveEntry(key, kind, representation);
            return key + "|" + representation + "|" + resolution.Layer?.UnitName + "|" + resolution.Entry?.LogicalKey + "|" + resolution.Entry?.Representation
                   + "|" + resolution.Entry?.FileGuid;
        }

        // NUnit の非同期の例外の assert は task を同期で待つので、main thread へ戻る継続を待つ task では死鎖する。await で受ける。
        private static async Task<T> CatchAsync<T>(Task task) where T : Exception
        {
            try { await task; }
            catch (T expected) { return expected; }
            catch (Exception other) { Assert.Fail("Expected " + typeof(T).Name + " but got " + other); }
            Assert.Fail("Expected " + typeof(T).Name + " but the task succeeded.");
            return null!;
        }

        // ─── AC-2: native の id の重なりは組ごと巻き戻し、直せば成功する ───

        [Test]
        public Task NativeIdClash_RollsBackTheWholeBatch_AndTheFixedRequestSucceeds() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            H.ExpectRequestFailureLine();
            await h.Loader.LoadSceneAsync(H.Scene("SceneU2"));
            var good = h.Fixture.Natives["u1"].Root!;
            // u1 の TexU1 を common の ProbeState と同じ native の id にする。
            h.Fixture.Natives["u1"].Root = h.Fixture.NewRoot(F.Identity("u1"), new[]
            {
                F.Entry("SceneU1", BuildContentKind.Scene, "a1000000000000000000000000000004"),
                F.Entry("TexU1", BuildContentKind.Object, "a1000000000000000000000000000001"),
            });
            var mark = h.Log.Count;

            var error = await CatchAsync<ContentResolutionException>(h.Loader.LoadAssetAsync<Texture2D>(H.Asset("TexU1"), AssetOwner.Manual).AsTask());

            Assert.That(error!.Rejection, Is.EqualTo(ContentLoadRejection.CandidatePreparationFailed));
            Assert.That(error.InnerException, Is.InstanceOf<ContentDirectoryException>());
            Assert.That(((ContentDirectoryException)error.InnerException!).Code, Is.EqualTo(ContentDirectoryFailureCode.EntryAmbiguous));
            Assert.That(h.Log.Skip(mark), Is.EqualTo(new[] { "group register", "u1 register", "u1 unregister", "group unregister" }),
                "同じ区間で足した単位を逆順に解除する");
            Assert.That(h.Count("u2 unregister"), Is.Zero, "前の区間で公開した単位を解除しない");
            Assert.That(h.CanDelete("group") && h.CanDelete("u1"), Is.True, "延長を取り消す（gate の登録の層は追加の前と同じ）");
            Assert.That(h.CanDelete("u2"), Is.False);
            Assert.That(h.Session.IsAccepting, Is.True);
            var probe = await h.Loader.LoadAssetAsync<Texture2D>(H.Asset("ProbeState"), AssetOwner.Manual);
            h.Assets.Release(probe.Handle);

            h.Fixture.Natives["u1"].Root = good;
            var fixedLoad = await h.Loader.LoadAssetAsync<Texture2D>(H.Asset("TexU1"), AssetOwner.Manual);
            h.Assets.Release(fixedLoad.Handle);
            Assert.That(h.Supply.Records.Select(x => x.State), Is.EqualTo(new[]
                { ContentUnitSupplyBatchState.Succeeded, ContentUnitSupplyBatchState.Failed, ContentUnitSupplyBatchState.Succeeded }));
        });

        // ─── AC-3: 半端な単位・検証していない単位を登録しない ───

        [Test]
        public Task AppendVerification_RejectsASetMissingAnAncestor() => UnitRegistrationFixture.WithAsync(f =>
        {
            var registered = f.Verify("common", "boot");
            var error = Assert.Throws<ContentDeliveryException>(() => InstalledRevisionUnits.VerifyAppendInsideLease(registered, new[] { "u1" }));
            Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.MissingFile));
            StringAssert.Contains("group", error.Message);
            Assert.Throws<ContentDeliveryException>(() => InstalledRevisionUnits.VerifyAppendInsideLease(registered, new[] { "boot" }), "登録済みの単位");
            var appended = InstalledRevisionUnits.VerifyAppendInsideLease(registered, new[] { "u1", "group" });
            Assert.That(appended.UnitNames, Is.EqualTo(new[] { "group", "u1" }), "登録の順");
            Assert.That(f.Log, Is.Empty, "検証は native に触れない");
            return Task.CompletedTask;
        });

        [Test]
        public Task VerificationFailureInsideTheLease_RegistersNothing_AndTheFixedRequestSucceeds() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            H.ExpectRequestFailureLine();
            var receipt = Path.Combine(h.Fixture.UnitRoot("u2"), "receipt.json");
            var original = File.ReadAllText(receipt);
            h.Supply.AfterAcquiredForTest = _ =>
            {
                var value = JsonUtility.FromJson<ContentInstallReceipt>(File.ReadAllText(receipt));
                value.manifestSha256 = new string('0', 64);
                File.WriteAllText(receipt, JsonUtility.ToJson(value));
            };
            var mark = h.Log.Count;

            var error = await CatchAsync<ContentResolutionException>(h.Loader.LoadSceneAsync(H.Scene("SceneU2")).AsTask());
            await H.FlushMainAsync();

            Assert.That(error!.Rejection, Is.EqualTo(ContentLoadRejection.CandidatePreparationFailed));
            Assert.That(error.InnerException, Is.InstanceOf<ContentDeliveryException>());
            Assert.That(h.Log.Skip(mark), Is.Empty, "Extend も native の登録もしない");
            Assert.That(h.Supply.Records.Single().SectionEntries, Is.Zero);
            Assert.That(h.CanDelete("u2"), Is.True, "取得の lease を返した");

            h.Supply.AfterAcquiredForTest = null;
            File.WriteAllText(receipt, original);
            await h.Loader.LoadSceneAsync(H.Scene("SceneU2"));
            Assert.That(h.Count("u2 register"), Is.EqualTo(1));
        });

        [Test]
        public Task NativeRegistrationFailure_CancelsTheExtension_AndTheNextRequestSucceeds() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            H.ExpectRequestFailureLine();
            h.Fixture.Natives["u2"].InvalidHandle = true;
            var candidate = await h.CandidateAsync(H.Asset("TexU2"));

            await CatchAsync<ContentDirectoryException>(h.PrepareAsync(candidate));
            Assert.That(h.CanDelete("u2"), Is.True, "延長を取り消し、取得の lease も返した");
            Assert.That(h.Count("u2 unregister"), Is.Zero, "登録の handle を得ていない層は解除しない");

            h.Fixture.Natives["u2"].InvalidHandle = false;
            await h.PrepareAsync(candidate);
            Assert.That(h.Session.HasUnit("u2"), Is.True, "次の同じ要求の Extend は拒まれない");
        });

        // ─── AC-4: 同じ単位の要求は 1 回の取得と登録にまとまる ───

        [Test]
        public Task ConcurrentRequestsForOneUnit_ShareOneAcquisitionAndOneRegistration() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            var blocked = h.Origin.BlockNextOpen(path => path.StartsWith(F.Identity("u2") + "/content/", StringComparison.Ordinal));
            var tex = h.PrepareAsync(await h.CandidateAsync(H.Asset("TexU2")));
            await blocked;
            using var cancel = new CancellationTokenSource();
            var sceneA = h.PrepareAsync(await h.CandidateAsync(H.Scene("SceneU2")));
            var sceneB = h.PrepareAsync(await h.CandidateAsync(H.Scene("SceneU2")), cancel.Token);
            var other = h.PrepareAsync(await h.CandidateAsync(H.Asset("TexU1")));
            Assert.That(tex.IsCompleted || sceneA.IsCompleted || sceneB.IsCompleted, Is.False);
            Assert.That(h.Session.HasUnit("u2"), Is.False);
            cancel.Cancel();
            await CatchAsync<OperationCanceledException>(sceneB);

            h.Origin.ReleaseAll();
            await Task.WhenAll(tex, sceneA, other);

            var opened = h.Origin.OpenedSnapshot();
            Assert.That(opened.Where(x => x.StartsWith(F.Identity("u2") + "/content/", StringComparison.Ordinal)).GroupBy(x => x).All(g => g.Count() == 1),
                Is.True, string.Join("\n", opened));
            Assert.That(opened.Where(x => x.EndsWith(ContentRevisionIndex.FileName, StringComparison.Ordinal)), Is.Empty, "索引を開かない");
            Assert.That(h.Count("u2 register"), Is.EqualTo(1));
            var records = h.Supply.Records;
            Assert.That(records.Select(x => string.Join(",", x.Units)), Is.EqualTo(new[] { "u2", "group,u1" }),
                "走っている組に含まれない要求は次の組で、前の組の単位を含まない");
            Assert.That(records.All(x => x.State == ContentUnitSupplyBatchState.Succeeded), Is.True);
        }, BootOnly);

        [Test]
        public Task IndependentQueuedRequests_FormSeparateBatches_AndAFailureStaysInItsBatch() => H.WithAsync(async h =>
        {
            h.Start(new[] { "common" });
            H.ExpectRequestFailureLine();
            var blocked = h.Origin.BlockNextOpen(path => path.StartsWith(F.Identity("boot") + "/", StringComparison.Ordinal));
            var boot = h.Supply.EnsureRegisteredAsync("boot", CancellationToken.None).AsTask();
            await blocked;
            var u2 = h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask();
            var u1 = h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None).AsTask();
            h.Fixture.Natives["u2"].InvalidHandle = true;

            h.Origin.ReleaseAll();
            await boot;
            await CatchAsync<ContentDirectoryException>(u2);
            await u1;
            Assert.That(h.Supply.Records.Select(x => string.Join(",", x.Units)), Is.EqualTo(new[] { "boot", "u2", "group,u1" }));
        }, CommonOnly);

        [Test]
        public Task AncestorWaiterThatJoinedARunningBatch_SharesItsFailure_AndAnIndependentRetrySucceeds() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            H.ExpectRequestFailureLine();
            h.Fixture.Natives["u1"].InvalidHandle = true;
            var blocked = h.Origin.BlockNextOpen(path => path.StartsWith(F.Identity("group") + "/", StringComparison.Ordinal));
            var u1 = h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None).AsTask();
            await blocked;
            var group = h.Supply.EnsureRegisteredAsync("group", CancellationToken.None).AsTask();

            h.Origin.ReleaseAll();
            await CatchAsync<ContentDirectoryException>(u1);
            await CatchAsync<ContentDirectoryException>(group);
            Assert.That(h.Session.HasUnit("group"), Is.False);

            await h.Supply.EnsureRegisteredAsync("group", CancellationToken.None);
            Assert.That(h.Session.HasUnit("group"), Is.True);
        }, BootOnly);

        [Test]
        public Task AnAncestorOnlyRequest_RunsBeforeTheDescendantBatchQueuedEarlier() => H.WithAsync(async h =>
        {
            h.Start(new[] { "common" });
            H.ExpectRequestFailureLine();
            h.Fixture.Natives["u1"].InvalidHandle = true;
            var blocked = h.Origin.BlockNextOpen(path => path.StartsWith(F.Identity("boot") + "/", StringComparison.Ordinal));
            var boot = h.Supply.EnsureRegisteredAsync("boot", CancellationToken.None).AsTask();
            await blocked;
            var u1 = h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None).AsTask();
            var group = h.Supply.EnsureRegisteredAsync("group", CancellationToken.None).AsTask();

            h.Origin.ReleaseAll();
            await boot;
            await group;
            await CatchAsync<ContentDirectoryException>(u1);
            Assert.That(h.Supply.Records.Select(x => string.Join(",", x.Units)), Is.EqualTo(new[] { "boot", "group", "u1" }));
            Assert.That(h.Session.HasUnit("group"), Is.True);
        }, CommonOnly);

        // ─── AC-5: 解除は終わりに逆順、巻き戻せない層は終わりまで持つ ───

        [Test]
        public Task Close_UnregistersInTheReverseOfRegistration_AndReturnsTheGateAfterTheLastLayer() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            await h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None);
            await h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None);
            var reservedAtCommon = true;
            h.Fixture.Natives["common"].OnUnregister = () => reservedAtCommon = !h.CanDelete("u2");
            var mark = h.Log.Count;

            await h.Assets.CloseContentDirectoryAsync();

            Assert.That(h.Log.Skip(mark).Where(x => x.EndsWith("unregister", StringComparison.Ordinal)),
                Is.EqualTo(new[] { "u1 unregister", "group unregister", "u2 unregister", "boot unregister", "common unregister" }));
            Assert.That(reservedAtCommon, Is.True, "gate の登録は最後の層の解除の後に返る");
            Assert.That(h.Fixture.NoReservation(), Is.True);
        });

        [TestCase(false)]
        [TestCase(true)]
        public Task RollbackFailure_StopsTheSession_AndTheEndUnregistersTheLeftLayersInOrder(bool playStop) => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            H.ExpectRequestFailureLine();
            var held = await h.Assets.LoadContentAssetAsync<Texture2D>("ProbeState", "Full", AssetOwner.Manual);
            var candidate = await h.CandidateAsync(H.Asset("ProbeState"));
            Assert.That(h.Route.UnitsProvider!.IsLoadedBy(candidate, h.Assets), Is.True);
            h.Fixture.Natives["u1"].Root = h.Fixture.NewRoot(F.Identity("u1"), new[]
            {
                F.Entry("SceneU1", BuildContentKind.Scene, "a1000000000000000000000000000004"),
                F.Entry("TexU1", BuildContentKind.Object, "a1000000000000000000000000000001"),
            });
            h.Fixture.Natives["u1"].FailUnregisterCount = 1;
            var mark = h.Log.Count;

            await CatchAsync<AggregateException>(h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None).AsTask());

            Assert.That(h.Log.Skip(mark), Is.EqualTo(new[] { "group register", "u1 register", "u1 unregister-failed" }), "親を先に解除しない");
            Assert.That(h.Session.IsFaulted && !h.Session.IsAccepting, Is.True);
            Assert.That((await h.Route.UnitsProvider!.FindAsync(H.Asset("ProbeState"), CancellationToken.None)).Status, Is.EqualTo(ContentAvailabilityStatus.Unavailable));
            Assert.That(h.Route.UnitsProvider.IsLoadedBy(candidate, h.Assets), Is.False);
            Assert.That(h.CanDelete("group") || h.CanDelete("u1"), Is.False, "未解除の層の lease を持つ");
            Assert.That(h.Supply.IsStopped, Is.True);
            h.Assets.Release(held);
            Assert.That(h.Log.Skip(mark).Count(x => x.EndsWith(" unregister", StringComparison.Ordinal)), Is.Zero, "最後の token を離しても自動の解除は起きない");

            mark = h.Log.Count;
            if (playStop) h.Assets.CompleteContentDirectoryPlayStop();
            else await h.Assets.CloseContentDirectoryAsync();
            Assert.That(h.Log.Skip(mark).Where(x => x.Contains("unregister")),
                Is.EqualTo(new[] { "u1 unregister", "group unregister", "boot unregister", "common unregister" }));
            Assert.That(h.Fixture.NoReservation(), Is.True);
        });

        [Test]
        public Task RollbackFailure_ThatAlsoFailsAtTheEnd_IsDeferredToTheNextRegistration() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            H.ExpectRequestFailureLine();
            h.Fixture.Natives["u2"].Root = h.Fixture.NewRoot(F.Identity("u2"), new[]
            {
                F.Entry("SceneU2", BuildContentKind.Scene, "a1000000000000000000000000000006"),
                F.Entry("TexU2", BuildContentKind.Object, "a1000000000000000000000000000001"),
            });
            h.Fixture.Natives["u2"].FailUnregisterCount = 2;
            await CatchAsync<AggregateException>(h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask());

            h.Assets.CompleteContentDirectoryPlayStop();

            Assert.That(ContentDirectoryLayers.HasPendingRollback, Is.True);
            Assert.That(h.CanDelete("u2") || h.CanDelete("boot"), Is.False, "gate の登録は返らない");
            h.Fixture.Natives["u2"].FailUnregisterCount = 0;
            var next = h.Fixture.Register("common");
            Assert.That(ContentDirectoryLayers.HasPendingRollback, Is.False);
            Assert.That(h.CanDelete("u2") && h.CanDelete("boot"), Is.True, "再試行で解除できた後に返る");
            await next.CloseAsync();
        });

        // ─── AC-6: 停止の後に追加しない、停止は取得を待たない、lease を漏らさない ───

        [TestCase(false)]
        [TestCase(true)]
        public Task StopWhileTheWorkerOwnsTheBatch_RegistersNothing_AndTheWorkerReturnsTheLease(bool synchronousShutdown) => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            var hold = h.Supply.InstallHoldForTest();
            var load = h.Loader.LoadAssetAsync<Texture2D>(H.Asset("TexU2"), AssetOwner.Manual).AsTask();
            await hold.Reached;
            Assert.That(h.CanDelete("u2"), Is.False, "取得の lease の陽性の対照");
            var mark = h.Log.Count;

            if (synchronousShutdown) h.Session.BeginSynchronousShutdown();
            else h.Assets.CompleteContentDirectoryPlayStop();

            var error = await CatchAsync<ContentResolutionException>(load);
            Assert.That(error!.Rejection, Is.EqualTo(ContentLoadRejection.CandidatePreparationFailed));
            Assert.That(error.InnerException, Is.InstanceOf<OperationCanceledException>());
            hold.Release();
            await h.Supply.WhenWorkerDoneAsync();
            var record = h.Supply.Records.Single();
            Assert.That(record.State, Is.EqualTo(ContentUnitSupplyBatchState.Stopped));
            Assert.That(record.SectionEntries + record.RegisterCalls, Is.Zero);
            Assert.That(h.Log.Skip(mark).Where(x => x.EndsWith(" register", StringComparison.Ordinal)), Is.Empty);
            Assert.That(h.CanDelete("u2"), Is.True);
            if (synchronousShutdown) Assert.That(h.Session.IsClosed, Is.True);
        });

        [Test]
        public Task StopInTheMiddleOfAFileStopsTheAcquisition_AndPublishesNoPartialInstall() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            var blocked = h.Origin.BlockNextOpen(path => path.StartsWith(F.Identity("u2") + "/content/", StringComparison.Ordinal));
            var wait = h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask();
            await blocked;

            h.Assets.CompleteContentDirectoryPlayStop();

            await CatchAsync<OperationCanceledException>(wait);
            await h.Supply.WhenWorkerDoneAsync();
            Assert.That(h.Supply.Records.Single().State, Is.EqualTo(ContentUnitSupplyBatchState.Stopped));
            var index = h.Fixture.Verify("common").Index;
            Assert.That(ContentUnitAcquisition.Inspect(h.Fixture.Store, index).IsInstalled("u2"), Is.False);
            Assert.That(Directory.Exists(h.Fixture.UnitRoot("u2")), Is.False, "半端な staging を公開しない");
        }, BootOnly);

        [Test]
        public Task StopAfterTheHandoffToTheMainThread_ReturnsTheLeaseAtOnce_AndTheOldContinuationDoesNothing() => H.WithAsync(async h =>
        {
            var queued = new List<Action>();
            var handed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            h.Start(Bootstrap, H.AfterStartLine(action => { lock (queued) queued.Add(action); handed.TrySetResult(true); }), clock: H.FrozenClock);
            var wait = h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask();
            await handed.Task;
            Assert.That(h.CanDelete("u2"), Is.False);

            h.Assets.CompleteContentDirectoryPlayStop();

            Assert.That(h.CanDelete("u2"), Is.True, "停止の呼び出しの中で取得の lease が返る");
            await CatchAsync<OperationCanceledException>(wait);
            Assert.That(h.Supply.Records.Single().State, Is.EqualTo(ContentUnitSupplyBatchState.Abandoned));
            var next = h.Fixture.Register("common", "boot");
            try
            {
                var mark = h.Log.Count;
                foreach (var action in queued) action();
                Assert.That(h.Log.Skip(mark), Is.Empty, "古い継続は Extend も native の登録もしない");
                Assert.That(next.VerifiedUnits!.UnitNames, Is.EqualTo(Bootstrap), "新しい session の層は変わらない");
            }
            finally { await next.CloseAsync(); }
        });

        // main thread へ渡す口が例外で終わっても、取得の lease を漏らさない。worker が受け渡しの物を放棄に替えて lease を返し、組を失敗で終える。
        // keepCallback が真なら、口は継続を保存してから投げる（後から走らせても放棄を見て何もしないことを見る）。
        [TestCase(false)]
        [TestCase(true)]
        public Task DispatchToTheMainThreadThrows_ReturnsTheLease_FailsTheRequest_AndALateContinuationDoesNothing(bool keepCallback) => H.WithAsync(async h =>
        {
            var context = SynchronizationContext.Current!;
            var saved = new List<Action>();
            var failNext = true;
            var dispatchFailure = new InvalidOperationException("dispatch failed");
            h.Start(Bootstrap, H.AfterStartLine(action =>
            {
                if (!failNext) { context.Post(_ => action(), null); return; }
                failNext = false;
                if (keepCallback) lock (saved) saved.Add(action);
                throw dispatchFailure;
            }), clock: H.FrozenClock);
            H.ExpectRequestFailureLine();
            var mark = h.Log.Count;

            var error = await CatchAsync<InvalidOperationException>(h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask());
            await H.FlushMainAsync();

            Assert.That(error, Is.SameAs(dispatchFailure), "要求は渡す口の例外で終わる");
            await h.Supply.WhenWorkerDoneAsync();
            Assert.That(h.Supply.IsWorkerRunning, Is.False, "worker は終わる");
            var record = h.Supply.Records.Single();
            Assert.That(record.State, Is.EqualTo(ContentUnitSupplyBatchState.Failed));
            Assert.That(record.SectionEntries + record.RegisterCalls, Is.Zero);
            Assert.That(h.Log.Skip(mark).Where(x => x.EndsWith(" register", StringComparison.Ordinal)), Is.Empty, "native の登録は 0");
            Assert.That(h.CanDelete("u2"), Is.True, "取得の lease を返した");
            Assert.That(saved.Count, Is.EqualTo(keepCallback ? 1 : 0));

            var lateMark = h.Log.Count;
            foreach (var action in saved) action();
            Assert.That(h.Log.Skip(lateMark), Is.Empty, "遅れた継続は Extend も native の登録もしない");
            Assert.That(h.Session.HasUnit("u2"), Is.False);
            Assert.That(h.Supply.Records.Single().SectionEntries, Is.Zero);

            await h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None);
            Assert.That(h.Session.HasUnit("u2"), Is.True, "供給は塞がらず、次の要求は次の組で成功する");
            Assert.That(h.Count("u2 register"), Is.EqualTo(1));
        });

        // 停止の全ての経路で、待ちを起こす前に受付を止める（起こした load は停止の呼び出しの中で同期に再開し、受付を確かめ直す）。
        [TestCase("BeginStop")]
        [TestCase("CompletePlayStop")]
        [TestCase("BeginSynchronousShutdown")]
        [TestCase("StopAndDrainAsync")]
        public Task StopDuringTheAppendWait_EndsTheWaitingLoadWithoutTheNativeLoad_AndRunsNoSection(string stopPath) => H.WithAsync(async h =>
        {
            var posted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var context = SynchronizationContext.Current!;
            h.Start(Bootstrap, H.AfterStartLine(action => context.Post(_ => { action(); posted.TrySetResult(true); }, null)), clock: H.FrozenClock);
            h.Boot.Hold();
            var pending = h.Session.LoadSceneAsync("Boot", "Full", default, CancellationToken.None).AsTask();
            var wait = h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask();
            await posted.Task;
            var commonLoads = h.Fixture.Natives["common"].LoadCount;
            var waiting = h.Session.LoadAssetAsync<Texture2D>("ProbeState", "Full", CancellationToken.None).AsTask();
            Assert.That(waiting.IsCompleted, Is.False, "追加の待ちの間は native の処理を始めない");

            Task? draining = null;
            switch (stopPath)
            {
                case "BeginStop": h.Session.BeginStop(); break;
                case "CompletePlayStop": h.Session.CompletePlayStop(); break;
                case "BeginSynchronousShutdown": h.Session.BeginSynchronousShutdown(); break;
                // 発行中の Boot の load を待つので、ここでは終わらない（停止の通知と待ちの起こしは最初の await の前に済む）。
                case "StopAndDrainAsync": draining = h.Session.StopAndDrainAsync().AsTask(); break;
                default: Assert.Fail("unknown stop path " + stopPath); break;
            }

            Assert.That(waiting.IsCompleted, Is.True, "待ちの load は停止の呼び出しの中で終わる");
            var refused = await CatchAsync<ContentDirectoryException>(waiting);
            Assert.That(refused!.Code, Is.EqualTo(ContentDirectoryFailureCode.DirectoryNotRegistered));
            Assert.That(h.Fixture.Natives["common"].LoadCount, Is.EqualTo(commonLoads), "native へ渡らない");
            await CatchAsync<OperationCanceledException>(wait);
            h.Boot.Release();
            var scene = await pending;
            if (draining != null) await draining;
            await h.Session.UnloadSceneAsync(scene);
            if (!h.Session.IsClosed) await h.Session.CloseAsync();
            Assert.That(h.Supply.Records.Single().SectionEntries, Is.Zero, "区間は走らない");
            Assert.That(h.Count("u2 register"), Is.Zero);
            Assert.That(h.Fixture.NoReservation(), Is.True);
        });

        // 区間の失敗で組が終わった直後（worker の thread が走っている組の印を外す前）に来た同じ単位の要求は、終わった組に合流せず、
        // 次の組で取り直して成功する。窓は main thread の側で決定的に作る: 発行中の Boot の load を放すと、同じ呼び出しの中で区間が走り、
        // 失敗で組を終え（Finish）、最後に追加の待ちを起こす。待たされた load の継続はその場で同期に走るので、そこで出す要求は必ず Finish の後で、
        // worker の後始末（thread pool）より前であることが多い。worker の後始末の時機は test から止められないので、直す前の code が必ず落ちる
        // とは言えない（合流した待ち手は誰にも終えられず、安全網の token の取消で落ちる）。直した後の code はどの時機でも次の組で成功する。
        [Test]
        public Task ARequestRightAfterTheBatchFailed_DoesNotJoinTheFinishedBatch_AndSucceedsInTheNextBatch() => H.WithAsync(async h =>
        {
            var posted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var context = SynchronizationContext.Current!;
            h.Start(Bootstrap, H.AfterStartLine(action => context.Post(_ => { action(); posted.TrySetResult(true); }, null)), clock: H.FrozenClock);
            H.ExpectRequestFailureLine();
            var good = h.Fixture.Natives["u2"].Root!;
            // u2 の TexU2 を common の ProbeState と同じ native の id にする（区間の検査で落ちる）。
            h.Fixture.Natives["u2"].Root = h.Fixture.NewRoot(F.Identity("u2"), new[]
            {
                F.Entry("SceneU2", BuildContentKind.Scene, "a1000000000000000000000000000006"),
                F.Entry("TexU2", BuildContentKind.Object, "a1000000000000000000000000000001"),
            });
            h.Boot.Hold();
            var pending = h.Session.LoadSceneAsync("Boot", "Full", default, CancellationToken.None).AsTask();
            var first = h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask();
            await posted.Task;
            using var safety = new CancellationTokenSource();
            Task? second = null;
            ContentUnitSupplyBatchState stateAtTheRequest = ContentUnitSupplyBatchState.Running;
            async UniTask<IContentAssetToken> RequestAgainAfterTheWaitAsync()
            {
                var asset = await h.Session.LoadAssetAsync<Texture2D>("ProbeState", "Full", CancellationToken.None);
                // ここは区間の finally（追加の待ちの終わり）の中で、同期に走っている。
                stateAtTheRequest = h.Supply.Records.Single().State;
                h.Fixture.Natives["u2"].Root = good;
                second = h.Supply.EnsureRegisteredAsync("u2", safety.Token).AsTask();
                return asset;
            }
            var waiting = RequestAgainAfterTheWaitAsync().AsTask();

            h.Boot.Release();

            Assert.That(second, Is.Not.Null, "要求は Boot の load を放す呼び出しの中で出る");
            Assert.That(stateAtTheRequest, Is.EqualTo(ContentUnitSupplyBatchState.Failed), "要求は組が失敗で終わった後に出る");
            var firstError = await CatchAsync<Exception>(first);
            Assert.That(firstError, Is.Not.InstanceOf<OperationCanceledException>());
            // 安全網: 直す前の code では終わった組に合流した待ち手が終わらない。その時はこの取消で落ちる（時間で合否を決めない）。
            safety.CancelAfter(TimeSpan.FromSeconds(30));
            await second!;
            Assert.That(h.Session.HasUnit("u2"), Is.True);
            Assert.That(h.Supply.Records.Select(x => x.State), Is.EqualTo(new[]
                { ContentUnitSupplyBatchState.Failed, ContentUnitSupplyBatchState.Succeeded }), "要求は次の組で取り直す");
            h.Session.Release(await waiting);
            await h.Session.UnloadSceneAsync(await pending);
        });

        [Test]
        public Task CloseWhileAnAppendWaitingLoadHoldsTheLoadGate_Completes() => H.WithAsync(async h =>
        {
            var posted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var context = SynchronizationContext.Current!;
            h.Start(Bootstrap, H.AfterStartLine(action => context.Post(_ => { action(); posted.TrySetResult(true); }, null)), clock: H.FrozenClock);
            h.Boot.Hold();
            var scene = h.Assets.LoadContentSceneAsync("Boot", "Full").AsTask();
            var wait = h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask();
            await posted.Task;
            var asset = h.Assets.LoadContentAssetAsync<Texture2D>("ProbeState", "Full", AssetOwner.Manual).AsTask();

            var close = h.Assets.CloseContentDirectoryAsync().AsTask();
            await CatchAsync<ContentDirectoryException>(asset);
            h.Boot.Release();
            await scene;
            await close;

            Assert.That(h.Supply.IsStopped, Is.True);
            Assert.That(h.Supply.IsWorkerRunning, Is.False, "close の完了の時に worker は終わっている");
            await CatchAsync<OperationCanceledException>(wait);
            Assert.That(h.Count("u2 register"), Is.Zero, "close の後に登録しない");
            Assert.That(h.Fixture.NoReservation(), Is.True);
        });

        [Test]
        public void ExtendAfterTheRegistrationIsReturned_IsRefusedAndTakesNoLease()
        {
            var basePath = NewDirectory();
            var addedPath = NewDirectory();
            try
            {
                var reservation = ContentRevisionGate.Reserve(new[] { new ContentRevisionLayer("r.u.a", "t", basePath) }, true);
                reservation.Dispose();
                var error = Assert.Throws<ContentDirectoryException>(() => ContentRevisionGate.Extend(reservation, new[] { new ContentRevisionLayer("r.u.b", "t", addedPath) }));
                Assert.That(error!.Code, Is.EqualTo(ContentDirectoryFailureCode.DirectoryNotRegistered));
                Assert.That(ContentRevisionGate.TryAcquireDelete("r.u.b", "t", addedPath, out var lease, out _), Is.True);
                lease!.Dispose();

                using var plain = ContentRevisionGate.Reserve(new[] { new ContentRevisionLayer("plain", "t", basePath) });
                Assert.That(Assert.Throws<ContentDirectoryException>(() => ContentRevisionGate.Extend(plain, new[] { new ContentRevisionLayer("r.u.b", "t", addedPath) }))!.Code,
                    Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration), "単位でない登録は延ばせない");
            }
            finally { Directory.Delete(basePath, true); Directory.Delete(addedPath, true); }
        }

        [Test]
        public void Extension_IsReturnedWithTheRegistrationAfterCommit_OrAloneOnDispose()
        {
            var basePath = NewDirectory();
            var addedPath = NewDirectory();
            try
            {
                var reservation = ContentRevisionGate.Reserve(new[] { new ContentRevisionLayer("r.u.a", "t", basePath) }, true);
                var extension = ContentRevisionGate.Extend(reservation, new[] { new ContentRevisionLayer("r.u.b", "t", addedPath) });
                Assert.That(ContentRevisionGate.TryAcquireDelete("r.u.b", "t", addedPath, out _, out _), Is.False);
                extension.Dispose();
                Assert.That(ContentRevisionGate.TryAcquireDelete("r.u.b", "t", addedPath, out var lease, out _), Is.True, "取消は自分の層を外して lease を返す");
                lease!.Dispose();

                extension = ContentRevisionGate.Extend(reservation, new[] { new ContentRevisionLayer("r.u.b", "t", addedPath) });
                extension.Commit();
                extension.Dispose();
                Assert.That(ContentRevisionGate.TryAcquireDelete("r.u.b", "t", addedPath, out _, out _), Is.False, "commit の後の Dispose は何もしない");
                reservation.Dispose();
                Assert.That(ContentRevisionGate.TryAcquireDelete("r.u.b", "t", addedPath, out lease, out _), Is.True, "登録の返却で一緒に返る");
                lease!.Dispose();
            }
            finally { Directory.Delete(basePath, true); Directory.Delete(addedPath, true); }
        }

        // ─── AC-7: 取得の失敗は理由つきで、直せば成功する ───

        [Test]
        public Task MissingPublication_FailsWithTheAcquisitionReason_AndSucceedsOnceRestored() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            H.ExpectRequestFailureLine();
            var published = Path.Combine(h.Fixture.Origin, F.Identity("u2"));
            var aside = published + ".aside";
            Directory.Move(published, aside);

            var error = await CatchAsync<ContentResolutionException>(h.Loader.LoadSceneAsync(H.Scene("SceneU2")).AsTask());
            await H.FlushMainAsync();

            Assert.That(error!.Rejection, Is.EqualTo(ContentLoadRejection.CandidatePreparationFailed));
            Assert.That(error.InnerException, Is.InstanceOf<ContentUnitSupplyException>());
            Assert.That(((ContentUnitSupplyException)error.InnerException!).State, Is.EqualTo(ContentUnitAcquisitionState.UnitFailed));
            Assert.That(h.Session.VerifiedUnits!.UnitNames, Is.EqualTo(Bootstrap), "層を足さない");

            Directory.Move(aside, published);
            var outcome = await h.Loader.LoadSceneAsync(H.Scene("SceneU2"));
            Assert.That(outcome.Record.Candidate.Identity.Revision, Is.EqualTo(F.Identity("u2")));
        }, BootOnly);

        // ─── AC-8: 単位でない経路は追加を持たない ───

        [Test]
        public Task NonUnitSessions_RefuseTheAppendAndTheSupply_AndMismatchedSuppliesAreRefused() => UnitRegistrationFixture.WithAsync(async f =>
        {
            var path = NewDirectory();
            var native = new OverlayRegistrationFixture.LayerNative("plain", f.Log) { Root = f.NewRoot("plain", new[] { F.Entry("Plain", BuildContentKind.Object, "b1000000000000000000000000000001") }) };
            var plain = ContentDirectorySession.Register(path, "plain", F.Target, native);
            try
            {
                Assert.That(Assert.Throws<ContentDirectoryException>(() => new ContentUnitSupply(plain, Array.Empty<ContentAcquisitionOrigin>(), f.Store, f.IndexSha, 1))!.Code,
                    Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration));
                var units = f.Verify("common", "boot");
                Assert.That(Assert.Throws<ContentDirectoryException>(() => plain.AppendUnitsInSection(units))!.Code, Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration));
                plain.BeginStop();
                Assert.That(plain.IsAccepting, Is.True, "単位でない session の停止の通知は今の close の順を変えない");
            }
            finally { await plain.CloseAsync(); Directory.Delete(path, true); }

            var session = f.Register("common", "boot");
            try
            {
                var origins = Array.Empty<ContentAcquisitionOrigin>();
                Assert.That(Assert.Throws<ContentDirectoryException>(() => new ContentUnitSupply(session, origins, new ContentCacheStore(Path.Combine(f.Root, "other")), f.IndexSha, 1))!.Code,
                    Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration), "別の cache root");
                Assert.That(Assert.Throws<ContentDirectoryException>(() => new ContentUnitSupply(session, origins, f.Store, new string('c', 64), 1))!.Code,
                    Is.EqualTo(ContentDirectoryFailureCode.InvalidConfiguration), "別の索引の digest");
                var supply = new ContentUnitSupply(session, origins, f.Store, f.IndexSha, 1);
                session.AttachUnitSupply(supply);
                Assert.Throws<ContentDirectoryException>(() => session.AttachUnitSupply(supply), "2 回目");
            }
            finally { await session.CloseAsync(); }
        });

        [Test]
        public Task UnitSessionWithoutASupply_FailsThePreparationOfAMissingUnit() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap, attachSupply: false);
            var error = await CatchAsync<ContentResolutionException>(h.Loader.LoadSceneAsync(H.Scene("SceneU2")).AsTask());
            Assert.That(error!.Rejection, Is.EqualTo(ContentLoadRejection.CandidatePreparationFailed));
            StringAssert.Contains("no unit supply", error.InnerException!.Message);
            await h.Loader.LoadSceneAsync(H.Scene("Boot"));
        });

        // ─── AC-9: 由来を偽らない ───

        [Test]
        public Task Binding_IsFalseForAMissingUnit_AndTheRecordNamesTheUnitAndTheIndex() => H.WithAsync(async h =>
        {
            h.Start(Bootstrap);
            var candidate = await h.CandidateAsync(H.Asset("TexU2"));
            Assert.That(h.Route.UnitsProvider!.IsLoadedBy(candidate, h.Assets), Is.False, "未登録の単位の候補");
            var direct = await CatchAsync<ContentDirectoryException>(h.Assets.LoadContentAssetAsync<Texture2D>("TexU2", "Full", AssetOwner.Manual).AsTask());
            Assert.That(direct!.Code, Is.EqualTo(ContentDirectoryFailureCode.EntryMissing));
            StringAssert.Contains("unit u2", direct.Message);
            Assert.That(h.Origin.OpenedSnapshot(), Is.Empty, "直接の経路は取得しない");

            var outcome = await h.Loader.LoadAssetAsync<Texture2D>(H.Asset("TexU2"), AssetOwner.Manual);
            try
            {
                var u2 = h.Fixture.Verify("common").Index.FindUnit("u2")!;
                Assert.That(outcome.Record.Candidate.Identity, Is.EqualTo(new ContentIdentity(F.Set, F.Identity("u2"), F.Target, u2.ManifestSha256)));
                Assert.That(outcome.Record.Candidate.Facts[ContentCompatibilityFactKeys.UnitRevisionIndexSha256], Is.EqualTo(h.Fixture.IndexSha));
                Assert.That(outcome.Record.SourceBindingVerified, Is.True);
                Assert.That(outcome.Record.OwnerLabel, Is.EqualTo(AssetOwner.Manual.ToString()));
            }
            finally { h.Assets.Release(outcome.Handle); }
        });

        [Test]
        public Task LoadWaitingForAnAppend_IsRefusedWhenTheAppendStopsTheSession() => H.WithAsync(async h =>
        {
            var posted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var context = SynchronizationContext.Current!;
            h.Start(Bootstrap, H.AfterStartLine(action => context.Post(_ => { action(); posted.TrySetResult(true); }, null)), clock: H.FrozenClock);
            H.ExpectRequestFailureLine();
            h.Fixture.Natives["u2"].Root = h.Fixture.NewRoot(F.Identity("u2"), new[]
            {
                F.Entry("SceneU2", BuildContentKind.Scene, "a1000000000000000000000000000006"),
                F.Entry("TexU2", BuildContentKind.Object, "a1000000000000000000000000000001"),
            });
            h.Fixture.Natives["u2"].FailUnregisterCount = 1;
            h.Boot.Hold();
            var pending = h.Session.LoadSceneAsync("Boot", "Full", default, CancellationToken.None).AsTask();
            var wait = h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask();
            await posted.Task;
            var commonLoads = h.Fixture.Natives["common"].LoadCount;
            var waiting = h.Session.LoadAssetAsync<Texture2D>("ProbeState", "Full", CancellationToken.None).AsTask();

            h.Boot.Release();

            await CatchAsync<AggregateException>(wait);
            Assert.That(h.Session.IsFaulted, Is.True);
            var refused = await CatchAsync<ContentDirectoryException>(waiting);
            Assert.That(refused!.Code, Is.EqualTo(ContentDirectoryFailureCode.DirectoryNotRegistered));
            Assert.That(h.Fixture.Natives["common"].LoadCount, Is.EqualTo(commonLoads), "止めた session から native へ渡らない");
            var scene = await pending;
            await h.Session.UnloadSceneAsync(scene);
            await h.Session.CloseAsync();
            Assert.That(h.Fixture.NoReservation(), Is.True);
        });

        // ─── AC-10: 追加は発行中の native の処理と重ねず、飢えない ───

        [Test]
        public Task Append_WaitsForInFlightLoads_AndHoldsNewLoadsUntilItEnds() => H.WithAsync(async h =>
        {
            var posted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var context = SynchronizationContext.Current!;
            h.Start(Bootstrap, H.AfterStartLine(action => context.Post(_ => { action(); posted.TrySetResult(true); }, null)), clock: H.FrozenClock);
            h.Boot.Hold();
            var pending = h.Session.LoadSceneAsync("Boot", "Full", default, CancellationToken.None).AsTask();
            var wait = h.Supply.EnsureRegisteredAsync("u2", CancellationToken.None).AsTask();
            await posted.Task;
            var first = h.Session.LoadAssetAsync<Texture2D>("ProbeState", "Full", CancellationToken.None).AsTask();
            var second = h.Session.LoadAssetAsync<Texture2D>("TexU2", "Full", CancellationToken.None).AsTask();
            Assert.That(h.Count("u2 register"), Is.Zero, "発行中の処理が残る間は区間に入らない");
            var mark = h.Log.Count;

            h.Boot.Release();
            await wait;
            var assets = new[] { await first, await second };

            var order = h.Log.Skip(mark).ToList();
            Assert.That(order.IndexOf("u2 register"), Is.LessThan(order.IndexOf("common load ProbeState/Full")), string.Join("\n", order));
            Assert.That(order, Does.Contain("u2 load TexU2/Full"), "待たされた load は区間の後に解決をやり直す（待つ前は u2 が未登録）");
            foreach (var asset in assets) h.Session.Release(asset);
            await h.Session.UnloadSceneAsync(await pending);
            await h.Session.CloseAsync();
        });

        private static string NewDirectory()
        {
            var path = Path.Combine(Path.GetTempPath(), "osm-s44b2-" + Guid.NewGuid().ToString("N").Substring(0, 10));
            Directory.CreateDirectory(path);
            return path;
        }
        // ═══ S4-3c-3: 供給の要求の組の確認（AC7 (h)(j)）と、利用の記録の失敗（AC9 (h1)(h2)） ═══

        private const int RetentionTimeoutMs = 60000;

        // AC7 (h): 供給の要求（索引の写しを置かない）は、組の確認に索引の bytes を足さない。cache に同じ path の違う bytes の写しを置き（公開の組の取得なら
        // 索引の bytes を予約する形）、予算を「組の content だけなら候補（前からあった u2）を回収して入るが、索引の bytes を足すと入らない」値にする。
        [Test, Timeout(RetentionTimeoutMs)]
        public async Task DemandSetCheck_ReservesNoIndex()
        {
            var sizes = await RetentionSizesAsync();
            await H.WithAsync(async h =>
            {
                var copy = h.Fixture.Store.RevisionIndexPath(F.Set, F.Revision);
                var index = File.ReadAllBytes(Path.Combine(h.Fixture.Origin, F.Revision, ContentRevisionIndex.FileName));
                Assert.That(File.ReadAllBytes(copy), Is.EqualTo(index), "前提: 同じ bytes の写しが在る（起動は写しを digest で読む）");
                var changed = (byte[])index.Clone();
                changed[0] ^= 0x20;
                long g = sizes["group"], u1 = sizes["u1"], u2 = sizes["u2"];
                var used = RetentionCacheBytes(h.Fixture);
                var budget = used - u2 + g + u1;
                Assert.That(used + g + u1, Is.GreaterThan(budget), "前提: 何も消さなければ収まらない");
                // 組の確認の下限は content の bytes（単位ごとの予約の上乗せを含まない）。索引の bytes を足した下限が、候補を全て回収した空きを超える。
                Assert.That(used - u2 + F.PayloadBytes("group") + F.PayloadBytes("u1") + index.Length, Is.GreaterThan(budget),
                    "前提: 索引の bytes を足すと候補を全て回収しても入らない");
                h.Start(Bootstrap, budget: budget);
                // 組の確認の時点では、同じ path・同じ長さの違う bytes の写しにする（公開の組の取得なら索引の bytes を全て予約する形。使用量は変わらない）。
                // 登録の前の検証は写しを digest で読むので、取得の後・登録の前の口で元の bytes に戻す。
                File.WriteAllBytes(copy, changed);
                byte[]? seenAfterAcquire = null;
                h.Supply.AfterAcquiredForTest = _ => { seenAfterAcquire = File.ReadAllBytes(copy); File.WriteAllBytes(copy, index); };

                await h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None);
                h.Supply.AfterAcquiredForTest = null;
                var record = h.Supply.Records.Last();
                Assert.That(string.Join(",", record.Units) + ":" + record.State, Is.EqualTo("group,u1:Succeeded"), "(h) 候補を回収して成功する");
                Assert.That(seenAfterAcquire, Is.EqualTo(changed), "組の確認と取得の間、写しは違う bytes のままだった（供給は写しを書かない）");
                var cache = ContentUnitAcquisition.Inspect(h.Fixture.Store, h.Fixture.Verify("common").Index);
                Assert.That(cache.IsInstalled("u2"), Is.False, "u2 を回収した");
            }, new[] { "u2" });
        }

        // AC7 (j): 確認の失敗を供給の実際の失敗から読む（store の口を直接呼ばない）。空きが無く候補も無い cache で組 {group, u1} を要求する → 組は Failed、
        // 例外が容量を持つ物を名指しし、組の単位は 1 つも入らない。「u1 だけ入らない」形の区別は D の InfeasibleSet_…（SupplyDemand）が見る
        // （この fixture の単位は content が小さく、組の下限と単位ごとの予約の間に区間を置けない）。
        [Test, Timeout(RetentionTimeoutMs)]
        public async Task SetCheckFailure_IsReadFromTheSupplyFailure()
        {
            await H.WithAsync(async h =>
            {
                h.Start(Bootstrap, budget: RetentionCacheBytes(h.Fixture));
                H.ExpectRequestFailureLine();
                var error = await CatchAsync<ContentUnitSupplyException>(h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None).AsTask());
                await H.FlushMainAsync();
                var record = h.Supply.Records.Last();
                Assert.That(string.Join(",", record.Units) + ":" + record.State, Is.EqualTo("group,u1:Failed"));
                Assert.That(record.Failure, Does.Contain("BudgetUnsatisfied"));
                Assert.That(error.CapacityHolders, Is.Not.Empty, "容量を持つ物（session の保護の単位）を名指しする");
                var cache = ContentUnitAcquisition.Inspect(h.Fixture.Store, h.Fixture.Verify("common").Index);
                Assert.That(cache.IsInstalled("group") || cache.IsInstalled("u1"), Is.False, "組の単位を 1 つも始めない");
            }, BootOnly);
        }

        [Test, Timeout(RetentionTimeoutMs)]
        public async Task FailedPromotion_IsLoggedAndTheUnitStaysSpeculative()
        {
            await H.WithAsync(async h =>
            {
                await FailPromotionAsync(h);
                // (h1) 注入を外し、供給を止めて lease を返してから、新しい store で予算を超える取得 → 投機のままの group が最初に消える。
                var store = h.Fixture.Store;
                var results = store.Evict(store.Inspect().UsedBytes - 1);
                var deleted = results.Where(x => x.Status == ContentDeleteStatus.Deleted && x.Area == ContentCacheArea.Installed).ToArray();
                Assert.That(deleted.Select(x => x.Key), Is.EqualTo(new[] { F.Identity("group") }), "(h1) 投機の group が最初に消える");
                Assert.That(deleted[0].Reason, Does.Contain("Speculative"));
            }, BootOnly, withPair: true);
        }

        [Test, Timeout(RetentionTimeoutMs)]
        public async Task FailedPromotion_IsRetriedOnTheNextArrival()
        {
            await H.WithAsync(async h =>
            {
                await FailPromotionAsync(h);
                // (h2) 注入を外し、同じ cache root の新しい session と供給（group は未登録）で要求がもう一度 group に着く → 利用済みになり、予算を超える取得で残る。
                using var capture = new SupplyLogCapture();
                var next = H.For(h.Fixture);
                try
                {
                    next.Start(Bootstrap);
                    await next.Supply.EnsureRegisteredAsync("u1", CancellationToken.None);
                    var record = next.Supply.Records.Last();
                    Assert.That(string.Join(",", record.Units) + ":" + record.State + ":" + record.AlreadyInstalled, Is.EqualTo("group,u1:Succeeded:2"));
                    Assert.That(record.UsageRecord, Is.EqualTo(ContentUsageRecordOutcome.Recorded));
                    await capture.WaitForAsync(1);
                    Assert.That(capture.Lines.Select(x => x.Line).Single(x => x.Contains(" units=group,u1 ")), Does.Contain(" usageRecord=ok"));
                }
                finally
                {
                    await next.CloseAsync();
                    next.DestroyTextures();
                }
                var store = h.Fixture.Store;
                Assert.That(store.Inspect().Entries.Single(x => x.Revision == F.Identity("group")).Class, Is.EqualTo(ContentRetentionClass.Used), "(h2) 利用済み");
                var error = Assert.Throws<ContentDeliveryException>(() => store.Evict(store.Inspect().UsedBytes - 1));
                Assert.That(error!.Code, Is.EqualTo(ContentDeliveryFailureCode.BudgetUnsatisfied), "根の revision の利用済みの単位は全て守られる");
                Assert.That(Directory.Exists(h.Fixture.UnitRoot("group")), Is.True, "(h2) group は残る");
            }, BootOnly, withPair: true);
        }

        // AC9 (h) の共通: 先読みが group・pair を入れ（投機）、revision を根にする。注入なしの対照（pair に着く要求）は usageRecord=ok。
        // usage.json の置き換えを失敗させて要求が group に着く → 組は成功し、usage.json の bytes は前と同じ、log の行は usageRecord=failed、group は投機のまま。
        // 最後に注入を外し、session を止めて lease を返す。
        private static async Task FailPromotionAsync(H h)
        {
            using var capture = new SupplyLogCapture();
            Directory.Move(Path.Combine(h.Fixture.Origin, F.Identity("u2")), Path.Combine(h.Fixture.Origin, F.Identity("u2")) + ".aside");
            h.Start(Bootstrap);
            ContentUnitStartup.StartPrefetch(h.Session);
            await h.Supply.WhenWorkerDoneAsync();
            Assert.That(h.Supply.Records.Select(x => x.Units[0] + ":" + x.State), Is.EqualTo(new[] { "group:Succeeded", "pair:Succeeded", "u2:Failed" }),
                "前提: 先読みが group・pair を入れた");
            Assert.That(h.Fixture.Store.DeclareSelection("owner", F.Set, new ContentRetentionRoot(F.Set, F.Revision, h.Fixture.IndexSha)),
                Is.EqualTo(ContentRootWriteStatus.Written));
            var usage = Path.Combine(h.Fixture.CacheRoot, "control", "usage.json");

            // 注入なしの対照: 同じ操作で usage.json の bytes が変わり、行は usageRecord=ok。
            var controlBefore = File.ReadAllBytes(usage);
            var lines = capture.Lines.Count;
            await h.Supply.EnsureRegisteredAsync("u4", CancellationToken.None);
            Assert.That(string.Join(",", h.Supply.Records.Last().Units), Is.EqualTo("pair,u4"));
            await capture.WaitForAsync(lines + 1);
            Assert.That(capture.Lines.Select(x => x.Line).Single(x => x.Contains(" units=pair,u4 ")), Does.Contain(" usageRecord=ok"), "対照");
            Assert.That(File.ReadAllBytes(usage), Is.Not.EqualTo(controlBefore), "対照: 注入なしでは usage.json が書き換わる");

            // 注入: 読みを共有し、削除と書き込みを共有しない handle で開いたままにする。
            var before = File.ReadAllBytes(usage);
            lines = capture.Lines.Count;
            using (new FileStream(usage, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                await h.Supply.EnsureRegisteredAsync("u1", CancellationToken.None);
                var record = h.Supply.Records.Last();
                Assert.That(string.Join(",", record.Units) + ":" + record.State, Is.EqualTo("group,u1:Succeeded"), "組は成功する");
                Assert.That(record.AlreadyInstalled, Is.EqualTo(1), "group は先読みが入れた entry");
                Assert.That(record.UsageRecord, Is.EqualTo(ContentUsageRecordOutcome.Failed));
                Assert.That(File.ReadAllBytes(usage), Is.EqualTo(before), "注入が効いた: usage.json の bytes は前と同じ");
            }
            await capture.WaitForAsync(lines + 1);
            Assert.That(capture.Lines.Select(x => x.Line).Single(x => x.Contains(" units=group,u1 ")), Does.Contain(" usageRecord=failed"));
            await h.CloseAsync();
            Assert.That(h.Fixture.Store.Inspect().Entries.Single(x => x.Revision == F.Identity("group")).Class, Is.EqualTo(ContentRetentionClass.Speculative),
                "記録の書き込みが失敗した group は投機のまま");
        }

        private static long RetentionCacheBytes(F f)
            => new[] { "installed", "staging", "tombstone", "indexes" }.Sum(x => RetentionDirectoryBytes(Path.Combine(f.CacheRoot, x)));

        private static long RetentionDirectoryBytes(string root)
            => Directory.Exists(root) ? Directory.GetFiles(root, "*", SearchOption.AllDirectories).Sum(x => new FileInfo(x).Length) : 0;

        // 全ての単位を取った別の fixture で、単位ごとの installed の directory の大きさ（install の予約と同じ bytes）を測る。
        private static async Task<Dictionary<string, long>> RetentionSizesAsync()
        {
            var fixture = await F.CreateAsync(new[] { "u1", "u2" });
            try { return fixture.Units.ToDictionary(x => x.Name, x => RetentionDirectoryBytes(fixture.UnitRoot(x.Name))); }
            finally { await fixture.CleanupAsync(); }
        }
    }
}
