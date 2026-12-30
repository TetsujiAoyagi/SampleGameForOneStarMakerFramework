#nullable enable

using OneStarMaker.Editor.Play;
using OneStarMaker.Editor.Play.Player;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;

namespace SampleGame.Tests.Editor.Build
{
    /// <summary>
    /// 入口の順と停止（D6）、再利用の包み（D8）、子 process の環境（D6 の (6)）を、port を差し替えて確かめる。Player は起動しない
    /// （process を作る port は今の process を返すだけ）。
    /// </summary>
    public sealed class PlayerOverlayLaunchTests
    {
        private const string PlayerId = "20261124T010000000Z-play";
        private const string OverlayId = "20261124T020000000Z-over";
        private const string OverlayPath = @"D:\artifacts\bs2b\content\over";

        private readonly List<string> _calls = new();
        private PlayerOverlayAttempt? _written;
        private PlayerLaunchRequest? _launched;

        // NUnit は 1 つの fixture の instance を全ての test で使い回す。呼び出しの列と記録を test ごとに空にしないと、
        // 前の test の列が後の test の順の assert に混ざる。
        [SetUp]
        public void ResetRecordedCalls()
        {
            _calls.Clear();
            _written = null;
            _launched = null;
        }

        private const string OtherPlayerId = "20261123T010000000Z-other";
        private const string TransportPath = @"D:\artifacts\playable\transport\" + PlayerId;

