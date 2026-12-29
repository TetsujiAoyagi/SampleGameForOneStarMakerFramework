#nullable enable

using OneStarMaker.Editor.Play;
using OneStarMaker.Editor.Play.Player;
using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using OneStarMaker.Editor.ContentOverlay;
using SampleGame.DependOnAll.Editor.Build;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 起動の後の観測。1 回分の規則（<see cref="PlayerOverlayStartupObserver.Step"/>）の遷移の表と、観測の 1 回の順
    /// （製品の <c>ObserveOnce()</c> が使う port つきの overload を、一時 file の記録と fake の口で呼ぶ）。Player は起動しない。
    /// </summary>
    public sealed class PlayerOverlayStartupObserverTests
    {
        private const PlayerProcessLiveness Alive = PlayerProcessLiveness.Alive;
        private const PlayerProcessLiveness Exited = PlayerProcessLiveness.Exited;
        private const string Overlay = "20261124T030000000Z-over";
        private static readonly string Registered = ContentOverlayPlayConfig.RegisteredLogMarker + "identity=" + Overlay + " baseRevision=base path=D:\\o";
        private static readonly string FirstScene = ContentOverlayPlayConfig.PlayerFirstSceneLogMarker + "scene=Title identity=base kind=playable stable=True";

        private static PlayerOverlayAttempt Pending(bool overlay = true) => new()
        {
            outcome = nameof(PlayerOverlayOutcome.Launched), startup = nameof(PlayerOverlayStartup.Pending),
            hasOverlay = overlay, overlayIdentity = overlay ? Overlay : "",
        };

        [Test]
        public void FirstSceneAfterTheRegistration_IsObserved()
        {
            var step = PlayerOverlayStartupObserver.Step(Pending(), "a\r\n" + Registered + "\r\n" + FirstScene + "\r\n", Alive, 5);
            Assert.That(step.Startup, Is.EqualTo(PlayerOverlayStartup.Observed));
            Assert.That(step.Changed, Is.True);
        }

        [Test]
        public void FirstSceneWithoutTheRegistration_FailsForAnOverlayLaunch_AndIsObservedWithout()
        {
            Assert.That(PlayerOverlayStartupObserver.Step(Pending(), FirstScene + "\n" + Registered, Alive, 5).Startup,
                Is.EqualTo(PlayerOverlayStartup.Failed), "登録の行は初回 Scene の行より前に要る");
            var other = Registered.Replace(Overlay, "another-overlay");
            Assert.That(PlayerOverlayStartupObserver.Step(Pending(), other + "\n" + FirstScene, Alive, 5).Startup,
                Is.EqualTo(PlayerOverlayStartup.Failed), "別の上書きの登録では足りない");
            Assert.That(PlayerOverlayStartupObserver.Step(Pending(overlay: false), FirstScene, Alive, 5).Startup,
                Is.EqualTo(PlayerOverlayStartup.Observed));
        }

        [Test]
        public void ExitBeforeTheFirstScene_Fails_WithTheFirstExceptionLine()
        {
            var log = "x\nContentDirectoryException: Content overlay digest does not match the overlay directory.\nInvalidOperationException: later\n";
            var step = PlayerOverlayStartupObserver.Step(Pending(), log, Exited, 3);
            Assert.That(step.Startup, Is.EqualTo(PlayerOverlayStartup.Failed));
            Assert.That(step.Reason, Is.EqualTo("ContentDirectoryException: Content overlay digest does not match the overlay directory."));
            Assert.That(PlayerOverlayStartupObserver.Step(Pending(), "", Exited, 3).Reason, Is.Not.Empty);
        }

        [Test]
        public void NoFirstSceneWithinTheLimit_StaysPending_ThenTimesOut()
        {
            var waiting = PlayerOverlayStartupObserver.Step(Pending(), Registered, Alive, PlayerOverlayStartupObserver.TimeoutSeconds);
            Assert.That(waiting.Startup, Is.EqualTo(PlayerOverlayStartup.Pending));
            Assert.That(waiting.Changed, Is.False);
            Assert.That(PlayerOverlayStartupObserver.Step(Pending(), Registered, Alive, PlayerOverlayStartupObserver.TimeoutSeconds + 1).Startup,
                Is.EqualTo(PlayerOverlayStartup.TimedOut));
        }

        [Test]
        public void ReReadWithoutTheProcess_DecidesFromTheLogAlone()
        {
            // domain reload・Editor の再起動の後、pid の process が無い時は log だけで決める。
            Assert.That(PlayerOverlayStartupObserver.Step(Pending(), Registered + "\n" + FirstScene, Exited, 999).Startup,
                Is.EqualTo(PlayerOverlayStartup.Observed));
            Assert.That(PlayerOverlayStartupObserver.Step(Pending(), Registered, Exited, 999).Startup, Is.EqualTo(PlayerOverlayStartup.Failed));
        }

        [Test]
        public void AFinishedRecord_IsNotRewritten()
        {
            var done = Pending();
            done.startup = nameof(PlayerOverlayStartup.Observed);
            var step = PlayerOverlayStartupObserver.Step(done, "", Exited, 999);
            Assert.That(step.Changed, Is.False);
            Assert.That(step.Startup, Is.EqualTo(PlayerOverlayStartup.Observed));
            var notStarted = new PlayerOverlayAttempt { outcome = nameof(PlayerOverlayOutcome.BaseNotInstalled) };
            Assert.That(PlayerOverlayStartupObserver.Step(notStarted, FirstScene, Alive, 1).Changed, Is.False);
        }

        [Test]
        public void UnreadableOrUnknown_StepDecidesNothingWithinTheLimit()
        {
            Assert.That(PlayerOverlayStartupObserver.Step(Pending(), null, Exited, 5).Changed, Is.False, "読めない log");
            Assert.That(PlayerOverlayStartupObserver.Step(Pending(), "", PlayerProcessLiveness.Unknown, 5).Changed, Is.False, "終わったか分からない");
            Assert.That(PlayerOverlayStartupObserver.Step(Pending(), null, Alive, PlayerOverlayStartupObserver.TimeoutSeconds + 1).Startup,
                Is.EqualTo(PlayerOverlayStartup.TimedOut));
        }

        // ─── 観測の 1 回の順（製品と同じ port つきの overload を一時 file の記録で呼ぶ） ───

        private const string StartTicks = "638700000000000000";
        private string _root = "";
        private int _reports;

        [SetUp]
        public void CreateRoot()
        {
            _root = Path.Combine(Path.GetTempPath(), "osm-obs-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(_root);
            _reports = 0;
        }

        [TearDown]
        public void DeleteRoot()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private string RecordPath => Path.Combine(_root, PlayerOverlayRecords.LastAttemptFileName);

        /// <summary><c>Pending</c> の記録を書く。<paramref name="startTicks"/> が null なら開始時刻を空にする（入口が <c>StartTime</c> を読めなかった時）。</summary>
        private PlayerOverlayAttempt WriteRecord(bool overlay = false, string? startTicks = StartTicks)
        {
            var attempt = Pending(overlay);
            attempt.pid = 4242;
            attempt.processStartUtcTicks = startTicks ?? string.Empty;
            attempt.launchedUtcTicks = "1";
            attempt.playerLogPath = Path.Combine(_root, "player.log");
            PlayerOverlayRecords.WriteAttempt(RecordPath, attempt);
            return attempt;
        }

        private PlayerOverlayAttempt Observe(Func<PlayerOverlayAttempt, PlayerProcessLiveness> liveness, Func<string, string?> readLog, double elapsed) =>
            PlayerOverlayStartupObserver.ObserveOnce(RecordPath, liveness, readLog, _ => elapsed, _ => _reports++)!;

        private PlayerOverlayAttempt Stored() => PlayerOverlayRecords.ReadAttempt(RecordPath)!;

        [Test]
        public void ExitAfterTheLastLine_IsDecidedFromTheLogReadAfterTheExitCheck()
        {
            WriteRecord();
            var exitChecked = false;
            // Player が初回 Scene の行を書いて終わった: 終了の確認の後に読めば行がある、前に読めば無い。
            var result = Observe(_ => { exitChecked = true; return Exited; }, _ => exitChecked ? "a\n" + FirstScene + "\n" : "a\n", 5);
            Assert.That(result.Startup, Is.EqualTo(PlayerOverlayStartup.Observed), result.startupReason);
            Assert.That(Stored().Startup, Is.EqualTo(PlayerOverlayStartup.Observed));
            Assert.That(_reports, Is.EqualTo(1));
        }

        [Test]
        public void UnreadableLog_DecidesNothingUntilTheLimit_ThenTimesOut()
        {
            WriteRecord();
            var before = File.ReadAllText(RecordPath);
            // 製品の ReadLog に、開くと IOException を投げる口を渡す（Player が共有なしで開いている時と同じ）。
            Func<string, string?> locked = path => PlayerOverlayStartupObserver.ReadLog(path, _ => throw new IOException("The process cannot access the file."));

            var waiting = Observe(_ => Exited, locked, 5);
            Assert.That(waiting.Startup, Is.EqualTo(PlayerOverlayStartup.Pending), "読めない log と終了の組で Failed にしない");
            Assert.That(File.ReadAllText(RecordPath), Is.EqualTo(before), "制限の内では記録を書き換えない");
            Assert.That(_reports, Is.Zero);

            var timedOut = Observe(_ => Exited, locked, PlayerOverlayStartupObserver.TimeoutSeconds + 1);
            Assert.That(timedOut.Startup, Is.EqualTo(PlayerOverlayStartup.TimedOut));
            StringAssert.Contains("could not be read", timedOut.startupReason);
            Assert.That(Stored().Startup, Is.EqualTo(PlayerOverlayStartup.TimedOut));
            Assert.That(Stored().refusalCode, Is.EqualTo(nameof(PlayRefusalCode.PlayerStartupUnconfirmed)));
            Assert.That(Stored().nextAction, Is.Not.Empty);
        }

        [Test]
        public void ReadLog_ReturnsNull_ForAFileOpenedWithoutSharing()
        {
            var path = Path.Combine(_root, "held.log");
            File.WriteAllText(path, FirstScene);
            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.That(PlayerOverlayStartupObserver.ReadLog(path), Is.Null);
            Assert.That(PlayerOverlayStartupObserver.ReadLog(path), Does.Contain("scene=Title"), "共有なしの持ち手が閉じた後は読める");
        }

        [Test]
        public void UnknownExit_IsNeverFailed()
        {
            WriteRecord(startTicks: null);
            // 製品の生存の確認に、pid の process が無いと答える照会を渡す。記録に開始時刻が無いので「終わった」とは確かめられない。
            Func<PlayerOverlayAttempt, PlayerProcessLiveness> liveness = attempt => PlayerOverlayStartupObserver.Liveness(attempt, _ => null);
            Assert.That(liveness(Stored()), Is.EqualTo(PlayerProcessLiveness.Unknown));

            var waiting = Observe(liveness, _ => "no first scene yet\n", 5);
            Assert.That(waiting.Startup, Is.EqualTo(PlayerOverlayStartup.Pending));
            Assert.That(_reports, Is.Zero);

            var timedOut = Observe(liveness, _ => "no first scene yet\n", PlayerOverlayStartupObserver.TimeoutSeconds + 1);
            Assert.That(timedOut.Startup, Is.EqualTo(PlayerOverlayStartup.TimedOut), "不明の間は制限で TimedOut にし、Failed にしない");
        }

        [Test]
        public void ProcessQueryFailure_IsUnknown_NotExited()
        {
            var attempt = WriteRecord();
            var ticks = long.Parse(StartTicks, CultureInfo.InvariantCulture);
            Assert.That(PlayerOverlayStartupObserver.Liveness(attempt, _ => throw new Win32Exception(5, "Access is denied")),
                Is.EqualTo(PlayerProcessLiveness.Unknown));
            Assert.That(PlayerOverlayStartupObserver.Liveness(attempt, _ => throw new InvalidOperationException("No process is associated with this object.")),
                Is.EqualTo(PlayerProcessLiveness.Unknown));
            // 確かめた終了は Exited のまま。
            Assert.That(PlayerOverlayStartupObserver.Liveness(attempt, _ => null), Is.EqualTo(PlayerProcessLiveness.Exited), "pid の process が無い");
            Assert.That(PlayerOverlayStartupObserver.Liveness(attempt, _ => new PlayerProcessSnapshot(true, 0)), Is.EqualTo(PlayerProcessLiveness.Exited));
            Assert.That(PlayerOverlayStartupObserver.Liveness(attempt, _ => new PlayerProcessSnapshot(false, ticks + 10 * TimeSpan.TicksPerSecond)),
                Is.EqualTo(PlayerProcessLiveness.Exited), "pid の再利用（開始時刻が違う）");
            Assert.That(PlayerOverlayStartupObserver.Liveness(attempt, _ => new PlayerProcessSnapshot(false, ticks)), Is.EqualTo(PlayerProcessLiveness.Alive));

            var observed = Observe(a => PlayerOverlayStartupObserver.Liveness(a, _ => throw new Win32Exception(5, "Access is denied")),
                _ => "no first scene yet\n", 5);
            Assert.That(observed.Startup, Is.EqualTo(PlayerOverlayStartup.Pending));
        }

        [Test]
        public void ReadLog_ReturnsNull_WhenOpeningIsDenied_EvenIfTheFileDoesNotExist()
        {
            var missing = Path.Combine(_root, "never-created.log");
            Assert.That(File.Exists(missing), Is.False);
            Assert.That(PlayerOverlayStartupObserver.ReadLog(missing, _ => throw new UnauthorizedAccessException("Access to the path is denied.")), Is.Null);
            Assert.That(PlayerOverlayStartupObserver.ReadLog(missing), Is.Null, "不在も読めないとして扱い、空の log にしない");
        }

        [Test]
        public void FirstSceneWithoutRegistration_FailsEvenWhenTheExitIsUnknown()
        {
            WriteRecord(overlay: true);
            var failed = Observe(_ => PlayerProcessLiveness.Unknown, _ => FirstScene + "\n", 5);
            Assert.That(failed.Startup, Is.EqualTo(PlayerOverlayStartup.Failed));
            StringAssert.Contains("without registering the overlay", failed.startupReason);
            Assert.That(Stored().Startup, Is.EqualTo(PlayerOverlayStartup.Failed));
            Assert.That(Stored().refusalCode, Is.EqualTo(nameof(PlayRefusalCode.PlayerStartupFailed)));
            Assert.That(Stored().nextAction, Is.Not.Empty);
        }
    }
}
