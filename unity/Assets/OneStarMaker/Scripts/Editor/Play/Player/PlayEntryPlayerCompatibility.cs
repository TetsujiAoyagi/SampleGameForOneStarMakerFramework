#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace OneStarMaker.Editor.Play.Player
{
    /// <summary>Creates the input fingerprint shared by Player build and Editor launch.</summary>
    public static class PlayEntryPlayerCompatibility
    {
        public static PlayEntryPlayerCompatibilityRecord CreateRecord(string identity, PlayEntryHostDefinition definition)
        {
            var host = new PlayEntryHost(definition);
            var player = host.Player ?? throw new InvalidOperationException("This Play host does not provide Player settings.");
            return new PlayEntryPlayerCompatibilityRecord(PlayerCompatibility.CreateRecord(identity, PlayerInputFiles.Collect(player)));
        }
    }

    public sealed class PlayEntryPlayerCompatibilityRecord
    {
        private readonly string _serialized;

        internal PlayEntryPlayerCompatibilityRecord(PlayerCompatibilityRecord record)
        {
            Digest = record.digest;
            Files = Array.AsReadOnly(record.files.Select(file => new PlayEntryPlayerInput(file.path, file.sha256)).ToArray());
            _serialized = PlayerCompatibility.ToJson(record);
        }

        public string Digest { get; }
        public IReadOnlyList<PlayEntryPlayerInput> Files { get; }
        public string ToJson() => _serialized;
    }

    public sealed class PlayEntryPlayerInput
    {
        internal PlayEntryPlayerInput(string path, string sha256)
        {
            Path = path;
            Sha256 = sha256;
        }

        public string Path { get; }
        public string Sha256 { get; }
    }
}