        private static ContentInstallResult Install(string root = @"D:\cache\installed\spring-full\" + PlayerId, bool existing = true) =>
            new(root, root + @"\content",
                new ValidatedContentManifest("manifest-sha", new ContentTransportManifest { contentSet = "spring-full", revision = PlayerId, target = "t" },
                    Array.Empty<ContentTransportFile>(), 0), existing);

        /// <summary>1 回目の解決は未 install、install の後の解決は <paramref name="second"/>（既定は解決できる）。</summary>
        private Func<PlayablePlayerChoice, PlayerBaseResolution> UnresolvedThen(PlayerBaseResolution? second = null)
        {
            var calls = 0;
            return _ =>
            {
                _calls.Add("Base");
                return ++calls == 1
                    ? PlayerBaseResolution.NotInstalled("The Player's content revision " + PlayerId + " is not installed. Install " + TransportPath + " with the Content Delivery window.")
                    : second ?? PlayerBaseResolution.Resolved(Install());
            };
        }

        private PlayerOverlayLaunchPorts UnresolvedPorts(PlayerBaseInstallResult? install = null, PlayerBaseResolution? second = null)
        {
            var ports = Ports();
            ports.ResolveBase = UnresolvedThen(second);
            ports.InstallBase = _ => { _calls.Add("Install"); return install ?? PlayerBaseInstallResult.Succeeded(Install(existing: false)); };
            return ports;
        }

        private static readonly PlayerInputFileEntry[] Inputs = { new("ProjectSettings/TagManager.asset", "aa"), new("Packages/manifest.json", "bb") };

        private static PlayablePlayerChoice Player() =>
            PlayablePlayerLocator.Choose(new[] { new PlayablePlayerCandidate(PlayerId, @"D:\players\" + PlayerId, PlayerId, "transport-sha", true, null) });

        /// <summary>全段が通る port。overlay は計画の状態と再利用・build の返り値を選べる。</summary>
        private PlayerOverlayLaunchPorts Ports(PlayEntryOverlayPlanState plan = PlayEntryOverlayPlanState.BuildRequired,
            PlayEntryOverlayArtifact? reuse = null, Func<string, string>? digest = null, IReadOnlyList<PlayerInputFileEntry>? local = null)
        {
            var overlay = new PlayEntryOverlayPorts
            {
                Prepare = () => _calls.Add("Prepare"),
                Plan = () => { _calls.Add("Plan"); return new PlayEntryOverlayPlanSummary(plan, 1, Array.Empty<PlayEntryUnbuildableRoot>(), new[] { "Title" }); },
                AcknowledgeAndReuse = () => { _calls.Add("Reuse"); return reuse; },
                AcknowledgeAndBuild = () => { _calls.Add("Build"); return new PlayEntryOverlayArtifact(true, OverlayId, OverlayPath, "", null); },
            };
            return new PlayerOverlayLaunchPorts
            {
                LocatePlayer = () => { _calls.Add("Locate"); return Player(); },
                ResolveBase = _ => { _calls.Add("Base"); return PlayerBaseResolution.Resolved(Install()); },
                InstallBase = _ => { _calls.Add("Install"); return PlayerBaseInstallResult.Succeeded(Install(existing: false)); },
                // 数え手は static なので、他の test の残りに左右されないよう既定は「走っていない」にする（製品の印は AC10 の test が使う）。
                MainThreadInstallRunning = () => false,
                ConfirmSaveScenes = () => { _calls.Add("SaveScenes"); return true; },
                EnumerateUnsavedAssets = () => Array.Empty<string>(),
                ConfirmSaveAssets = _ => { _calls.Add("ConfirmAssets"); return true; },
                SaveAssets = () => _calls.Add("SaveAssets"),
                ReadPlayerCompatibility = _ => { _calls.Add("Compat"); return PlayerCompatibility.CreateRecord(PlayerId, Inputs); },
                CollectPlayerInputs = () => { _calls.Add("Collect"); return local ?? Inputs; },
                OverlayPorts = _ => overlay,
                ComputeDigest = digest ?? (_ => "digest-1"),
                ReadBuildRecord = id => new PlayerOverlayBuildRecord { identity = id, digest = "digest-1" },
                WriteBuildRecord = record => _calls.Add("WriteRecord:" + record.digest),
                BeforeProcessStart = path => _calls.Add("BeforeStart"),
                InheritedEnvironment = () => new Dictionary<string, string>
                {
                    ["PATH"] = @"C:\bin",
                    ["SAMPLEGAME_CONTENT__RUNTIMEMODE"] = "directory",
                    ["samplegame_content__firstScene"] = "Title",
                    ["SAMPLEGAME_EDITOR__CONTENTOVERLAYPATH"] = @"D:\old",
                },
                NewPlayerLogPath = () => @"D:\logs\p.log",
                StartProcess = request => { _calls.Add("Start"); _launched = request; return Process.GetCurrentProcess(); },
                WriteAttempt = attempt => _written = attempt,
                BeginObserving = () => _calls.Add("Observe"),
            };
        }

        [Test]
        public void BuiltOverlay_Launches_WithThePairAndTheThreeOverlayKeysOnly()
        {
            var result = PlayerOverlayLaunch.Run(Ports(), PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.Launched), result.Attempt.detail);
            Assert.That(result.Process, Is.Not.Null);
            Assert.That(_calls, Is.EqualTo(new[]
            {
                "Locate", "Compat", "SaveScenes", "Collect", "Base", "Prepare", "Plan", "Reuse", "Build", "WriteRecord:digest-1", "BeforeStart", "Start", "Observe",
            }));
            var attempt = _written!;
            Assert.That(attempt.startup, Is.EqualTo(nameof(PlayerOverlayStartup.Pending)));
            Assert.That(attempt.reuse, Is.EqualTo("Built"));
            Assert.That(attempt.overlayRoots, Is.EqualTo(new[] { "Title" }));
            Assert.That(attempt.overlayDigest, Is.EqualTo("digest-1"));
            Assert.That(attempt.playerIdentity, Is.EqualTo(PlayerId));
            Assert.That(attempt.pid, Is.EqualTo(Process.GetCurrentProcess().Id));
            Assert.That(attempt.environmentNames, Is.EqualTo(new[]
            {
                "SAMPLEGAME_CONTENT__INSTALLEDREVISIONPATH", "SAMPLEGAME_CONTENT__MANIFESTSHA256",
                "SAMPLEGAME_EDITOR__CONTENTOVERLAYDIGEST", "SAMPLEGAME_EDITOR__CONTENTOVERLAYIDENTITY", "SAMPLEGAME_EDITOR__CONTENTOVERLAYPATH",
            }));
            var env = _launched!.Environment;
            Assert.That(env["PATH"], Is.EqualTo(@"C:\bin"), "SAMPLEGAME_ 以外の継承は残す");
            Assert.That(env["SAMPLEGAME_EDITOR__CONTENTOVERLAYPATH"], Is.EqualTo(OverlayPath), "古い上書きの key を継承しない");
            Assert.That(env["SAMPLEGAME_EDITOR__CONTENTOVERLAYDIGEST"], Is.EqualTo("digest-1"));
            Assert.That(env["SAMPLEGAME_CONTENT__MANIFESTSHA256"], Is.EqualTo("manifest-sha"));
            Assert.That(_launched.Executable, Is.EqualTo(Path.Combine(@"D:\players\" + PlayerId, "SampleGame.exe")));
            StringAssert.Contains(@"-logFile ""D:\logs\p.log""", _launched.Arguments);
        }

        [Test]
        public void NoEdits_LaunchesWithoutOverlayKeys()
        {
            var result = PlayerOverlayLaunch.Run(Ports(PlayEntryOverlayPlanState.NotRequired), PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.LaunchedWithoutOverlay));
            Assert.That(_written!.hasOverlay, Is.False);
            Assert.That(_written.environmentNames, Is.EqualTo(new[] { "SAMPLEGAME_CONTENT__INSTALLEDREVISIONPATH", "SAMPLEGAME_CONTENT__MANIFESTSHA256" }));
            Assert.That(_calls, Does.Not.Contain("BeforeStart"));
            Assert.That(PlayerOverlayLaunch.Run(Ports(PlayEntryOverlayPlanState.UnbuildableOnly), PlayHostFixture.IsolatedPlayerNotice()).Outcome, Is.EqualTo(PlayerOverlayOutcome.LaunchedWithoutOverlay));
        }

        [Test]
        public void SavingChangesAPlayerInput_StopsAsPlayerInputDiffers_BeforePrepareAndLaunch()
        {
            // 保存の port が指紋に入る file を書き換える: 照合は保存の後なので、書き換えた後の disk で止まる。
            var disk = Inputs.ToList();
            var ports = Ports(local: disk);
            ports.EnumerateUnsavedAssets = () => new[] { "Assets/Settings/PC_RPAsset.asset" };
            ports.SaveAssets = () => { _calls.Add("SaveAssets"); disk[0] = new PlayerInputFileEntry("ProjectSettings/TagManager.asset", "changed"); };
            var result = PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.PlayerInputDiffers));
            Assert.That(result.Attempt.refusalCode, Is.EqualTo(nameof(PlayRefusalCode.PlayerInputDiffers)));
            Assert.That(result.Attempt.nextAction, Is.Not.Empty);
            StringAssert.Contains("ProjectSettings/TagManager.asset (changed)", result.Attempt.detail);
            Assert.That(result.Attempt.startup, Is.EqualTo(nameof(PlayerOverlayStartup.NotStarted)));
            Assert.That(_calls, Does.Not.Contain("Prepare").And.Not.Contain("Start"));
            Assert.That(_calls.IndexOf("SaveAssets"), Is.LessThan(_calls.IndexOf("Collect")));
            Assert.That(result.Process, Is.Null);
        }

        [Test]
        public void OverlayChangedBetweenTheRecordAndTheRecheck_StopsWithoutAProcess()
        {
            var calls = 0;
            var result = PlayerOverlayLaunch.Run(Ports(digest: _ => ++calls == 1 ? "digest-1" : "digest-2"), PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.OverlayChangedAfterBuild));
            Assert.That(result.Attempt.refusalCode, Is.EqualTo(nameof(PlayRefusalCode.OverlayChangedAfterBuild)));
            Assert.That(result.Attempt.nextAction, Is.Not.Empty);
            Assert.That(_calls, Does.Contain("WriteRecord:digest-1").And.Not.Contain("Start").And.Not.Contain("BeforeStart"));
            Assert.That(result.Process, Is.Null);
        }

        [Test]
        public void ReuseWrapper_KeepsTheReuseOnlyWhenTheRecordedDigestMatches()
        {
            var reused = new PlayEntryOverlayArtifact(true, OverlayId, OverlayPath, "", null);
            var ports = Ports();
            Assert.That(PlayerOverlayLaunch.VerifiedReuse(ports, reused), Is.SameAs(reused));
            Assert.That(PlayerOverlayLaunch.VerifiedReuse(ports, null), Is.Null);
            ports.ReadBuildRecord = _ => null;
            Assert.That(PlayerOverlayLaunch.VerifiedReuse(ports, reused), Is.Null, "記録が無い・壊れている");
            ports.ReadBuildRecord = id => new PlayerOverlayBuildRecord { identity = id, digest = "other" };
            Assert.That(PlayerOverlayLaunch.VerifiedReuse(ports, reused), Is.Null, "digest が違う");
        }

        [Test]
        public void Reused_LaunchesWithoutBuilding_AndRecordsReused()
        {
            var result = PlayerOverlayLaunch.Run(Ports(reuse: new PlayEntryOverlayArtifact(true, OverlayId, OverlayPath, "", null)), PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.Launched));
            Assert.That(_written!.reuse, Is.EqualTo("Reused"));
            Assert.That(_calls, Does.Not.Contain("Build"));
        }

        [Test]
        public void ReuseWithAChangedDirectory_FallsThroughToBuild()
        {
            var ports = Ports(reuse: new PlayEntryOverlayArtifact(true, "old-overlay", @"D:\old", "", null));
            ports.ReadBuildRecord = id => new PlayerOverlayBuildRecord { identity = id, digest = id == "old-overlay" ? "stale" : "digest-1" };
            var result = PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.Launched));
            Assert.That(_written!.reuse, Is.EqualTo("Built"));
            Assert.That(_written.overlayIdentity, Is.EqualTo(OverlayId));
        }

