#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
{
    internal sealed class CacheWindowPanel
    {
        private long _evict;
        private long _budget;
        internal string[] LastObservationRows { get; private set; } = Array.Empty<string>();
        internal string[] LastOperationRows { get; private set; } = Array.Empty<string>();
        internal long LastDrawnVersion { get; private set; }
        internal long PaintCount { get; private set; }

        internal void Draw(CacheWindowController controller)
        {
            EditorGUILayout.LabelField("Content cache", EditorStyles.boldLabel);
            var observationRows = ObservationRows(controller).ToArray();
            if (Event.current.type == EventType.Repaint) LastObservationRows = observationRows;
            foreach (var row in observationRows)
                EditorGUILayout.LabelField(row, EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUI.DisabledScope(controller.Busy))
                if (GUILayout.Button("Refresh cache")) controller.Start(CacheWindowAction.Refresh);
            using (new EditorGUI.DisabledScope(controller.Busy || controller.Root == null))
            {
                if (GUILayout.Button("Trim to budget")) controller.Start(CacheWindowAction.Trim);
                using (new EditorGUILayout.HorizontalScope())
                {
                    _evict = EditorGUILayout.LongField("Remaining bytes", _evict);
                    if (GUILayout.Button("Evict")) controller.Start(CacheWindowAction.Evict, _evict);
                }
                if (GUILayout.Button("Clear unused cache")) RunConfirmed(controller, CacheWindowAction.Clear);
                if (GUILayout.Button("Verify and quarantine confirmed damage")) controller.Start(CacheWindowAction.Verify);
                using (new EditorGUILayout.HorizontalScope())
                {
                    _budget = EditorGUILayout.LongField("Shared budget bytes", _budget);
                    if (GUILayout.Button("Update budget")) controller.Start(CacheWindowAction.SetBudget, _budget);
                }
                if (GUILayout.Button("Release this checkout's roots")) RunConfirmed(controller, CacheWindowAction.ReleaseOwner);
            }

            if (controller.Busy && GUILayout.Button("Cancel cache operation")) controller.Cancel();
            var operationRows = OperationRows(controller).ToArray();
            if (Event.current.type == EventType.Repaint)
            {
                LastOperationRows = operationRows;
                LastDrawnVersion = controller.PresentationVersion;
            }
            foreach (var row in operationRows)
                EditorGUILayout.LabelField(row, EditorStyles.wordWrappedMiniLabel);
            if (Event.current.type == EventType.Repaint) PaintCount++;
        }

        internal static void RunConfirmed(CacheWindowController controller, CacheWindowAction action,
            Func<string, string, string, string, bool>? respond = null)
        {
            respond ??= EditorUtility.DisplayDialog;
            controller.StartWithConfirmation(action, () => action switch
            {
                CacheWindowAction.Clear => respond("Clear content cache",
                    "Remove cache data at " + controller.Root + " including roots retained by other checkouts. Active leases and reservations are kept.",
                    "Clear", "Cancel"),
                CacheWindowAction.ReleaseOwner => respond("Release roots",
                    "Release this checkout's retention at " + controller.Root + ". A later selection or launch can declare the roots again.",
                    "Release", "Cancel"),
                _ => throw new ArgumentOutOfRangeException(nameof(action)),
            });
        }

        internal static IEnumerable<string> ObservationRows(CacheWindowController controller)
        {
            if (controller.Root != null) yield return "Saved cache root: " + controller.Root;
            if (controller.CheckoutBudget is long budget) yield return "Checkout fallback budget: " + budget + " bytes";
            yield return controller.Snapshot is { } snapshot ? Summary(snapshot, controller.Stale) : "Cache has not been observed.";
            if (controller.ObservationMessage.Length != 0) yield return "Observation: " + controller.ObservationMessage;
            if (controller.Snapshot is not { Snapshot: { } cache } observation) yield break;
            yield return "Shared budget: " + (cache.BudgetBytes.HasValue ? cache.BudgetBytes.Value + " bytes" : observation.Budget.ToString());
            yield return "Physical bytes counted: " + (cache.UsedBytes - cache.ReservedBytes) + "; reserved: " + cache.ReservedBytes + "; garbage: " + cache.GarbageBytes;
            if (observation.Roots != ContentCacheRecordState.Recorded) yield return "Retention record: " + observation.Roots;
            yield return "Usage record: " + observation.Usage;
            yield return "Policy candidates: " + cache.ReclaimableBytes + " bytes; other process usage may prevent return.";
            foreach (var row in observation.Entries)
            {
                var entry = row.Entry;
                yield return entry.ContentSet + "/" + entry.Revision + " · " + entry.Bytes + " B · " + entry.Class
                    + " · installed " + entry.InstalledUtc.ToString("O", CultureInfo.InvariantCulture)
                    + " · used " + (entry.LastUsedUtc?.ToString("O", CultureInfo.InvariantCulture) ?? "unrecorded")
                    + " · " + row.Use + (entry.RootOwners.Count != 0 ? " · roots " + string.Join(", ", entry.RootOwners) : "");
            }
            foreach (var path in cache.CorruptPaths) yield return "Confirmed damage · " + path;
            foreach (var path in cache.UnverifiedPaths) yield return "Undetermined · " + path;
            foreach (var path in cache.ForeignPaths) yield return "Other version · " + path;
            foreach (var holder in observation.Holders)
                yield return holder.Kind + " · " + holder.Path + " · " + (holder.Bytes?.ToString(CultureInfo.InvariantCulture) ?? "unknown bytes") + " · " + holder.Reason;
            if (cache.LastSweep is { } sweep)
            {
                yield return "Last sweep: " + sweep.Utc.ToString("O", CultureInfo.InvariantCulture);
                foreach (var row in sweep.Results) yield return DeleteRow(row);
            }
            else yield return "Last sweep: " + observation.Sweep;
        }

        internal static IEnumerable<string> OperationRows(CacheWindowController controller)
        {
            if (controller.OperationMessage.Length != 0) yield return "Operation result: " + controller.OperationMessage;
            if (controller.Write is { } write)
                yield return "Operation result: " + (write.Action == CacheWindowAction.SetBudget ? "Shared budget" : "Checkout roots") + " · " + write.Status
                    + (write.Status switch
                    {
                        ContentRootWriteStatus.Busy => " · Wait for the current cache operation and retry.",
                        ContentRootWriteStatus.RecordUnreadable => " · Check the shared record and cache permissions before retrying.",
                        _ => "",
                    });
            if (controller.Operation is not { } operation) yield break;
            yield return "Operation result: " + operation.Status + (operation.Reason == null ? "" : " · " + operation.Reason);
            yield return "Sweep record: " + operation.Record + (operation.RecordReason == null ? "" : " · " + operation.RecordReason);
            if (operation.Limit.HasValue) yield return "Requested limit: " + operation.Limit + " bytes";
            foreach (var row in operation.Deletions) yield return DeleteRow(row);
            foreach (var row in operation.Verification) yield return row.Status + " · " + row.Path + " · " + row.Reason;
            foreach (var holder in operation.Holders) yield return holder.Kind + " · " + holder.Path + " · " + holder.Reason;
        }

        internal static string Summary(ContentCacheObservation value, bool stale)
        {
            var snapshot = value.Snapshot!;
            var description = !value.RootExists ? "Cache root has not been created"
                : (snapshot.UsageComplete ? "" : "At least ") + snapshot.UsedBytes + " bytes including reservations";
            return (stale ? "Stale · " : "") + description + " · " + value.Utc?.ToString("O", CultureInfo.InvariantCulture);
        }

        private static string DeleteRow(ContentDeleteResult row) => row.Status + " · " + row.Path + " · " + row.Reason;
    }
}
