#nullable enable

using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// 遊べる Player の起動の観測先（<c>last-attempt.json</c> の場所と、観測している起動の pid・起動の時刻）。観測する側が所有し、SessionState
    /// （<see cref="SessionKey"/>）に置くので domain reload をまたいで残り、Editor の process と共に消える。入口は Pending を書けた時に保存してから
    /// 観測を始め、reload の後の観測は登録より先にこれを読む（登録の値が変わっても、観測中の起動の記録先を変えない）。
    /// <para>
    /// 保存できる観測先は 1 つ。観測中の起動と別の記録先への新しい起動は入口が拒む。読めない値は「無い」ではなく破損として返し、
    /// 呼び手は新しい起動を保留して別の root へ切り替えない。
    /// </para>
    /// </summary>
    internal sealed class PlayerObservationLocation
    {
        internal const string SessionKey = "OSM.PlayerOverlay.Pending.v1";

        private readonly Func<string> _read;
        private readonly Action<string> _write;
        private readonly Action _erase;

        internal PlayerObservationLocation(Func<string> read, Action<string> write, Action erase)
        {
            _read = read ?? throw new ArgumentNullException(nameof(read));
            _write = write ?? throw new ArgumentNullException(nameof(write));
            _erase = erase ?? throw new ArgumentNullException(nameof(erase));
        }

        /// <summary>製品の保存先（SessionState）。</summary>
        internal static PlayerObservationLocation Session { get; } = new(
            () => SessionState.GetString(SessionKey, string.Empty),
            value => SessionState.SetString(SessionKey, value),
            () => SessionState.EraseString(SessionKey));

        [Serializable]
        internal sealed class Entry
        {
            /// <summary>正規化した <c>last-attempt.json</c> の絶対 path。</summary>
            public string path = "";
            public int pid;
            public string launchedUtcTicks = "";

            internal bool IsSameGeneration(PlayerOverlayAttempt attempt) =>
                attempt.pid == pid && string.Equals(attempt.launchedUtcTicks, launchedUtcTicks, StringComparison.Ordinal);
        }

        /// <summary>観測先。無ければ null。読めない値は null と <paramref name="problem"/>（呼び手は新しい起動を保留する）。</summary>
        internal Entry? Read(out string problem)
        {
            problem = string.Empty;
            var json = _read();
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var entry = JsonUtility.FromJson<Entry>(json);
                // 観測先は起動した Player の世代（pid と起動の時刻）を必ず持つ。欠けた値は壊れた値として扱う（別の root へ切り替えない）。
                if (entry != null && !string.IsNullOrEmpty(entry.path) && Path.IsPathRooted(entry.path) && entry.pid > 0
                    && long.TryParse(entry.launchedUtcTicks, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out _))
                    return entry;
            }
            catch (ArgumentException) { }
            problem = "The Player observation location (" + SessionKey + ") cannot be read.";
            return null;
        }

        internal void Write(string recordPath, int pid, string launchedUtcTicks) =>
            _write(JsonUtility.ToJson(new Entry { path = Normalize(recordPath), pid = pid, launchedUtcTicks = launchedUtcTicks }));

        /// <summary>今の値が <paramref name="entry"/> と同じ観測の時だけ、同じ記録先の新しい世代へ置き換える（後から保存した別の観測を上書きしない）。</summary>
        internal bool ReplaceIfSame(Entry entry, int pid, string launchedUtcTicks)
        {
            if (!IsCurrent(entry)) return false;
            Write(entry.path, pid, launchedUtcTicks);
            return true;
        }

        /// <summary>今の値が <paramref name="entry"/> と同じ観測か。</summary>
        internal bool IsCurrent(Entry entry)
        {
            var current = Read(out _);
            return current != null && SamePath(current.path, entry.path) && current.pid == entry.pid
                   && string.Equals(current.launchedUtcTicks, entry.launchedUtcTicks, StringComparison.Ordinal);
        }

        /// <summary>今の値が <paramref name="entry"/> と同じ観測の時だけ消す（後から保存した新しい観測を消さない）。</summary>
        internal bool EraseIfSame(Entry entry)
        {
            if (!IsCurrent(entry)) return false;
            _erase();
            return true;
        }

        /// <summary>壊れた値を消す（診断を出した後の明示の回復だけが呼ぶ）。</summary>
        internal void EraseUnreadable()
        {
            Read(out var problem);
            if (problem.Length != 0) _erase();
        }

        internal static string Normalize(string path) => Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');

        internal static bool SamePath(string a, string b) => string.Equals(Normalize(a), Normalize(b), StringComparison.OrdinalIgnoreCase);
    }
}