        [Test]
        public void Stops_ForNoPlayer_NoBase_InvalidBase_CancelAndPlanFailure()
        {
            var ports = Ports();
            ports.LocatePlayer = () => PlayablePlayerLocator.Choose(Array.Empty<PlayablePlayerCandidate>());
            var noPlayer = PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(noPlayer.Outcome, Is.EqualTo(PlayerOverlayOutcome.NoPlayablePlayer));
            Assert.That(noPlayer.Attempt.refusalCode, Is.EqualTo(nameof(PlayRefusalCode.NoPlayablePlayer)));
            Assert.That(noPlayer.Attempt.nextAction, Is.Not.Empty);

            // base が無く transport も無い: install の port が TransportMissing を返して BaseNotInstalled で止まる。
            ports = UnresolvedPorts(PlayerBaseInstallResult.TransportMissing(TransportPath));
            var notInstalled = PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(notInstalled.Outcome, Is.EqualTo(PlayerOverlayOutcome.BaseNotInstalled));
            Assert.That(notInstalled.Attempt.refusalCode, Is.EqualTo(nameof(PlayRefusalCode.BaseNotInstalled)));
            Assert.That(notInstalled.Attempt.nextAction, Is.Not.Empty);
            Assert.That(notInstalled.Attempt.startup, Is.EqualTo(nameof(PlayerOverlayStartup.NotStarted)));

            // install しても検証に落ちる base: BaseInvalid。
            ports = UnresolvedPorts(second: PlayerBaseResolution.Invalid("bad"));
            Assert.That(PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice()).Outcome, Is.EqualTo(PlayerOverlayOutcome.BaseInvalid));

