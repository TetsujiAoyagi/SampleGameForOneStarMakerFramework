#nullable enable

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.SceneSystem;

namespace OneStarMaker.Runtime
{
    internal static class PlayerUnitCacheStartup
    {
        internal const string ReportPrefix = "[AppInit] Player unit cache cache=unitCache ";
        private static readonly Regex RelativeKey = new(
            @"\A[A-Za-z0-9_-][A-Za-z0-9_.-]*(?:/[A-Za-z0-9_-][A-Za-z0-9_.-]*)*\z",
            RegexOptions.CultureInvariant);

        internal static string Owner(string dataPath) =>
            "player-windows:" + Path.GetFullPath(dataPath).Replace('\\', '/').TrimEnd('/').ToLowerInvariant();

        // The caller is the Windows Playable branch. Keep eligibility and the synchronous root write
        // on the same main-thread continuation so shutdown cannot run in between.
        internal static async UniTask ContinueAsync(ISceneInstance? firstScene, ContentDirectorySession? session,
            ContentUnitStartupSettings? settings, string dataPath, CancellationToken token, Action<string> report,
            Action<ContentDirectorySession> prefetch,
            Func<ContentCacheStore, string, ContentRetentionRoot, string[], ContentRootWriteStatus>? write = null,
            Func<ContentCacheStore, long, CancellationToken, ContentCacheOperationResult>? trim = null)
        {
            if (settings == null || session?.VerifiedUnits is not { } units ||
                firstScene?.IsAvailable != true || !firstScene.IsServicePublished ||
                !session.IsAccepting || token.IsCancellationRequested)
                return;

            ContentCacheStore? store = null;
            ContentRootWriteStatus? status = null;
            try
            {
                var owner = Owner(dataPath);
                store = new ContentCacheStore(units.CacheRoot);
                var root = new ContentRetentionRoot(units.ContentSet, units.Revision, units.IndexSha256);
                var registered = units.UnitNames.ToArray();
                status = write == null ? store.MarkLaunched(owner, root, registered) : write(store, owner, root, registered);
            }
            catch (Exception ex)
            {
                report(ReportPrefix + $"stage=MarkLaunched status=Exception type={ex.GetType().FullName}");
            }

            if (status.HasValue)
                report(ReportPrefix + $"stage=MarkLaunched status={status} units={units.UnitNames.Count}");

            if (status == ContentRootWriteStatus.Written)
            {
                ContentCacheOperationResult? result = null;
                Exception? failure = null;
                try
                {
                    // Await the worker on the caller's Unity synchronization context, including
                    // its failure path, before reporting or touching session state again.
                    result = await Task.Run(() => trim == null ? store!.Trim(settings.DiskBudgetBytes, token)
                        : trim(store!, settings.DiskBudgetBytes, token));
                }
                catch (Exception ex) { failure = ex; }

                if (failure != null)
                    report(ReportPrefix + $"stage=Trim status=Exception type={failure.GetType().FullName}");
                else
                    ReportTrim(result!, report);
            }
            else
                report(ReportPrefix + "stage=Trim status=Skipped");

            if (session.IsAccepting && !token.IsCancellationRequested)
                prefetch(session);
        }

        internal static void ReportTrim(ContentCacheOperationResult result, Action<string> report)
        {
            foreach (var holder in result.Holders)
            {
                var detail = holder.Detail switch
                {
                    ContentCacheHolderDetail.NotProbed => "not-probed",
                    ContentCacheHolderDetail.UsageUnknown => "usage-unknown",
                    ContentCacheHolderDetail.RootsUnreadable => "roots-unreadable",
                    ContentCacheHolderDetail.ItemUndetermined => "item-undetermined",
                    ContentCacheHolderDetail.ItemDeleteFailed => "item-delete-failed",
                    _ => "none",
                };
                var key = SafeKey(holder.Path);
                if (key == "omitted" && holder.Kind == ContentCacheHolderKind.Reservation)
                {
                    var parts = holder.Path.Split('/');
                    if (parts.Length == 2 && parts.All(ContentManifestValidation.Segment))
                        key = holder.Path;
                }
                report(ReportPrefix + $"stage=Trim holder={holder.Kind} detail={detail} key={key} bytes={Bytes(holder.Bytes)}");
            }
            foreach (var deletion in result.Deletions)
            {
                report(ReportPrefix + $"stage=Trim area={deletion.Area} item={deletion.Status} " +
                    $"key={SafeKey(deletion.Path, deletion.Area == ContentCacheArea.Index ? "indexes" : deletion.Area.ToString().ToLowerInvariant())}");
            }
            report(ReportPrefix + $"stage=Trim status={result.Status} observation={result.Observation?.ToString() ?? "unknown"} " +
                $"record={result.Record} used={Bytes(result.UsedBytes)} limit={Bytes(result.Limit)} " +
                $"holders={result.Holders.Count} items={result.Deletions.Count}");
        }

        private static string Bytes(long? count) => count?.ToString(CultureInfo.InvariantCulture) ?? "unknown";

        private static string SafeKey(string path, string? area = null)
        {
            if (!RelativeKey.IsMatch(path) || !ContentManifestValidation.Relative(path)) return "omitted";
            var separator = path.IndexOf('/');
            var prefix = separator < 0 ? path : path.Substring(0, separator);
            if (area != null && prefix != area) return "omitted";
            return prefix is "installed" or "staging" or "tombstone" or "indexes" or "control" ? path : "omitted";
        }
    }
}
