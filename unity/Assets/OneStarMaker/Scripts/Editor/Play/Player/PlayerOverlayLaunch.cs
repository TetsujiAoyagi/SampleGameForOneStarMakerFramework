#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using OneStarMaker.Editor.ContentOverlay;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace OneStarMaker.Editor.Play.Player
{
    /// <summary>子 process の起動の要求。<see cref="Environment"/> は子の環境の全体（継承した値を含み、登録の接頭辞の値は入口が置いた物だけ）。</summary>
    internal sealed class PlayerLaunchRequest
    {
        internal PlayerLaunchRequest(string executable, string arguments, IReadOnlyDictionary<string, string> environment)
        { Executable = executable; Arguments = arguments; Environment = environment; }
        internal string Executable { get; }
        internal string Arguments { get; }
        internal IReadOnlyDictionary<string, string> Environment { get; }
    }

    /// <summary>入口の port。実物は <see cref="PlayerOverlayLaunch.ProductPorts"/> が作り、test は差し替える（Player を起動しない）。</summary>
    internal sealed class PlayerOverlayLaunchPorts
    {
        internal Func<PlayablePlayerChoice> LocatePlayer { get; set; } = () => throw new InvalidOperationException("LocatePlayer is not set.");
        internal Func<PlayablePlayerChoice, PlayerBaseResolution> ResolveBase { get; set; } = _ => throw new InvalidOperationException("ResolveBase is not set.");
        /// <summary>
        /// Player 自身の base を Player の横の transport から install して終わりを待つ（<see cref="PlayerBaseInstall.Install"/>）。
        /// base が解決できない時に、入口の 1 回で最大 1 回だけ呼ぶ。
        /// </summary>
        internal Func<PlayablePlayerChoice, PlayerBaseInstallResult> InstallBase { get; set; } = _ => throw new InvalidOperationException("InstallBase is not set.");
        /// <summary>同じ Editor の中で main thread を要する install の操作が走っているか（製品は <see cref="MainThreadInstallTracker.IsBusy"/>）。</summary>
        internal Func<bool> MainThreadInstallRunning { get; set; } = MainThreadInstallTracker.IsBusy;
        /// <summary>未保存の Scene の確認と保存。Cancel なら偽。</summary>
        internal Func<bool> ConfirmSaveScenes { get; set; } = () => true;
        internal Func<IReadOnlyList<string>> EnumerateUnsavedAssets { get; set; } = () => Array.Empty<string>();
        /// <summary>未保存の asset の一覧を示して「Save and continue / Cancel」を問う。Cancel なら偽。0 件の時は呼ばない。</summary>
        internal Func<IReadOnlyList<string>, bool> ConfirmSaveAssets { get; set; } = _ => false;
        internal Action SaveAssets { get; set; } = () => { };
        /// <summary>Player の folder の <c>player-compat.json</c> を読む。読めなければ例外。</summary>
        internal Func<string, PlayerCompatibilityRecord> ReadPlayerCompatibility { get; set; } = _ => throw new InvalidOperationException("ReadPlayerCompatibility is not set.");
        /// <summary>保存の後の disk から、Player の入力の指紋の file を集める（<see cref="PlayerInputFiles.Collect(PlayEntryPlayerSettings)"/>）。</summary>
        internal Func<IReadOnlyList<PlayerInputFileEntry>> CollectPlayerInputs { get; set; } = () => throw new InvalidOperationException("CollectPlayerInputs is not set.");
        /// <summary>base の install から上書きの段の port を作る（<c>suppliedSceneKeys</c> は空、contentSet は Player の上書きの物）。</summary>
        internal Func<ContentInstallResult, PlayEntryOverlayPorts> OverlayPorts { get; set; } = _ => throw new InvalidOperationException("OverlayPorts is not set.");
        /// <summary>上書きの directory の digest（<see cref="ContentOverlayPlayConfig.ComputeOverlayDigest"/>）。</summary>
        internal Func<string, string> ComputeDigest { get; set; } = ContentOverlayPlayConfig.ComputeOverlayDigest;
        /// <summary>上書きの identity の <c>overlay-record.json</c>。無い・読めなければ null。</summary>
        internal Func<string, PlayerOverlayBuildRecord?> ReadBuildRecord { get; set; } = _ => null;
        internal Action<PlayerOverlayBuildRecord> WriteBuildRecord { get; set; } = _ => { };
        /// <summary>
        /// 起動の直前の digest の取り直しの後・process を作る前に 1 回呼ぶ。引数は上書きの directory（上書きが無ければ呼ばない）。
        /// 製品では何もしない。判定の test だけが、入口の照合を通った後の書き換えを Player が止めることを確かめるために使う。
        /// </summary>
        internal Action<string> BeforeProcessStart { get; set; } = _ => { };
        /// <summary>今の Editor の process の環境（子へ継承する元）。</summary>
        internal Func<IReadOnlyDictionary<string, string>> InheritedEnvironment { get; set; } = () => new Dictionary<string, string>();
        /// <summary>Player の log（<c>-logFile</c>）の path を 1 つ作る。</summary>
        internal Func<string> NewPlayerLogPath { get; set; } = () => throw new InvalidOperationException("NewPlayerLogPath is not set.");
        internal Func<PlayerLaunchRequest, Process> StartProcess { get; set; } = _ => throw new InvalidOperationException("StartProcess is not set.");
        internal Action<PlayerOverlayAttempt> WriteAttempt { get; set; } = _ => { };
        /// <summary>process を作った後の観測を始める（製品は <see cref="PlayerOverlayStartupObserver.Begin"/>）。</summary>
        internal Action BeginObserving { get; set; } = () => { };
        internal Action<string> Info { get; set; } = _ => { };
        /// <summary>Player の folder の実行 file の名前（製品は登録の Player の値）。</summary>
        internal Func<string> ExecutableName { get; set; } = () => PlayHostAccess.Default.Read().Require().Player.Executable;
        /// <summary>子の環境から消して置き直す環境変数の接頭辞（製品は登録の値）。</summary>
        internal Func<string> EnvironmentPrefix { get; set; } = () => PlayHostAccess.Default.Read().Require().EnvironmentPrefix;
        /// <summary>この起動の <c>last-attempt.json</c> の path（入口の先頭で 1 回だけ決める）。空なら観測先の照合をしない（観測先を持たない test）。</summary>
        internal Func<string> RecordPath { get; set; } = () => string.Empty;
        /// <summary>今観測している起動の記録先（無ければ null）と、観測先が読めない理由（読めれば空）。</summary>
        internal Func<(string? Path, string Problem)> ObservedLocation { get; set; } = () => (null, string.Empty);
        /// <summary>Pending を書けた後、観測を始める前に観測先（記録先・pid・起動の時刻）を保存する。</summary>
        internal Action<string, int, string> RecordPending { get; set; } = (_, _, _) => { };
        /// <summary>観測中の別の記録先に当たった時、観測を 1 回照合し直す（製品は <see cref="PlayerOverlayStartupObserver.Recheck"/>）。</summary>
        internal Action RecheckObserved { get; set; } = () => { };
        internal Func<string, PlayerOverlayAttemptRead> ReadObservedAttempt { get; set; } = PlayerOverlayRecords.ReadAttemptForObservation;
        internal Action<string> Warn { get; set; } = _ => { };
        /// <summary>止めた理由を Console と dialog に出す。</summary>
        internal Action<string> Stop { get; set; } = _ => { };
    }

    /// <summary>入口の 1 回の結果。<see cref="Process"/> は process を作った時だけ（判定の test が exit code を読み、閉じる要求を送る）。</summary>
    internal sealed class PlayerOverlayLaunchResult
    {
        internal PlayerOverlayLaunchResult(PlayerOverlayAttempt attempt, Process? process) { Attempt = attempt; Process = process; }
        internal PlayerOverlayAttempt Attempt { get; }
        internal Process? Process { get; }
        internal PlayerOverlayOutcome Outcome => Enum.TryParse<PlayerOverlayOutcome>(Attempt.outcome, out var value) ? value : PlayerOverlayOutcome.EntryFailed;
    }

    /// <summary>
    /// 遊べる Player に手元の編集の上書きを 1 つ重ねて起動する入口（menu 1 つ、D6）。Player の配置・宣言・実行 file・環境変数の接頭辞は
    /// 登録（<see cref="PlayHostAccess"/>）の Player の値で、menu は製品の port を作る前に登録を確かめる。順は、Player を決める → Player の compat を 1 回読み、
    /// その identity を Player の identity と比べる → 未保存の物を保存の確認に通す → 保存の後の disk で Player の入力の指紋を同じ compat と照合する
    /// → base を決める（解決できなければ Player の横の transport から install して、もう 1 回決める）→ 上書きの段（準備・計画・認め・再利用か build）
    /// → digest を取り直す → 環境を組み立てて Player を起動する → 観測を始める。
    /// <para>
    /// 止めるのは「入れた物が信用できない」時だけで、base だけの起動や別の revision へ縮退しない。content の編集が無い時だけ上書きの key なしで起動する
    /// （照合の失敗の縮退ではないことを Console と記録の <c>outcome</c> で分ける）。入口が書き換えるのは、Player 自身の revision の install
    /// （Framework の installer を通す。cache の他の revision への影響は installer の容量の確保だけ）と、新しい上書きの artifacts と
    /// 成果物の root の <c>overlays</c> の記録だけである。transport・Player の出力・source・既存の上書きの directory・Delivery の ledger・
    /// Editor の process の環境は書き換えず、Editor の Play の入口の状態（pin・選んだ base の記録）も読まない。
    /// </para>
    /// <para>規則は既存の port と <see cref="PlayablePlayerLocator"/>・<see cref="PlayerCompatibility"/> にあり、ここは順だけを持つ。</para>
    /// </summary>
    internal static class PlayerOverlayLaunch
    {
        internal const string MenuPath = "OneStarMaker/Content/Play Playable Player With Local Edits";
        internal const string NoOverlayNotice = "上書きなし（content の編集なし）";
        private const string LogPrefix = "[PlayerOverlay] ";
        private const string DialogTitle = "Play Playable Player With Local Edits";

        [MenuItem(MenuPath)]
        private static void Menu() => Launch(PlayHostAccess.Default, ProductPorts, PlayerLaunchRefusalNotice.Session, ShowStopDialog);

        [MenuItem(MenuPath, true)]
        private static bool ValidateMenu() => PlayHostAccess.Default.Read().Host?.Player != null;

        private static void ShowStopDialog(string message)
        {
            if (!Application.isBatchMode) EditorUtility.DisplayDialog(DialogTitle, message, "OK");
        }

        private static void ReportStop(string message, Action<string> showDialog)
        {
            Debug.LogError(message);
            showDialog(message);
        }

        internal static PlayerOverlayLaunchResult? Launch(PlayHostAccess access, Func<PlayEntryHost, PlayerOverlayLaunchPorts> ports,
            PlayerLaunchRefusalNotice notice, Action<string> showDialog)
        {
            PlayEntryHost? host;
            try { host = access.ForNewOperation(); }
            catch (InvalidOperationException ex)
            {
                var refusal = PlayRefusal.FromException(ex) ?? PlayRefusal.Create(PlayRefusalCode.Unexpected, ex.Message);
                notice.Save(refusal, null);
                ReportStop(LogPrefix + refusal.Code + ": " + refusal.ForDisplay(), showDialog);
                return null;
            }
            return host?.Player == null ? null : Run(ports(host), notice);
        }

        internal static PlayerOverlayLaunchResult Run(PlayerOverlayLaunchPorts ports, PlayerLaunchRefusalNotice notice)
        {
            if (ports == null) throw new ArgumentNullException(nameof(ports));
            var attempt = new PlayerOverlayAttempt();

            // (0) The observer owns reconciliation. A refusal never writes either attempt or the observation location.
            var recordPath = ports.RecordPath();
            var observed = ports.ObservedLocation();
            if (observed.Problem.Length == 0 && recordPath.Length != 0 && observed.Path != null && !PlayerObservationLocation.SamePath(observed.Path, recordPath))
            {
                ports.RecheckObserved();
                observed = ports.ObservedLocation();
            }
            if (observed.Problem.Length != 0)
                return Refused(ports, attempt, notice, recordPath, PlayRefusal.UnreadableObservation(observed.Problem));
            if (recordPath.Length != 0 && observed.Path != null && !PlayerObservationLocation.SamePath(observed.Path, recordPath))
            {
                var read = ports.ReadObservedAttempt(observed.Path);
                var refusal = read.Kind is PlayerOverlayAttemptReadKind.Corrupt or PlayerOverlayAttemptReadKind.Unreadable
                    ? PlayRefusal.Create(PlayRefusalCode.PlayerObservationRecordUnreadable, "The observed Player attempt at " + observed.Path + " cannot be read: " + read.Problem)
                    : PlayRefusal.Create(PlayRefusalCode.PlayerStillObserved, "The Player started with the records at " + observed.Path + " is still being observed. " +
                        "Launch again after its startup result is recorded (the records here would be " + recordPath + ").");
                return Refused(ports, attempt, notice, recordPath, refusal);
            }
            notice.Clear();

            // (1) Player。最新の 1 つだけを使い、古い Player へ戻らない。
            var player = ports.LocatePlayer();
            if (!player.IsFound) return Stopped(ports, attempt, PlayerOverlayOutcome.NoPlayablePlayer, PlayRefusal.Create(PlayRefusalCode.NoPlayablePlayer, player.Failure));
            attempt.playerIdentity = player.Identity;
            ports.Info(LogPrefix + "Player: " + player.Identity + " (" + player.Directory + ")");

            // (2) Player の compat。入口の 1 回で 1 回だけ読み、identity の照合と (4) の指紋の照合に同じ record を使う（保存の確認の間に
            //     file が差し替わっても、identity を見ていない record が指紋の照合に入らない）。自己照合（記録の digest と file の一覧）は
            //     別の Player の compat を写した folder でも通るので、identity を選んだ Player と比べる。保存に依らないので保存の確認より前に置き、
            //     別の Player の記録で保存の確認すら出さない。
            PlayerCompatibilityRecord compatibility;
            try { compatibility = ports.ReadPlayerCompatibility(player.Directory); }
            catch (Exception ex) when (ex is IOException or FormatException or ArgumentException or UnauthorizedAccessException)
            {
                return Stopped(ports, attempt, PlayerOverlayOutcome.NoPlayablePlayer,
                    PlayRefusal.Create(PlayRefusalCode.NoPlayablePlayer, "The Player's " + PlayerCompatibility.FileName + " cannot be read: " + ex.Message + ". " + PlayablePlayerLocator.BuildGuidance));
            }
            catch (Exception ex)
            {
                return Stopped(ports, attempt, PlayerOverlayOutcome.EntryFailed, PlayRefusal.Create(PlayRefusalCode.Unexpected, "Reading the Player's " + PlayerCompatibility.FileName + " failed: " + ex.Message));
            }
            if (!string.Equals(compatibility.identity, player.Identity, StringComparison.Ordinal))
                return Stopped(ports, attempt, PlayerOverlayOutcome.PlayerCompatibilityMismatch,
                    PlayRefusal.Create(PlayRefusalCode.PlayerCompatibilityMismatch, "The Player's " + PlayerCompatibility.FileName + " was recorded for the Player " + compatibility.identity + ", not for the selected Player " +
                    player.Identity + " (" + player.Directory + "). The Player folder holds another Player's record. " + PlayablePlayerLocator.BuildGuidance));

            // (3) 上書きは disk の file から作るので、未保存の物を先に確認に通す。0 件なら確認を呼ばない（batch の dialog は false を返す）。
            if (!ports.ConfirmSaveScenes()) return Stopped(ports, attempt, PlayerOverlayOutcome.Cancelled, PlayRefusal.Create(PlayRefusalCode.Cancelled, "Saving the modified scenes was cancelled."));
            var unsaved = ports.EnumerateUnsavedAssets();
            if (unsaved.Count != 0)
            {
                if (!ports.ConfirmSaveAssets(unsaved))
                    return Stopped(ports, attempt, PlayerOverlayOutcome.Cancelled, PlayRefusal.Create(PlayRefusalCode.Cancelled, "Saving the modified assets was cancelled: " + string.Join(", ", unsaved)));
                ports.SaveAssets();
            }

            // (4) 指紋は保存の後の disk で照合する（保存の前に照合すると、Inspector で変えた Player の入力が照合の後の保存ですり抜ける）。
            //     上書きの準備（Prepare）より前に置き、設定の違う exe に上書きを作らない。
            try
            {
                var differences = PlayerCompatibility.Compare(compatibility, ports.CollectPlayerInputs());
                if (differences.Count != 0)
                    return Stopped(ports, attempt, PlayerOverlayOutcome.PlayerInputDiffers,
                        PlayRefusal.Create(PlayRefusalCode.PlayerInputDiffers, "Player inputs other than content differ from the Player " + player.Identity + ": " + string.Join(", ", differences) +
                        ". Build the playable Player again. If Unity only rewrote a file (for example the URP global settings on the first open of a new checkout), restore it."));
            }
            catch (Exception ex)
            {
                return Stopped(ports, attempt, PlayerOverlayOutcome.EntryFailed, PlayRefusal.Create(PlayRefusalCode.Unexpected, "Collecting the Player inputs failed: " + ex.Message));
            }

            // (5) base。Player を受け入れると決めた後に置く（install は cache を書く高い段）。
            var install = ResolveOrInstallBase(ports, attempt, player, out var stopped);
            if (install == null) return stopped!;

            // (6) 上書きの段。再利用の照合が通っても、記録の digest と今の digest が違えば build し直させる（Run の後では build の段に戻れない）。
            PlayEntryOverlayResult overlay;
            try
            {
                var overlayPorts = ports.OverlayPorts(install);
                var reuse = overlayPorts.AcknowledgeAndReuse;
                overlayPorts.AcknowledgeAndReuse = () => VerifiedReuse(ports, reuse());
                overlay = PlayEntryOverlay.Run(overlayPorts);
            }
            catch (Exception ex)
            {
                return Stopped(ports, attempt, PlayerOverlayOutcome.EntryFailed, PlayRefusal.Create(PlayRefusalCode.Unexpected, "The overlay could not be planned or built: " + ex.Message));
            }
            attempt.overlayRoots = overlay.OverlayRootKeys.ToArray();
            foreach (var warning in PlayEntryOverlay.Warnings(overlay)) ports.Warn(LogPrefix + warning);

            var artifact = overlay.Artifact;
            if (artifact != null)
            {
                attempt.hasOverlay = true;
                attempt.overlayIdentity = artifact.Identity;
                attempt.overlayPath = artifact.ContentPath;
                attempt.reuse = overlay.State.ToString();
                string recorded;
                try
                {
                    if (overlay.State == PlayEntryOverlayState.Built)
                    {
                        // build の時の digest を残す（Editor の再起動をまたいで再利用の照合に使う）。記録は Run が Built を返した後に入口が書く。
                        recorded = ports.ComputeDigest(artifact.ContentPath);
                        ports.WriteBuildRecord(new PlayerOverlayBuildRecord { identity = artifact.Identity, contentPath = artifact.ContentPath, digest = recorded });
                    }
                    else
                    {
                        recorded = ports.ReadBuildRecord(artifact.Identity)?.digest
                                   ?? throw new InvalidOperationException("The reused overlay has no build record: " + artifact.Identity);
                    }
                    // (7) 起動の直前に取り直す。違えば process を作らない（Player に渡す digest は記録の値で、取り直した値ではない）。
                    var current = ports.ComputeDigest(artifact.ContentPath);
                    if (!string.Equals(current, recorded, StringComparison.Ordinal))
                        return Stopped(ports, attempt, PlayerOverlayOutcome.OverlayChangedAfterBuild,
                            PlayRefusal.Create(PlayRefusalCode.OverlayChangedAfterBuild, "The overlay directory changed after it was built: " + artifact.ContentPath + " (recorded " + recorded + ", now " + current + ")."));
                }
                catch (Exception ex)
                {
                    return Stopped(ports, attempt, PlayerOverlayOutcome.EntryFailed, PlayRefusal.Create(PlayRefusalCode.Unexpected, "The overlay digest could not be taken: " + ex.Message));
                }
                attempt.overlayDigest = recorded;
                ports.BeforeProcessStart(artifact.ContentPath);
            }
            else
            {
                ports.Info(LogPrefix + NoOverlayNotice + ": the Player starts on the installed base only (" + overlay.State + ").");
            }

            // (8) 子の環境。継承した登録の接頭辞の値を全て消し、installed の pair と（あれば）上書きの 3 key だけを置く。
            var prefix = ports.EnvironmentPrefix();
            var environment = BuildEnvironment(ports.InheritedEnvironment(), install.RevisionRoot, install.ManifestSha256,
                artifact == null ? null : (artifact.ContentPath, artifact.Identity, attempt.overlayDigest), prefix);
            attempt.environmentNames = environment.Keys.Where(x => LaunchKeys.IsPrefixed(prefix, x)).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            attempt.playerLogPath = ports.NewPlayerLogPath();
            Process process;
            try
            {
                process = ports.StartProcess(new PlayerLaunchRequest(Path.Combine(player.Directory, ports.ExecutableName()),
                    "-logFile \"" + attempt.playerLogPath + "\"", environment));
            }
            catch (Exception ex)
            {
                return Stopped(ports, attempt, PlayerOverlayOutcome.EntryFailed, PlayRefusal.Create(PlayRefusalCode.Unexpected, "The Player process could not be started: " + ex.Message));
            }

            attempt.outcome = (artifact == null ? PlayerOverlayOutcome.LaunchedWithoutOverlay : PlayerOverlayOutcome.Launched).ToString();
            attempt.startup = nameof(PlayerOverlayStartup.Pending);
            attempt.launchedUtcTicks = DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture);
            attempt.pid = process.Id;
            try { attempt.processStartUtcTicks = process.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture); }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { attempt.processStartUtcTicks = string.Empty; }
            ports.WriteAttempt(attempt);
            // Pending を書けた記録先を観測先として保存してから観測を始める（reload の後も登録の値に依らずこの記録を観測する）。
            if (recordPath.Length != 0) ports.RecordPending(recordPath, attempt.pid, attempt.launchedUtcTicks);
            ports.BeginObserving();
            ports.Info(LogPrefix + attempt.outcome + ": Player " + player.Identity +
                       (artifact == null ? string.Empty : " with overlay " + artifact.Identity + " (" + attempt.reuse + ")") +
                       ". Player log: " + attempt.playerLogPath);
            return new PlayerOverlayLaunchResult(attempt, process);
        }

        /// <summary>
        /// 既存の再利用の照合が返した上書きを、入口の記録の digest と今の digest で確かめる。記録が無い・読めない・digest が違えば null
        /// （既存の build の段へ進ませる）。
        /// </summary>
        internal static PlayEntryOverlayArtifact? VerifiedReuse(PlayerOverlayLaunchPorts ports, PlayEntryOverlayArtifact? reused)
        {
            if (reused == null || !reused.IsSuccess) return reused;
            var record = ports.ReadBuildRecord(reused.Identity);
            if (record == null) return null;
            return string.Equals(ports.ComputeDigest(reused.ContentPath), record.digest, StringComparison.Ordinal) ? reused : null;
        }

        /// <summary>
        /// base の段。Player の identity と receipt の digest に合う install を決め（<see cref="PlayerOverlayLaunchPorts.ResolveBase"/>）、
        /// 決まらなければ（未 install も検証の失敗も）Player の横の transport から 1 回だけ install して、もう 1 回決める。起動に使うのは
        /// 2 回目の解決の結果だけで、install の結果（<c>RevisionRoot</c>）をそのまま使わない（検証を通った install だけを Player に渡す）。
        /// 再利用・修理・食い違いの判断は installer に任せる。止める時は null を返し、<paramref name="stopped"/> に止めた結果を置く。
        /// </summary>
        private static ContentInstallResult? ResolveOrInstallBase(PlayerOverlayLaunchPorts ports, PlayerOverlayAttempt attempt, PlayablePlayerChoice player,
            out PlayerOverlayLaunchResult? stopped)
        {
            stopped = null;
            var first = ports.ResolveBase(player);
            if (first.Install != null) return first.Install;
            ports.Info(LogPrefix + "The Player's base is not ready (" + WithoutDeliveryGuidance(first.Failure) + "). Installing it from the Player's transport.");

            // 同じ Editor の中で main thread を要する install が走っていると、その予約に installer が合流し、main thread を塞ぐ待ちと互いに待つ。
            if (ports.MainThreadInstallRunning())
            {
                stopped = Stopped(ports, attempt, PlayerOverlayOutcome.BaseInstallFailed,
                    PlayRefusal.Create(PlayRefusalCode.BaseInstallBusy, "Another content install is running in this Editor (the Content Delivery window or a Verify Play operation). " +
                    "Choose " + MenuPath + " again after it finishes."));
                return null;
            }

            PlayerBaseInstallResult installed;
            try { installed = ports.InstallBase(player); }
            catch (Exception ex)
            {
                stopped = Stopped(ports, attempt, PlayerOverlayOutcome.BaseInstallFailed, PlayRefusal.Create(PlayRefusalCode.BaseInstallFailed, "Installing the Player's base failed: " + ex.GetType().Name + ": " + ex.Message));
                return null;
            }
            attempt.baseInstall = installed.InstalledKind;
            switch (installed.Outcome)
            {
                case PlayerBaseInstallOutcome.TransportMissing:
                    stopped = Stopped(ports, attempt, PlayerOverlayOutcome.BaseNotInstalled,
                        PlayRefusal.Create(PlayRefusalCode.BaseNotInstalled, "The Player's content transport is missing: " + installed.Reason + ". Copy the transport/" + player.Identity +
                        "/ folder of the playable artifacts together with the Player folder, or build the playable Player again. " + PlayablePlayerLocator.BuildGuidance));
                    return null;
                case PlayerBaseInstallOutcome.Failed:
                    stopped = Stopped(ports, attempt, PlayerOverlayOutcome.BaseInstallFailed, PlayRefusal.Create(PlayRefusalCode.BaseInstallFailed, "Installing the Player's base failed: " + installed.Reason));
                    return null;
                case PlayerBaseInstallOutcome.Cancelled:
                    stopped = Stopped(ports, attempt, PlayerOverlayOutcome.Cancelled,
                        PlayRefusal.Create(PlayRefusalCode.Cancelled, installed.InstalledKind.Length == 0
                            ? "Installing the Player's base was cancelled."
                            : "Installing the Player's base was cancelled after the install finished (" + installed.InstalledKind + "). The Player was not started."));
                    return null;
            }

            ports.Info(LogPrefix + "The Player's base install: " + installed.InstalledKind + ".");
            var second = ports.ResolveBase(player);
            if (second.Install != null) return second.Install;
            stopped = Stopped(ports, attempt, PlayerOverlayOutcome.BaseInvalid,
                PlayRefusal.Create(PlayRefusalCode.BaseInvalid, "The Player's base was installed (" + installed.InstalledKind + ") but it still cannot be used: " + WithoutDeliveryGuidance(second.Failure)));
            return null;
        }

        /// <summary>
        /// <see cref="PlayEntryCandidates.ResolvePlayerBase"/> の理由から「Content Delivery の窓で install せよ」の文を除く（入口が install した後に、
        /// 手で install する案内を出さない）。文の形は <c>ResolvePlayerBase</c> の <c>installGuidance</c> と同じ。
        /// </summary>
        private static string WithoutDeliveryGuidance(string failure)
        {
            const string suffix = " with the Content Delivery window.";
            var end = failure.LastIndexOf(suffix, StringComparison.Ordinal);
            if (end < 0 || end + suffix.Length != failure.Length) return failure;
            var start = failure.LastIndexOf("Install ", end, StringComparison.Ordinal);
            return start < 0 ? failure : failure.Substring(0, start).TrimEnd();
        }

        /// <summary>製品の登録の接頭辞で <see cref="BuildEnvironment(IReadOnlyDictionary{string, string}, string, string, ValueTuple{string, string, string}?, string)"/>。</summary>
        internal static Dictionary<string, string> BuildEnvironment(IReadOnlyDictionary<string, string> inherited, string revisionRoot, string manifestSha256,
            (string Path, string Identity, string Digest)? overlay) =>
            BuildEnvironment(inherited, revisionRoot, manifestSha256, overlay, PlayHostAccess.Default.Read().Require().EnvironmentPrefix);

        /// <summary>
        /// 子 process の環境。継承した値から登録の接頭辞（<paramref name="prefix"/>）で始まる物を全て消し（Editor の Play が残しうる runtimeMode・
        /// firstScene・playerKind や古い上書きの key を Player へ渡さない）、installed の pair と、上書きがあれば path・identity・digest を置く。
        /// protected の値、初回 Scene、runtime の既定値、Editor の snapshot の印は置かない。
        /// </summary>
        internal static Dictionary<string, string> BuildEnvironment(IReadOnlyDictionary<string, string> inherited, string revisionRoot, string manifestSha256,
            (string Path, string Identity, string Digest)? overlay, string prefix)
        {
            var environment = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in inherited)
                if (!LaunchKeys.IsPrefixed(prefix, pair.Key)) environment[pair.Key] = pair.Value;
            environment[LaunchKeys.EnvironmentName(prefix, LaunchKeys.InstalledRevisionPath)] = revisionRoot;
            environment[LaunchKeys.EnvironmentName(prefix, LaunchKeys.ManifestSha256)] = manifestSha256;
            if (overlay != null)
            {
                environment[LaunchKeys.EnvironmentName(prefix, LaunchKeys.OverlayPath)] = overlay.Value.Path;
                environment[LaunchKeys.EnvironmentName(prefix, LaunchKeys.OverlayIdentity)] = overlay.Value.Identity;
                environment[LaunchKeys.EnvironmentName(prefix, LaunchKeys.OverlayDigest)] = overlay.Value.Digest;
            }
            return environment;
        }

        /// <summary>記録を書かずに止める（観測中の起動の記録を置き換えない拒否）。</summary>
        private static PlayerOverlayLaunchResult Refused(PlayerOverlayLaunchPorts ports, PlayerOverlayAttempt attempt,
            PlayerLaunchRefusalNotice notice, string recordPath, PlayRefusal refusal)
        {
            notice.Save(refusal, recordPath);
            attempt.outcome = PlayerOverlayOutcome.EntryFailed.ToString();
            attempt.detail = refusal.Reason;
            attempt.SetRefusal(refusal);
            attempt.startup = nameof(PlayerOverlayStartup.NotStarted);
            ports.Stop(LogPrefix + PlayerOverlayOutcome.EntryFailed + ": " + refusal.Code + ": " + refusal.ForDisplay());
            return new PlayerOverlayLaunchResult(attempt, null);
        }

        private static PlayerOverlayLaunchResult Stopped(PlayerOverlayLaunchPorts ports, PlayerOverlayAttempt attempt, PlayerOverlayOutcome outcome, PlayRefusal refusal)
        {
            attempt.outcome = outcome.ToString();
            attempt.detail = refusal.Reason;
            attempt.SetRefusal(refusal);
            attempt.startup = nameof(PlayerOverlayStartup.NotStarted);
            ports.WriteAttempt(attempt);
            ports.Stop(LogPrefix + outcome + ": " + refusal.ForDisplay());
            return new PlayerOverlayLaunchResult(attempt, null);
        }

        /// <summary>
        /// 製品の port。判定の test は必要な port だけを差し替えて使う（<see cref="PlayerOverlayLaunchPorts.BeforeProcessStart"/> 等）。
        /// 入口の 1 回ごとに作る（menu も判定の test も <see cref="Run"/> の前に作り直す）。Delivery の窓の設定（cache root と予算）はこの port の組で
        /// 1 回だけ読み、1 回目と 2 回目の base の解決と install に同じ値を渡す。
        /// </summary>
        internal static PlayerOverlayLaunchPorts ProductPorts() => ProductPorts(PlayHostAccess.Default.Read().Require());

        /// <summary>登録 <paramref name="host"/> の Player の配置・宣言・実行 file・接頭辞の port。</summary>
        internal static PlayerOverlayLaunchPorts ProductPorts(PlayEntryHost host) => ProductPorts(host, ShowStopDialog);

        internal static PlayerOverlayLaunchPorts ProductPorts(PlayEntryHost host, Action<string> showDialog)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            var playerSettings = host.Player ?? throw new InvalidOperationException("This Play host does not provide Player settings.");
            var playableRoot = playerSettings.ArtifactsRoot;
            var declaration = playerSettings.Declaration;
            ContentDeliveryWindow.Settings? settings = null;
            ContentDeliveryWindow.Settings LoadedSettings() => settings ??= ContentDeliverySettings.Read(ContentDeliverySettings.SettingsPath, host);
            string CacheRoot() => VerifyPlayLauncher.ResolveCacheRoot(LoadedSettings().cacheRoot);
            return new PlayerOverlayLaunchPorts
            {
                LocatePlayer = () => PlayablePlayerLocator.Locate(Path.Combine(playableRoot, "players")),
                ResolveBase = player => PlayEntryCandidates.ResolvePlayerBase(CacheRoot(), declaration, VerifyPlayLauncher.Target,
                    player.Identity, player.TransportManifestSha256, PlayerBaseInstall.TransportDirectoryOf(playableRoot, player.Identity)),
                InstallBase = player => PlayerBaseInstall.Install(CacheRoot(),
                    PlayerBaseInstall.Request(player, declaration, LoadedSettings().budget),
                    PlayerBaseInstall.TransportDirectoryOf(playableRoot, player.Identity),
                    directory => new LocalContentArtifactSource(directory), PlayerBaseInstall.EditorWaitPorts(player.Identity)),
                MainThreadInstallRunning = MainThreadInstallTracker.IsBusy,
                ConfirmSaveScenes = EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo,
                // 検出は Editor の Play の入口と共有し、確認の dialog と応答はこの入口の物にする（先置きの応答の key を取り合わない）。
                EnumerateUnsavedAssets = PlayEntryInterceptor.EnumerateUnsavedAssets,
                ConfirmSaveAssets = unsaved => EditorUtility.DisplayDialog(DialogTitle,
                    "These assets have unsaved changes. The overlay is built from the files on disk:\n" + string.Join("\n", unsaved),
                    "Save and continue", "Cancel"),
                SaveAssets = () => { AssetDatabase.SaveAssets(); AssetDatabase.Refresh(); },
                ReadPlayerCompatibility = directory => PlayerCompatibility.FromJson(File.ReadAllText(Path.Combine(directory, PlayerCompatibility.FileName))),
                CollectPlayerInputs = () => PlayerInputFiles.Collect(playerSettings),
                // Player には snapshot の供給元が無いので、開いている Scene の編集も上書きに入れる（suppliedSceneKeys は空）。
                OverlayPorts = install => host.OverlayPorts(declaration, install, Array.Empty<string>(),
                    host.PlayerOverlayContentSetOf(declaration), () => EditorApplication.timeSinceStartup),
                ReadBuildRecord = identity => PlayerOverlayRecords.ReadBuildRecord(PlayerOverlayRecords.BuildRecordPath(playableRoot, identity), identity),
                WriteBuildRecord = record => PlayerOverlayRecords.WriteBuildRecord(PlayerOverlayRecords.BuildRecordPath(playableRoot, record.identity), record),
                InheritedEnvironment = CurrentEnvironment,
                NewPlayerLogPath = () =>
                {
                    var logs = Path.Combine(PlayerOverlayRecords.OverlaysRoot(playableRoot), "logs");
                    Directory.CreateDirectory(logs);
                    return Path.Combine(logs, DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ", CultureInfo.InvariantCulture) + "-" +
                                              Guid.NewGuid().ToString("N").Substring(0, 8) + ".log");
                },
                StartProcess = StartPlayer,
                WriteAttempt = attempt => PlayerOverlayRecords.WriteAttempt(PlayerOverlayRecords.LastAttemptPath(playableRoot), attempt),
                BeginObserving = PlayerOverlayStartupObserver.Begin,
                Info = Debug.Log,
                Warn = Debug.LogWarning,
                ExecutableName = () => playerSettings.Executable,
                EnvironmentPrefix = () => host.EnvironmentPrefix,
                RecordPath = () => PlayerObservationLocation.Normalize(PlayerOverlayRecords.LastAttemptPath(playableRoot)),
                ObservedLocation = () =>
                {
                    var entry = PlayerObservationLocation.Session.Read(out var problem);
                    return (entry?.path, problem);
                },
                RecordPending = PlayerObservationLocation.Session.Write,
                RecheckObserved = PlayerOverlayStartupObserver.Recheck,
                Stop = message => ReportStop(message, showDialog),
            };
        }

        private static IReadOnlyDictionary<string, string> CurrentEnvironment()
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
                values[(string)entry.Key] = (string?)entry.Value ?? string.Empty;
            return values;
        }

        /// <summary>窓つきで起動する（-batchmode なし）。環境は要求の値で置き換える（Editor の環境を足し合わせない）。</summary>
        private static Process StartPlayer(PlayerLaunchRequest request)
        {
            var info = new ProcessStartInfo(request.Executable, request.Arguments)
            {
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(request.Executable)!,
            };
            info.Environment.Clear();
            foreach (var pair in request.Environment) info.Environment[pair.Key] = pair.Value;
            return Process.Start(info) ?? throw new InvalidOperationException("Process.Start returned no process: " + request.Executable);
        }
    }
}
