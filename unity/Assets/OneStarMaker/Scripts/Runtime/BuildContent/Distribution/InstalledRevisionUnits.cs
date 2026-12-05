#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>
    /// installed の単位の組を、呼び手が pin した索引の digest で検証した値。登録の順（単位の木の親 → 子、同じ深さは名前の ordinal 順）に
    /// 単位ごとの検証済みの installed revision を持つ。返す値は利用権ではなく、登録は予約の中で同じ検証をやり直す。
    /// </summary>
    internal sealed class VerifiedRevisionUnits
    {
        internal VerifiedRevisionUnits(string cacheRoot, string indexPath, ContentRevisionIndex index, IReadOnlyList<string> names,
            IReadOnlyList<VerifiedInstalledRevision> units)
        {
            CacheRoot = cacheRoot; IndexPath = indexPath; Index = index; UnitNames = names; Units = units;
        }

        internal string CacheRoot { get; }
        internal string IndexPath { get; }
        internal ContentRevisionIndex Index { get; }
        internal string Revision => Index.Revision;
        internal string ContentSet => Index.ContentSet;
        internal string Target => Index.Target;
        internal string IndexSha256 => Index.Sha256!;
        /// <summary>登録する単位の名前（登録の順）。<see cref="Units"/> と同じ並び。</summary>
        internal IReadOnlyList<string> UnitNames { get; }
        internal IReadOnlyList<VerifiedInstalledRevision> Units { get; }
    }

    /// <summary>
    /// 単位の組の検証: cache の索引の写しを pin した digest で照合し直し（写しを根拠にしない）、選んだ単位の祖先が全て組にあること、
    /// 各単位が installed で receipt と manifest の digest が索引の値と一致し、identity が索引の revision と名前から作った値であることを確かめる。
    /// どれかに落ちた組は登録しない（部分的な組を登録しない）。
    /// </summary>
    internal static class InstalledRevisionUnits
    {
        internal static VerifiedRevisionUnits Verify(ContentCacheStore store, string contentSet, string revision, string indexSha256,
            IEnumerable<string> units, string target)
        {
            if (store == null) throw new ArgumentNullException(nameof(store));
            if (units == null) throw new ArgumentNullException(nameof(units));
            var chosen = units.ToArray();
            return VerifyCore(store.RootPath, store.RevisionIndexPath(contentSet, revision), contentSet, revision, indexSha256,
                _ => chosen, target, InstalledRevisionVerifier.Verify);
        }

        /// <summary>
        /// 索引の bootstrap の組（bootstrap の単位とその祖先）を検証する。組は呼び手が pin した digest で照合した索引から導き、
        /// 入口（候補）と起動（登録）で bootstrap の組の導き方を 2 つにしない。
        /// </summary>
        internal static VerifiedRevisionUnits VerifyBootstrap(ContentCacheStore store, string contentSet, string revision, string indexSha256, string target)
        {
            if (store == null) throw new ArgumentNullException(nameof(store));
            return VerifyCore(store.RootPath, store.RevisionIndexPath(contentSet, revision), contentSet, revision, indexSha256,
                index => index.WithAncestors(new[] { index.BootstrapUnit }), target, InstalledRevisionVerifier.Verify);
        }

        /// <summary>登録の予約の中で、同じ入力から組を検証し直す（予約の前と後で cache が入れ替わった組を登録しない）。</summary>
        internal static VerifiedRevisionUnits VerifyInsideLease(VerifiedRevisionUnits value)
            => VerifyCore(value.CacheRoot, value.IndexPath, value.ContentSet, value.Revision, value.IndexSha256, _ => value.UnitNames.ToArray(),
                value.Target, InstalledRevisionVerifier.VerifyInsideLease);

        /// <summary>
        /// 登録済みの単位の組に足す単位を、取得の read lease の中で検証する（要求の時点の供給の worker が呼ぶ）。祖先の欠けは
        /// 「登録済み ∪ 足す単位」に対して見て、receipt・manifest・content の検証は足す単位だけ行う。索引は登録した時の検証済みの値で、
        /// cache の写しは読み直さない。返す値の単位は足す単位だけで、登録の順（索引の順）に並ぶ。
        /// </summary>
        /// <exception cref="ContentDeliveryException">足す単位が空・索引に無い・既に登録済み、祖先が欠ける、installed でない・digest が違う。</exception>
        internal static VerifiedRevisionUnits VerifyAppendInsideLease(VerifiedRevisionUnits registered, IReadOnlyList<string> appended)
        {
            if (registered == null) throw new ArgumentNullException(nameof(registered));
            if (appended == null || appended.Count == 0)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Choose at least one unit to add.");
            var index = registered.Index;
            var unknown = appended.Where(x => index.FindUnit(x) == null).ToArray();
            if (unknown.Length != 0)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.IdentityMismatch,
                    "The revision index has no unit named " + string.Join(", ", unknown) + ".");
            var present = new HashSet<string>(registered.UnitNames, StringComparer.Ordinal);
            var again = appended.Where(present.Contains).ToArray();
            if (again.Length != 0)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest,
                    "Units " + string.Join(", ", again) + " are already registered.");
            foreach (var name in appended) present.Add(name);
            // 子は祖先の物を key で引きうるので、足した後の組で祖先が欠ける単位は足さない。
            var missing = appended.SelectMany(index.Ancestors).Where(x => !present.Contains(x)).Distinct(StringComparer.Ordinal)
                .OrderBy(x => x, StringComparer.Ordinal).ToArray();
            if (missing.Length != 0)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.MissingFile,
                    "The units to add lack ancestor units " + string.Join(", ", missing) + " that are not registered.");
            var chosen = new HashSet<string>(appended, StringComparer.Ordinal);
            var ordered = index.Units.Where(x => chosen.Contains(x.Name)).ToArray();
            var verified = new List<VerifiedInstalledRevision>(ordered.Length);
            foreach (var unit in ordered)
            {
                var root = Path.Combine(registered.CacheRoot, "installed", registered.ContentSet, unit.Identity);
                try { verified.Add(InstalledRevisionVerifier.VerifyInsideLease(root, unit.ManifestSha256, registered.ContentSet, unit.Identity, registered.Target)); }
                catch (ContentDeliveryException ex)
                {
                    throw new ContentDeliveryException(ex.Code, "Unit " + unit.Name + " is not installed as the revision index describes: " + ex.Message, ex);
                }
            }
            return new VerifiedRevisionUnits(registered.CacheRoot, registered.IndexPath, index, ordered.Select(x => x.Name).ToArray(), verified);
        }

        /// <summary>登録済みの組に足した単位の組を続けた値（登録の順: 登録済みの並びの後に足した単位）。</summary>
        internal static VerifiedRevisionUnits Append(VerifiedRevisionUnits registered, VerifiedRevisionUnits appended)
            => new(registered.CacheRoot, registered.IndexPath, registered.Index,
                registered.UnitNames.Concat(appended.UnitNames).ToArray(), registered.Units.Concat(appended.Units).ToArray());

        private static VerifiedRevisionUnits VerifyCore(string cacheRoot, string indexPath, string contentSet, string revision, string indexSha256,
            Func<ContentRevisionIndex, IReadOnlyList<string>> unitsOf, string target, Func<string, string, string, string, string, VerifiedInstalledRevision> verify)
        {
            // 写しは cache の transaction の外で読む（登録の予約の中で transaction を取ると、cache の操作の lock の順と逆になる）。
            // 写しの書き込みは一時 file と rename なので、読む bytes は書きかけにならない。中身は digest で照合する。
            byte[] bytes;
            try
            {
                ContentDeliveryFiles.RejectReparseAncestors(Path.GetPathRoot(Path.GetFullPath(indexPath))!, indexPath);
                if (!File.Exists(indexPath))
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.MissingFile,
                        "The revision index of " + revision + " is not in the content cache; acquire the units with the index digest.");
                if (new FileInfo(indexPath).Length > ContentManifestValidation.MaxManifestBytes)
                    throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "The cached revision index exceeds its byte limit.");
                bytes = File.ReadAllBytes(indexPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new ContentDeliveryException(ContentDeliveryFailureCode.IoFailure, "The cached revision index could not be read.", ex);
            }
            var index = ContentRevisionIndex.Read(bytes, indexSha256);
            if (!index.IsValid)
                throw new ContentDeliveryException(index.Failure == ContentRevisionIndexFailure.DigestMismatch
                        ? ContentDeliveryFailureCode.IntegrityMismatch : ContentDeliveryFailureCode.InvalidManifest,
                    "The cached revision index does not match the pinned digest or is invalid: " + index.Detail);
            if (index.ContentSet != contentSet || index.Revision != revision || index.Target != target)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.IdentityMismatch,
                    "The revision index does not describe " + contentSet + "/" + revision + " for " + target + ".");
            var units = unitsOf(index);
            if (units.Count == 0)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Choose at least one unit to register.");
            var unknown = units.Where(x => index.FindUnit(x) == null).ToArray();
            if (unknown.Length != 0)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.IdentityMismatch,
                    "The revision index has no unit named " + string.Join(", ", unknown) + ".");
            var chosen = new HashSet<string>(units, StringComparer.Ordinal);
            // 子は祖先の物を key で引きうるので、祖先を欠いた組は登録しない（取得の後に祖先だけが消えた cache を含む）。
            var missing = units.SelectMany(index.Ancestors).Where(x => !chosen.Contains(x)).Distinct(StringComparer.Ordinal)
                .OrderBy(x => x, StringComparer.Ordinal).ToArray();
            if (missing.Length != 0)
                throw new ContentDeliveryException(ContentDeliveryFailureCode.MissingFile,
                    "The unit set lacks ancestor units " + string.Join(", ", missing) + "; acquire them again with the same index digest.");
            var ordered = index.Units.Where(x => chosen.Contains(x.Name)).ToArray();
            var verified = new List<VerifiedInstalledRevision>(ordered.Length);
            foreach (var unit in ordered)
            {
                var root = Path.Combine(cacheRoot, "installed", contentSet, unit.Identity);
                try { verified.Add(verify(root, unit.ManifestSha256, contentSet, unit.Identity, target)); }
                catch (ContentDeliveryException ex)
                {
                    throw new ContentDeliveryException(ex.Code, "Unit " + unit.Name + " is not installed as the revision index describes: " + ex.Message, ex);
                }
            }
            return new VerifiedRevisionUnits(cacheRoot, indexPath, index, ordered.Select(x => x.Name).ToArray(), verified);
        }
    }
}
