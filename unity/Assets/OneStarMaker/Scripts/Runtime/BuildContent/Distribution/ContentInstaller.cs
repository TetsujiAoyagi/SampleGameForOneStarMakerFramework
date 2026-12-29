#nullable enable
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>install の切れ目（test だけが使う口の引数）。</summary>
    internal enum ContentInstallPoint
    {
        /// <summary>admission の区間を出た後・取得元の content の読みの前（staging の path）。</summary>
        Admitted,
        /// <summary>staging の全 hash の後・公開の段の前（staging の path）。</summary>
        Verified,
    }

    /// <summary>
    /// test だけが使う install の口（<see cref="ContentCacheStore.InstallHooks"/>）。製品は設定しない。
    /// 口は止める・失敗を注入する・区間の番号を見るためにあり、install の規則を変えない。
    /// </summary>
    internal sealed class ContentInstallHooks
    {
        /// <summary>admission の区間の中、容量の確保の後・予約の作成の前に、区間の番号で呼ぶ。</summary>
        internal Action<long>? CapacityReserved { get; set; }
        /// <summary>admission の区間の中、生存の file の作成の後・staging の directory の作成の前に、区間の番号と staging の path で呼ぶ。</summary>
        internal Action<long, string>? LivenessCreated { get; set; }
        /// <summary>予約の記録を書く直前に記録の path で呼ぶ（投げると記録の書き込みの失敗になる）。</summary>
        internal Action<string>? RecordWriting { get; set; }
        /// <summary>公開の後に予約の記録を消す直前に呼ぶ（投げると記録の削除の失敗になる）。</summary>
        internal Action<string>? RecordDeleting { get; set; }
        /// <summary>install の切れ目で呼ぶ（lock の外）。</summary>
        internal Action<ContentInstallPoint, string>? Point { get; set; }
        /// <summary>修理の削除の lease の中の判定のやり直しの結果を差し替える（null は「不在」）。</summary>
        internal Func<ContentEntryJudgement?, ContentEntryJudgement?>? RepairJudgement { get; set; }
    }

    /// <summary>
    /// install の結果と、検証した entry の読みの lease（成功の時だけ）。lease は呼び手が返す（<see cref="Dispose"/> は何度呼んでもよい）。
    /// lease は公開の型の欄に載せず、この internal の包みで運ぶ。
    /// </summary>
    internal sealed class ContentInstallLeased : IDisposable
    {
        private IDisposable? _lease;
        internal ContentInstallLeased(ContentInstallResult result, IDisposable? lease) { Result = result; _lease = lease; }
        internal ContentInstallResult Result { get; }
        /// <summary>lease の持ち主を呼び手へ移す（以後この包みの Dispose は返さない）。</summary>
        internal IDisposable? TakeLease() => Interlocked.Exchange(ref _lease, null);
        public void Dispose() => Interlocked.Exchange(ref _lease, null)?.Dispose();
    }

    /// <summary>
    /// 一回の取得、検証、公開を所有し、成功時だけ immutable revision を可視化する（HANDOFF CONTENT_CACHE_LOCK の A1-1）。
    /// <para>
    /// 段: (0) lock の前に取得元から <c>transport.json</c> を読んで検証し、予約の bytes を決める。(a) admission（1 つの短い区間）: 同じ identity の
    /// 生きている予約を見て合流するか、final が在れば再利用へ、無ければ片付け・容量の確保・予約の作成（生存の file → 記録 → staging の directory）を
    /// lock を返さずに続けて行う。(b) 転送（lock の外、生存の file を持ったまま）: 取得元の content の読みと staging の書き込み、全ての出力を閉じた後の
    /// staging の全 hash。(c) 公開（短い区間）: final が無いことの確認、final の読みの lease、rename、利用の記録、予約の記録の削除と生存の file の
    /// 解放。(b') 再利用: final の entry を lock の外で読みの lease の中で全 hash する。
    /// </para>
    /// <para>
    /// 予約の bytes は公開した後の entry の大きさ（content の file の size の和 + <c>transport.json</c> + 受領の印 + 置き場の印）で、余りを足さない。
    /// 取得元の I/O と全 hash の間は cache の lock を握らないので、同じ cache root の観測・別の取得・回収はその間も進む。
    /// </para>
    /// </summary>
    public sealed class ContentInstaller
    {
        private readonly ContentCacheStore _store;
        public ContentInstaller(ContentCacheStore store) => _store = store ?? throw new ArgumentNullException(nameof(store));

        public async Task<ContentInstallResult> InstallAsync(ContentInstallRequest request,
            IContentArtifactSource source, CancellationToken cancellationToken)
        {
            // 公開の口は lease を結果を返す前に自分で返す（今の寿命）。
            using var leased = await InstallLeasedAsync(request, source, cancellationToken);
            return leased.Result;
        }

        /// <summary>install して、検証した entry（公開した entry か再利用した entry）の読みの lease を持ったまま返す。</summary>
        internal async Task<ContentInstallLeased> InstallLeasedAsync(ContentInstallRequest request,
            IContentArtifactSource source, CancellationToken cancellationToken)
        {
            try { return await InstallCore(request, source, cancellationToken); }
            catch (OperationCanceledException) { throw; }
            catch (ContentDeliveryException) { throw; }
            catch (ContentDirectoryException ex)
            {
                var busy = ex.Code is ContentDirectoryFailureCode.RevisionBusy or ContentDirectoryFailureCode.DeletionInProgress;
                throw new ContentDeliveryException(busy ? ContentDeliveryFailureCode.Busy : ContentDeliveryFailureCode.LockUnavailable,
                    "Install revision lease is unavailable.", ex);
            }
            catch (OverflowException ex)
            {
                throw new ContentDeliveryException(ContentDeliveryFailureCode.BudgetUnsatisfied, "Install size overflowed.", ex);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                throw new ContentDeliveryException(ContentDeliveryFailureCode.IoFailure, "Content install I/O failed.", ex);
            }
        }

        // 1 回の install の値（(0) で決めて、admission・転送・公開が使う）。
        private sealed class Plan
        {
            internal ContentInstallRequest Request = null!;
            internal ValidatedContentManifest Manifest = null!;
            internal byte[] ManifestBytes = null!;
            internal string Digest = "";
            internal string Final = "";
            internal string Guid = "";
            internal string Staging = "";
            internal ContentInstallReceipt Receipt = null!;
            internal ContentStagingMarker Marker = null!;
            internal ContentReservationRecord Record = null!;
            internal string? RepairReason;

            // guid と staging の path だけを替える（置き場の印の長さは guid の長さが同じなので変わらず、予約の bytes も変わらない）。
            internal void Renew(string cacheRoot)
            {
                Guid = System.Guid.NewGuid().ToString("N");
                Staging = Path.Combine(cacheRoot, "staging", Guid);
                Marker.stagingRoot = Staging;
            }
        }

        private ContentInstallHooks? Hooks => _store.InstallHooks;

        private async Task<ContentInstallLeased> InstallCore(ContentInstallRequest request, IContentArtifactSource source, CancellationToken cancellationToken)
        {
            // ─── (0) lock の前: transport.json の読みと検証、予約の bytes ───
            var plan = await PlanAsync(request, source, cancellationToken);
            for (var attempt = 0; ; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                // やり直す時は新しい guid の予約にする（前の予約の物が片付けに残っていても名前が当たらない）。
                if (attempt != 0) plan.Renew(_store.RootPath);
                // ─── (a) admission ───
                var admission = Admit(plan, cancellationToken);
                if (admission.JoinLock != null)
                {
                    // 同じ identity の生きている予約: lock の外で持ち主が外れるまで待ち、admission からやり直す（合流した側も自分で全 hash する）。
                    await _store.WaitForReleaseAsync(admission.JoinLock, cancellationToken);
                    continue;
                }
                if (admission.Reservation == null)
                {
                    // ─── (b') final が在る: 再利用の判定（修理を含む） ───
                    var reuse = await ReuseAsync(plan, cancellationToken);
                    if (reuse.Done != null) return reuse.Done;
                    if (reuse.Transfer == null) continue;
                    admission.Reservation = reuse.Transfer;
                }
                var done = await TransferAndPublish(plan, admission.Reservation, source, cancellationToken);
                if (done != null) return done;
            }
        }

        private async Task<Plan> PlanAsync(ContentInstallRequest request, IContentArtifactSource source, CancellationToken cancellationToken)
        {
            var manifestBytes = await ReadBounded(source, "transport.json", ContentManifestValidation.MaxManifestBytes, cancellationToken);
            var digest = ContentDeliveryFiles.Sha256(manifestBytes);
            ContentTransportManifest dto;
            try
            {
                var json = new UTF8Encoding(false, true).GetString(manifestBytes);
                ContentManifestValidation.ValidateRequiredFields(json);
                dto = JsonUtility.FromJson<ContentTransportManifest>(json) ?? throw new FormatException();
            }
            catch (Exception ex)
            {
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Transport manifest JSON is invalid.", ex);
            }
            var manifest = ContentManifestValidation.Validate(dto, digest, request);
            var guid = Guid.NewGuid().ToString("N");
            var staging = Path.Combine(_store.RootPath, "staging", guid);
            var receipt = new ContentInstallReceipt
            {
                manifestSha256 = digest, contentSet = manifest.ContentSet, revision = manifest.Revision, target = manifest.Target,
                installedUtc = DateTime.UtcNow.ToString("O"),
            };
            var marker = new ContentStagingMarker
            {
                cacheRoot = _store.RootPath, stagingRoot = staging, contentSet = manifest.ContentSet, revision = manifest.Revision,
            };
            // 予約の bytes = 公開した後の entry の大きさ（今の式のまま。余りを足さない）。
            var metadataBytes = checked((long)manifestBytes.Length
                + Encoding.UTF8.GetByteCount(JsonUtility.ToJson(receipt, true))
                + Encoding.UTF8.GetByteCount(JsonUtility.ToJson(marker, true)));
            var reservedBytes = checked(manifest.TotalBytes + metadataBytes);
            return new Plan
            {
                Request = request, Manifest = manifest, ManifestBytes = manifestBytes, Digest = digest,
                Final = _store.RevisionRoot(manifest.ContentSet, manifest.Revision), Guid = guid, Staging = staging, Receipt = receipt, Marker = marker,
                Record = new ContentReservationRecord
                {
                    kind = ContentReservationKinds.Transfer, contentSet = manifest.ContentSet, revision = manifest.Revision, digest = digest,
                    target = manifest.Target, intent = request.Intent.ToString(), bytes = reservedBytes,
                },
            };
        }

        private sealed class Admission
        {
            internal string? JoinLock;
            internal ContentStagingReservation? Reservation;
        }

        // (a) 1 つの短い区間: 同じ identity の生きている予約 → final → 片付け・容量の確保・予約の作成。容量の確保と予約の作成の間で lock を返さない。
        private Admission Admit(Plan plan, CancellationToken cancellationToken) => _store.Execute(section =>
        {
            // digest と target が同じ生きている予約が在れば合流する（同じ identity に digest の違う予約が並んでも、合う物を全件から探す。
            // 組の確認の credit と同じ探索）。合う物が無ければ合流せず、final の確認で今どおり identity の衝突になる。
            var same = _store.StagingCensusUnsafe()?.JoinableFor(plan.Manifest.ContentSet, plan.Manifest.Revision, plan.Digest, plan.Manifest.Target);
            if (same != null) return new Admission { JoinLock = same.LockPath };
            if (Directory.Exists(plan.Final)) return new Admission();
            return new Admission { Reservation = Reserve(plan, plan.Record, section) };
        }, cancellationToken);

        // 片付け・容量の確保・予約の作成（呼び手が transaction を持つ）。書く置き場（staging と final）は容量の確保と作成の前に root の包含と
        // reparse point を確かめる（計測は置き場そのものの junction を 0 bytes と数えるので、確かめないと junction の先へ書く）。
        private ContentStagingReservation Reserve(Plan plan, ContentReservationRecord record, long section)
        {
            _store.RequireWritablePlace(plan.Staging);
            _store.RequireWritablePlace(plan.Final);
            _store.EnsureCapacityUnsafe(record.bytes, plan.Request.DiskBudgetBytes, plan.Manifest.ContentSet, plan.Manifest.Revision,
                plan.Request.ProtectedRevisions, plan.Request.Intent);
            Hooks?.CapacityReserved?.Invoke(section);
            var reservation = ContentStagingReservation.Open(Path.GetDirectoryName(plan.Staging)!, plan.Guid);
            try
            {
                Hooks?.RecordWriting?.Invoke(reservation.RecordPath);
                reservation.WriteRecord(record);
                Hooks?.LivenessCreated?.Invoke(section, reservation.DirectoryPath);
                if (record.IsTransfer) reservation.CreateDirectory();
                return reservation;
            }
            catch (Exception ex)
            {
                // 記録の書き込みの失敗は admission の失敗。生存の file を閉じて返す（残りは死んだ予約としてごみになる）。
                reservation.Abandon();
                throw ex is ContentDeliveryException ? ex
                    : new ContentDeliveryException(ContentDeliveryFailureCode.IoFailure, "The install reservation could not be written.", ex);
            }
        }

        private sealed class Reuse
        {
            internal ContentInstallLeased? Done;
            internal ContentStagingReservation? Transfer;
        }

        // (b') final を lock の外で読みの lease の中で全 hash する。正常なら利用の記録を短い区間で書いて再利用、確定した破損で installed を
        // 変えてよい取得なら修理（A1-9）、entry が無くなっていれば admission からやり直す、それ以外は今どおり失敗。
        private async Task<Reuse> ReuseAsync(Plan plan, CancellationToken cancellationToken)
        {
            var (judgement, lease) = await _store.JudgeLeasedAsync(plan.Manifest.ContentSet, plan.Manifest.Revision, plan.Digest, cancellationToken);
            if (judgement == null) return new Reuse();
            if (judgement.Verdict == ContentCacheVerdict.Valid)
            {
                try
                {
                    var result = new ContentInstallResult(plan.Final, Path.Combine(plan.Final, "content"), plan.Manifest, true)
                    {
                        Repaired = plan.RepairReason != null, RepairReason = plan.RepairReason ?? string.Empty,
                        // 再利用も取得が entry に着いた時点（要求なら利用済みと新しい番号、先読みなら変えない）。失敗は結果を変えない。
                        UsageRecord = NoteUse(plan, judgement.Receipt!.installedUtc, published: false),
                    };
                    return new Reuse { Done = new ContentInstallLeased(result, lease) };
                }
                catch
                {
                    lease!.Dispose();
                    throw;
                }
            }
            if (judgement.Verdict != ContentCacheVerdict.Confirmed || plan.Request.Intent != ContentAcquisitionIntent.Demand || plan.RepairReason != null)
                throw judgement.ToException(ContentDeliveryFailureCode.InstallConflict);
            return await RepairAsync(plan, judgement, cancellationToken);
        }

        private ContentUsageRecordOutcome NoteUse(Plan plan, string mark, bool published)
        {
            try { return _store.Execute(() => _store.NoteUseUnsafe(plan.Manifest.ContentSet, plan.Manifest.Revision, mark, plan.Request.Intent, published)); }
            catch (ContentDeliveryException) { return ContentUsageRecordOutcome.Failed; }
        }

        // 修理（HANDOFF CONTENT_CACHE_LOCK の A1-9）: 同じ identity の取得を修理の所有（予約の bytes 0、容量を持たない）で 1 つに決め、所有を持った
        // install だけが削除の lease を取り、lease の中・lock の外で判定をやり直す。lease の競合は transaction を持たずに上限まで待ち、上限で所有を
        // 返して Busy（entry は消さない。1 回の install の中で繰り返さない）。容量の確保は隔離の後で、壊れた entry と取り直しの bytes を同時に数えない。
        private async Task<Reuse> RepairAsync(Plan plan, ContentEntryJudgement first, CancellationToken cancellationToken)
        {
            var set = plan.Manifest.ContentSet;
            var revision = plan.Manifest.Revision;
            var ownership = _store.Execute(section =>
            {
                var same = _store.StagingCensusUnsafe()?.LiveFor(set, revision);
                if (same != null) return (Join: same.LockPath, Owner: (ContentStagingReservation?)null);
                var record = new ContentReservationRecord
                {
                    kind = ContentReservationKinds.Repair, contentSet = set, revision = revision, digest = plan.Digest, target = plan.Manifest.Target,
                    intent = plan.Request.Intent.ToString(), bytes = 0,
                };
                var owner = ContentStagingReservation.Open(Path.GetDirectoryName(plan.Staging)!, plan.Guid);
                try
                {
                    Hooks?.RecordWriting?.Invoke(owner.RecordPath);
                    owner.WriteRecord(record);
                }
                catch (Exception ex)
                {
                    owner.Abandon();
                    throw ex is ContentDeliveryException ? ex
                        : new ContentDeliveryException(ContentDeliveryFailureCode.IoFailure, "The repair ownership could not be written.", ex);
                }
                return (Join: (string?)null, Owner: (ContentStagingReservation?)owner);
            });
            if (ownership.Join != null)
            {
                await _store.WaitForReleaseAsync(ownership.Join, cancellationToken);
                return new Reuse();
            }
            var owner = ownership.Owner!;
            var keep = false;
            try
            {
                var content = Path.Combine(plan.Final, "content");
                ContentDeletionLease? deletion;
                ContentCacheWaiter? waiter = null;
                try
                {
                    while (!ContentRevisionGate.TryAcquireDelete(revision, plan.Manifest.Target, content, out deletion, out var rejection))
                    {
                        if (rejection is not (ContentDirectoryFailureCode.RevisionBusy or ContentDirectoryFailureCode.DeletionInProgress
                            or ContentDirectoryFailureCode.PathInUse))
                            throw new ContentDeliveryException(ContentDeliveryFailureCode.LockUnavailable,
                                "The damaged install of " + revision + " could not be locked for repair: " + rejection);
                        waiter ??= _store.WaitingOrDefault.Begin(ContentCacheWaitKind.LeaseConflict, bounded: true);
                        if (waiter.Expired)
                            throw new ContentDeliveryException(ContentDeliveryFailureCode.Busy,
                                "The damaged install of " + revision + " is in use beyond the wait limit; it was not quarantined (" + rejection + ").");
                        await waiter.PauseAsync(cancellationToken);
                    }
                }
                finally { waiter?.Dispose(); }

                ContentEntryJudgement? again;
                var events = ContentCacheLog.Begin("Repair");
                try
                {
                    _store.QuarantineLeaseAcquired?.Invoke(plan.Final);
                    // 古い判定を削除の許可にしない。lease の中でやり直した判定（全 hash を含む）で分ける。
                    again = Directory.Exists(plan.Final)
                        ? _store.ClassifyInstalledUnsafe(set, revision, plan.Digest, verifyContent: true, takeReadLease: false)
                        : null;
                    if (Hooks?.RepairJudgement != null) again = Hooks.RepairJudgement(again);
                    if (again != null)
                    {
                        if (again.Verdict == ContentCacheVerdict.Valid) return new Reuse();
                        if (again.Verdict != ContentCacheVerdict.Confirmed) throw again.ToException(ContentDeliveryFailureCode.InstallConflict);
                        var damagedDigest = again.Receipt?.manifestSha256 ?? string.Empty;
                        var quarantine = _store.Execute(section => _store.QuarantineHeldUnsafe(set, revision, damagedDigest, "Quarantined.", section,
                            auditReason: again.Reason));
                        if (Directory.Exists(plan.Final))
                            throw new ContentDeliveryException(quarantine.Status == ContentDeleteStatus.DeferredBusy
                                    ? ContentDeliveryFailureCode.Busy : ContentDeliveryFailureCode.InstallConflict,
                                "The damaged install of " + revision + " could not be quarantined: " + quarantine.Reason);
                        plan.RepairReason = first.Reason + " (" + quarantine.Status + ": " + quarantine.Reason + ")";
                    }
                }
                finally
                {
                    deletion!.Dispose();
                    events?.Dispose();
                }

                // 隔離した（または別の操作が消した）後、同じ所有のまま容量を実の使用量で確保し、記録を転送の予約に置き換えて転送へ進む。
                try
                {
                    _store.Execute(section =>
                    {
                        _store.RequireWritablePlace(plan.Staging);
                        _store.RequireWritablePlace(plan.Final);
                        _store.EnsureCapacityUnsafe(plan.Record.bytes, plan.Request.DiskBudgetBytes, set, revision, plan.Request.ProtectedRevisions,
                            plan.Request.Intent);
                        Hooks?.CapacityReserved?.Invoke(section);
                        owner.ReplaceRecord(plan.Record);
                        Hooks?.LivenessCreated?.Invoke(section, owner.DirectoryPath);
                        owner.CreateDirectory();
                        return true;
                    });
                }
                catch (Exception ex)
                {
                    NoteRepair(ex, plan.RepairReason);
                    throw;
                }
                keep = true;
                return new Reuse { Transfer = owner };
            }
            finally { if (!keep) owner.Abandon(); }
        }

        // (b) 転送と (c) 公開。失敗・取消の後片付けは、生存の file を持ったまま staging と記録を消し、最後に生存の file を閉じる。
        // null は「admission からやり直す」（公開の前に final が現れ、それが無くなった・合流した時）。
        private async Task<ContentInstallLeased?> TransferAndPublish(Plan plan, ContentStagingReservation reservation, IContentArtifactSource source,
            CancellationToken cancellationToken)
        {
            var staging = reservation.DirectoryPath;
            var published = false;
            try
            {
                Hooks?.Point?.Invoke(ContentInstallPoint.Admitted, staging);
                var content = Path.Combine(staging, "content");
                Directory.CreateDirectory(content);
                ContentDeliveryFiles.WriteJson(Path.Combine(staging, "staging-owner.json"), plan.Marker);
                File.WriteAllBytes(Path.Combine(staging, "transport.json"), plan.ManifestBytes);
                foreach (var file in plan.Manifest.Files)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var path = ContentDeliveryFiles.Resolve(content, file.path);
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    using var input = await source.OpenReadAsync("content/" + file.path, cancellationToken);
                    using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                    await CopyExact(input, output, file.size, cancellationToken);
                }
                // 全ての出力の stream は上の using で閉じている。全 hash はその後。
                ContentDeliveryFiles.VerifyTree(content, plan.Manifest);
                ContentDeliveryFiles.WriteJson(Path.Combine(staging, "receipt.json"), plan.Receipt);
                Hooks?.Point?.Invoke(ContentInstallPoint.Verified, staging);

                // ─── (c) 公開 ───
                // 取消を見る最後の点は最後の file の取得元からの最後の読みで、ここから先の公開の区間と、final が現れた時の再利用の判定は
                // 取消を見ない（13 章「取得元と取得」の取消。最後の点の後の取消は Acquired で終わる）。例外は公開の lease が拒まれて
                // 実際に待っている間だけで、そこでは取消を見て staging と予約を片付ける（A1-1 (c)。待たずに公開できれば取消は見ない）。
                ContentCacheWaiter? waiter = null;
                try
                {
                    while (true)
                    {
                        var step = Publish(plan, reservation, CancellationToken.None);
                        if (step.Lease != null)
                        {
                            published = true;
                            return new ContentInstallLeased(new ContentInstallResult(plan.Final, Path.Combine(plan.Final, "content"), plan.Manifest, false)
                            {
                                Repaired = plan.RepairReason != null, RepairReason = plan.RepairReason ?? string.Empty, UsageRecord = step.Usage,
                            }, step.Lease);
                        }
                        if (step.FinalExists)
                        {
                            // admission の後に final が現れた（同じ identity の合流しない install、古い版の process）。自分の staging を捨てて再利用の判定へ。
                            reservation.Abandon();
                            var reuse = await ReuseAsync(plan, CancellationToken.None);
                            if (reuse.Done != null) return reuse.Done;
                            // 修理へ進んだ時は、その所有のまま転送をやり直す（取得元の content を読み直す）。
                            if (reuse.Transfer != null) return await TransferAndPublish(plan, reuse.Transfer, source, cancellationToken);
                            return null;
                        }
                        // 読みの lease が別の削除の lease で拒まれた: staging と予約を持ったまま、lock の外で上限まで待って公開をやり直す。
                        // lease 無しで公開しない。上限を超えたら staging と予約を片付けて Busy。待っている間の取消は Canceled で、同じく片付ける。
                        waiter ??= _store.WaitingOrDefault.Begin(ContentCacheWaitKind.PublishLease, bounded: true);
                        if (waiter.Expired)
                            throw new ContentDeliveryException(ContentDeliveryFailureCode.Busy,
                                "The read lease of " + plan.Manifest.Revision + " could not be taken for publication within the wait limit.");
                        await waiter.PauseAsync(cancellationToken);
                    }
                }
                finally { waiter?.Dispose(); }
            }
            catch (OperationCanceledException ex) when (!published) { CleanupAfterFailure(reservation, ex); NoteRepair(ex, plan.RepairReason); throw; }
            catch (ContentDeliveryException ex) when (!published) { CleanupAfterFailure(reservation, ex); NoteRepair(ex, plan.RepairReason); throw; }
            catch (Exception ex) when (!published)
            {
                CleanupAfterFailure(reservation, ex);
                NoteRepair(ex, plan.RepairReason);
                var wrapped = new ContentDeliveryException(ContentDeliveryFailureCode.IoFailure, "Content install failed before publication.", ex);
                CopyCleanupDiagnostics(ex, wrapped);
                throw wrapped;
            }
        }

        private sealed class PublishStep
        {
            internal bool FinalExists;
            internal IDisposable? Lease;
            internal ContentUsageRecordOutcome Usage;
        }

        // (c) 1 つの短い区間: final が無いことの確認 → final の読みの lease（区間の中では待たない）→ rename → 利用の記録 → 予約の記録の削除 → 生存の file の解放。
        private PublishStep Publish(Plan plan, ContentStagingReservation reservation, CancellationToken cancellationToken) => _store.Execute(() =>
        {
            if (Directory.Exists(plan.Final)) return new PublishStep { FinalExists = true };
            IDisposable lease;
            try { lease = ContentRevisionGate.AcquireRead(plan.Manifest.Revision, plan.Manifest.Target, Path.Combine(plan.Final, "content")); }
            catch (ContentDirectoryException ex) when (ex.Code is ContentDirectoryFailureCode.DeletionInProgress or ContentDirectoryFailureCode.RevisionBusy)
            {
                return new PublishStep();
            }
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(plan.Final)!);
                // 同じ volume の rename だけを公開点にし、final の部分更新を作らない。一時的な失敗（監視 tool の handle）だけを移し直す。
                _store.MoveDirectory(reservation.DirectoryPath, plan.Final);
            }
            catch
            {
                lease.Dispose();
                throw;
            }
            // ここから先の失敗で公開した install を失敗にしない（今の契約）。利用の記録が書けなければ保持の保証だけが劣り、結果の欄に出る。
            // 予約の記録が消せなければ、生存の file を閉じた後の片付けが死んだ予約の残りとして消す。
            var usage = _store.NoteUseUnsafe(plan.Manifest.ContentSet, plan.Manifest.Revision, plan.Receipt.installedUtc, plan.Request.Intent, published: true);
            try
            {
                Hooks?.RecordDeleting?.Invoke(reservation.RecordPath);
                File.Delete(reservation.RecordPath);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException) { /* 次の片付けが消す */ }
            reservation.Dispose();
            return new PublishStep { Lease = lease, Usage = usage };
        }, cancellationToken);

        private static async Task<byte[]> ReadBounded(IContentArtifactSource source, string path,
            int limit, CancellationToken cancellationToken)
        {
            using var stream = await source.OpenReadAsync(path, cancellationToken);
            using var memory = new MemoryStream();
            var buffer = new byte[81920];
            while (true)
            {
                var read = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                if (read == 0) break;
                if (memory.Length + read > limit)
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest,
                        "Manifest exceeds its byte limit.");
                memory.Write(buffer, 0, read);
            }
            return memory.ToArray();
        }

        private static async Task CopyExact(Stream input, Stream output, long expected,
            CancellationToken cancellationToken)
        {
            var buffer = new byte[81920]; long total = 0;
            while (true)
            {
                var read = await input.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                if (read == 0) break;
                total += read;
                if (total > expected) throw new ContentDeliveryException(
                    ContentDeliveryFailureCode.IntegrityMismatch, "Artifact exceeded its declared size.");
                await output.WriteAsync(buffer, 0, read, cancellationToken);
            }
            if (total != expected) throw new ContentDeliveryException(
                ContentDeliveryFailureCode.IntegrityMismatch, "Artifact was shorter than declared.");
        }

        private static void CleanupAfterFailure(ContentStagingReservation reservation, Exception primary)
        {
            // 元の failure/code/stack を置き換えず、caller が残留 staging を特定して次回 cleanup の対象にできる診断だけを同じ例外へ付加する。
            // 生存の file は最後に閉じるので、閉じた後に残った物は次の片付けが死んだ予約として消す。
            var leftover = reservation.Abandon();
            if (leftover == null) return;
            primary.Data["ContentDeliveryCleanupFailure"] = new IOException("The staging could not be removed: " + leftover);
            primary.Data["ContentDeliveryStagingPath"] = leftover;
        }

        // 隔離した後に install が失敗した時も、隔離したことを呼び手の診断に残す（entry は戻らない。次の取得が取り直す）。
        private static void NoteRepair(Exception failure, string? repairReason)
        {
            if (repairReason != null) failure.Data["ContentDeliveryQuarantined"] = repairReason;
        }

        private static void CopyCleanupDiagnostics(Exception source, Exception destination)
        {
            foreach (var key in new[] { "ContentDeliveryCleanupFailure", "ContentDeliveryStagingPath", "ContentDeliveryQuarantined" })
                if (source.Data.Contains(key)) destination.Data[key] = source.Data[key];
        }
    }
}
