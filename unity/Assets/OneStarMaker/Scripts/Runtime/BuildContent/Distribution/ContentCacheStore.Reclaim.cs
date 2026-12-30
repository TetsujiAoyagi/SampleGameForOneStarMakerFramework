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
        private enum CacheCommand { Trim, Evict, Clear, Verify }

        private sealed class CapturedEntry : IDisposable
        {
            internal CapturedEntry(string set, string name, string path, ContentCacheEntryStamp? stamp)
                => (Set, Name, Path, Stamp) = (set, name, path, stamp);

            internal string Set { get; }
            internal string Name { get; }
            internal string Path { get; }
            internal ContentCacheEntryStamp? Stamp { get; }
            internal ContentEntryJudgement? InitialJudgement { get; set; }
            internal bool Processed { get; set; }

            internal bool CloseMatchingStamp(CancellationToken token)
            {
                token.ThrowIfCancellationRequested();
                var matches = Stamp?.Matches(Path) == true;
                token.ThrowIfCancellationRequested();
                if (!matches) return false;
                Dispose();
                return true;
            }

            public void Dispose() => Stamp?.Dispose();
        }

        private sealed class CacheBatch : IDisposable
        {
            internal readonly List<CapturedEntry> Entries = new();
            internal readonly List<CleanupItem> Cleanup = new();
            internal readonly List<ContentDeleteResult> Deletions = new();
            internal readonly List<ContentVerifyResult> Verification = new();
            internal ContentCacheOperationStatus Status;
            internal string? Reason;
            internal long? Limit;
            internal long? Used;
            internal bool Started;
            internal bool UseFallback;

            public void Dispose()
            {
                foreach (var entry in Entries) entry.Dispose();
                foreach (var item in Cleanup) item.Dispose();
            }
        }

        internal Action? OperationItemsCaptured { get; set; }

        public ContentCacheOperationResult Trim(long checkoutBudget, CancellationToken cancellationToken = default)
        {
            if (checkoutBudget <= 0) throw new ArgumentOutOfRangeException(nameof(checkoutBudget));
            return RunDetailed(CacheCommand.Trim, checkoutBudget, cancellationToken);
        }

        public ContentCacheOperationResult EvictDetailed(long budgetBytes, CancellationToken cancellationToken = default)
        {
            if (budgetBytes < 0) throw new ArgumentOutOfRangeException(nameof(budgetBytes));
            return RunDetailed(CacheCommand.Evict, budgetBytes, cancellationToken);
        }

        private ContentCacheOperationResult RunDetailed(CacheCommand command, long requestedLimit, CancellationToken token)
        {
            using var batch = new CacheBatch();
            var reclaim = command is CacheCommand.Trim or CacheCommand.Evict;
            try
            {
                Execute(() =>
                {
                    batch.Started = true;
                    var budget = ReadBudgetFile();
                    batch.UseFallback = budget.Verdict == ContentCacheVerdict.Valid && budget.Value == null;
                    foreach (var (set, name, path) in InstalledItems())
                    {
                        token.ThrowIfCancellationRequested();
                        var entry = new CapturedEntry(set, name, path, ContentCacheEntryStamp.TryOpen(path));
                        batch.Entries.Add(entry);
                        if (reclaim && entry.Stamp != null && ValidName(entry))
                            entry.InitialJudgement = ClassifyInstalledUnsafe(set, name, null, verifyContent: false, takeReadLease: false);
                    }
                    CaptureCleanup(batch, token);
                    return true;
                }, token);
                OperationItemsCaptured?.Invoke();

                if (reclaim)
                {
                    RunCleanup(command, batch, token, leftoversOnly: true, keepOccupiedIndex: false);
                    foreach (var entry in batch.Entries.Where(x => x.InitialJudgement?.Verdict != ContentCacheVerdict.Valid))
                    {
                        token.ThrowIfCancellationRequested();
                        var removed = entry.InitialJudgement?.Verdict == ContentCacheVerdict.Confirmed
                            ? Execute(() => QuarantineUnsafe(entry.Set, entry.Name, ContentQuarantineMode.Structural, null,
                                () => entry.CloseMatchingStamp(token)), token, command.ToString())
                            : EntryRefusal(entry, entry.InitialJudgement?.Reason ?? "The entry cannot be identified.");
                        batch.Deletions.Add(removed);
                        entry.Processed = true;
                        entry.Dispose();
                        MaintenanceEntryProcessed?.Invoke(entry.Path);
                    }
                    RunCleanup(command, batch, token, leftoversOnly: false, keepOccupiedIndex: false);
                    while (Execute(() => ReclaimOneUnsafe(batch, command, requestedLimit, token), token, command.ToString()) is CapturedEntry item)
                    {
                        MaintenanceEntryProcessed?.Invoke(item.Path);
                        var separator = item.Name.IndexOf(ContentRevisionIndex.UnitSeparator, StringComparison.Ordinal);
                        if (separator > 0)
                            RunCleanup(command, batch, token, leftoversOnly: false, keepOccupiedIndex: false,
                                index: (item.Set, item.Name.Substring(0, separator)));
                    }
                    RunCleanup(command, batch, token, leftoversOnly: false, keepOccupiedIndex: true);
                    Execute(() => { MeasureReclaimUnsafe(batch, command, requestedLimit); return true; }, token, command.ToString());
                }
                else
                {
                    RunDetailedMaintenance(command, batch, token);
                    RunCleanup(command, batch, token, leftoversOnly: false, keepOccupiedIndex: true);
                }
                token.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException) { batch.Status = ContentCacheOperationStatus.Canceled; batch.Reason = "Operation canceled."; }
            catch (ContentDeliveryException ex)
            {
                batch.Status = ex.Code == ContentDeliveryFailureCode.Busy ? ContentCacheOperationStatus.Busy : ContentCacheOperationStatus.Unavailable;
                batch.Reason = ex.Message;
            }

            var record = ContentCacheSweepWriteStatus.NotAttempted;
            string? recordReason = null;
            if (batch.Started)
            {
                try
                {
                    Execute(() => { WriteLastSweepUnsafe(batch.Deletions); return true; }, source: command.ToString());
                    record = ContentCacheSweepWriteStatus.Written;
                }
                catch (ContentDeliveryException ex)
                {
                    record = ex.Code == ContentDeliveryFailureCode.Busy ? ContentCacheSweepWriteStatus.Busy : ContentCacheSweepWriteStatus.Failed;
                    recordReason = ex.Message;
                }
            }

            // Preserve item-level reasons when a fresh observation cannot acquire the transaction.
            var observation = reclaim ? Observe() : null;
            var holders = observation?.Holders.ToList() ?? new List<ContentCacheHolder>();
            var reported = holders.Select(x => (x.Kind, x.Path)).ToHashSet();
            foreach (var deletion in batch.Deletions)
            {
                ContentCacheHolderKind? kind = deletion.Status switch
                {
                    ContentDeleteStatus.Protected when observation?.Status != ContentCacheObservationStatus.Available => ContentCacheHolderKind.Root,
                    ContentDeleteStatus.DeferredBusy when deletion.Area == ContentCacheArea.Staging => ContentCacheHolderKind.Reservation,
                    ContentDeleteStatus.DeferredBusy => ContentCacheHolderKind.Lease,
                    ContentDeleteStatus.Undetermined or ContentDeleteStatus.DeleteFailed => ContentCacheHolderKind.Unknown,
                    _ => null,
                };
                if (kind is { } holderKind && reported.Add((holderKind, deletion.Path)))
                {
                    var detail = deletion.Status switch
                    {
                        ContentDeleteStatus.Undetermined => ContentCacheHolderDetail.ItemUndetermined,
                        ContentDeleteStatus.DeleteFailed => ContentCacheHolderDetail.ItemDeleteFailed,
                        _ => ContentCacheHolderDetail.None,
                    };
                    holders.Add(new ContentCacheHolder(holderKind, deletion.Path, null, deletion.Reason, detail));
                }
            }
            return new ContentCacheOperationResult(batch.Status, batch.Reason, batch.Deletions.ToArray(), batch.Verification.ToArray(),
                record, recordReason, batch.Limit, batch.Used, holders.ToArray(), observation?.Status);
        }

        private void RunCleanup(CacheCommand command, CacheBatch batch, CancellationToken token, bool leftoversOnly, bool keepOccupiedIndex,
            (string Set, string Revision)? index = null)
        {
            foreach (var item in batch.Cleanup)
            {
                if (item.Processed || (leftoversOnly && item.Area is not (ContentCacheArea.Staging or ContentCacheArea.Tombstone))) continue;
                if (index is { } copy && (item.Set != copy.Set || item.IndexRevision != copy.Revision)) continue;
                token.ThrowIfCancellationRequested();
                var result = Execute(() =>
                {
                    try { return CleanupUnsafe(item, batch.Deletions, keepOccupiedIndex, token); }
                    catch (Exception ex) when (ex is ContentDeliveryException or IOException or UnauthorizedAccessException)
                    {
                        item.Processed = true;
                        return new ContentDeleteResult(ContentDeleteStatus.Undetermined, item.Key,
                            "Could not check cleanup item: " + ex.Message, item.Area, item.Set, Relative(item.Path));
                    }
                }, token, command.ToString());
                if (result != null) batch.Deletions.Add(result);
                if (item.Processed)
                {
                    item.Dispose();
                    MaintenanceEntryProcessed?.Invoke(item.Path);
                }
            }
        }

        private bool MeasureReclaimUnsafe(CacheBatch batch, CacheCommand command, long requestedLimit)
        {
            var budget = ReadBudgetFile();
            batch.Limit = command == CacheCommand.Evict ? requestedLimit : budget.Value?.bytes
                ?? (batch.UseFallback && budget.Verdict == ContentCacheVerdict.Valid ? requestedLimit : (long?)null);
            if (budget.Verdict != ContentCacheVerdict.Valid) batch.UseFallback = false;
            var usage = MeasureManagedUsage();
            batch.Used = usage.Complete ? usage.Bytes : null;
            batch.Status = batch.Limit == null || batch.Used == null ? ContentCacheOperationStatus.Unavailable
                : batch.Used > batch.Limit ? ContentCacheOperationStatus.LimitNotReached : ContentCacheOperationStatus.Completed;
            batch.Reason = batch.Limit == null ? "The shared budget cannot be determined. Check the record and try again."
                : batch.Used == null ? "Part of the cache cannot be measured. Refresh and try again."
                : batch.Status == ContentCacheOperationStatus.LimitNotReached ? "The requested limit could not be reached." : null;
            return batch.Status == ContentCacheOperationStatus.LimitNotReached;
        }

        private CapturedEntry? ReclaimOneUnsafe(CacheBatch batch, CacheCommand command, long requestedLimit, CancellationToken token)
        {
            var overLimit = MeasureReclaimUnsafe(batch, command, requestedLimit);
            if (!overLimit && batch.Status != ContentCacheOperationStatus.Unavailable) return null;
            var retention = ReadRetentionUnsafe(readRoots: true);
            var remaining = batch.Entries.Where(x => !x.Processed).ToDictionary(x => x.Path, StringComparer.Ordinal);
            var candidates = AnnotateUnsafe(remaining.Values.Select(x =>
                new ContentCacheEntry(x.Path, x.InitialJudgement!.Receipt!, 0)).ToArray(), retention);
            var candidate = ContentEvictionPolicy.Order(candidates).FirstOrDefault();
            if (candidate == null) return null;
            token.ThrowIfCancellationRequested();
            var item = remaining[candidate.RevisionRoot];
            var current = ClassifyInstalledUnsafe(item.Set, item.Name, null, verifyContent: false, takeReadLease: false);
            var matchesReceipt = current.Verdict == ContentCacheVerdict.Valid
                && string.Equals(current.Receipt!.installedUtc, candidate.InstalledMark, StringComparison.Ordinal)
                && string.Equals(current.Receipt.target, candidate.Target, StringComparison.Ordinal)
                && string.Equals(current.Receipt.manifestSha256, candidate.ManifestSha256, StringComparison.Ordinal);
            if (matchesReceipt)
                candidate = AnnotateUnsafe(new[] { new ContentCacheEntry(item.Path, current.Receipt!, 0) }, retention)[0];
            if (item.Stamp?.Matches(item.Path) != true)
                batch.Deletions.Add(EntryRefusal(item, "The entry changed after enumeration."));
            else if (!matchesReceipt)
                batch.Deletions.Add(EntryRefusal(item, "The receipt changed after enumeration."));
            else if (retention.RootsUnreadable)
                batch.Deletions.Add(EntryRefusal(item, "Retention roots cannot be read."));
            else if (!overLimit)
                batch.Deletions.Add(EntryRefusal(item, batch.Reason ?? "The reclaim limit cannot be determined."));
            else if (candidate.RootOwners.Count != 0)
                batch.Deletions.Add(new ContentDeleteResult(ContentDeleteStatus.Protected, item.Name, string.Join(", ", candidate.RootOwners),
                    ContentCacheArea.Installed, item.Set, Relative(item.Path)));
            else batch.Deletions.Add(EvictEntry(candidate, () => item.CloseMatchingStamp(token)));
            item.Processed = true;
            item.Dispose();
            return item;
        }

        private static bool ValidName(CapturedEntry entry)
            => ContentManifestValidation.Segment(entry.Set) && ContentManifestValidation.Segment(entry.Name);

        private ContentDeleteResult EntryRefusal(CapturedEntry entry, string reason)
            => new(ContentDeleteStatus.Undetermined, entry.Name, reason, ContentCacheArea.Installed, entry.Set, Relative(entry.Path));
    }
}
