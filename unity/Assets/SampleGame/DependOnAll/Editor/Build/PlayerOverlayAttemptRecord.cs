#nullable enable

using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// 入口が Player の process を作るか止めるかを決めた時点の結果（<c>last-attempt.json</c> の <c>outcome</c>。名前で書く）。
    /// 判定はこの値で合否を読むので、名前を変えない。
    /// </summary>
    internal enum PlayerOverlayOutcome
    {
        /// <summary>上書きつきで Player の process を作った。</summary>
        Launched,
        /// <summary>content の編集が無い（作り直せない root だけの時を含む）ので、上書きの key なしで Player の process を作った。照合の失敗の縮退ではない。</summary>
        LaunchedWithoutOverlay,
        NoPlayablePlayer,
        BaseNotInstalled,
        BaseInvalid,
        /// <summary>Player に焼き込む content 以外の入力が手元と違う（D11）。</summary>
        PlayerInputDiffers,
        /// <summary>上書きの directory が build の時の digest と違う（起動の直前の取り直し）。</summary>
        OverlayChangedAfterBuild,
        Cancelled,
        EntryFailed,
        /// <summary>Player の <c>player-compat.json</c> の <c>identity</c> が選んだ Player の identity と違う（別の Player の記録）。値の順を変えずに末尾へ足した。</summary>
        PlayerCompatibilityMismatch,
        /// <summary>Player 自身の base の install が失敗した、または同じ Editor の中で main thread を要する install が走っていて install しなかった。</summary>
        BaseInstallFailed,
    }

    /// <summary>process を作った後の観測の状態（<c>startup</c>）。<see cref="Pending"/> から 1 回だけ書き換わる。</summary>
    internal enum PlayerOverlayStartup { NotStarted, Pending, Observed, Failed, TimedOut }

    /// <summary>遊べる Player の成果物の root の <c>overlays/last-attempt.json</c>。入口・観測・判定の test が読み書きする。</summary>
    [Serializable]
    internal sealed class PlayerOverlayAttempt
    {
        public string outcome = "";
        public string detail = "";
        public string startup = nameof(PlayerOverlayStartup.NotStarted);
        public string startupReason = "";
        public string refusalCode = "";
        public string nextAction = "";

        internal void SetRefusal(PlayRefusal refusal)
        {
            refusalCode = refusal.Code.ToString();
            nextAction = refusal.NextAction;
        }
        public string playerIdentity = "";
        /// <summary>上書きつきの起動か（観測が登録の行を求めるか）。</summary>
        public bool hasOverlay;
        public string overlayIdentity = "";
        public string overlayPath = "";
        public string overlayDigest = "";
        /// <summary>計画が上書きに入れた root の logical key。</summary>
        public string[] overlayRoots = Array.Empty<string>();
        /// <summary>再利用の段の結果（<c>Reused</c> か <c>Built</c>。上書きが無ければ空）。</summary>
        public string reuse = "";
        /// <summary>子 process の環境に置いた、登録の接頭辞の環境変数の名前（入口が実際に組み立てた環境から取る）。</summary>
        public string[] environmentNames = Array.Empty<string>();
        public int pid;
        /// <summary>process の開始時刻（UTC の ticks の 10 進）。pid の再利用と見分ける。</summary>
        public string processStartUtcTicks = "";
        public string playerLogPath = "";
        /// <summary>起動の時刻（UTC の ticks の 10 進）。<c>TimedOut</c> の経過はここから数える。</summary>
        public string launchedUtcTicks = "";
        /// <summary>
        /// 入口が Player の base を install した時の結果の種類（<c>Installed</c> / <c>AlreadyInstalled</c>）。install しなかった・install が成功しなかった時は空。
        /// 取消の前に install が成功していた取消（<c>outcome</c> が <c>Cancelled</c>）でも値を持つ。
        /// </summary>
        public string baseInstall = "";

        internal PlayerOverlayStartup Startup =>
            Enum.TryParse<PlayerOverlayStartup>(startup, out var value) ? value : PlayerOverlayStartup.NotStarted;
    }

    /// <summary>遊べる Player の成果物の root の <c>overlays/&lt;上書きの identity&gt;/overlay-record.json</c>。build の時の上書きの digest。</summary>
    [Serializable]
    internal sealed class PlayerOverlayBuildRecord
    {
        public string identity = "";
        public string contentPath = "";
        public string digest = "";
    }

    internal enum PlayerOverlayAttemptReadKind { Found, Absent, Unreadable, Corrupt }

    /// <summary>観測のための記録の読みの結果（<see cref="PlayerOverlayRecords.ReadAttemptForObservation"/>）。</summary>
    internal readonly struct PlayerOverlayAttemptRead
    {
        internal PlayerOverlayAttemptRead(PlayerOverlayAttemptReadKind kind, PlayerOverlayAttempt? attempt, string problem)
        { Kind = kind; Attempt = attempt; Problem = problem; }
        internal PlayerOverlayAttemptReadKind Kind { get; }
        internal PlayerOverlayAttempt? Attempt { get; }
        internal string Problem { get; }
    }

    /// <summary>
    /// 入口の 2 つの記録の置き場と読み書き。どちらも別名に書いてから 1 回の操作で置き換える（途中で失敗しても前の記録は残り、
    /// 読み手が半端な file を読まない）。入口の記録は Editor の再起動をまたいで残る（成果物の root は git の管理外に置く）。
    /// </summary>
    internal static class PlayerOverlayRecords
    {
        internal const string LastAttemptFileName = "last-attempt.json";
        internal const string BuildRecordFileName = "overlay-record.json";

        /// <summary>成果物の root の <c>overlays</c>（入口の記録と Player の log の置き場）。</summary>
        internal static string OverlaysRoot(string playableArtifactsRoot) => Path.Combine(playableArtifactsRoot, "overlays");

        internal static string LastAttemptPath(string playableArtifactsRoot) => Path.Combine(OverlaysRoot(playableArtifactsRoot), LastAttemptFileName);

        internal static string BuildRecordPath(string playableArtifactsRoot, string overlayIdentity)
        {
            if (string.IsNullOrWhiteSpace(overlayIdentity) || overlayIdentity.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                || overlayIdentity.Contains(".."))
                throw new ArgumentException("The overlay identity is not a valid folder name: " + overlayIdentity, nameof(overlayIdentity));
            return Path.Combine(OverlaysRoot(playableArtifactsRoot), overlayIdentity, BuildRecordFileName);
        }

        /// <summary>無い・読めない時は null。</summary>
        internal static PlayerOverlayAttempt? ReadAttempt(string path) => Read<PlayerOverlayAttempt>(path);

        /// <summary>
        /// 観測のための読み。<see cref="ReadAttempt"/> の null では分けられない不在・読取の失敗・破損を分ける。<c>File.Exists</c> の偽だけで不在を
        /// 決めず（権限の不足でも偽になる）、直接開いて不在の例外を確かめる。
        /// </summary>
        internal static PlayerOverlayAttemptRead ReadAttemptForObservation(string path)
        {
            string json;
            try { json = File.ReadAllText(path); }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                return new PlayerOverlayAttemptRead(PlayerOverlayAttemptReadKind.Absent, null, ex.Message);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new PlayerOverlayAttemptRead(PlayerOverlayAttemptReadKind.Unreadable, null, ex.Message);
            }
            try
            {
                var attempt = JsonUtility.FromJson<PlayerOverlayAttempt>(json);
                if (attempt == null) return new PlayerOverlayAttemptRead(PlayerOverlayAttemptReadKind.Corrupt, null, "The record is empty.");
                var problem = MissingFieldProblem(json) ?? SemanticProblem(attempt);
                return problem != null
                    ? new PlayerOverlayAttemptRead(PlayerOverlayAttemptReadKind.Corrupt, null, problem)
                    : new PlayerOverlayAttemptRead(PlayerOverlayAttemptReadKind.Found, attempt, string.Empty);
            }
            catch (ArgumentException ex)
            {
                return new PlayerOverlayAttemptRead(PlayerOverlayAttemptReadKind.Corrupt, null, ex.Message);
            }
        }

        // JsonUtility は欠けた欄を型の初期値（startup は NotStarted）で補い、欠落と既定値を区別しない。欄の有無だけを、初期値を
        // 番兵にした別の型で読む（入口は全ての記録に outcome と startup を書く。欠けた記録を起動前の拒否と読まない）。
        [Serializable]
        private sealed class FieldPresence
        {
            internal const string Missing = "\u0001missing";
            public string outcome = Missing;
            public string startup = Missing;
        }

        private static string? MissingFieldProblem(string json)
        {
            var presence = JsonUtility.FromJson<FieldPresence>(json);
            if (presence == null) return "The record is empty.";
            if (presence.outcome == FieldPresence.Missing) return "The record has no outcome.";
            if (presence.startup == FieldPresence.Missing) return "The record has no startup state.";
            return null;
        }

        /// <summary>
        /// 構文は読めても入口が書く形でない記録の理由（無ければ null）。入口は全ての記録に既知の <c>outcome</c> と <c>startup</c> を書き、
        /// 起動した記録（<c>startup</c> が <c>NotStarted</c> でない）には pid と起動の時刻を書く。<c>{}</c>・未知の状態・世代の欠けた記録を
        /// 終端と読むと、観測中の起動を失い別の記録先の起動を許すので、観測はこれを破損として扱う（起動前の拒否の記録は正しい形のまま通る）。
        /// </summary>
        internal static string? SemanticProblem(PlayerOverlayAttempt attempt)
        {
            if (Array.IndexOf(Enum.GetNames(typeof(PlayerOverlayOutcome)), attempt.outcome) < 0)
                return "The record has an unknown outcome '" + attempt.outcome + "'.";
            if (Array.IndexOf(Enum.GetNames(typeof(PlayerOverlayStartup)), attempt.startup) < 0)
                return "The record has an unknown startup state '" + attempt.startup + "'.";
            // 入口は process を作った時だけ Launched / LaunchedWithoutOverlay と Pending を書き（観測が後で終端へ変える）、拒否・失敗は
            // NotStarted と一緒に書く。食い違う組は破損（起動した記録を起動前の拒否と読んで観測先を消さない）。
            var launched = attempt.outcome == nameof(PlayerOverlayOutcome.Launched) || attempt.outcome == nameof(PlayerOverlayOutcome.LaunchedWithoutOverlay);
            if (launched != (attempt.Startup != PlayerOverlayStartup.NotStarted))
                return "The record's outcome '" + attempt.outcome + "' contradicts its startup state '" + attempt.startup + "'.";
            if (attempt.Startup != PlayerOverlayStartup.NotStarted
                && (attempt.pid <= 0 || !long.TryParse(attempt.launchedUtcTicks, System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out _)))
                return "The record of a started Player has no process id or launch time.";
            return null;
        }

        /// <summary>無い・読めない・identity が違う時は null（入口は build し直す）。</summary>
        internal static PlayerOverlayBuildRecord? ReadBuildRecord(string path, string overlayIdentity)
        {
            var record = Read<PlayerOverlayBuildRecord>(path);
            return record != null && string.Equals(record.identity, overlayIdentity, StringComparison.Ordinal) && record.digest.Length != 0
                ? record : null;
        }

        internal static void WriteAttempt(string path, PlayerOverlayAttempt attempt) => Write(path, JsonUtility.ToJson(attempt, true));

        internal static void WriteBuildRecord(string path, PlayerOverlayBuildRecord record) => Write(path, JsonUtility.ToJson(record, true));

        private static T? Read<T>(string path) where T : class
        {
            try
            {
                return File.Exists(path) ? JsonUtility.FromJson<T>(File.ReadAllText(path)) : null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return null;
            }
        }

        private static void Write(string path, string json)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = path + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
            File.WriteAllText(temp, json, new UTF8Encoding(false));
            try
            {
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
