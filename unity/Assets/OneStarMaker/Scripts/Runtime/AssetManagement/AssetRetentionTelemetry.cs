#nullable enable

using System;
using OneStarMaker.Foundation.Core;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.AssetManagement.Internal;
using UnityEngine;

namespace OneStarMaker.Runtime.AssetManagement
{
    internal static class AssetRetentionTelemetry
    {
        internal static void Publish(AssetRetentionSnapshot snapshot, long sequence, bool restarted, TelemetryLevel level)
        {
            int frame = Time.frameCount;
            long ticks = DateTime.UtcNow.Ticks;
            long trace = AppTelemetry.GenerateId();
            var registry = snapshot.Registry;
            var directory = snapshot.Directory;
            var summary = new AssetRetentionFields(
                snapshotSequence: sequence,
                observationRestarted: restarted,
                registryEntries: registry.Entries,
                refCountMismatches: registry.RefCountMismatches,
                appOwnerRefs: registry.App,
                manualOwnerRefs: registry.Manual,
                sceneOwnerRefs: registry.Scene.Total,
                bindOwnerRefs: registry.Bind.Total,
                sceneOwnerRows: registry.Scene.Owners?.Count,
                bindOwnerRows: registry.Bind.Owners?.Count,
                sceneOwnerOmissionReason: registry.Scene.Owners == null ? "OwnerLimitExceeded" : null,
                bindOwnerOmissionReason: registry.Bind.Owners == null ? "OwnerLimitExceeded" : null,
                cacheState: !snapshot.CacheConfigured ? "NotConfigured"
                    : snapshot.CacheEntries.HasValue ? "Observed" : "Unavailable",
                cacheEntries: snapshot.CacheEntries,
                directoryState: !snapshot.DirectoryAttached ? "NotAttached"
                    : directory.HasValue ? "Observed" : "Unavailable",
                directorySessionState: directory?.State.ToString(),
                attachedSessions: !snapshot.DirectoryAttached ? 0 : directory.HasValue ? 1 : (int?)null,
                registeredSessions: directory?.RegisteredSessions,
                liveTokens: directory?.LiveTokens,
                unreleasedLayers: directory?.UnreleasedLayers,
                pendingOperations: directory?.PendingOperations,
                failedCleanups: directory?.FailedCleanups,
                reservationReturnConfirmed: directory?.ReservationReturnConfirmed);

            Write(null, "Summary", summary, trace);
            WriteOwners("Scene", registry.Scene);
            WriteOwners("Bind", registry.Bind);

            void WriteOwners(string stage, RetainedOwnerGroup group)
            {
                if (group.Owners == null)
                    return;
                foreach (var owner in group.Owners)
                    Write(owner.Key, stage, new AssetRetentionFields(ownerRefs: owner.Value), AppTelemetry.GenerateId());
            }

            void Write(string? target, string stage, in AssetRetentionFields fields, long span)
            {
                AppTelemetry.WriteRecord(new TelemetryRecord(
                    traceId: trace, spanId: span, parentSpanId: -1,
                    name: TelemetryStartType.AssetRetention,
                    startTimestampUtcTicks: ticks, endTimestampUtcTicks: ticks,
                    elapsedMs: 0, isSuccess: true, tags: null, level: level, metadata: default,
                    kind: TelemetryKind.Sample,
                    payload: TelemetryPayload.ForAssetRetention(target, stage, fields),
                    unityFrameAtStart: frame, unityFrameAtEnd: frame));
            }
        }
    }
}
