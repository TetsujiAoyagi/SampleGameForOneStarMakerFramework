#nullable enable

using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    internal sealed class VerifiedInstalledRevision
    {
        internal VerifiedInstalledRevision(string root, string content, string identity, string set, string target, string digest,
            string unityVersion, int rootSchemaVersion)
        {
            RevisionRoot = root;
            ContentPath = content;
            Identity = identity;
            ContentSet = set;
            Target = target;
            ManifestSha256 = digest;
            UnityVersion = unityVersion;
            RootSchemaVersion = rootSchemaVersion;
        }
        internal string RevisionRoot { get; }
        internal string ContentPath { get; }
        internal string Identity { get; }
        internal string ContentSet { get; }
        internal string Target { get; }
        internal string ManifestSha256 { get; }

        /// <summary>
        /// 検証で読んだ manifest の Unity の版と root schema の版（manifest の値そのもの）。要求時解決の候補の互換の事実と、
        /// 登録の時の版の違いの Warning に使う。Unity の版は照合しない記録で、実行中の Unity と違う値でありうる。
        /// root schema の版は検証が今の runtime の定数と一致しない manifest を拒むので今は定数と同じ値になるが、
        /// 事実を定数から作ると互換の判定が常に通る形になるため、manifest から運ぶ。
        /// </summary>
        internal string UnityVersion { get; }
        internal int RootSchemaVersion { get; }
    }

    internal static class InstalledRevisionVerifier
    {
        internal static VerifiedInstalledRevision Verify(string revisionRoot, string expectedDigest,
            string expectedSet, string expectedRevision, string expectedTarget)
            => NormalizeFailures(() =>
            {
                var root = Path.GetFullPath(revisionRoot);
                var content = Path.Combine(root, "content");
                // 返す値は利用権ではない。検証中だけ read を所有し、登録側は Reserve 後に再検証する。
                using (ContentRevisionGate.AcquireRead(expectedRevision, expectedTarget, content))
                    return VerifyInsideLease(root, expectedDigest, expectedSet, expectedRevision, expectedTarget);
            });

        internal static VerifiedInstalledRevision VerifyInsideLease(string root, string expectedDigest,
            string expectedSet, string expectedRevision, string expectedTarget)
            => NormalizeFailures(() =>
            {
                var manifest = ReadVerifiedManifest(root, expectedDigest, expectedSet, expectedRevision, expectedTarget);
                return new VerifiedInstalledRevision(root, Path.Combine(root, "content"), expectedRevision,
                    expectedSet, expectedTarget, expectedDigest, manifest.UnityVersion, manifest.RootSchemaVersion);
            });

        /// <summary>
        /// <see cref="Verify"/> と同じ検証（読みの lease の中で全 hash を 1 回）を行い、検証の結果と読んだ manifest の組を返す。
        /// 再利用の検証が manifest を得るためにもう 1 回全 hash しないための口（<see cref="VerifiedInstalledRevision"/> には file の一覧を乗せない。
        /// 起動と session が保持する値の寿命を変えないため）。<paramref name="takeReadLease"/> が偽なら lease を取らない
        /// （呼び手が削除の lease を持ち、同じ process の読みの台帳が自分の削除と衝突する時）。
        /// </summary>
        internal static (VerifiedInstalledRevision Verified, ValidatedContentManifest Manifest) VerifyWithManifest(string revisionRoot,
            string expectedDigest, string expectedSet, string expectedRevision, string expectedTarget, bool takeReadLease = true)
            => NormalizeFailures(() =>
            {
                var root = Path.GetFullPath(revisionRoot);
                var content = Path.Combine(root, "content");
                using (takeReadLease ? ContentRevisionGate.AcquireRead(expectedRevision, expectedTarget, content) : null)
                {
                    var manifest = ReadVerifiedManifest(root, expectedDigest, expectedSet, expectedRevision, expectedTarget);
                    return (new VerifiedInstalledRevision(root, content, expectedRevision, expectedSet, expectedTarget, expectedDigest,
                        manifest.UnityVersion, manifest.RootSchemaVersion), manifest);
                }
            });

        internal static ValidatedContentManifest ReadValidatedManifestInsideLease(VerifiedInstalledRevision value)
            => NormalizeFailures(() =>
            {
                using (ContentRevisionGate.AcquireRead(value.Identity, value.Target, value.ContentPath))
                    return ReadVerifiedManifest(value.RevisionRoot, value.ManifestSha256, value.ContentSet, value.Identity, value.Target);
            });

        private static ValidatedContentManifest ReadVerifiedManifest(string root, string digest,
            string set, string revision, string target)
        {
            if (!IsPublishedRoot(root, set, revision))
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InstallConflict,
                    "Only an installed revision root can be registered.");
            ContentLocalNtfs.Require(root, "Installed content requires local NTFS.");
            ContentDeliveryFiles.RejectReparseAncestors(Path.GetPathRoot(root)!, root);
            var receipt = ContentDeliveryFiles.ReadJson<ContentInstallReceipt>(Path.Combine(root, "receipt.json"));
            // receipt の不一致を 1 つの code にまとめない: 別の版（version 2 以上・未知の target）、破損（構文・欄・置き場）、
            // 要求との違い（digest・target）を分けて投げる。判定は ContentCacheDamage の 1 か所の policy に従う。
            switch (ContentCacheDamage.ClassifyReceipt(receipt, set, revision))
            {
                case ContentCacheVerdict.Foreign:
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.CompatibilityMismatch,
                        "Installed receipt was written by another version of the cache.");
                case ContentCacheVerdict.Valid:
                    break;
                default:
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest,
                        "Installed receipt is semantically invalid for its place.");
            }
            if (receipt.manifestSha256 != digest || receipt.target != target)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.IntegrityMismatch,
                    "Installed receipt does not match the requested revision.");

            var path = Path.Combine(root, "transport.json");
            ContentDeliveryFiles.RejectReparseAncestors(Path.GetPathRoot(root)!, path);
            if (new FileInfo(path).Length > ContentManifestValidation.MaxManifestBytes)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Installed manifest exceeds its byte limit.");
            var bytes = File.ReadAllBytes(path);
            if (ContentDeliveryFiles.Sha256(bytes) != digest)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.IntegrityMismatch, "Installed manifest digest differs.");
            var json = new UTF8Encoding(false, true).GetString(bytes);
            ContentManifestValidation.ValidateRequiredFields(json);
            var dto = JsonUtility.FromJson<ContentTransportManifest>(json)
                ?? throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Installed manifest is invalid.");
            var manifest = ContentManifestValidation.Validate(dto, digest, new ContentInstallRequest(digest, set, revision,
                target, ContentManifestValidation.SupportedRootSchemaVersion, long.MaxValue));
            ContentDeliveryFiles.VerifyTree(Path.Combine(root, "content"), manifest);
            return manifest;
        }

        private static T NormalizeFailures<T>(Func<T> operation)
        {
            try { return operation(); }
            catch (ContentDeliveryException) { throw; }
            catch (ContentDirectoryException ex)
            {
                var busy = ex.Code is ContentDirectoryFailureCode.RevisionBusy or ContentDirectoryFailureCode.DeletionInProgress;
                throw new ContentDeliveryException(busy ? ContentDeliveryFailureCode.Busy : ContentDeliveryFailureCode.LockUnavailable,
                    "Installed revision lock is unavailable.", ex);
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException)
            {
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Installed metadata is invalid.", ex);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new ContentDeliveryException(ContentDeliveryFailureCode.IoFailure, "Installed revision verification failed.", ex);
            }
        }

        internal static bool LooksManaged(string contentPath)
        {
            var parent = Directory.GetParent(Path.GetFullPath(contentPath));
            return parent != null && (File.Exists(Path.Combine(parent.FullName, "receipt.json"))
                || File.Exists(Path.Combine(parent.FullName, "transport.json"))
                || string.Equals(parent.Parent?.Parent?.Name, "installed", StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsPublishedRoot(string root, string set, string revision)
        {
            var directory = new DirectoryInfo(root);
            return ContentManifestValidation.Segment(set) && ContentManifestValidation.Segment(revision)
                && string.Equals(directory.Name, revision, StringComparison.OrdinalIgnoreCase)
                && string.Equals(directory.Parent?.Name, set, StringComparison.OrdinalIgnoreCase)
                && string.Equals(directory.Parent?.Parent?.Name, "installed", StringComparison.OrdinalIgnoreCase);
        }
    }
}
