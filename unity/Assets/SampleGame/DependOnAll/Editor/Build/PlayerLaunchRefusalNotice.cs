#nullable enable

using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>The latest pre-launch refusal for this Editor session.</summary>
    internal sealed class PlayerLaunchRefusalNotice
    {
        internal const string SessionKey = "OSM.PlayerOverlay.LaunchRefusal.v1";

        private readonly Func<string> _read;
        private readonly Action<string> _write;
        private readonly Action _erase;
        private readonly Func<DateTimeOffset> _utcNow;

        internal PlayerLaunchRefusalNotice(Func<string> read, Action<string> write, Action erase, Func<DateTimeOffset> utcNow)
        {
            _read = read;
            _write = write;
            _erase = erase;
            _utcNow = utcNow;
        }

        internal static PlayerLaunchRefusalNotice Session { get; } = ForEditorSession(() => DateTimeOffset.UtcNow);

        internal static PlayerLaunchRefusalNotice ForEditorSession(Func<DateTimeOffset> utcNow) => new(
            () => SessionState.GetString(SessionKey, string.Empty),
            value => SessionState.SetString(SessionKey, value),
            () => SessionState.EraseString(SessionKey),
            utcNow);

        [Serializable]
        internal sealed class Entry
        {
            public string code = "";
            public string reason = "";
            public string nextAction = "";
            public string timestamp = "";
            public string requestedRecordPath = "";
        }

        internal Entry? Read()
        {
            var json = _read();
            if (string.IsNullOrEmpty(json)) return null;
            var entry = JsonUtility.FromJson<Entry>(json);
            if (entry == null || !Enum.TryParse<PlayRefusalCode>(entry.code, out var code)
                || !Enum.IsDefined(typeof(PlayRefusalCode), code) || code.ToString() != entry.code
                || string.IsNullOrWhiteSpace(entry.reason) || string.IsNullOrWhiteSpace(entry.nextAction)
                || !DateTimeOffset.TryParseExact(entry.timestamp, "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out var timestamp)
                || timestamp.Offset != TimeSpan.Zero)
                throw new FormatException("The previous Player launch refusal cannot be read.");
            return entry;
        }

        internal void Save(PlayRefusal refusal, string? requestedRecordPath) => _write(JsonUtility.ToJson(new Entry
        {
            code = refusal.Code.ToString(),
            reason = refusal.Reason,
            nextAction = refusal.NextAction,
            timestamp = _utcNow().ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
            requestedRecordPath = requestedRecordPath ?? string.Empty,
        }));

        internal void Clear() => _erase();
    }
}
