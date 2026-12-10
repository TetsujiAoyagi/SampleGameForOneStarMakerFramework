#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OneStarMaker.Runtime.BuildContent;
using UnityEngine;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>削除・片付けの 1 件の結果。値の順を変えない（末尾にだけ足す）。</summary>
    public enum ContentDeleteStatus
    {
        Deleted, DeferredBusy, DeleteFailed, Protected,
        /// <summary>判定できない・同定できない・削除の前の安全の確認が成り立たない物。消していない。</summary>
        Undetermined,
        /// <summary>別の版の OSM が書いたかもしれない物。自動では消さない（<see cref="ContentCacheStore.Clear"/> でだけ消す）。</summary>
        Foreign,
    }

    /// <summary>cache root の下の置き場。</summary>
    public enum ContentCacheArea { Installed, Staging, Tombstone, Index, Control }

    public sealed class ContentDeleteResult
    {
        internal ContentDeleteResult(ContentDeleteStatus status, string key, string reason)
            : this(status, key, reason, ContentCacheArea.Installed, string.Empty, string.Empty)
        {
        }

        internal ContentDeleteResult(ContentDeleteStatus status, string key, string reason, ContentCacheArea area, string contentSet, string path)
        {
            Status = status;
            Key = key;
            Reason = reason;
            Area = area;
            ContentSet = contentSet;
            Path = path;
        }
        public ContentDeleteStatus Status { get; }
        /// <summary>revision の名前か directory（今までの意味のまま）。</summary>
        public string Key { get; }
        public string Reason { get; }
        public ContentCacheArea Area { get; }
        /// <summary>分かる時の contentSet（無ければ空）。</summary>
        public string ContentSet { get; }
        /// <summary>cache root からの相対 path（無ければ空）。</summary>
        public string Path { get; }
    }

    /// <summary><see cref="ContentCacheStore.Verify"/> の entry ごとの結果。</summary>
    public enum ContentVerifyStatus { Valid, Quarantined, DeferredBusy, Undetermined, Foreign, DeleteFailed }

    public sealed class ContentVerifyResult
    {
        internal ContentVerifyResult(string contentSet, string revision, string path, ContentVerifyStatus status, string reason)
        {
            ContentSet = contentSet;
            Revision = revision;
            Path = path;
            Status = status;
            Reason = reason;
        }
        public string ContentSet { get; }
        public string Revision { get; }
        /// <summary>cache root からの相対 path。</summary>
        public string Path { get; }
        public ContentVerifyStatus Status { get; }
        public string Reason { get; }
    }

    /// <summary>最後に片付けを走らせた操作の時刻と結果（<c>control/last-sweep.json</c> の写し。失っても作り直せる）。</summary>
    public sealed class ContentCacheSweepRecord
    {
        internal ContentCacheSweepRecord(DateTime utc, IReadOnlyList<ContentDeleteResult> results)
        {
            Utc = utc;
            Results = results;
        }
        public DateTime Utc { get; }
        public IReadOnlyList<ContentDeleteResult> Results { get; }
    }

    /// <summary>
    /// cache の観測値。削除の許可ではない。<see cref="Entries"/> は receipt の構造が読めた entry で、正常（全 hash を通った）と確かめた物ではない。
    /// </summary>
    public sealed class ContentCacheSnapshot
    {
        internal ContentCacheSnapshot(IReadOnlyList<ContentCacheEntry> entries, IReadOnlyList<string> corruptPaths)
            : this(entries, corruptPaths, Array.Empty<string>(), Array.Empty<string>(), 0, 0, true, null)
        {
        }

        internal ContentCacheSnapshot(IReadOnlyList<ContentCacheEntry> entries, IReadOnlyList<string> corruptPaths,
            IReadOnlyList<string> unverifiedPaths, IReadOnlyList<string> foreignPaths, long usedBytes, long garbageBytes, bool usageComplete,
            ContentCacheSweepRecord? lastSweep, IReadOnlyList<ContentCacheRootInfo>? roots = null, long? budgetBytes = null, long reclaimableBytes = 0,
            IReadOnlyList<ContentCacheReservation>? reservations = null, long reservedBytes = 0)
        {
            Reservations = reservations ?? Array.Empty<ContentCacheReservation>();
            ReservedBytes = reservedBytes;
            Roots = roots ?? Array.Empty<ContentCacheRootInfo>();
            BudgetBytes = budgetBytes;
            ReclaimableBytes = reclaimableBytes;
            Entries = entries;
            CorruptPaths = corruptPaths;
            UnverifiedPaths = unverifiedPaths;
            ForeignPaths = foreignPaths;
            UsedBytes = usedBytes;
            GarbageBytes = garbageBytes;
            UsageComplete = usageComplete;
            LastSweep = lastSweep;
        }
        public IReadOnlyList<ContentCacheEntry> Entries { get; }
        /// <summary>確定した破損の entry の receipt の path（自動の片付けが隔離する物）。</summary>
        public IReadOnlyList<string> CorruptPaths { get; }
        /// <summary>判定できない entry の path（一時的な読みの失敗、reparse point、同定できない名前）。消さずに次の機会に判定し直す。</summary>
        public IReadOnlyList<string> UnverifiedPaths { get; }
        /// <summary>別の版の OSM が書いたかもしれない entry の path。自動では消さない。</summary>
        public IReadOnlyList<string> ForeignPaths { get; }
        /// <summary>
        /// 使用量: installed・tombstone・indexes と死んだ予約の staging の物理の bytes（reparse point は辿らず 0）に、生きている予約の bytes
        /// （<see cref="ReservedBytes"/>）を足した値。生きている予約の staging の directory と、予約の記録・生存の file は歩かない。
        /// <see cref="UsageComplete"/> が偽なら測れた分の下限。
        /// </summary>
        public long UsedBytes { get; }
        /// <summary>
        /// 次の片付けで回収する物の bytes（死んだ予約の staging・tombstone・確定した破損・写しのごみ・同定できない物）。
        /// 生きている予約の staging は数えない。
        /// </summary>
        public long GarbageBytes { get; }
        /// <summary>
        /// 書き込み中の予約（install が admission で確保し、まだ公開していない物）。生存が判定できない予約も入る（<see cref="ContentCacheReservation.IsLive"/> が偽）。
        /// 書き込み中の物は <see cref="Entries"/> に出ない。
        /// </summary>
        public IReadOnlyList<ContentCacheReservation> Reservations { get; }
        /// <summary>bytes の分かる生きている予約の bytes の和（<see cref="UsedBytes"/> に含まれる）。</summary>
        public long ReservedBytes { get; }
        /// <summary>使用量を全て測れた時だけ真。偽の間、新しい bytes の予約は <see cref="ContentDeliveryFailureCode.UsageUnknown"/> で失敗する。</summary>
        public bool UsageComplete { get; }
        /// <summary>最後の片付けの記録。無い・読めない時は null。</summary>
        public ContentCacheSweepRecord? LastSweep { get; }
        /// <summary>
        /// 根の記録（<c>control/roots.json</c>）に在る根の一覧。期限の切れた根も、記録から落ちるまでは <see cref="ContentCacheRootInfo.IsActive"/> が偽で在る。
        /// 記録が無い・読めない時は空。観測で、Play の候補の選択に使わない（根は選択を変えない）。
        /// </summary>
        public IReadOnlyList<ContentCacheRootInfo> Roots { get; }
        /// <summary>cache root の予算の記録（<c>control/budget.json</c>）。無い・読めない時は null（容量の確保は呼び手が渡した値を使う）。</summary>
        public long? BudgetBytes { get; }
        /// <summary>
        /// 回収できる量: 根が守る entry を除く正常な entry の bytes に、installed の単位が全てそれに当たる単位の revision の写しの bytes を足した値。
        /// 使用中（lease）は数えから外さない。根の記録が読めない時は 0。
        /// </summary>
        public long ReclaimableBytes { get; }
    }

    /// <summary>
    /// 書き込み中の予約の観測（<see cref="ContentCacheSnapshot.Reservations"/>）。予約は install の持ち主が生きている間だけ在り、持ち主が落ちれば
    /// 次の片付けがごみとして回収する。
    /// </summary>
    public sealed class ContentCacheReservation
    {
        internal ContentCacheReservation(string contentSet, string revision, long? bytes, bool isLive, bool speculative)
        {
            ContentSet = contentSet;
            Revision = revision;
            Bytes = bytes;
            IsLive = isLive;
            Speculative = speculative;
        }

        /// <summary>予約の記録の contentSet（記録が読めない時は空）。</summary>
        public string ContentSet { get; }
        /// <summary>予約の記録の revision か単位の identity（記録が読めない時は空）。</summary>
        public string Revision { get; }
        /// <summary>予約の bytes（公開した後の entry の大きさ。修理の所有は 0）。記録が読めない時は null（その間、新しい予約は作られない）。</summary>
        public long? Bytes { get; }
        /// <summary>持ち主が生きている。偽なら生存を判定できない（消さずに残す）。</summary>
        public bool IsLive { get; }
        /// <summary>先読みの取得の予約。</summary>
        public bool Speculative { get; }
    }

    public sealed class ContentCacheEntry
    {
        internal ContentCacheEntry(string root, ContentInstallReceipt receipt, long bytes)
        {
            RevisionRoot = root;
            ContentSet = receipt.contentSet;
            Revision = receipt.revision;
            Target = receipt.target;
            ManifestSha256 = receipt.manifestSha256;
            Bytes = bytes;
            InstalledMark = receipt.installedUtc;
            InstalledUtc = DateTime.Parse(receipt.installedUtc, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.RoundtripKind);
        }

        /// <summary>保持の欄を足した写し（記録は entry の観測の後に当てる）。</summary>
        internal ContentCacheEntry With(ContentRetentionClass retentionClass, long useOrder, DateTime? lastUsedUtc, IReadOnlyList<string> rootOwners)
            => new(this, retentionClass, useOrder, lastUsedUtc, rootOwners);

        private ContentCacheEntry(ContentCacheEntry source, ContentRetentionClass retentionClass, long useOrder, DateTime? lastUsedUtc,
            IReadOnlyList<string> rootOwners)
        {
            RevisionRoot = source.RevisionRoot;
            ContentSet = source.ContentSet;
            Revision = source.Revision;
            Target = source.Target;
            ManifestSha256 = source.ManifestSha256;
            Bytes = source.Bytes;
            InstalledMark = source.InstalledMark;
            InstalledUtc = source.InstalledUtc;
            Class = retentionClass;
            UseOrder = useOrder;
            LastUsedUtc = lastUsedUtc;
            RootOwners = rootOwners;
        }
        public string RevisionRoot { get; }
        public string ContentSet { get; }
        public string Revision { get; }
        public string Target { get; }
        public string ManifestSha256 { get; }
        public long Bytes { get; }
        public DateTime InstalledUtc { get; }
        /// <summary>receipt の <c>installedUtc</c> の文字列そのまま（利用の行の印と比べる）。</summary>
        internal string InstalledMark { get; }
        /// <summary>分類（利用の記録が無い・印が合わない entry は利用済み）。</summary>
        public ContentRetentionClass Class { get; } = ContentRetentionClass.Used;
        /// <summary>利用の順（cache root の通し番号。記録が無い entry は 0）。小さいほど先に回収される。</summary>
        public long UseOrder { get; }
        /// <summary>最後に使った時刻（観測だけ。順には使わない）。記録が無ければ null。</summary>
        public DateTime? LastUsedUtc { get; }
        /// <summary>この entry を守る有効な根の持ち主（守られていなければ空）。</summary>
        public IReadOnlyList<string> RootOwners { get; } = Array.Empty<string>();
    }

    public sealed partial class ContentCacheStore
    {
        private readonly string _root;
        private const string SupportedTarget = ContentCacheDamage.SupportedTarget;

        // store は root 値だけを保持する。transaction の区間の中で revision lease を待たず（取れなければ区間を出てから待つ）、
        // session 側に transaction を要求しないので、利用者の終了を待つ循環は作らない。
        public ContentCacheStore(string cacheRoot)
        {
            if (string.IsNullOrWhiteSpace(cacheRoot) || !System.IO.Path.IsPathRooted(cacheRoot))
                throw new ArgumentException("Cache root must be absolute.", nameof(cacheRoot));
            _root = System.IO.Path.GetFullPath(cacheRoot).TrimEnd(System.IO.Path.DirectorySeparatorChar);
            if (_root.Length < System.IO.Path.GetPathRoot(cacheRoot)!.Length) _root = System.IO.Path.GetPathRoot(cacheRoot)!;
            ContentDeliveryFiles.RejectReparseAncestors(System.IO.Path.GetPathRoot(_root)!, _root);
            ContentLocalNtfs.Require(_root, "DIST cache requires local NTFS.");
        }

        public string RootPath => _root;

        // 同じ volume の directory の移動（installer の staging → final の公開と、削除の tombstone への移動）。
        // 開発の PC の監視 tool が一瞬 file を開くと rename が拒まれるので、一時的な失敗だけを ContentStagingMove の規則で移し直す。
        // test だけが差し替える（一時的な失敗を k 回返す移動を ContentStagingMove に渡して、再試行の経路を通す）。
        internal Action<string, string> MoveDirectory { get; set; } = ContentStagingMove.Move;

        /// <summary>test だけが設定する install の口（止める点・失敗の注入・区間の番号）。製品では null。</summary>
        internal ContentInstallHooks? InstallHooks { get; set; }

        /// <summary>
        /// 登録の前の検証: 期待の digest で全 hash を 1 回走らせ、検証済みの manifest を返す（判定は <see cref="ClassifyInstalledUnsafe"/> と同じ）。
        /// 同じ名前で digest の違う entry は <see cref="ContentDeliveryFailureCode.IntegrityMismatch"/>、別の版は
        /// <see cref="ContentDeliveryFailureCode.CompatibilityMismatch"/> で拒む。
        /// </summary>
        /// <remarks>全 hash は cache の lock の外で、revision の読みの lease の中で行う（その間の追い出し・隔離・<see cref="Clear"/> はこの entry を消さない）。</remarks>
        public ContentInstallResult ValidateInstalled(string revisionRoot, string digest, string contentSet, string revision, string target)
            => Normalize(() => ValidateInstalledUnsafe(revisionRoot, digest, contentSet, revision, target));

        private ContentInstallResult ValidateInstalledUnsafe(string revisionRoot, string digest, string contentSet, string revision, string target)
        {
            var expectedRoot = RevisionRoot(contentSet, revision);
            if (!SamePath(expectedRoot, revisionRoot))
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InstallConflict, "Installed revision is outside this cache root.");
            if (!string.Equals(target, SupportedTarget, StringComparison.Ordinal))
                throw new ContentDeliveryException(ContentDeliveryFailureCode.IntegrityMismatch, "Installed receipt does not match the requested revision.");
            var judgement = ClassifyInstalledUnsafe(contentSet, revision, digest, verifyContent: true, takeReadLease: true);
            if (judgement.Verdict != ContentCacheVerdict.Valid)
                throw judgement.ToException(ContentDeliveryFailureCode.IntegrityMismatch);
            return new ContentInstallResult(expectedRoot, System.IO.Path.Combine(expectedRoot, "content"), judgement.Manifest!, true);
        }

        /// <summary>
        /// 1 つの entry を期待の digest で判定する（全 hash を含む。隔離はしない）。cache の lock の外で、読みの lease の中で行い、lease は返してから戻る。
        /// 隔離は installer が修理の所有と削除の lease の中で判定し直してから行う。
        /// </summary>
        internal ContentEntryJudgement JudgeInstalled(string contentSet, string revision, string digest)
            => Normalize(() => ClassifyInstalledUnsafe(contentSet, revision, digest, verifyContent: true, takeReadLease: true));

        /// <summary>
        /// 到着点・再利用の判定（HANDOFF CONTENT_CACHE_LOCK の A1-1 (b')・A1-5）: 読みの lease を先に取り、その中で cache の lock の外で全 hash する。
        /// 正常なら lease を持ったまま返す（呼び手が返す）。正常でなければ lease を返してから戻る。entry が無ければ判定は null。
        /// <para>
        /// 読みの lease が別の削除の lease で拒まれた時は、transaction を持たずに待つ: 同じ identity の生きている予約（修理の所有）が在れば
        /// その持ち主が外れるまで待って観測し直し（合流）、無ければ上限まで取消を見ながら取り直す。上限を超えたら <see cref="ContentDeliveryFailureCode.Busy"/>。
        /// </para>
        /// </summary>
        internal async Task<(ContentEntryJudgement? Judgement, IDisposable? Lease)> JudgeLeasedAsync(string contentSet, string revision, string? digest,
            CancellationToken cancellationToken)
        {
            var root = RevisionRoot(contentSet, revision);
            ContentCacheWaiter? waiter = null;
            try
            {
                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (!Directory.Exists(root)) return (null, null);
                    IDisposable lease;
                    try { lease = ContentRevisionGate.AcquireRead(revision, SupportedTarget, System.IO.Path.Combine(root, "content")); }
                    catch (ContentDirectoryException ex) when (ex.Code is ContentDirectoryFailureCode.DeletionInProgress or ContentDirectoryFailureCode.RevisionBusy)
                    {
                        var owner = Execute(() => StagingCensusUnsafe()?.LiveFor(contentSet, revision)?.LockPath);
                        if (owner != null)
                        {
                            await WaitForReleaseAsync(owner, cancellationToken);
                            continue;
                        }
                        waiter ??= WaitingOrDefault.Begin(ContentCacheWaitKind.LeaseConflict, bounded: true);
                        if (waiter.Expired)
                            throw new ContentDeliveryException(ContentDeliveryFailureCode.Busy,
                                "The installed " + revision + " is being deleted by another operation beyond the wait limit.", ex);
                        await waiter.PauseAsync(cancellationToken);
                        continue;
                    }
                    catch (ContentDirectoryException ex)
                    {
                        throw new ContentDeliveryException(ContentDeliveryFailureCode.LockUnavailable, "Revision lease is unavailable.", ex);
                    }
                    try
                    {
                        var judgement = ClassifyInstalledUnsafe(contentSet, revision, digest, verifyContent: true, takeReadLease: false);
                        if (judgement.Verdict == ContentCacheVerdict.Valid) return (judgement, lease);
                        lease.Dispose();
                        return (judgement, null);
                    }
                    catch
                    {
                        lease.Dispose();
                        throw;
                    }
                }
            }
            finally { waiter?.Dispose(); }
        }

        /// <summary>
        /// 同じ identity の予約の生存の file が外れるまで待つ（上限を置かない。先の取得の取得元の読みは長くなりうるので、上限で切ると同時の取得が
        /// 両方は終わらない。止める形は後続の S4-4b-10）。生存を判定できなくなった時も待ちを終える（呼び手が admission からやり直す）。
        /// </summary>
        internal async Task WaitForReleaseAsync(string lockPath, CancellationToken cancellationToken)
        {
            using var waiter = WaitingOrDefault.Begin(ContentCacheWaitKind.SameIdentity, bounded: false);
            while (ContentStagingReservation.Probe(lockPath) == ContentReservationLiveness.Live)
                await waiter.PauseAsync(cancellationToken);
        }

        /// <summary>この store の待ち方。null なら process の口（<see cref="ContentCacheLock.Waiting"/>）。test だけが設定する。</summary>
        internal ContentCacheWaiting? Waiting { get; set; }

        internal ContentCacheWaiting WaitingOrDefault => Waiting ?? ContentCacheLock.Waiting;

        internal string RevisionRoot(string set, string revision)
        {
            if (!ContentManifestValidation.Segment(set) || !ContentManifestValidation.Segment(revision))
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Invalid cache identity segment.");
            return System.IO.Path.Combine(_root, "installed", set, revision);
        }

        /// <summary>cache root の transaction を取る（上限まで待つ。<see cref="ContentCacheLock"/>）。区間の中で await しない。</summary>
        internal IDisposable AcquireTransaction() => ContentCacheLock.Acquire(_root, WaitingOrDefault);

        /// <summary>短い区間を 1 つ走らせる（transaction を取り、失敗を cache の失敗の code に写す）。</summary>
        internal T Execute<T>(Func<T> operation, CancellationToken cancellationToken = default)
            => Normalize(() => ContentCacheLock.Run(_root, operation, WaitingOrDefault, cancellationToken));

        /// <summary>区間の番号を受ける形（admission の口が区間の番号を test へ渡す）。lock の待ちは呼び手の取消で打ち切る。</summary>
        internal T Execute<T>(Func<long, T> operation, CancellationToken cancellationToken = default)
            => Normalize(() => ContentCacheLock.Run(_root, operation, WaitingOrDefault, cancellationToken));

        // 失敗を cache の失敗の code に写す（lock を取らない操作にも同じ写しを使う）。
        private T Normalize<T>(Func<T> operation)
        {
            try { return operation(); }
            catch (ContentDeliveryException) { throw; }
            catch (ContentDirectoryException ex)
            {
                var busy = ex.Code is ContentDirectoryFailureCode.RevisionBusy or ContentDirectoryFailureCode.DeletionInProgress;
                throw new ContentDeliveryException(busy ? ContentDeliveryFailureCode.Busy : ContentDeliveryFailureCode.LockUnavailable,
                    "Revision lease is unavailable.", ex);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or OverflowException)
            {
                throw new ContentDeliveryException(ContentDeliveryFailureCode.IoFailure, "Content cache operation failed.", ex);
            }
        }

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

        /// <summary>
        /// 片付け（sweep の全ての段）の後に、<paramref name="budgetBytes"/> に入るまで通常の追い出しを行う。<c>long.MaxValue</c> なら片付けだけ。
        /// 有効な根が守る entry と使用中の entry は消さない。目標は明示の値で、予算の記録（<see cref="SetBudget"/>）に依らない。
        /// 目標に届かなくても候補を順に回収し、届かなければ回収の後に <see cref="ContentDeliveryFailureCode.BudgetUnsatisfied"/> を投げる
        /// （「できるだけ返す」操作なので、入るかの事前の確認は掛けない）。削除の結果の <c>Reason</c> は消した entry の分類を含む。
        /// </summary>
        public IReadOnlyList<ContentDeleteResult> Evict(long budgetBytes)
            => Execute<IReadOnlyList<ContentDeleteResult>>(() => MakeRoom(0, budgetBytes, null, null, ContentAcquisitionIntent.Demand, useRecordedBudget: false));

        // protectedRevisions は同じ contentSet の revision で、今回の対象と同じく追い出さない（単位の取得が、同じ組の先に入れた単位を守る）。
        // この 1 回の容量の確保にだけ効き、永続しない。intent が先読みなら installed を変えない（MakeRoom）。
        internal void EnsureCapacityUnsafe(long requestedBytes, long budgetBytes, string requestedSet, string requestedRevision,
            IEnumerable<string>? protectedRevisions = null, ContentAcquisitionIntent intent = ContentAcquisitionIntent.Demand)
            => MakeRoom(requestedBytes, budgetBytes, requestedSet + "\n" + requestedRevision,
                (protectedRevisions ?? Array.Empty<string>()).Select(x => requestedSet + "\n" + x), intent);

        /// <summary>
        /// 容量の確保: 片付け → 保持の記録を読む → 保護（今回の対象・保護の列・有効な根）→ 候補と順 → 入るかの確認 → 追い出し。
        /// </summary>
        /// <param name="budgetBytes">呼び手の予算。<paramref name="useRecordedBudget"/> が真で予算の記録が正常に読めた時は、記録の値を使う。</param>
        /// <param name="intent">
        /// 先読み（<see cref="ContentAcquisitionIntent.Speculative"/>）なら installed の content を 1 つも消さず（追い出しも、sweep の (3)(4)(5) もしない。
        /// 根の記録も読まない）、staging と tombstone の片付けだけを行い、予算に収まらなければ <see cref="ContentDeliveryFailureCode.BudgetUnsatisfied"/> を投げる。
        /// </param>
        private List<ContentDeleteResult> MakeRoom(long requestedBytes, long budgetBytes, string? requestedKey,
            IEnumerable<string>? protectedKeys, ContentAcquisitionIntent intent = ContentAcquisitionIntent.Demand, bool useRecordedBudget = true)
        {
            if (requestedBytes < 0 || budgetBytes < 0)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.BudgetUnsatisfied, "Disk budget cannot be negative.");
            var demand = intent == ContentAcquisitionIntent.Demand;
            var results = new List<ContentDeleteResult>();
            try
            {
                SweepUnsafe(results, demand ? SweepStages.All : SweepStages.Leftovers);
                var retention = ReadRetentionUnsafe(readRoots: demand);
                var budget = useRecordedBudget && retention.BudgetBytes is long recorded ? recorded : budgetBytes;
                var pins = new HashSet<string>(StringComparer.Ordinal);
                if (requestedKey != null) pins.Add(requestedKey);
                foreach (var key in protectedKeys ?? Array.Empty<string>()) pins.Add(key);
                var snapshot = InspectCore(retention);
                // 使用量は生きている予約の bytes を含む（書き込み中の別の install の分を同じ空きとして数えない）。
                var usage = MeasureManagedUsage();
                // 新しい bytes の予約は、未知の量を 0 として行わない（I6。使用量の分からない予約が在る時も）。片付けの段はもう走っている。
                if (!usage.Complete && requestedBytes > 0)
                    throw WithResults(new ContentDeliveryException(ContentDeliveryFailureCode.UsageUnknown,
                        "Part of the cache could not be measured, so new bytes are not reserved."), results);
                long required;
                try { required = checked(usage.Bytes + requestedBytes); }
                catch (OverflowException ex)
                {
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.BudgetUnsatisfied, "Cache byte total overflowed.", ex,
                        long.MaxValue, budget);
                }
                // 根の記録が読めない時（判定できない・別の版）は、その回の確保で正常な entry を 1 つも追い出さない（S4-3c-2 の I8）。
                var candidates = !demand || retention.RootsUnreadable || !usage.Complete ? Array.Empty<ContentCacheEntry>()
                    : ContentEvictionPolicy.Order(snapshot.Entries.Where(x => IsCandidate(x, pins)));
                // 入るかの確認（I2）: 新しい bytes を予約する確保は、回収できる量を全て回収しても入らなければ、何も追い出さずに失敗する。
                // 要求の bytes が 0 の Evict には掛けない（候補にならない bytes が少しでも在る cache で、1 件も消さなくなる）。
                if (requestedBytes > 0 && required > budget && required - ReclaimableUnsafe(candidates) > budget)
                    throw WithHolders(WithResults(new ContentDeliveryException(ContentDeliveryFailureCode.BudgetUnsatisfied,
                        "The request does not fit even after reclaiming every candidate; nothing was evicted.", requiredBytes: required, availableBytes: budget),
                        results), snapshot.Entries, pins, retention, results);
                foreach (var entry in candidates)
                {
                    if (required <= budget) break;
                    results.Add(EvictEntry(entry));
                    // 物理削除が部分失敗した場合にも、tombstone の残量を含む実 bytes で再計算する。
                    usage = MeasureManagedUsage();
                    if (!usage.Complete) break;
                    required = checked(usage.Bytes + requestedBytes);
                }
                if (required > budget)
                    throw WithHolders(WithResults(new ContentDeliveryException(ContentDeliveryFailureCode.BudgetUnsatisfied,
                        "Protected, busy, or undeletable content prevents the requested budget.", requiredBytes: required, availableBytes: budget), results),
                        snapshot.Entries, pins, retention, results);
                if (demand) PruneUsageRowsUnsafe(snapshot.Entries);
                return results;
            }
            finally { WriteLastSweep(results); }
        }

        private static bool IsCandidate(ContentCacheEntry entry, ISet<string> pins)
            => entry.RootOwners.Count == 0 && !pins.Contains(entry.ContentSet + "\n" + entry.Revision);

        /// <summary>
        /// 単位の組の確認（I2）: 組の最初の単位を入れる前に、組の下限の bytes が、回収できる量を全て回収すれば入るかを確かめる。追い出さない。
        /// 自分の transaction を取り、要求の確保と同じ片付けを走らせ（<c>last-sweep.json</c> は今どおり書かれる）、片付けの後の状態から数える。
        /// 組の下限は、正常に installed でない単位（receipt の digest と target が索引と合わない・無い）の content の bytes の和に、
        /// <paramref name="indexBytes"/>（索引の写しを置く入口だけが渡す）の予約（<see cref="WriteRevisionIndex"/> と同じ規則: 同じ bytes の写しが在れば 0。その時は写しが残る前提なので、その写しを回収できる量に数えない）を足した値。
        /// 単位ごとの manifest・receipt・marker と単位の記録の写しは取る前に分からないので入れない（それで足りない組は途中で失敗し、巻き戻さない）。
        /// 入らなければ <see cref="ContentDeliveryFailureCode.BudgetUnsatisfied"/>（容量の持ち主つき）を投げる。予約が 0 なら確かめない。
        /// </summary>
        internal void CheckDemandFits(string contentSet, string revision, IReadOnlyList<ContentDemandUnit> units, byte[]? indexBytes, long budgetBytes,
            IEnumerable<string> protectedRevisions) => Execute(() =>
        {
            var results = new List<ContentDeleteResult>();
            try
            {
                SweepUnsafe(results, SweepStages.All);
                var retention = ReadRetentionUnsafe(readRoots: true);
                var budget = retention.BudgetBytes ?? budgetBytes;
                long requested = 0;
                // 合流の credit: 同じ単位の identity・digest・target の生きている転送の予約（容量を確保済み）が在る単位は、その bytes が使用量の予約に
                // 既に入っていて単位の取得は合流するので、要求に足さない。死んだ・判定できない・digest の違う予約と修理の所有には与えない。
                // 合流した先の取得が失敗した時は、その単位の実の install の admission が予算を確かめ直す（ここは下限の事前の確かめ）。
                var census = StagingCensusUnsafe();
                foreach (var unit in units)
                    if (!UnitInstalledUnsafe(contentSet, unit) && !JoinableTransfer(census, contentSet, unit))
                        requested = checked(requested + unit.ContentBytes);
                // 同じ bytes の写しが在る時は予約を 0 と数える。その写しは残る前提なので、回収できる量にも数えない（ReclaimableUnsafe の keptCopy）。
                var keepsCopy = indexBytes != null && SameIndexCopyUnsafe(contentSet, revision, indexBytes);
                if (indexBytes != null && !keepsCopy) requested = checked(requested + indexBytes.LongLength);
                if (requested == 0) return true;
                var usage = MeasureManagedUsage();
                // 測れない部分が在る時は確かめない（単位の確保が UsageUnknown で、何も追い出さずに失敗する）。
                if (!usage.Complete) return true;
                var pins = new HashSet<string>(units.Select(x => contentSet + "\n" + x.Identity)
                    .Concat(protectedRevisions.Select(x => contentSet + "\n" + x)), StringComparer.Ordinal);
                var snapshot = InspectCore(retention);
                var candidates = retention.RootsUnreadable ? Array.Empty<ContentCacheEntry>()
                    : snapshot.Entries.Where(x => IsCandidate(x, pins)).ToArray();
                var required = checked(usage.Bytes + requested);
                if (required > budget && required - ReclaimableUnsafe(candidates, keepsCopy ? (contentSet, revision) : null) > budget)
                    throw WithHolders(new ContentDeliveryException(ContentDeliveryFailureCode.BudgetUnsatisfied,
                        "The unit set does not fit even after reclaiming every candidate; nothing was evicted.", requiredBytes: required, availableBytes: budget),
                        snapshot.Entries, pins, retention, results);
                return true;
            }
            finally { WriteLastSweep(results); }
        });

        private static bool JoinableTransfer(ContentStagingCensus? census, string contentSet, ContentDemandUnit unit)
            => census != null && census.Groups.Any(x => x.Known && x.Record!.IsTransfer && x.Record.contentSet == contentSet
                && x.Record.revision == unit.Identity && x.Record.digest == unit.ManifestSha256 && x.Record.target == unit.Target);

        // 単位が正常に installed か（ReadUnitStates と同じ規則: receipt の digest と target が索引と合う。名前の在否では数えない）。
        private bool UnitInstalledUnsafe(string set, ContentDemandUnit unit)
        {
            var root = RevisionRoot(set, unit.Identity);
            if (!Directory.Exists(root)) return false;
            try
            {
                var receipt = ContentDeliveryFiles.ReadJson<ContentInstallReceipt>(System.IO.Path.Combine(root, "receipt.json"));
                ValidateReceipt(receipt, set, unit.Identity);
                return string.Equals(receipt.manifestSha256, unit.ManifestSha256, StringComparison.Ordinal)
                       && string.Equals(receipt.target, unit.Target, StringComparison.Ordinal);
            }
            catch (ContentDeliveryException) { return false; }
        }

        private static ContentDeliveryException WithResults(ContentDeliveryException failure, List<ContentDeleteResult> results)
        {
            failure.Data["DeletionResults"] = results.ToArray();
            return failure;
        }

        // 失敗の Data に容量の持ち主（この確保の後も残る正常な entry と、書き込み中の予約と、残る理由）を入れる。
        private ContentDeliveryException WithHolders(ContentDeliveryException failure, IReadOnlyList<ContentCacheEntry> entries, ISet<string> pins,
            RetentionState retention, IReadOnlyList<ContentDeleteResult> results)
        {
            var reservations = StagingCensusUnsafe()?.Groups.Where(x => x.Known && x.Record!.IsTransfer).Select(x => x.Record!).ToArray();
            failure.Data[ContentCapacityHolder.DataKey] = ContentEvictionPolicy.Holders(entries, pins, retention.RootsUnreadable, results, reservations);
            return failure;
        }

        // 通常の追い出しの 1 件。削除の lease の下で receipt が候補を選んだ時と同じことと、削除の前の安全の確認（reparse point を含まない、
        // root の包含、名前が Segment を通る）を確かめる。計測の walk が 0 と数えた link を削除の許可にしない。
        private ContentDeleteResult EvictEntry(ContentCacheEntry entry)
        {
            var relative = Relative(entry.RevisionRoot);
            if (!ContentRevisionGate.TryAcquireDelete(entry.Revision, entry.Target, System.IO.Path.Combine(entry.RevisionRoot, "content"),
                    out var lease, out var rejection))
                return Rejected(entry.Revision, rejection, ContentCacheArea.Installed, entry.ContentSet, relative);
            try
            {
                if (!SafeToDelete(entry.RevisionRoot, out var unsafeReason))
                    return new ContentDeleteResult(ContentDeleteStatus.Undetermined, entry.Revision, unsafeReason, ContentCacheArea.Installed, entry.ContentSet, relative);
                var receipt = ContentDeliveryFiles.ReadJson<ContentInstallReceipt>(System.IO.Path.Combine(entry.RevisionRoot, "receipt.json"));
                ValidateReceipt(receipt, entry.ContentSet, entry.Revision);
                if (receipt.target != entry.Target || receipt.manifestSha256 != entry.ManifestSha256)
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.InstallConflict, "Receipt changed after candidate selection.");
                DeleteEntry(entry.RevisionRoot, entry.ContentSet, entry.Revision, entry.ManifestSha256);
                var result = new ContentDeleteResult(ContentDeleteStatus.Deleted, entry.Revision, "Evicted (" + entry.Class + ").",
                    ContentCacheArea.Installed, entry.ContentSet, relative);
                // 単位の revision の最後の単位なら、同じ transaction の中で索引の写しも消す。消せなかった写しは次の片付けの (4) が続ける
                // （写しは使用量に数え続けるので、次の確保の計算からは外れない）。
                try { RemoveRevisionIndexIfLastUnitUnsafe(entry.ContentSet, entry.Revision); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* (4) が回収する */ }
                ForgetUsageRowUnsafe(entry.ContentSet, entry.Revision);
                return result;
            }
            catch (Exception ex)
            {
                return new ContentDeleteResult(ContentDeleteStatus.DeleteFailed, entry.Revision, ex.Message, ContentCacheArea.Installed, entry.ContentSet, relative);
            }
            finally { lease!.Dispose(); }
        }

        private static ContentDeleteResult Rejected(string key, ContentDirectoryFailureCode rejection, ContentCacheArea area, string contentSet, string path)
        {
            var status = rejection is ContentDirectoryFailureCode.RevisionBusy or ContentDirectoryFailureCode.DeletionInProgress
                or ContentDirectoryFailureCode.PathInUse ? ContentDeleteStatus.DeferredBusy : ContentDeleteStatus.DeleteFailed;
            return new ContentDeleteResult(status, key, rejection.ToString(), area, contentSet, path);
        }

        /// <summary>
        /// <c>control/</c> の記録が在るか: 親の列挙に名前が在れば真、列挙に成功して名前が無ければ偽、列挙できなければ null（判定できない）。
        /// <see cref="File.Exists(string)"/> は使わない: 権限が足りない・属性が読めない時も偽を返すので、在るが読めない記録を「記録なし」と読む。
        /// </summary>
        private static bool? ControlRecordPresence(string directory, string name)
        {
            try { return !ContentCacheDamage.AbsentByListing(directory, name); }
            catch (Exception ex) when (ex is not OutOfMemoryException) { return null; }
        }

        // control/ の記録を一時 file から置き換える（途中で落ちた一時 file は sweep の (5) が消す）。
        private void ReplaceControlFile<T>(string name, T value)
        {
            var path = System.IO.Path.Combine(_root, "control", name);
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                ContentDeliveryFiles.WriteJson(temporary, value);
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        private static bool SamePath(string left, string right)
            => string.Equals(System.IO.Path.GetFullPath(left).TrimEnd(System.IO.Path.DirectorySeparatorChar),
                System.IO.Path.GetFullPath(right).TrimEnd(System.IO.Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);

        // receipt の値の判定は ContentCacheDamage の 1 か所に置き、ここは「正しい receipt でなければ投げる」だけにする。
        private static void ValidateReceipt(ContentInstallReceipt receipt, string set, string revision)
        {
            if (ContentCacheDamage.ClassifyReceipt(receipt, set, revision) != ContentCacheVerdict.Valid)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Installed receipt is semantically invalid.");
        }

        private string Relative(string path)
        {
            var full = System.IO.Path.GetFullPath(path);
            return full.StartsWith(_root + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                ? full.Substring(_root.Length + 1).Replace('\\', '/') : full;
        }

        [Serializable]
        private sealed class Tombstone
        {
            public int version;
            public string cacheRoot = "";
            public string revisionRoot = "";
            public string contentPath = "";
            public string contentSet = "";
            public string revision = "";
            public string target = "";
            // 隔離した entry の digest は分からないことがある（壊れた receipt）。空を許し、片付けの所有の確認には使わない。
            public string digest = "";
        }
    }
}