            ports = Ports();
            ports.ConfirmSaveScenes = () => false;
            Assert.That(PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice()).Outcome, Is.EqualTo(PlayerOverlayOutcome.Cancelled));

            ports = Ports();
            ports.EnumerateUnsavedAssets = () => new[] { "Assets/x.asset" };
            ports.ConfirmSaveAssets = _ => false;
            Assert.That(PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice()).Outcome, Is.EqualTo(PlayerOverlayOutcome.Cancelled));

            _calls.Clear();
            ports = Ports();
            ports.OverlayPorts = _ => throw new InvalidOperationException("plan broke");
            var failed = PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(failed.Outcome, Is.EqualTo(PlayerOverlayOutcome.EntryFailed));
            StringAssert.Contains("plan broke", failed.Attempt.detail);
            Assert.That(_calls, Does.Not.Contain("Start"));
        }

        // ─── compat の identity（AC1） ───

        [Test]
        public void CompatibilityForAnotherIdentity_StopsBeforeSavingCollectingInstallingAndLaunching()
        {
            // file の一覧と digest は手元の指紋と一致し、identity だけが違う compat（別の Player の記録を写した folder）。
            var ports = UnresolvedPorts();
            ports.ReadPlayerCompatibility = _ => { _calls.Add("Compat"); return PlayerCompatibility.CreateRecord(OtherPlayerId, Inputs); };
            ports.EnumerateUnsavedAssets = () => { _calls.Add("Enumerate"); return new[] { "Assets/x.asset" }; };
            ports.OverlayPorts = _ => { _calls.Add("Overlay"); throw new InvalidOperationException("overlay must not be reached"); };
            var result = PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.PlayerCompatibilityMismatch), result.Attempt.detail);
            Assert.That(result.Attempt.refusalCode, Is.EqualTo(nameof(PlayRefusalCode.PlayerCompatibilityMismatch)));
            Assert.That(result.Attempt.nextAction, Is.Not.Empty);
            Assert.That(result.Attempt.startup, Is.EqualTo(nameof(PlayerOverlayStartup.NotStarted)));
            StringAssert.Contains(PlayerId, result.Attempt.detail);
            StringAssert.Contains(OtherPlayerId, result.Attempt.detail);
            Assert.That(result.Process, Is.Null);
            Assert.That(_calls, Is.EqualTo(new[] { "Locate", "Compat" }),
                "保存の確認・保存・指紋の収集・base・install・上書き・起動のどれにも進まない");

            // identity が一致する正常の経路（install を含む）で、compat は 1 回だけ、保存の確認より前に読む。
            _calls.Clear();
            var launched = PlayerOverlayLaunch.Run(UnresolvedPorts(), PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(launched.Outcome, Is.EqualTo(PlayerOverlayOutcome.Launched), launched.Attempt.detail);
            Assert.That(_calls.Count(x => x == "Compat"), Is.EqualTo(1));
            Assert.That(_calls.IndexOf("Compat"), Is.LessThan(_calls.IndexOf("SaveScenes")));
        }

        // ─── base の install（AC3・AC4・AC10） ───

        [Test]
        public void UnresolvedBase_InstallsOnceAfterTheInputCheck_ThenResolvesAgainAndLaunches()
        {
            var result = PlayerOverlayLaunch.Run(UnresolvedPorts(), PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.Launched), result.Attempt.detail);
            Assert.That(_calls, Is.EqualTo(new[]
            {
                "Locate", "Compat", "SaveScenes", "Collect", "Base", "Install", "Base", "Prepare", "Plan", "Reuse", "Build", "WriteRecord:digest-1", "BeforeStart", "Start", "Observe",
            }));
            Assert.That(_written!.baseInstall, Is.EqualTo("Installed"));

            _calls.Clear();
            var reused = PlayerOverlayLaunch.Run(UnresolvedPorts(PlayerBaseInstallResult.Succeeded(Install(existing: true))), PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(reused.Outcome, Is.EqualTo(PlayerOverlayOutcome.Launched), reused.Attempt.detail);
            Assert.That(reused.Attempt.baseInstall, Is.EqualTo("AlreadyInstalled"));

            // 検証に落ちた base（未 install でない）も、Player 自身の transport から 1 回だけ install を試みる。
            _calls.Clear();
            var invalidFirst = Ports();
            var calls = 0;
            invalidFirst.ResolveBase = _ => { _calls.Add("Base"); return ++calls == 1 ? PlayerBaseResolution.Invalid("tampered") : PlayerBaseResolution.Resolved(Install()); };
            Assert.That(PlayerOverlayLaunch.Run(invalidFirst, PlayHostFixture.IsolatedPlayerNotice()).Outcome, Is.EqualTo(PlayerOverlayOutcome.Launched));
            Assert.That(_calls.Count(x => x == "Install"), Is.EqualTo(1));
        }

        [Test]
        public void ResolvedBase_DoesNotInstall()
        {
            var ports = Ports();
            ports.MainThreadInstallRunning = () => true; // install が要らなければ印は読まない（止めない）
            var result = PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.Launched), result.Attempt.detail);
            Assert.That(_calls, Does.Not.Contain("Install"));
            Assert.That(_calls.Count(x => x == "Base"), Is.EqualTo(1));
            Assert.That(result.Attempt.baseInstall, Is.Empty);
        }

        [Test]
        public void PlayerInputDiffers_StopsBeforeInstalling()
        {
            var ports = UnresolvedPorts();
            ports.CollectPlayerInputs = () => { _calls.Add("Collect"); return new[] { new PlayerInputFileEntry("ProjectSettings/TagManager.asset", "changed"), Inputs[1] }; };
            var result = PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.PlayerInputDiffers));
            Assert.That(result.Attempt.refusalCode, Is.EqualTo(nameof(PlayRefusalCode.PlayerInputDiffers)));
            Assert.That(result.Attempt.nextAction, Is.Not.Empty);
            Assert.That(_calls, Does.Not.Contain("Install").And.Not.Contain("Start"));
            Assert.That(result.Attempt.baseInstall, Is.Empty);
        }

        [Test]
        public void InstallFailureCancelOrMissingTransport_StopsWithoutAProcess()
        {
            var failed = PlayerOverlayLaunch.Run(UnresolvedPorts(PlayerBaseInstallResult.Failed("IntegrityMismatch: Transport manifest digest mismatch.")), PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(failed.Outcome, Is.EqualTo(PlayerOverlayOutcome.BaseInstallFailed));
            Assert.That(failed.Attempt.refusalCode, Is.EqualTo(nameof(PlayRefusalCode.BaseInstallFailed)));
            Assert.That(failed.Attempt.nextAction, Is.Not.Empty);
            StringAssert.Contains("IntegrityMismatch: Transport manifest digest mismatch.", failed.Attempt.detail);
            Assert.That(failed.Attempt.baseInstall, Is.Empty);

            var cancelled = PlayerOverlayLaunch.Run(UnresolvedPorts(PlayerBaseInstallResult.Cancelled(null)), PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(cancelled.Outcome, Is.EqualTo(PlayerOverlayOutcome.Cancelled));
            Assert.That(cancelled.Attempt.refusalCode, Is.EqualTo(nameof(PlayRefusalCode.Cancelled)));
            Assert.That(cancelled.Attempt.nextAction, Is.Not.Empty);
            Assert.That(cancelled.Attempt.baseInstall, Is.Empty);

            var missing = PlayerOverlayLaunch.Run(UnresolvedPorts(PlayerBaseInstallResult.TransportMissing(TransportPath)), PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(missing.Outcome, Is.EqualTo(PlayerOverlayOutcome.BaseNotInstalled));
            Assert.That(missing.Attempt.refusalCode, Is.EqualTo(nameof(PlayRefusalCode.BaseNotInstalled)));
            Assert.That(missing.Attempt.nextAction, Is.Not.Empty);
            StringAssert.Contains(TransportPath, missing.Attempt.detail);
            StringAssert.Contains("build the playable Player again", missing.Attempt.detail);
            Assert.That(missing.Attempt.detail, Does.Not.Contain("Delivery"), "手で install する案内を出さない");

            foreach (var result in new[] { failed, cancelled, missing })
            {
                Assert.That(result.Process, Is.Null);
                Assert.That(result.Attempt.startup, Is.EqualTo(nameof(PlayerOverlayStartup.NotStarted)));
            }
            Assert.That(_calls, Does.Not.Contain("Start").And.Not.Contain("Prepare"));
            Assert.That(_calls.Count(x => x == "Install"), Is.EqualTo(3));
        }

        [Test]
        public void StillUnresolvedAfterInstall_StopsAsBaseInvalid_WithoutASecondInstall()
        {
            var still = PlayerBaseResolution.NotInstalled("The installed revision " + PlayerId + " has a different manifest digest from the Player's transport. Install " +
                                                          TransportPath + " with the Content Delivery window.");
            var result = PlayerOverlayLaunch.Run(UnresolvedPorts(second: still), PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.BaseInvalid));
            Assert.That(result.Attempt.refusalCode, Is.EqualTo(nameof(PlayRefusalCode.BaseInvalid)));
            Assert.That(result.Attempt.nextAction, Is.Not.Empty);
            StringAssert.Contains("has a different manifest digest", result.Attempt.detail, "2 回目の解決の理由");
            Assert.That(result.Attempt.detail, Does.Not.Contain("Content Delivery window"));
            Assert.That(_calls.Count(x => x == "Install"), Is.EqualTo(1));
            Assert.That(_calls.Count(x => x == "Base"), Is.EqualTo(2));
            Assert.That(_calls, Does.Not.Contain("Start"));
            Assert.That(result.Process, Is.Null);
        }

        [Test]
        public void LaunchUsesTheSecondResolution_NotTheInstallResult()
        {
            var installResult = Install(root: @"D:\install-result\" + PlayerId, existing: false);
            var second = Install(root: @"D:\second-resolution\" + PlayerId);
            var result = PlayerOverlayLaunch.Run(UnresolvedPorts(PlayerBaseInstallResult.Succeeded(installResult), PlayerBaseResolution.Resolved(second)), PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.Launched), result.Attempt.detail);
            Assert.That(_launched!.Environment["SAMPLEGAME_CONTENT__INSTALLEDREVISIONPATH"], Is.EqualTo(second.RevisionRoot));
        }

        [Test]
        public void MainThreadInstallRunning_StopsBeforeInstalling()
        {
            var ports = UnresolvedPorts();
            ports.MainThreadInstallRunning = () => true;
            var result = PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.BaseInstallFailed));
            StringAssert.Contains("Content Delivery window or a Verify Play operation", result.Attempt.detail);
            Assert.That(result.Attempt.refusalCode, Is.EqualTo(nameof(PlayRefusalCode.BaseInstallBusy)));
            Assert.That(result.Attempt.nextAction, Is.Not.Empty);
            Assert.That(_calls, Does.Not.Contain("Install").And.Not.Contain("Start"));
            Assert.That(result.Process, Is.Null);
        }

        [Test]
        public void CancelAfterASuccessfulInstall_StopsAsCancelled_AndRecordsTheInstall()
        {
            var result = PlayerOverlayLaunch.Run(UnresolvedPorts(PlayerBaseInstallResult.Cancelled(Install(existing: false))), PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.Cancelled));
            Assert.That(result.Attempt.baseInstall, Is.EqualTo("Installed"));
            Assert.That(_calls.Count(x => x == "Base"), Is.EqualTo(1), "取消の後に解決し直して起動しない");
            Assert.That(_calls, Does.Not.Contain("Start"));
            Assert.That(result.Process, Is.Null);
        }

        [Test]
        public void TrackedUnfinishedInstall_StopsTheEntryBeforeInstalling()
        {
            // 製品の印の port（数え手を読む）を使う。数え手に終わっていない操作を渡している間は install しない。
            var gate = new TaskCompletionSource<bool>();
            var tracked = MainThreadInstallTracker.Track(() => gate.Task);
            try
            {
                var ports = UnresolvedPorts();
                ports.MainThreadInstallRunning = PlayerOverlayLaunch.ProductPorts().MainThreadInstallRunning;
                var result = PlayerOverlayLaunch.Run(ports, PlayHostFixture.IsolatedPlayerNotice());
                Assert.That(result.Outcome, Is.EqualTo(PlayerOverlayOutcome.BaseInstallFailed));
                Assert.That(_calls, Does.Not.Contain("Install").And.Not.Contain("Start"));
            }
            finally
            {
                gate.SetResult(true);
            }
            Assert.That(tracked.IsCompleted, Is.True);
        }

        [Test]
        public void NoUnsavedAssets_DoesNotAskForConfirmation()
        {
            PlayerOverlayLaunch.Run(Ports(), PlayHostFixture.IsolatedPlayerNotice());
            Assert.That(_calls, Does.Not.Contain("ConfirmAssets").And.Not.Contain("SaveAssets"));
        }

        [Test]
        public void BuildRecord_IsNullWhenMissingCorruptOrForAnotherIdentity()
        {
            var root = Path.Combine(Path.GetTempPath(), "osm-s42-rec-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            try
            {
                var path = PlayerOverlayRecords.BuildRecordPath(root, OverlayId);
                Assert.That(PlayerOverlayRecords.ReadBuildRecord(path, OverlayId), Is.Null);
                PlayerOverlayRecords.WriteBuildRecord(path, new PlayerOverlayBuildRecord { identity = OverlayId, contentPath = OverlayPath, digest = "d" });
                Assert.That(PlayerOverlayRecords.ReadBuildRecord(path, OverlayId)!.digest, Is.EqualTo("d"));
                Assert.That(PlayerOverlayRecords.ReadBuildRecord(path, "other"), Is.Null);
                File.WriteAllText(path, "{not json");
                Assert.That(PlayerOverlayRecords.ReadBuildRecord(path, OverlayId), Is.Null);
                Assert.Throws<ArgumentException>(() => PlayerOverlayRecords.BuildRecordPath(root, @"..\x"));

                var attemptPath = PlayerOverlayRecords.LastAttemptPath(root);
                PlayerOverlayRecords.WriteAttempt(attemptPath, new PlayerOverlayAttempt { outcome = "Launched", startup = "Pending" });
                PlayerOverlayRecords.WriteAttempt(attemptPath, new PlayerOverlayAttempt { outcome = "Cancelled" });
                Assert.That(PlayerOverlayRecords.ReadAttempt(attemptPath)!.outcome, Is.EqualTo("Cancelled"), "置き換えで書く");
                Assert.That(Directory.GetFiles(Path.GetDirectoryName(attemptPath)!, "*.tmp"), Is.Empty);
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}
