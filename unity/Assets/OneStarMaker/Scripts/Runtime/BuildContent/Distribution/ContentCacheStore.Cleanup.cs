#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    public sealed partial class ContentCacheStore
    {
        private sealed class CleanupItem : IDisposable
        {
            internal CleanupItem(ContentCacheArea area, string path, string key, string set, bool stamp = true)
            {
                Area = area;
                Path = path;
                Key = key;
                Set = set;
                if (stamp) Stamp = ContentCacheEntryStamp.TryOpen(path);
            }

            internal ContentCacheArea Area { get; }
            internal string Path { get; }
            internal string Key { get; }
            internal string Set { get; }
            internal ContentCacheEntryStamp? Stamp { get; }
            internal ContentStagingGroup? Reservation { get; set; }
            internal string? IndexRevision { get; set; }
            internal (ulong, ulong, ulong)? UnitTemporaryId { get; set; }
            internal bool Processed { get; set; }
            internal Dictionary<string, (ulong, ulong, ulong)>? Children { get; set; }

            public void Dispose() => Stamp?.Dispose();
        }

        private void CaptureCleanup(CacheBatch batch, CancellationToken token)
        {
            var items = batch.Cleanup;
            var staging = Path.Combine(_root, "staging");
            CaptureArea(ContentCacheArea.Staging, staging, () =>
            {
                ContentDeliveryFiles.RejectReparseAncestors(Path.GetPathRoot(_root)!, staging);
                var census = ContentStagingReservation.Census(staging);
                foreach (var item in census.Others)
                {
                    token.ThrowIfCancellationRequested();
                    items.Add(new CleanupItem(ContentCacheArea.Staging, item, Path.GetFileName(item), ""));
                }
                foreach (var group in census.Groups)
                {
                    token.ThrowIfCancellationRequested();
                    var path = group.DirectoryPath ?? group.RecordPath ?? group.LockPath ?? group.TemporaryPaths[0];
                    items.Add(new CleanupItem(ContentCacheArea.Staging, path, group.Guid, group.Record?.contentSet ?? "",
                        stamp: !group.Kept && group.DirectoryPath != null) { Reservation = group });
                }
            });

            var tombstone = Path.Combine(_root, "tombstone");
            CaptureArea(ContentCacheArea.Tombstone, tombstone, () =>
            {
                foreach (var item in ListOrThrow(tombstone))
                {
                    token.ThrowIfCancellationRequested();
                    items.Add(new CleanupItem(ContentCacheArea.Tombstone, item, Path.GetFileName(item), ""));
                }
            });

            var indexes = Path.Combine(_root, "indexes");
            CaptureArea(ContentCacheArea.Index, indexes, () =>
            {
                // Capture occupied indexes as well. Their last installed unit may be reclaimed by this operation.
                foreach (var folder in ListOrThrow(indexes))
                {
                    var set = Path.GetFileName(folder);
                    CaptureArea(ContentCacheArea.Index, folder, () =>
                    {
                        if ((File.GetAttributes(folder) & FileAttributes.Directory) == 0) return;
                        foreach (var item in ListOrThrow(folder))
                        {
                            token.ThrowIfCancellationRequested();
                            var name = Path.GetFileName(item);
                            if (name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                            {
                                items.Add(new CleanupItem(ContentCacheArea.Index, item, name, set));
                                continue;
                            }
                            var directory = Directory.Exists(item);
                            var suffix = directory ? ".units" : ".json";
                            if (!name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) continue;
                            var revision = name.Substring(0, name.Length - suffix.Length);
                            if (!ContentManifestValidation.Segment(set) || !ContentManifestValidation.Segment(revision)) continue;

                            var captured = new CleanupItem(ContentCacheArea.Index, item, name, set) { IndexRevision = revision };
                            items.Add(captured);
                            if (!directory) continue;
                            var children = ReadIndexChildren(item);
                            captured.Children = children;
                            if (children == null) continue;
                            foreach (var child in children.Keys.Where(IsUnitTemporary))
                                items.Add(new CleanupItem(ContentCacheArea.Index, child, Path.GetFileName(child), set, stamp: false)
                                    { UnitTemporaryId = children[child] });
                        }
                    });
                }
            });

            var control = Path.Combine(_root, "control");
            CaptureArea(ContentCacheArea.Control, control, () =>
            {
                foreach (var item in ListOrThrow(control))
                {
                    token.ThrowIfCancellationRequested();
                    if (CanSweepControl(item)) items.Add(new CleanupItem(ContentCacheArea.Control, item, Path.GetFileName(item), ""));
                }
            });

            void CaptureArea(ContentCacheArea area, string path, Action capture)
            {
                token.ThrowIfCancellationRequested();
                try { capture(); }
                catch (Exception ex) when (ex is ContentDeliveryException or IOException or UnauthorizedAccessException)
                {
                    batch.Deletions.Add(new ContentDeleteResult(ContentDeleteStatus.Undetermined, Path.GetFileName(path),
                        "Could not enumerate cleanup items: " + ex.Message, area, "", Relative(path)));
                }
            }
        }

        private static bool IsUnitTemporary(string path)
        {
            var name = Path.GetFileName(path);
            return name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) && name.Length > 37
                && name[name.Length - 37] == '.' && Guid.TryParseExact(name.Substring(name.Length - 36, 32), "N", out _);
        }

        private Dictionary<string, (ulong, ulong, ulong)>? ReadIndexChildren(string directory)
        {
            try
            {
                var children = new Dictionary<string, (ulong, ulong, ulong)>(StringComparer.OrdinalIgnoreCase);
                foreach (var child in ListOrThrow(directory))
                {
                    if (Directory.Exists(child)) return null;
                    using var stamp = ContentCacheEntryStamp.TryOpen(child);
                    if (stamp == null) return null;
                    children.Add(child, stamp.Identity);
                }
                return children;
            }
            catch (Exception ex) when (ex is ContentDeliveryException or IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        internal Action<string>? BeforeExplicitCleanupChange { get; set; }

        private ContentDeleteResult? CleanupUnsafe(CleanupItem item, List<ContentDeleteResult> results, bool keepOccupiedIndex,
            CancellationToken token)
        {
            var path = item.Path;

            void BeforeFirstChange(string changedPath)
            {
                BeforeExplicitCleanupChange?.Invoke(changedPath);
                token.ThrowIfCancellationRequested();
            }
            if (item.Reservation is ContentStagingGroup group)
            {
                CleanupReservationUnsafe(item, group, results, BeforeFirstChange);
                return null;
            }

            if (item.IndexRevision is string revision && InstalledUnitsUnsafe(item.Set, revision).Any())
            {
                // During reclaim this is retried once if an installed unit was removed.
                item.Processed = keepOccupiedIndex;
                return null;
            }

            item.Processed = true;
            if (item.Area == ContentCacheArea.Control && !CanSweepControl(path)) return CleanupChanged(item);
            if (item.UnitTemporaryId is { } originalId)
            {
                // Unit-record temporaries have GUID names. Keep the parent free of child handles between transactions.
                if (!File.Exists(path)) return null;
                using var current = ContentCacheEntryStamp.TryOpen(path);
                if (!IsUnitTemporary(path) || current == null || current.Identity != originalId) return CleanupChanged(item);
                current.Dispose();
                return DeleteLeftover(path, item.Area, item.Key, item.Set, null, BeforeFirstChange);
            }
            if (item.Children != null)
            {
                var current = ReadIndexChildren(path);
                if (current == null || current.Any(child =>
                        !item.Children.TryGetValue(child.Key, out var original) || child.Value != original))
                    return CleanupChanged(item);
            }
            else if (item.IndexRevision != null && Directory.Exists(path)) return CleanupChanged(item);

            if (item.Area == ContentCacheArea.Tombstone)
                return SweepTombstoneItem(path, () => CloseMatchingStamp(item), BeforeFirstChange);

            if (!CloseMatchingStamp(item)) return CleanupChanged(item);
            return DeleteLeftover(path, item.Area, item.Key, item.Set, null, BeforeFirstChange);
        }

        private static bool CloseMatchingStamp(CleanupItem item)
        {
            if (item.Stamp?.Matches(item.Path) != true) return false;
            item.Dispose();
            return true;
        }

        private void CleanupReservationUnsafe(CleanupItem item, ContentStagingGroup original, List<ContentDeleteResult> results,
            Action<string> beforeFirstChange)
        {
            item.Processed = true;
            var census = StagingCensusUnsafe();
            if (census == null)
            {
                results.Add(new ContentDeleteResult(ContentDeleteStatus.Undetermined, item.Key,
                    "Could not read staging reservations.", item.Area, item.Set, Relative(item.Path)));
                return;
            }

            var current = census.Groups.FirstOrDefault(x => x.Guid == original.Guid);
            if (original.Kept)
            {
                // A reservation can publish normally while the operation is between transactions.
                if (current != null) results.Add(current.Kept ? StagingKept(current) : CleanupChanged(item));
                return;
            }
            if (current?.Kept == true)
            {
                results.Add(StagingKept(current));
                return;
            }
            if (current == null || current.DirectoryPath != original.DirectoryPath
                || !StagingPaths(current).All(path => StagingPaths(original).Contains(path, StringComparer.OrdinalIgnoreCase))
                || (original.DirectoryPath != null && !CloseMatchingStamp(item)))
            {
                results.Add(CleanupChanged(item));
                return;
            }
            // Each reservation is one item. Once its first change starts, finish the remaining files together.
            Action<string>? beforeChange = null;
            beforeChange = path =>
            {
                beforeFirstChange(path);
                beforeChange = null;
            };
            foreach (var path in StagingPaths(current))
                results.Add(DeleteLeftover(path, ContentCacheArea.Staging, original.Guid, item.Set, null, beforeChange));
        }

        private ContentDeleteResult CleanupChanged(CleanupItem item)
            => new(ContentDeleteStatus.Undetermined, item.Key, "The cleanup item changed or cannot be identified.",
                item.Area, item.Set, Relative(item.Path));

        private static IEnumerable<string> StagingPaths(ContentStagingGroup group)
            => new[] { group.DirectoryPath }.Concat(group.TemporaryPaths).Concat(new[] { group.RecordPath, group.LockPath }).OfType<string>();
    }
}
