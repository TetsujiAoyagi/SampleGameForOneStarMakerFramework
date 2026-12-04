#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    // cache の単位に分けた revision の読み書き（索引の写しと単位ごとの状態）。transaction の内側の読みと同じ変更理由なので
    // ContentCacheStore の一部で、file の行数のためだけに分けている。
    public sealed partial class ContentCacheStore
    {
        // ─── 単位に分けた revision（索引の写しと、単位ごとの状態） ───
        // 索引の写しは `indexes/<contentSet>/<revision>.json`。読む側は常に呼び手が pin した digest で照合し直し、写しを根拠にしない。
        // 写しは使用量に数え、その revision の最後の単位を追い出し・削除する同じ transaction の中で消す
        // （写しの数は installed の単位を 1 つ以上持つ revision の数を超えない）。

        internal string RevisionIndexPath(string set, string revision)
        {
            if (!ContentManifestValidation.Segment(set) || !ContentManifestValidation.Segment(revision) || ContentRevisionIndex.IsUnitIdentity(revision))
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Invalid cache identity segment.");
            return Path.Combine(_root, "indexes", set, revision + ".json");
        }

        /// <summary>
        /// 検証済みの索引の bytes を写しとして置く。その revision の単位が 1 つも installed でなければ書かずに false（写しだけを残さない）。
        /// 予算が足りない時は <see cref="ContentDeliveryFailureCode.BudgetUnsatisfied"/>、IO の失敗は <see cref="ContentDeliveryFailureCode.IoFailure"/> を投げる。
        /// </summary>
        /// <param name="protectedRevisions">容量の確保で追い出さない同じ contentSet の revision（単位の取得の組）。この 1 回の確保にだけ効く。</param>
        internal bool WriteRevisionIndex(string set, string revision, byte[] bytes, long budgetBytes, IEnumerable<string> protectedRevisions) => Execute(() =>
        {
            if (!InstalledUnitsUnsafe(set, revision).Any()) return false;
            var path = RevisionIndexPath(set, revision);
            ContentDeliveryFiles.RejectReparseAncestors(Path.GetPathRoot(_root)!, path);
            // 同じ bytes の写しが既に在れば書き直さない。取り直し（単位が全て AlreadyInstalled）に、写しの分の空きを余分に求めないため。
            if (File.Exists(path) && new FileInfo(path).Length == bytes.LongLength && File.ReadAllBytes(path).SequenceEqual(bytes)) return true;
            // 写しは使用量に数えるので、install と同じく書く前に予約する。予約するのは一時 file の bytes で、置き換えの間は
            // 旧い写し（既に使用量に入っている）と並ぶので、その瞬間の実使用量も予算に収まる。組の単位は保護して追い出さない。
            MakeRoom(bytes.LongLength, budgetBytes, null,
                (protectedRevisions ?? throw new ArgumentNullException(nameof(protectedRevisions))).Select(x => set + "\n" + x));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllBytes(temporary, bytes);
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
            return true;
        });

        /// <summary>
        /// 索引の単位ごとに、installed（receipt の digest が索引の値と同じ）かを返す。file の中身の検証はしない（登録の予約が行う）。
        /// </summary>
        internal IReadOnlyList<bool> ReadUnitStates(ContentRevisionIndex index) => Execute(() =>
            (IReadOnlyList<bool>)index.Units.Select(unit =>
            {
                var root = RevisionRoot(index.ContentSet, unit.Identity);
                if (!Directory.Exists(root)) return false;
                try
                {
                    var receipt = ContentDeliveryFiles.ReadJson<ContentInstallReceipt>(Path.Combine(root, "receipt.json"));
                    ValidateReceipt(receipt, index.ContentSet, unit.Identity);
                    return string.Equals(receipt.manifestSha256, unit.ManifestSha256, StringComparison.Ordinal)
                           && string.Equals(receipt.target, index.Target, StringComparison.Ordinal);
                }
                catch (ContentDeliveryException) { return false; }
            }).ToArray());

        private IEnumerable<string> InstalledUnitsUnsafe(string set, string revision)
            => Directories(Path.Combine(_root, "installed", set)).Select(Path.GetFileName)
                .Where(x => x.StartsWith(revision + ContentRevisionIndex.UnitSeparator, StringComparison.OrdinalIgnoreCase));

        private void RemoveRevisionIndexIfLastUnitUnsafe(string set, string unitIdentity)
        {
            var separator = unitIdentity.IndexOf(ContentRevisionIndex.UnitSeparator, StringComparison.Ordinal);
            if (separator <= 0) return;
            var revision = unitIdentity.Substring(0, separator);
            if (InstalledUnitsUnsafe(set, revision).Any()) return;
            var path = RevisionIndexPath(set, revision);
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
