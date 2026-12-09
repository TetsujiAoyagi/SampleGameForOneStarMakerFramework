#nullable enable
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>一回の取得、検証、公開を所有し、成功時だけ immutable revision を可視化する。</summary>
    public sealed class ContentInstaller
    {
        private readonly ContentCacheStore _store;
        public ContentInstaller(ContentCacheStore store) => _store = store ?? throw new ArgumentNullException(nameof(store));

        public async Task<ContentInstallResult> InstallAsync(ContentInstallRequest request,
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

        private async Task<ContentInstallResult> InstallCore(ContentInstallRequest request,
            IContentArtifactSource source, CancellationToken cancellationToken)
        {
            // admission から rename まで直列化し、同じ空き容量の二重予約を防ぐ。
            using (_store.AcquireTransaction())
            {
                var manifestBytes = await ReadBounded(source, "transport.json",
                    ContentManifestValidation.MaxManifestBytes, cancellationToken);
                var digest = ContentDeliveryFiles.Sha256(manifestBytes);
                ContentTransportManifest dto;
                try
                {
                    var json = new UTF8Encoding(false, true).GetString(manifestBytes);
                    ContentManifestValidation.ValidateRequiredFields(json);
                    dto = JsonUtility.FromJson<ContentTransportManifest>(json)
                          ?? throw new FormatException();
                }
                catch (Exception ex)
                {
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest,
                        "Transport manifest JSON is invalid.", ex);
                }
                var manifest = ContentManifestValidation.Validate(dto, digest, request);
                var final = _store.RevisionRoot(manifest.ContentSet, manifest.Revision);
                string? repairReason = null;
                if (Directory.Exists(final))
                {
                    // final は上書きせず、同一 digest の完全再検証だけを再利用とする。判定は store の 1 か所（ClassifyInstalledUnsafe）で、
                    // installer は結果で分けるだけ: 正常なら再利用、確定した破損かつ installed を変えてよい取得なら隔離して同じ transaction の中で
                    // install へ進む（修理は 1 回の install に 1 回）、identity の衝突は置き換えない、それ以外は今どおり失敗。
                    // 判定の読みの lease は判定の中で返しているので、隔離の削除の lease と衝突しない。
                    var judgement = _store.ClassifyInstalledUnsafe(manifest.ContentSet, manifest.Revision, digest, verifyContent: true, takeReadLease: true);
                    if (judgement.Verdict == ContentCacheVerdict.Valid)
                        return new ContentInstallResult(final, Path.Combine(final, "content"), manifest, true)
                        {
                            // 再利用の枝も取得が entry に着いた時点（要求なら利用済みと新しい番号、先読みなら変えない）。失敗は結果を変えない。
                            UsageRecord = _store.NoteUseUnsafe(manifest.ContentSet, manifest.Revision, judgement.Receipt!.installedUtc, request.Intent, published: false),
                        };
                    if (judgement.Verdict != ContentCacheVerdict.Confirmed || request.Intent != ContentAcquisitionIntent.Demand)
                        throw judgement.ToException(ContentDeliveryFailureCode.InstallConflict);
                    var quarantine = _store.QuarantineUnsafe(manifest.ContentSet, manifest.Revision, ContentQuarantineMode.Verified, digest);
                    if (Directory.Exists(final))
                        throw new ContentDeliveryException(quarantine.Status == ContentDeleteStatus.DeferredBusy
                                ? ContentDeliveryFailureCode.Busy : ContentDeliveryFailureCode.InstallConflict,
                            "The damaged install of " + manifest.Revision + " could not be quarantined: " + quarantine.Reason);
                    repairReason = judgement.Reason + " (" + quarantine.Status + ": " + quarantine.Reason + ")";
                }
                var receipt = new ContentInstallReceipt
                {
                    manifestSha256 = digest,
                    contentSet = manifest.ContentSet,
                    revision = manifest.Revision,
                    target = manifest.Target,
                    installedUtc = DateTime.UtcNow.ToString("O")
                };
                var staging = Path.Combine(_store.RootPath, "staging", Guid.NewGuid().ToString("N"));
                var marker = new ContentStagingMarker
                {
                    cacheRoot = _store.RootPath, stagingRoot = staging,
                    contentSet = manifest.ContentSet, revision = manifest.Revision,
                };
                var metadataBytes = checked((long)manifestBytes.Length
                    + Encoding.UTF8.GetByteCount(JsonUtility.ToJson(receipt, true))
                    + Encoding.UTF8.GetByteCount(JsonUtility.ToJson(marker, true)));
                var reservedBytes = checked(manifest.TotalBytes + metadataBytes);
                // 書く置き場（staging と final）は、容量の確保（追い出しを含む）と作成の前に root の包含と reparse point を確かめる。
                // 計測は置き場そのものの junction を 0 bytes と数えるので、確かめないと junction の先（cache の外）へ書く。
                _store.RequireWritablePlace(staging);
                _store.RequireWritablePlace(final);
                _store.EnsureCapacityUnsafe(reservedBytes, request.DiskBudgetBytes,
                    manifest.ContentSet, manifest.Revision, request.ProtectedRevisions, request.Intent);
                try
                {
                    var content = Path.Combine(staging, "content");
                    Directory.CreateDirectory(content);
                    ContentDeliveryFiles.WriteJson(Path.Combine(staging, "staging-owner.json"), marker);
                    File.WriteAllBytes(Path.Combine(staging, "transport.json"), manifestBytes);
                    foreach (var file in manifest.Files)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var path = ContentDeliveryFiles.Resolve(content, file.path);
                        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                        using var input = await source.OpenReadAsync("content/" + file.path, cancellationToken);
                        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                        await CopyExact(input, output, file.size, cancellationToken);
                    }
                    ContentDeliveryFiles.VerifyTree(content, manifest);
                    ContentDeliveryFiles.WriteJson(Path.Combine(staging, "receipt.json"), receipt);
                    Directory.CreateDirectory(Path.GetDirectoryName(final)!);
                    // 同じ volume の rename だけを公開点にし、final の部分更新を作らない。
                    // 一時的な失敗（監視 tool の handle）だけを移し直す。final が既にある時は移し直さずに失敗する。
                    _store.MoveDirectory(staging, final);
                    // ownership marker は opaque な install metadata として残す。
                    // 公開後の cleanup failure で成功した immutable install を失敗へ変えない。利用の記録（要求なら利用済み、先読みなら投機）も同じで、
                    // 書けなくても公開した install を失敗にしない（保持の保証だけが劣り、結果の欄に出る）。
                    var usage = _store.NoteUseUnsafe(manifest.ContentSet, manifest.Revision, receipt.installedUtc, request.Intent, published: true);
                    return new ContentInstallResult(final, Path.Combine(final, "content"), manifest, false)
                        { Repaired = repairReason != null, RepairReason = repairReason ?? string.Empty, UsageRecord = usage };
                }
                catch (OperationCanceledException ex) { CleanupAfterFailure(staging, ex); NoteRepair(ex, repairReason); throw; }
                catch (ContentDeliveryException ex) { CleanupAfterFailure(staging, ex); NoteRepair(ex, repairReason); throw; }
                catch (Exception ex)
                {
                    CleanupAfterFailure(staging, ex);
                    NoteRepair(ex, repairReason);
                    var wrapped = new ContentDeliveryException(ContentDeliveryFailureCode.IoFailure,
                        "Content install failed before publication.", ex);
                    CopyCleanupDiagnostics(ex, wrapped);
                    throw wrapped;
                }
            }
        }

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

        private static void CleanupAfterFailure(string staging, Exception primary)
        {
            if (!Directory.Exists(staging)) return;
            try { Directory.Delete(staging, true); }
            catch (Exception cleanup)
            {
                // 元の failure/code/stack を置き換えず、caller が残留 staging を特定して
                // 次回 cleanup の対象にできる診断だけを同じ例外へ付加する。
                primary.Data["ContentDeliveryCleanupFailure"] = cleanup;
                primary.Data["ContentDeliveryStagingPath"] = staging;
            }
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
