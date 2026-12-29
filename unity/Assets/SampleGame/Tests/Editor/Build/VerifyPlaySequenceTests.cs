#nullable enable

using OneStarMaker.Editor.Play;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.AssetManagement;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 検証 Play の段の順序と停止、1 つずつ、取り消し。段は偽物で、install の未完了は TaskCompletionSource で保つ（待ち時間は使わない）。
    /// 実物の開始検査を通る test が開発者の Variant profile の選択で拒否されないよう、選択の問い合わせは SetUp で外し TearDown で戻す。
    /// </summary>
    public sealed class VerifyPlaySequenceTests
    {
        private static readonly PublishedContent Published = new("published", "abc", "rev", "set", "spring-full", "Full",
            Array.Empty<KeyValuePair<string, string>>());

        private Func<string?>? _savedResolver;

        [SetUp]
        public void SetUp()
        {
            _savedResolver = SceneVariantRuntimeBridge.EditorSceneVariantResolver;
            SceneVariantRuntimeBridge.EditorSceneVariantResolver = null;
        }

        [TearDown]
        public void TearDown() => SceneVariantRuntimeBridge.EditorSceneVariantResolver = _savedResolver;

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public async Task DirectEntryReportsAndSavesHostRefusal(bool receive, bool registering)
        {
            using var savedRefusal = new PlayHostFixture.VerifyRefusalScope();
            var purpose = PlayHostAccess.Default.Read().Require().Default;
            const string resultPath = "fixture-last-result.json";
            var effects = new VerifyPlayLauncher.DirectoryPlayEffects
            {
                ReadMapSceneNames = _ => throw new AssertionException("Host refusal reached preflight."),
            };
            Task<VerifyPlayOutcome> Invoke(PlayHostAccess access)
            {
                var refusal = access.Read().Refusal!;
                PlayHostFixture.ExpectVerifyHostRefusal(receive ? "receive " + resultPath : "verify " + purpose.Name, refusal);
                return receive
                    ? VerifyPlayLauncher.ReceiveAsync(access, resultPath, () => throw new AssertionException("Selected a folder."),
                        false, CancellationToken.None, effects)
                    : VerifyPlayLauncher.VerifyAsync(access, purpose, false, effects);
            }

            Task<VerifyPlayOutcome>? pending = null;
            if (registering)
            {
                PlayHostAccess? access = null;
                access = new PlayHostAccess(() =>
                {
                    pending = Invoke(access!);
                    return PlayHostRegistration.NotAdopted;
                });
                Assert.That(access.Read().State, Is.EqualTo(PlayHostState.Unadopted));
            }
            else
            {
                pending = Invoke(new PlayHostAccess(null));
            }

            Assert.That(pending, Is.Not.Null);
            var outcome = await pending!;
            var code = registering ? PlayRefusalCode.HostNotReady : PlayRefusalCode.HostInvalid;
            Assert.That(outcome.Kind, Is.EqualTo(VerifyPlayOutcomeKind.Rejected));
            CheckVerifyRefusal(outcome, VerifyPlayStage.Start, code);
            var stored = PlayEntryVerifyReservation.ReadRefusal()!;
            Assert.That(stored.declaration, Is.EqualTo(receive ? "" : purpose.Name));
            Assert.That(stored.timestamp, Is.Not.Empty);
            var declaration = VerifyRows().Single(row => row.Key == "Operations.VerifyDeclaration");
            Assert.That(declaration.Kind, Is.EqualTo(receive ? PlayStateKind.Unconfirmed : PlayStateKind.Known));
        }

        private sealed class FakeStages : IVerifyPlayStages
        {
            internal readonly List<string> Calls = new();
            internal string? StartRejection;
            internal string? PlayRejection;
            internal VerifyPlayStage? Throw;
            internal TaskCompletionSource<InstalledContent>? PendingInstall;

            private void Record(string name, VerifyPlayStage stage)
            {
                Calls.Add(name);
                if (Throw == stage) throw new InvalidOperationException("injected " + name);
            }

            public PlayRefusal? CheckBeforeStart() { Record("start", VerifyPlayStage.Start); return StartRejection == null ? null : PlayRefusal.Create(PlayRefusalCode.VerifyBusy, StartRejection); }
            public PublishedContent Produce() { Record("produce", VerifyPlayStage.Produce); return Published; }

            public Task<InstalledContent> InstallAsync(PublishedContent published, CancellationToken token)
            {
                Record("install", VerifyPlayStage.Install);
                return PendingInstall?.Task ?? Task.FromResult(new InstalledContent("root", "abc", "rev"));
            }

            public PlayRefusal? CheckBeforePlay() { Record("before-play", VerifyPlayStage.BeforePlay); return PlayRejection == null ? null : PlayRefusal.Create(PlayRefusalCode.PlayInProgress, PlayRejection); }
            public void Bridge(PublishedContent published, InstalledContent installed) => Record("bridge", VerifyPlayStage.Bridge);
            public void EnterPlaymode() => Record("enter", VerifyPlayStage.EnterPlaymode);
            public void ResetBridge() => Calls.Add("reset");
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task RefusalClearsOnlyOnAcceptance(bool receiveFirst)
        {
            const string key = PlayEntryVerifyReservation.RefusalKey;
            var prior = SessionState.GetString(key, "");
            var root = Path.Combine(Path.GetTempPath(), "osm-verify-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            var access = PlayHostAccess.Default;
            var host = access.Read().Require();
            var purpose = host.Default;
            Assert.That(purpose.Name, Is.EqualTo("spring-full"));
            var resultFile = Path.Combine(root, "last-result.json");
            var publishedDirectory = Path.Combine(root, "published");
            var digest = PublishedDirectoryReceiveTests.WritePublished(publishedDirectory, "fixture-verify", purpose.Name, "Full", "Full");
            File.WriteAllText(resultFile, JsonUtility.ToJson(new SampleGameContentBatch.SuccessFile
            {
                identity = "fixture-verify", publishPath = publishedDirectory, manifestSha256 = digest,
                declaration = purpose.Name, buildMode = "Full", exitCode = SampleGameContentBatch.ExitSuccess,
            }));

            var install = new TaskCompletionSource<InstalledContent>();
            var installed = new InstalledContent("root", digest, "fixture-verify");
            var entering = 0;
            var callsBeforeInstall = 0;
            var oldRefusal = PlayRefusal.Create(PlayRefusalCode.RunPurposeChanged, "older Verify refusal");
            var oldJson = "";
            var effects = new VerifyPlayLauncher.DirectoryPlayEffects
            {
                ReadMapSceneNames = _ =>
                {
                    if (!install.Task.IsCompleted)
                    {
                        callsBeforeInstall++;
                        Assert.That(SessionState.GetString(key, ""), Is.EqualTo(oldJson));
                    }
                    return Array.Empty<string>();
                },
                BuildAndPublish = () => new PublishedContent(publishedDirectory, digest, "fixture-verify", purpose.Name,
                    purpose.Name, purpose.Representation.Primary, purpose.RuntimeDefaults),
                Install = (_, _) => install.Task,
                Bridge = (_, _) => { },
                EnterPlaymode = () => entering++,
            };
            Task<VerifyPlayOutcome>? a = null;
            try
            {
                PlayEntryVerifyReservation.StoreRefusal(purpose.Name, oldRefusal);
                oldJson = SessionState.GetString(key, "");
                Assert.That(oldJson, Is.Not.Empty);
                a = receiveFirst
                    ? VerifyPlayLauncher.ReceiveAsync(access, resultFile, () => throw new AssertionException("Published directory exists"),
                        false, CancellationToken.None, effects)
                    : VerifyPlayLauncher.VerifyAsync(access, purpose, false, effects);
                Assert.That(callsBeforeInstall, Is.EqualTo(1));
                Assert.That(a.IsCompleted, Is.False, a.IsCompletedSuccessfully ? a.Result.ToString() : null);
                Assert.That(SessionState.GetString(key, ""), Is.Empty);
                Assert.That(PlayStateReader.Read().Operations.VerifyCode.Kind, Is.EqualTo(PlayStateKind.Unset));
                Assert.That(VerifyPlaySequence.Shared.IsRunning, Is.True);

                if (receiveFirst)
                {
                    var busy = PlayRefusal.VerifyBusy();
                    var dialogs = 0;
                    var reservation = PlayEntryVerifyReservation.ProductPortsWithDialog(message =>
                    {
                        dialogs++;
                        Assert.That(message, Does.Contain(busy.Reason).And.Contain(busy.NextAction));
                    });
                    Action? scheduled = null;
                    reservation.Schedule = action => scheduled = action;
                    reservation.CurrentRunPurpose = _ => purpose.Name;
                    reservation.Verify = _ => throw new AssertionException("Reservation advanced despite a running receipt");
                    Assert.That(PlayEntryWindow.RequestVerify(purpose.Name, reservation), Is.Null);
                    LogAssert.Expect(LogType.Warning, RefusalLog(@"\[PlayEntry\]", busy));
                    scheduled!();
                    Assert.That(dialogs, Is.EqualTo(1));
                }
                else
                {
                    // A bad path would fail if the request were read before the sequence's busy check.
                    var busy = PlayRefusal.VerifyBusy();
                    LogAssert.Expect(LogType.Error, RefusalLog(@"\[VerifyPlay\]", busy));
                    var b = await VerifyPlayLauncher.ReceiveAsync(access, Path.Combine(root, "missing.json"),
                        () => throw new AssertionException("Folder selected while busy"), false, CancellationToken.None);
                    Assert.That(b.Refusal?.Code, Is.EqualTo(PlayRefusalCode.VerifyBusy));
                    Assert.That(b.Stage, Is.EqualTo(VerifyPlayStage.Start));
                }

                var bJson = SessionState.GetString(key, "");
                var saved = PlayEntryVerifyReservation.ReadRefusal()!;
                Assert.That(saved.code, Is.EqualTo(nameof(PlayRefusalCode.VerifyBusy)));
                Assert.That(saved.declaration, Is.EqualTo(receiveFirst ? purpose.Name : ""));
                Assert.That(DateTime.TryParse(saved.timestamp, out _), Is.True);
                Assert.That(saved.nextAction, Is.EqualTo(PlayRefusal.NextActionFor(PlayRefusalCode.VerifyBusy)));
                Assert.That(saved.reason, Does.Contain(PlayRefusal.VerifyBusy().Reason));
                var before = VerifyRows();
                Assert.That(before.Single(row => row.Key == "Operations.VerifyDeclaration").Kind,
                    Is.EqualTo(receiveFirst ? PlayStateKind.Known : PlayStateKind.Unconfirmed));
                Assert.That(before.Single(row => row.Key == "Operations.VerifyTime").Text, Is.EqualTo(saved.timestamp));
                Assert.That(before.Single(row => row.Key == "Operations.VerifyCode").Text, Is.EqualTo(saved.code));
                Assert.That(before.Single(row => row.Key == "Operations.VerifyReason").Text, Is.EqualTo(saved.reason));
                Assert.That(before.Single(row => row.Key == "Operations.VerifyNextAction").Text, Is.EqualTo(saved.nextAction));

                install.SetResult(installed);
                Assert.That((await a).Kind, Is.EqualTo(VerifyPlayOutcomeKind.PlayRequested));
                Assert.That(entering, Is.EqualTo(1));
                Assert.That(SessionState.GetString(key, ""), Is.EqualTo(bJson));
                Assert.That(VerifyRows().Select(row => (row.Key, row.Kind, row.Text)),
                    Is.EqualTo(before.Select(row => (row.Key, row.Kind, row.Text))));
            }
            finally
            {
                if (a != null && !a.IsCompleted)
                {
                    install.TrySetResult(installed);
                    await a;
                }
                if (prior.Length == 0) SessionState.EraseString(key);
                else SessionState.SetString(key, prior);
                Directory.Delete(root, true);
            }
        }

        [Test]
        public async Task StopsBeforeBridgeIfAcceptedHostIsUnavailableOrChanged()
        {
            var original = PlayHostAccess.Default.Read().Require();
            var other = new PlayEntryHost(SampleGamePlayHost.Definition());
            var declaration = original.Default;
            var root = Path.Combine(Path.GetTempPath(), "osm-verify-host", Guid.NewGuid().ToString("N"));
            var publish = Path.Combine(root, "published");
            var resultFile = Path.Combine(root, "last-result.json");
            var digest = PublishedDirectoryReceiveTests.WritePublished(publish, "verify-host", declaration.Name,
                declaration.Representation.Primary, "Full");
            File.WriteAllText(resultFile, JsonUtility.ToJson(new SampleGameContentBatch.SuccessFile
            {
                identity = "verify-host", publishPath = publish, manifestSha256 = digest, declaration = declaration.Name,
                buildMode = "Full", exitCode = SampleGameContentBatch.ExitSuccess,
            }));
            try
            {
                foreach (var received in new[] { false, true })
                foreach (var current in new[] { PlayHostRead.NotReady("import pending"), PlayHostRead.Ready(other), PlayHostRead.Ready(original) })
                {
                    var read = PlayHostRead.Ready(original);
                    var bridges = 0;
                    var plays = 0;
                    var effects = new VerifyPlayLauncher.DirectoryPlayEffects
                    {
                        ReadMapSceneNames = _ => Array.Empty<string>(),
                        BuildAndPublish = () => new PublishedContent(publish, digest, "verify-host", declaration.Name,
                            declaration.Name, declaration.Representation.Primary, declaration.RuntimeDefaults),
                        Install = (_, _) => { read = current; return Task.FromResult(new InstalledContent(root, digest, "verify-host")); },
                        Bridge = (_, _) => bridges++,
                        EnterPlaymode = () => plays++,
                    };
                    VerifyPlayLauncher.DirectoryPlayStages stages = received
                        ? new VerifyPlayLauncher.ReceivedStages(resultFile, () => null, false, original.FirstSceneOf,
                            new ContentDeliveryWindow.Settings(), original, effects, () => read)
                        : new VerifyPlayLauncher.PurposeStages(declaration, false, original.FirstSceneOf,
                            new ContentDeliveryWindow.Settings(), original, effects, () => read);
                    var outcome = await new VerifyPlaySequence().RunAsync(stages, CancellationToken.None);
                    var same = ReferenceEquals(current.Host, original);
                    Assert.That((bridges, plays), Is.EqualTo(same ? (1, 1) : (0, 0)));
                    Assert.That(outcome.Stage, Is.EqualTo(same ? VerifyPlayStage.EnterPlaymode : VerifyPlayStage.BeforePlay));
                }
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        [Test]
        public async Task VerifyReportsMapUnavailableAndLateInstallFailure()
        {
            const string key = PlayEntryVerifyReservation.RefusalKey;
            var prior = SessionState.GetString(key, "");
            var access = PlayHostAccess.Default;
            var purpose = access.Read().Require().Default;
            PlayEntryVerifyReservation.StoreRefusal(purpose.Name, PlayRefusal.VerifyBusy());
            var oldJson = SessionState.GetString(key, "");
            try
            {
                var effects = new VerifyPlayLauncher.DirectoryPlayEffects
                {
                    ReadMapSceneNames = _ =>
                    {
                        Assert.That(SessionState.GetString(key, ""), Is.EqualTo(oldJson));
                        return null;
                    },
                    BuildAndPublish = () => throw new AssertionException("Build after map refusal"),
                };
                var missingMap = PlayRefusal.MissingMap(access.Read().Require().SceneResourceMapPath);
                LogAssert.Expect(LogType.Error, RefusalLog(@"\[VerifyPlay\]", missingMap));
                var missing = await VerifyPlayLauncher.VerifyAsync(access, purpose, false, effects);
                CheckVerifyRefusal(missing, VerifyPlayStage.Start, PlayRefusalCode.SceneResourceMapMissing);

                effects.ReadMapSceneNames = _ => Array.Empty<string>();
                effects.BuildAndPublish = () => Published;
                effects.Install = (_, _) =>
                {
                    Assert.That(SessionState.GetString(key, ""), Is.Empty);
                    throw new IOException("fixture install failure");
                };
                var installFailed = PlayRefusal.Create(PlayRefusalCode.VerifyInstallFailed, "fixture install failure");
                LogAssert.Expect(LogType.Error, RefusalLog(@"\[VerifyPlay\]", installFailed));
                var failed = await VerifyPlayLauncher.VerifyAsync(access, purpose, false, effects);
                CheckVerifyRefusal(failed, VerifyPlayStage.Install, PlayRefusalCode.VerifyInstallFailed);
            }
            finally
            {
                if (prior.Length == 0) SessionState.EraseString(key);
                else SessionState.SetString(key, prior);
            }
        }

        [Test]
        public async Task ReceiveSelectionCancellationAndBeforePlayConflictReachTheirOwnBoundaries()
        {
            const string key = PlayEntryVerifyReservation.RefusalKey;
            var prior = SessionState.GetString(key, "");
            var access = PlayHostAccess.Default;
            var host = access.Read().Require();
            var purpose = host.Default;
            var root = Path.Combine(Path.GetTempPath(), "osm-recv-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            var resultFile = Path.Combine(root, "last-result.json");
            var directory = Path.Combine(root, "published");
            var digest = PublishedDirectoryReceiveTests.WritePublished(directory, "fixture-receipt", purpose.Name, "Full", "Full");
            File.WriteAllText(resultFile, JsonUtility.ToJson(new SampleGameContentBatch.SuccessFile
            {
                identity = "fixture-receipt", publishPath = directory, manifestSha256 = digest, declaration = purpose.Name,
                buildMode = "Full", exitCode = SampleGameContentBatch.ExitSuccess,
            }));
            var controlledKey = PurposeLaunchSettings.DirectoryPlayConfigKeys(purpose.RuntimeDefaults).First();
            var env = PurposeLaunchSettings.EnvironmentName(controlledKey, host);
            var oldEnv = Environment.GetEnvironmentVariable(env);
            var window = ScriptableObject.CreateInstance<ContentDeliveryWindow>();
            try
            {
                PlayEntryVerifyReservation.StoreRefusal(purpose.Name, PlayRefusal.VerifyBusy());
                var saved = SessionState.GetString(key, "");
                await window.ReceivePublished(() => "");
                Assert.That(SessionState.GetString(key, ""), Is.EqualTo(saved));

                Environment.SetEnvironmentVariable(env, null);
                var effects = new VerifyPlayLauncher.DirectoryPlayEffects
                {
                    ReadMapSceneNames = _ => Array.Empty<string>(),
                    Install = (_, _) => throw new AssertionException("Install after pre-start cancellation"),
                };
                using var cancel = new CancellationTokenSource();
                cancel.Cancel();
                LogAssert.Expect(LogType.Error, RefusalLog(@"\[VerifyPlay\]", PlayRefusal.Cancelled()));
                var cancelled = await VerifyPlayLauncher.ReceiveAsync(access, resultFile, () => null, false, cancel.Token, effects);
                CheckVerifyRefusal(cancelled, VerifyPlayStage.Start, PlayRefusalCode.Cancelled);
                Assert.That(PlayEntryVerifyReservation.ReadRefusal()!.declaration, Is.EqualTo(purpose.Name));

                effects.BuildAndPublish = () => new PublishedContent(directory, digest, "fixture-receipt", purpose.Name,
                    purpose.Name, purpose.Representation.Primary, purpose.RuntimeDefaults);
                effects.Install = (_, _) =>
                {
                    Assert.That(SessionState.GetString(key, ""), Is.Empty);
                    Environment.SetEnvironmentVariable(env, "fixture conflict introduced during install");
                    return Task.FromResult(new InstalledContent("root", digest, "fixture-receipt"));
                };
                effects.Bridge = (_, _) => throw new AssertionException("Bridge after a before-Play refusal");
                var conflict = PlayRefusal.EnvironmentKeys(env);
                LogAssert.Expect(LogType.Error, RefusalLog(@"\[VerifyPlay\]", conflict));
                var refused = await VerifyPlayLauncher.VerifyAsync(access, purpose, false, effects);
                CheckVerifyRefusal(refused, VerifyPlayStage.BeforePlay, PlayRefusalCode.EnvironmentVariablesSet);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(window);
                Environment.SetEnvironmentVariable(env, oldEnv);
                if (prior.Length == 0) SessionState.EraseString(key);
                else SessionState.SetString(key, prior);
                Directory.Delete(root, true);
            }
        }

        private static Regex RefusalLog(string prefix, PlayRefusal refusal) =>
            new("(?s)^" + prefix + ".*" + Regex.Escape(refusal.Reason) + ".*" + Regex.Escape(refusal.NextAction));

        private static PlayStateRow[] VerifyRows() => PlayStateRows.Build(PlayStateReader.Read())
            .Where(row => row.Key.StartsWith("Operations.Verify", StringComparison.Ordinal)).ToArray();

        private static void CheckVerifyRefusal(VerifyPlayOutcome outcome, VerifyPlayStage stage, PlayRefusalCode code)
        {
            Assert.That(outcome.Stage, Is.EqualTo(stage));
            Assert.That(outcome.Refusal?.Code, Is.EqualTo(code));
            var saved = PlayEntryVerifyReservation.ReadRefusal()!;
            Assert.That(saved.code, Is.EqualTo(code.ToString()));
            var rows = VerifyRows().ToDictionary(row => row.Key);
            Assert.That(rows["Operations.VerifyCode"].Text, Is.EqualTo(code.ToString()));
            Assert.That(rows["Operations.VerifyReason"].Text, Is.EqualTo(outcome.Refusal!.Reason));
            Assert.That(rows["Operations.VerifyNextAction"].Text, Is.EqualTo(outcome.Refusal.NextAction));
        }

        [Test]
        public async Task Success_RunsStagesInOrder()
        {
            var stages = new FakeStages();
            var sequence = new VerifyPlaySequence();
            var outcome = await sequence.RunAsync(stages, CancellationToken.None);
            Assert.That(outcome.Kind, Is.EqualTo(VerifyPlayOutcomeKind.PlayRequested));
            Assert.That(stages.Calls, Is.EqualTo(new[] { "start", "produce", "install", "before-play", "bridge", "enter" }));
            Assert.That(sequence.IsRunning, Is.False);
        }

        [Test]
        public async Task StartRejection_DoesNotBuild()
        {
            var stages = new FakeStages { StartRejection = "scene open" };
            var outcome = await new VerifyPlaySequence().RunAsync(stages, CancellationToken.None);
            Assert.That(outcome.Kind, Is.EqualTo(VerifyPlayOutcomeKind.Rejected));
            Assert.That(outcome.Message, Is.EqualTo("scene open"));
            Assert.That(stages.Calls, Is.EqualTo(new[] { "start" }), "build の段の呼び出しは 0 回");
        }

        [Test]
        public async Task BeforePlayRejection_StopsBeforeBridge_WithoutReset()
        {
            // install の待ちの間に profile が選ばれた、または外の値が置かれた。成果物は残り、環境は変えない。
            var stages = new FakeStages { PlayRejection = "profile selected" };
            var outcome = await new VerifyPlaySequence().RunAsync(stages, CancellationToken.None);
            Assert.That(outcome.Kind, Is.EqualTo(VerifyPlayOutcomeKind.Rejected));
            Assert.That(outcome.Stage, Is.EqualTo(VerifyPlayStage.BeforePlay));
            Assert.That(stages.Calls, Is.EqualTo(new[] { "start", "produce", "install", "before-play" }));
        }

        // 段は internal の enum なので、public な test method には名前で渡す。
        [TestCase("Start", new[] { "start" })]
        [TestCase("Produce", new[] { "start", "produce" })]
        [TestCase("Install", new[] { "start", "produce", "install" })]
        [TestCase("BeforePlay", new[] { "start", "produce", "install", "before-play" })]
        [TestCase("Bridge", new[] { "start", "produce", "install", "before-play", "bridge", "reset" })]
        [TestCase("EnterPlaymode", new[] { "start", "produce", "install", "before-play", "bridge", "enter", "reset" })]
        public async Task StageFailure_StopsLaterStages_AndResetsOnlyAfterBridge(string failingStage, string[] expected)
        {
            var failing = (VerifyPlayStage)Enum.Parse(typeof(VerifyPlayStage), failingStage);
            var stages = new FakeStages { Throw = failing };
            var outcome = await new VerifyPlaySequence().RunAsync(stages, CancellationToken.None);
            Assert.That(outcome.Kind, Is.EqualTo(VerifyPlayOutcomeKind.Failed));
            Assert.That(outcome.Stage, Is.EqualTo(failing));
            Assert.That(outcome.Refusal?.Code, Is.EqualTo(failing switch
            {
                VerifyPlayStage.Produce => PlayRefusalCode.VerifyPublishFailed,
                VerifyPlayStage.Install => PlayRefusalCode.VerifyInstallFailed,
                VerifyPlayStage.Bridge => PlayRefusalCode.VerifyBridgeFailed,
                VerifyPlayStage.EnterPlaymode => PlayRefusalCode.VerifyEnterPlayFailed,
                _ => PlayRefusalCode.Unexpected,
            }));
            Assert.That(stages.Calls, Is.EqualTo(expected));
        }

        [Test]
        public async Task SecondRequestWhileInstalling_IsRejectedBeforeBuild_FirstReachesBridge()
        {
            var sequence = new VerifyPlaySequence();
            var first = new FakeStages { PendingInstall = new TaskCompletionSource<InstalledContent>() };
            var firstRun = sequence.RunAsync(first, CancellationToken.None);
            Assert.That(sequence.IsRunning, Is.True);

            var second = new FakeStages();
            var secondOutcome = await sequence.RunAsync(second, CancellationToken.None);
            Assert.That(secondOutcome.Kind, Is.EqualTo(VerifyPlayOutcomeKind.Rejected));
            Assert.That(second.Calls, Is.Empty, "2 件目は build・publish・install に入らない");

            first.PendingInstall.SetResult(new InstalledContent("root", "abc", "rev"));
            var firstOutcome = await firstRun;
            Assert.That(firstOutcome.Kind, Is.EqualTo(VerifyPlayOutcomeKind.PlayRequested));
            Assert.That(first.Calls, Does.Contain("bridge"));
            Assert.That(sequence.IsRunning, Is.False);
        }

        [Test]
        public async Task CancelWhileInstalling_LateContinuationDoesNotBridge()
        {
            var sequence = new VerifyPlaySequence();
            using var cancellation = new CancellationTokenSource();
            var stages = new FakeStages { PendingInstall = new TaskCompletionSource<InstalledContent>() };
            var run = sequence.RunAsync(stages, cancellation.Token);
            cancellation.Cancel();
            // install が取り消しを無視して完了しても、bridge の直前で止まる。
            stages.PendingInstall.SetResult(new InstalledContent("root", "abc", "rev"));
            var outcome = await run;
            Assert.That(outcome.Kind, Is.EqualTo(VerifyPlayOutcomeKind.Cancelled));
            Assert.That(stages.Calls, Has.No.Member("bridge").And.No.Member("enter"));
            Assert.That(sequence.IsRunning, Is.False);
        }

        [Test]
        public async Task CancelWhileInstalling_InstallObservesToken()
        {
            var sequence = new VerifyPlaySequence();
            using var cancellation = new CancellationTokenSource();
            var stages = new FakeStages { PendingInstall = new TaskCompletionSource<InstalledContent>() };
            var run = sequence.RunAsync(stages, cancellation.Token);
            cancellation.Cancel();
            stages.PendingInstall.SetCanceled();
            var outcome = await run;
            Assert.That(outcome.Kind, Is.EqualTo(VerifyPlayOutcomeKind.Cancelled));
            Assert.That(stages.Calls, Has.No.Member("bridge"));
        }

        [Test]
        public async Task CancelBothRequests_NeitherRequestsPlay()
        {
            var sequence = new VerifyPlaySequence();
            using var cancellation = new CancellationTokenSource();
            var first = new FakeStages { PendingInstall = new TaskCompletionSource<InstalledContent>() };
            var firstRun = sequence.RunAsync(first, cancellation.Token);
            var second = new FakeStages();
            var secondOutcome = await sequence.RunAsync(second, cancellation.Token);
            cancellation.Cancel();
            first.PendingInstall.SetResult(new InstalledContent("root", "abc", "rev"));
            Assert.That((await firstRun).Kind, Is.EqualTo(VerifyPlayOutcomeKind.Cancelled));
            Assert.That(secondOutcome.Kind, Is.EqualTo(VerifyPlayOutcomeKind.Rejected));
            Assert.That(first.Calls, Has.No.Member("enter"));
            Assert.That(second.Calls, Is.Empty);
        }
    }

    /// <summary>検証 Play の publish も取得元の head を書く（AC7・S1）。書けない時は Play を止めず Warning にする。</summary>
    public sealed class VerifyPlayOriginHeadTests
    {
        [Test]
        public void HeadIsWritten_ForThePublish()
        {
            var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "osm-vph", Guid.NewGuid().ToString("N").Substring(0, 8));
            try
            {
                var published = System.IO.Path.Combine(root, "rev-1");
                System.IO.Directory.CreateDirectory(System.IO.Path.Combine(published, "content"));
                System.IO.File.WriteAllText(System.IO.Path.Combine(published, "transport.json"), UnityEngine.JsonUtility.ToJson(
                    new OneStarMaker.Runtime.BuildContent.Distribution.ContentTransportManifest
                    {
                        version = 1, product = "OneStarMaker", contentSet = "spring-full", revision = "rev-1", target = VerifyPlayLauncher.Target,
                        unityVersion = UnityEngine.Application.unityVersion, rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                    }));
                var warnings = new List<string>();
                Assert.That(VerifyPlayLauncher.RecordOriginHead(published, OneStarMaker.Editor.Build.Content.ContentOriginHeadWriter.Write, warnings.Add), Is.True);
                Assert.That(warnings, Is.Empty);
                Assert.That(System.IO.File.Exists(System.IO.Path.Combine(root, ".origin", "spring-full", VerifyPlayLauncher.Target + ".json")), Is.True);
            }
            finally
            {
                if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true);
            }
        }

        [Test]
        public void HeadFailure_IsAWarningAndDoesNotThrow()
        {
            var warnings = new List<string>();
            Assert.That(VerifyPlayLauncher.RecordOriginHead("published", _ => throw new System.IO.IOException("fixture head failure"), warnings.Add),
                Is.False);
            Assert.That(warnings, Has.Count.EqualTo(1));
            StringAssert.Contains("fixture head failure", warnings[0]);
            StringAssert.Contains("Play continues", warnings[0]);
        }
    }
}
