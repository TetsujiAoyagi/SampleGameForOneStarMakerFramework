#nullable enable

using System;
using UnityEngine;

namespace OneStarMaker.Editor.Play
{
    /// <summary>Writes the result shared by a host's batch build and the published directory receiver.</summary>
    public static class PlayEntryBatchResult
    {
        public static void WriteSuccess(Action<string> write, string identity, string publishPath, string manifestSha256,
            string declaration, string buildMode, int exitCode, string originHeadFailure)
        {
            write(JsonUtility.ToJson(new ContentBatchResult.Success
            {
                identity = identity,
                publishPath = publishPath,
                manifestSha256 = manifestSha256,
                declaration = declaration,
                buildMode = buildMode,
                exitCode = exitCode,
                originHeadFailure = originHeadFailure,
            }, true));
        }

        public static void WriteFailure(Action<string> write, int exitCode, string reason) =>
            write(JsonUtility.ToJson(new ContentBatchResult.Failure { exitCode = exitCode, reason = reason }, true));

        public static (string Root, string Note) ResolveOriginRoot(string defaultRoot) =>
            ContentOriginSettings.ResolveRoot(ContentOriginSettings.SettingsPath, defaultRoot);

        public static (string Root, string Note) ResolveOriginRoot(string settingsPath, string defaultRoot) =>
            ContentOriginSettings.ResolveRoot(settingsPath, defaultRoot);
    }
}
