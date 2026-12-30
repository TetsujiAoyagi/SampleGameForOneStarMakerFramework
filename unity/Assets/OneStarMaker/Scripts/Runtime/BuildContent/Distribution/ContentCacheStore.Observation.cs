#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    public sealed partial class ContentCacheStore
    {
        // snapshot は観測値であり削除許可ではない。候補確定後にも receipt と gate を再確認する。
        // 壊れた entry・読めない部分木・reparse point があっても投げない（それぞれ一覧と UsageComplete で返す）。
        // 保持の記録（根・利用・予算）がどの状態でも投げない（読めない記録の欄は「記録なし」の値）。Play の候補の選択と取得の確かめがこれを読む。
        // 投げるのは cache の lock が上限まで待っても取れない時だけ（lock は短い区間だけ握られるので、別の取得の途中でも待って読める）。
        public ContentCacheSnapshot Inspect() => Execute(InspectUnsafe);

        internal ContentCacheSnapshot InspectUnsafe() => InspectCore(ReadRetentionUnsafe(readRoots: true));

        private ContentCacheSnapshot InspectCore(RetentionState retention)
        {
            var entries = new List<ContentCacheEntry>();
            var corrupt = new List<string>();
            var unverified = new List<string>();
            var foreign = new List<string>();
            long garbage = 0;
            var installed = System.IO.Path.Combine(_root, "installed");
            foreach (var setItem in ListOrReport(installed, unverified))
            {
                var set = System.IO.Path.GetFileName(setItem);
                if (!Directory.Exists(setItem) || !ContentManifestValidation.Segment(set))
                {
                    unverified.Add(setItem);
                    garbage = checked(garbage + Measure(setItem).Bytes);
                    continue;
                }
                foreach (var entryItem in ListOrReport(setItem, unverified))
                {
                    var name = System.IO.Path.GetFileName(entryItem);
                    if (!Directory.Exists(entryItem) || !ContentManifestValidation.Segment(name))
                    {
                        // 同定できない物（installed/<set> の直下の file、Segment を通らない名前）は消さずに残し、ごみとして数える。
                        unverified.Add(entryItem);
                        garbage = checked(garbage + Measure(entryItem).Bytes);
                        continue;
                    }
                    var judgement = ClassifyInstalledUnsafe(set, name, null, verifyContent: false, takeReadLease: false);
                    switch (judgement.Verdict)
                    {
                        case ContentCacheVerdict.Valid:
                            entries.Add(new ContentCacheEntry(entryItem, judgement.Receipt!, Measure(entryItem).Bytes));
                            break;
                        case ContentCacheVerdict.Confirmed:
                            corrupt.Add(System.IO.Path.Combine(entryItem, "receipt.json"));
                            garbage = checked(garbage + Measure(entryItem).Bytes);
                            break;
                        case ContentCacheVerdict.Foreign:
                            foreign.Add(entryItem);
                            break;
                        default:
                            unverified.Add(entryItem);
                            break;
                    }
                }
            }
            // staging は死んだ予約と guid でない物だけがごみ（生きている・判定できない予約の staging は書き込み中で、ごみに数えない）。
            var census = StagingCensusUnsafe();
            garbage = checked(garbage + MeasureStaging(census).Physical + Measure(System.IO.Path.Combine(_root, "tombstone")).Bytes);
            foreach (var item in IndexGarbage())
                garbage = checked(garbage + Measure(item).Bytes);
            var usage = MeasureManagedUsage(census);
            var annotated = AnnotateUnsafe(entries, retention);
            var reclaimable = retention.RootsUnreadable ? 0 : ReclaimableUnsafe(annotated.Where(x => x.RootOwners.Count == 0).ToArray());
            var reservations = (census?.Groups ?? Array.Empty<ContentStagingGroup>()).Where(x => x.Kept)
                .Select(x => new ContentCacheReservation(x.Record?.contentSet ?? string.Empty, x.Record?.revision ?? string.Empty,
                    x.RecordState == ContentReservationRecordState.Valid ? x.Record!.bytes : null, x.Liveness == ContentReservationLiveness.Live,
                    x.Record?.Speculative ?? false))
                .ToArray();
            return new ContentCacheSnapshot(annotated, corrupt, unverified, foreign, usage.Bytes, garbage, usage.Complete, ReadLastSweep(),
                RootInfos(retention), retention.BudgetBytes, reclaimable, reservations, census?.ReservedBytes ?? 0);
        }

        /// <summary>管理用 snapshot を 1 回の transaction 試行で読む。revision の lease は開かない。</summary>
        public ContentCacheObservation Observe()
        {
            try
            {
                ContentDeliveryFiles.RejectReparseAncestors(Path.GetPathRoot(_root)!, _root);
                // Exists masks access errors. Only a confirmed missing path gets the empty, uncreated observation.
                FileAttributes attributes;
                try { attributes = File.GetAttributes(_root); }
                catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
                {
                    return new ContentCacheObservation(UtcNow(), false,
                        new ContentCacheSnapshot(Array.Empty<ContentCacheEntry>(), Array.Empty<string>()),
                        ContentCacheRecordState.Missing, ContentCacheRecordState.Missing, ContentCacheRecordState.Missing, ContentCacheRecordState.Missing,
                        Array.Empty<ContentCacheObservedEntry>(), Array.Empty<ContentCacheHolder>());
                }
                if ((attributes & FileAttributes.Directory) == 0)
                    return new ContentCacheObservation(ContentCacheObservationStatus.Unavailable, "The cache root is not a directory.");

                using var section = ContentCacheLock.AcquireImmediate(_root);
                if (section == null)
                    return new ContentCacheObservation(ContentCacheObservationStatus.Busy, "The cache transaction is in use. Refresh to try again.");

                var retention = ReadRetentionUnsafe(readRoots: true);
                var snapshot = InspectCore(retention);
                var entries = snapshot.Entries.Select(entry => new ContentCacheObservedEntry(entry,
                    ContentRevisionGate.Observe(entry.Revision, entry.Target, Path.Combine(entry.RevisionRoot, "content")) switch
                    {
                        ContentRevisionGate.LocalUse.Reading => ContentCacheUse.Reading,
                        ContentRevisionGate.LocalUse.Registered => ContentCacheUse.Registered,
                        ContentRevisionGate.LocalUse.Deletion => ContentCacheUse.Deletion,
                        ContentRevisionGate.LocalUse.IdentityConflict => ContentCacheUse.IdentityConflict,
                        _ => ContentCacheUse.Unknown,
                    })).ToArray();
                var sweep = ReadLastSweepFile();
                return new ContentCacheObservation(retention.Now, true, snapshot,
                    RecordState(retention.BudgetVerdict, retention.BudgetBytes.HasValue),
                    RecordState(retention.RootsVerdict, retention.Roots != null),
                    RecordState(retention.UsageVerdict, retention.Usage != null),
                    RecordState(sweep.Verdict, sweep.Value != null), entries, DescribeHolders(snapshot, retention, entries));
            }
            catch (Exception ex) when (ex is ContentDeliveryException or IOException or UnauthorizedAccessException or ArgumentException or OverflowException)
            {
                return new ContentCacheObservation(ContentCacheObservationStatus.Unavailable, ex.Message);
            }
        }

        private static ContentCacheRecordState RecordState(ContentCacheVerdict verdict, bool hasValue) => verdict switch
        {
            ContentCacheVerdict.Valid => hasValue ? ContentCacheRecordState.Recorded : ContentCacheRecordState.Missing,
            ContentCacheVerdict.Confirmed => ContentCacheRecordState.Corrupt,
            ContentCacheVerdict.Foreign => ContentCacheRecordState.Foreign,
            _ => ContentCacheRecordState.Unreadable,
        };

        private ContentCacheHolder[] DescribeHolders(ContentCacheSnapshot snapshot, RetentionState retention,
            IReadOnlyList<ContentCacheObservedEntry> entries)
        {
            var holders = new List<ContentCacheHolder>();
            foreach (var row in entries)
            {
                var entry = row.Entry;
                if (entry.RootOwners.Count > 0)
                    holders.Add(new ContentCacheHolder(ContentCacheHolderKind.Root, Relative(entry.RevisionRoot), entry.Bytes,
                        string.Join(", ", entry.RootOwners)));
                if (row.Use != ContentCacheUse.Unknown)
                    holders.Add(new ContentCacheHolder(ContentCacheHolderKind.Lease, Relative(entry.RevisionRoot), entry.Bytes, row.Use.ToString()));
            }

            foreach (var reservation in snapshot.Reservations)
                holders.Add(new ContentCacheHolder(ContentCacheHolderKind.Reservation,
                    reservation.ContentSet + "/" + reservation.Revision, reservation.Bytes,
                    reservation.IsLive ? "Live reservation" : "Reservation liveness is undetermined"));

            if (retention.RootsUnreadable)
                holders.Add(new ContentCacheHolder(ContentCacheHolderKind.Unknown, "control/roots.json", null,
                    "Retention roots cannot be read.", ContentCacheHolderDetail.RootsUnreadable));
            if (!snapshot.UsageComplete)
                holders.Add(new ContentCacheHolder(ContentCacheHolderKind.Unknown, "", null,
                    "Some cache usage could not be measured.", ContentCacheHolderDetail.UsageUnknown));
            if (entries.Any(row => row.Use == ContentCacheUse.Unknown))
                holders.Add(new ContentCacheHolder(ContentCacheHolderKind.Unknown, "installed", null,
                    "Usage by other processes has not been probed.", ContentCacheHolderDetail.NotProbed));
            return holders.ToArray();
        }
    }
}
