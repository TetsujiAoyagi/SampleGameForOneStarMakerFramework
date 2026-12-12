#nullable enable

using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using OneStarMaker.Editor.ContentOverlay;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>観測の 1 回分の結果。<see cref="Changed"/> が偽なら記録を書き換えない。</summary>
    internal readonly struct PlayerOverlayStartupStep
    {
        internal PlayerOverlayStartupStep(PlayerOverlayStartup startup, string reason, bool changed)
        { Startup = startup; Reason = reason; Changed = changed; }
        internal PlayerOverlayStartup Startup { get; }
        internal string Reason { get; }
        internal bool Changed { get; }
    }

    /// <summary>
    /// 記録の pid と開始時刻の process の生存。<see cref="Exited"/> は終わったことを確かめた時だけで、確かめられない時は <see cref="Unknown"/>
    /// （確かめていない終了を根拠に <c>Failed</c> を決めない）。
    /// </summary>
    internal enum PlayerProcessLiveness { Alive, Exited, Unknown }

    /// <summary>process の照会の 1 回分（<see cref="PlayerOverlayStartupObserver.Liveness"/> の口が返す）。</summary>
    internal readonly struct PlayerProcessSnapshot
    {
        internal PlayerProcessSnapshot(bool hasExited, long startUtcTicks) { HasExited = hasExited; StartUtcTicks = startUtcTicks; }
        internal bool HasExited { get; }
        /// <summary>process の開始時刻（UTC の ticks）。<see cref="HasExited"/> が真なら読まない。</summary>
        internal long StartUtcTicks { get; }
    }

    /// <summary>
    /// 入口が作った Player の起動の後の観測（D10）。<c>last-attempt.json</c> の <c>startup</c> を <c>Pending</c> から 1 回だけ
    /// <c>Observed</c>・<c>Failed</c>・<c>TimedOut</c> に書き換える。
    /// <para>
    /// 規則は Unity を呼ばない関数 <see cref="Step"/> にあり、製品の pump（<c>EditorApplication.update</c> と Editor の起動・domain reload
    /// の後の読み直し）と判定の test の待ちの loop が同じ口を呼ぶ（同期の test の間は update が回らないため）。
    /// 状態は記録の file だけに持つ（domain reload で handle と static を失っても、pid と開始時刻と Player の log の path から続けられる）。
    /// </para>
    /// </summary>
    [InitializeOnLoad]
    internal static class PlayerOverlayStartupObserver
    {
        /// <summary>起動から初回 Scene の行か process の終了までの制限（受け入れ条件の 120 秒と同じ値）。</summary>
        internal const double TimeoutSeconds = 120;
        private const double PumpIntervalSeconds = 1;
        private static double _nextPumpAt;
        private static bool _pumping;

        static PlayerOverlayStartupObserver()
        {
            // Editor の起動と domain reload の後に、観測の途中の記録があれば続ける。
            if (ReadCurrent()?.Startup == PlayerOverlayStartup.Pending) Begin();
        }

        /// <summary>
        /// 1 回分の規則。<paramref name="attempt"/> が <c>Pending</c> でなければ何もしない。
        /// log が読めなければ（null）何も決めず、制限を超えた時だけ <c>TimedOut</c>（読めない log を「初回 Scene の行が無い log」として扱わない）。
        /// 初回 Scene の行があれば <c>Observed</c>（上書きつきの起動で、その前にこの上書きの登録の行が無ければ <c>Failed</c>。終了と無関係な明示の失敗の
        /// 証拠なので、生存の値に依らない）、無いまま process が終わったと確かめていれば <c>Failed</c>（理由は Player の log の <c>Exception</c> を含む
        /// 最初の行）、無いまま制限を超えれば <c>TimedOut</c>。生存が <see cref="PlayerProcessLiveness.Unknown"/> の間は、終了を根拠にした <c>Failed</c> を決めない。
        /// </summary>
        /// <param name="playerLog">Player の log の今の中身。読めなければ null。</param>
        /// <param name="liveness">log を読む前に確かめた process の生存。</param>
        /// <param name="elapsedSeconds">起動からの経過。</param>
        internal static PlayerOverlayStartupStep Step(PlayerOverlayAttempt attempt, string? playerLog, PlayerProcessLiveness liveness, double elapsedSeconds)
        {
            if (attempt == null) throw new ArgumentNullException(nameof(attempt));
            var current = attempt.Startup;
            if (current != PlayerOverlayStartup.Pending) return new PlayerOverlayStartupStep(current, attempt.startupReason, false);

            if (playerLog == null)
                return elapsedSeconds > TimeoutSeconds
                    ? new PlayerOverlayStartupStep(PlayerOverlayStartup.TimedOut,
                        "The Player log could not be read within " + TimeoutSeconds.ToString(CultureInfo.InvariantCulture) + " seconds.", true)
                    : new PlayerOverlayStartupStep(PlayerOverlayStartup.Pending, string.Empty, false);

            var lines = playerLog.Split('\n').Select(x => x.TrimEnd('\r')).ToArray();
            var firstScene = Array.FindIndex(lines, x => x.Contains(ContentOverlayPlayConfig.PlayerFirstSceneLogMarker));
            if (firstScene >= 0)
            {
                if (!attempt.hasOverlay) return new PlayerOverlayStartupStep(PlayerOverlayStartup.Observed, string.Empty, true);
                var registered = ContentOverlayPlayConfig.RegisteredLogMarker + "identity=" + attempt.overlayIdentity + " ";
                return lines.Take(firstScene).Any(x => x.Contains(registered))
                    ? new PlayerOverlayStartupStep(PlayerOverlayStartup.Observed, string.Empty, true)
                    : new PlayerOverlayStartupStep(PlayerOverlayStartup.Failed,
                        "The Player reached its first scene without registering the overlay " + attempt.overlayIdentity + ".", true);
            }
            if (liveness == PlayerProcessLiveness.Exited)
            {
                var exception = lines.FirstOrDefault(x => x.Contains("Exception"));
                return new PlayerOverlayStartupStep(PlayerOverlayStartup.Failed,
                    exception ?? "The Player exited before its first scene (no exception line in the Player log).", true);
            }
            if (elapsedSeconds > TimeoutSeconds)
                return new PlayerOverlayStartupStep(PlayerOverlayStartup.TimedOut,
                    "The Player did not reach its first scene within " + TimeoutSeconds.ToString(CultureInfo.InvariantCulture) + " seconds.", true);
            return new PlayerOverlayStartupStep(PlayerOverlayStartup.Pending, string.Empty, false);
        }

        /// <summary>製品の pump を始める（入口が process を作った後と、読み直しで <c>Pending</c> を見つけた時）。何度呼んでも 1 つ。</summary>
        internal static void Begin()
        {
            if (_pumping) return;
            _pumping = true;
            _nextPumpAt = 0;
            EditorApplication.update += Pump;
        }

        private static void Pump()
        {
            if (EditorApplication.timeSinceStartup < _nextPumpAt) return;
            _nextPumpAt = EditorApplication.timeSinceStartup + PumpIntervalSeconds;
            PlayerOverlayAttempt? attempt;
            try { attempt = ObserveOnce(); }
            catch (Exception ex)
            {
                // 観測の失敗で update を毎 frame 落とさない。記録は Pending のまま残り、次の reload か入口の実行で読み直す。
                Debug.LogException(ex);
                attempt = null;
            }
            if (attempt?.Startup == PlayerOverlayStartup.Pending) return;
            EditorApplication.update -= Pump;
            _pumping = false;
        }

        /// <summary>
        /// 今の記録を 1 回観測し、変われば記録を書き換えて Console（と、batch でなければ dialog）に出す。返り値は観測の後の記録
        /// （記録が無ければ null）。製品の pump と判定の test の待ちの loop が呼ぶ。
        /// </summary>
        internal static PlayerOverlayAttempt? ObserveOnce() => ObserveOnce(CurrentPath(), ProductLiveness, ReadLog, Elapsed, Report);

        /// <summary>
        /// 観測の 1 回の順。製品の <see cref="ObserveOnce()"/> はこの overload に製品の口を渡すだけで、test は同じ overload を一時 file の記録と
        /// fake で呼ぶ（順を製品と test で 1 か所にする。分けた関数だけを test すると、製品の順が古いままでも緑になる）。
        /// <para>
        /// process の生存を先に確かめ、その後に log を読む。逆の順では、読んだ後・確かめる前に Player が初回 Scene の行を書いて終わると、
        /// 古い写し（行が無い）と「終わった」の組で <c>Failed</c> に決まる。終わったと確かめた後に読んだ log には、終わる前に書いた行が全てある。
        /// </para>
        /// </summary>
        /// <param name="recordPath"><c>last-attempt.json</c> の path。</param>
        /// <param name="liveness">記録の pid と開始時刻の process の生存（<see cref="Liveness"/>）。</param>
        /// <param name="readLog">Player の log を読む（<see cref="ReadLog(string)"/>）。読めなければ null。</param>
        /// <param name="elapsed">起動からの経過の秒。</param>
        /// <param name="report">記録を書き換えた後に結果を知らせる（製品は Console と、batch でなければ dialog）。</param>
        internal static PlayerOverlayAttempt? ObserveOnce(string recordPath, Func<PlayerOverlayAttempt, PlayerProcessLiveness> liveness,
            Func<string, string?> readLog, Func<PlayerOverlayAttempt, double> elapsed, Action<PlayerOverlayAttempt> report)
        {
            var path = recordPath ?? throw new ArgumentNullException(nameof(recordPath));
            var attempt = PlayerOverlayRecords.ReadAttempt(path);
            if (attempt == null || attempt.Startup != PlayerOverlayStartup.Pending) return attempt;

            var alive = liveness(attempt);
            var log = readLog(attempt.playerLogPath);
            var step = Step(attempt, log, alive, elapsed(attempt));
            if (!step.Changed) return attempt;
            // 入口がもう一度実行されて記録が置き換わっていたら、前の Player の観測の結果で上書きしない。
            var latest = PlayerOverlayRecords.ReadAttempt(path);
            if (latest == null || latest.pid != attempt.pid || latest.launchedUtcTicks != attempt.launchedUtcTicks) return latest;
            attempt.startup = step.Startup.ToString();
            attempt.startupReason = step.Reason;
            PlayerOverlayRecords.WriteAttempt(path, attempt);
            report(attempt);
            return attempt;
        }

        private static void Report(PlayerOverlayAttempt attempt)
        {
            switch (attempt.Startup)
            {
                case PlayerOverlayStartup.Observed:
                    Debug.Log("[PlayerOverlay] The Player " + attempt.playerIdentity + " reached its first scene" +
                              (attempt.hasOverlay ? " with the overlay " + attempt.overlayIdentity + "." : " without an overlay."));
                    break;
                case PlayerOverlayStartup.Failed:
                case PlayerOverlayStartup.TimedOut:
                    var message = "[PlayerOverlay] The Player " + attempt.playerIdentity + " startup " + attempt.startup + ": " + attempt.startupReason +
                                  " (Player log: " + attempt.playerLogPath + ")";
                    Debug.LogError(message);
                    if (!Application.isBatchMode) EditorUtility.DisplayDialog("Play Playable Player With Local Edits", message, "OK");
                    break;
            }
        }

        private static string CurrentPath() =>
            PlayerOverlayRecords.LastAttemptPath(SampleGamePlayerBuildCoordinator.ArtifactsRootOf(
                Path.GetFullPath(Path.Combine(Application.dataPath, "..")), PlayerBuildKind.Playable));

        private static PlayerOverlayAttempt? ReadCurrent()
        {
            try { return PlayerOverlayRecords.ReadAttempt(CurrentPath()); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
        }

        /// <summary>
        /// 起動中の Player が書いている <c>-logFile</c> を読む。Player が書き込みのために開いたままなので、書き込みと削除を共有する指定で開く
        /// （共有の指定が足りないと sharing violation で読めず、観測が進まない）。読めなければ null。
        /// </summary>
        internal static string? ReadLog(string path) =>
            ReadLog(path, p => new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));

        /// <summary>
        /// <paramref name="open"/> で開いて読む。不在（<see cref="FileNotFoundException"/>・<see cref="DirectoryNotFoundException"/>）・
        /// <see cref="IOException"/>・<see cref="UnauthorizedAccessException"/> は null（読めない）。事前の <c>File.Exists</c> で決めないのは、
        /// <c>File.Exists</c> が権限の不足でも偽を返し、読めない log を「空の log」に変えてしまうから。不在も読めないとして扱う
        /// （Player が <c>-logFile</c> を作る前の観測で、空の log と終了の組から <c>Failed</c> を決めない）。
        /// </summary>
        internal static string? ReadLog(string path, Func<string, Stream> open)
        {
            if (string.IsNullOrEmpty(path)) return null;
            try
            {
                using var stream = open(path);
                using var reader = new StreamReader(stream);
                return reader.ReadToEnd();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
        }

        private static PlayerProcessLiveness ProductLiveness(PlayerOverlayAttempt attempt) => Liveness(attempt, QueryProcess);

        /// <summary>
        /// pid と開始時刻が記録と同じ process の生存（pid は再利用されるので開始時刻も見る）。<see cref="PlayerProcessLiveness.Exited"/> は、
        /// process が終わっている、pid の process が無い（<paramref name="query"/> が null）、pid の process の開始時刻が記録と違う、のどれかを
        /// 確かめた時だけ。記録に pid か開始時刻が無い時（入口が <c>StartTime</c> を読めずに空を書いた時）と、照会が例外を投げた時は
        /// <see cref="PlayerProcessLiveness.Unknown"/>。
        /// </summary>
        internal static PlayerProcessLiveness Liveness(PlayerOverlayAttempt attempt, Func<int, PlayerProcessSnapshot?> query)
        {
            if (attempt == null) throw new ArgumentNullException(nameof(attempt));
            if (attempt.pid <= 0 || !long.TryParse(attempt.processStartUtcTicks, NumberStyles.None, CultureInfo.InvariantCulture, out var ticks))
                return PlayerProcessLiveness.Unknown;
            PlayerProcessSnapshot? snapshot;
            try { snapshot = query(attempt.pid); }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
            {
                return PlayerProcessLiveness.Unknown;
            }
            if (snapshot == null || snapshot.Value.HasExited) return PlayerProcessLiveness.Exited;
            return Math.Abs(snapshot.Value.StartUtcTicks - ticks) < TimeSpan.TicksPerSecond ? PlayerProcessLiveness.Alive : PlayerProcessLiveness.Exited;
        }

        /// <summary>pid の process の照会。pid の process が無ければ null。終わったかと開始時刻を読めなければ例外（呼び手は「不明」にする）。</summary>
        private static PlayerProcessSnapshot? QueryProcess(int pid)
        {
            Process process;
            // GetProcessById は pid の process が無い時だけ ArgumentException を投げる。
            try { process = Process.GetProcessById(pid); }
            catch (ArgumentException) { return null; }
            using (process)
            {
                if (process.HasExited) return new PlayerProcessSnapshot(true, 0);
                return new PlayerProcessSnapshot(false, process.StartTime.ToUniversalTime().Ticks);
            }
        }

        private static double Elapsed(PlayerOverlayAttempt attempt) =>
            long.TryParse(attempt.launchedUtcTicks, NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
                ? (DateTime.UtcNow.Ticks - ticks) / (double)TimeSpan.TicksPerSecond
                : double.MaxValue;
    }
}
