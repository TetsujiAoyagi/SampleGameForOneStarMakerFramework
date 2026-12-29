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
        // 写しは使用量に数え、その revision の最後の単位を追い出し・削除する同じ transaction の中で消す（単位の記録の写しも同じ）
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

        // ─── 単位の記録の写し（単位ごとの transport.json の bytes） ───
        // 置き場は `indexes/<contentSet>/<revision>.units/<unit>.json`。上書きの計画が bootstrap の組の外の単位の記録
        // （sourceFiles・sourceClosure・index）を読むために置く。索引の写しと同じく使用量に数え（indexes の木は MeasureManagedBytes が数える）、
        // その revision の最後の単位を追い出す同じ transaction で消す。読む側は常に索引の manifestSha256 で照合し直し、写しを根拠にしない。

        internal string UnitRecordsDirectory(string set, string revision)
        {
            var index = RevisionIndexPath(set, revision);
            return index.Substring(0, index.Length - ".json".Length) + ".units";
        }

        private string UnitRecordPath(string set, string revision, string unit)
        {
            if (!ContentManifestValidation.Segment(unit))
                throw new ContentDeliveryException(ContentDeliveryFailureCode.InvalidManifest, "Invalid unit name segment.");
            return Path.Combine(UnitRecordsDirectory(set, revision), unit + ".json");
        }

        /// <summary>
        /// 検証済みの単位の記録の bytes をまとめて置く（1 回の transaction・1 回の予約）。その revision の単位が 1 つも installed でなければ
        /// 書かずに false（写しだけを残さない）。同じ bytes が既に在る単位は書き直さず、予約にも数えない。
        /// 予算が足りない時は <see cref="ContentDeliveryFailureCode.BudgetUnsatisfied"/> を投げ、どの写しも置かない（予約は書く前）。
        /// 予約の後は file ごとに置き換えるので、途中の IO の失敗（<see cref="ContentDeliveryFailureCode.IoFailure"/>）では先に置いた写しが残る（巻き戻さない）。
        /// </summary>
        /// <param name="protectedRevisions">容量の確保で追い出さない同じ contentSet の単位の identity（呼び手の組と登録済みの単位）。</param>
        internal bool WriteUnitRecords(string set, string revision, IReadOnlyList<KeyValuePair<string, byte[]>> records, long budgetBytes,
            IEnumerable<string> protectedRevisions) => Execute(() =>
        {
            if (records == null) throw new ArgumentNullException(nameof(records));
            if (protectedRevisions == null) throw new ArgumentNullException(nameof(protectedRevisions));
            if (!InstalledUnitsUnsafe(set, revision).Any()) return false;
            var pending = new List<KeyValuePair<string, byte[]>>();
            long requested = 0;
            foreach (var record in records)
            {
                var path = UnitRecordPath(set, revision, record.Key);
                ContentDeliveryFiles.RejectReparseAncestors(Path.GetPathRoot(_root)!, path);
                if (File.Exists(path) && new FileInfo(path).Length == record.Value.LongLength && File.ReadAllBytes(path).SequenceEqual(record.Value)) continue;
                pending.Add(new KeyValuePair<string, byte[]>(path, record.Value));
                requested = checked(requested + record.Value.LongLength);
            }
            if (pending.Count == 0) return true;
            // install と索引の写しと同じく、書く前に一時 file の bytes を予約する（置き換えの間は旧い写しと並ぶので、その瞬間の実使用量も予算に収まる）。
            MakeRoom(requested, budgetBytes, null, protectedRevisions.Select(x => set + "\n" + x));
            Directory.CreateDirectory(UnitRecordsDirectory(set, revision));
            foreach (var item in pending)
            {
                var temporary = item.Key + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllBytes(temporary, item.Value);
                    if (File.Exists(item.Key)) File.Replace(temporary, item.Key, null);
                    else File.Move(temporary, item.Key);
                }
                finally { if (File.Exists(temporary)) File.Delete(temporary); }
            }
            return true;
        });

        /// <summary>
        /// 索引の単位ごとに記録の bytes を返す: 写しか installed の <c>transport.json</c> のうち、SHA-256 が索引の manifestSha256 と等しい物。
        /// どちらも無い・合わない単位は null（「記録なし」）。写しを根拠にせず、毎回照合し直す。
        /// </summary>
        internal IReadOnlyList<KeyValuePair<string, byte[]?>> ReadUnitRecords(ContentRevisionIndex index) => Execute(() =>
            (IReadOnlyList<KeyValuePair<string, byte[]?>>)index.Units.Select(unit =>
            {
                foreach (var path in new[]
                         {
                             UnitRecordPath(index.ContentSet, index.Revision, unit.Name),
                             Path.Combine(RevisionRoot(index.ContentSet, unit.Identity), "transport.json"),
                         })
                {
                    try
                    {
                        if (!File.Exists(path)) continue;
                        var bytes = File.ReadAllBytes(path);
                        if (string.Equals(ContentDeliveryFiles.Sha256(bytes), unit.ManifestSha256, StringComparison.Ordinal))
                            return new KeyValuePair<string, byte[]?>(unit.Name, bytes);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* 読めない写しは記録なしと同じ */ }
                }
                return new KeyValuePair<string, byte[]?>(unit.Name, null);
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
            // 写しの削除も片付けの (4) と同じ削除の前の安全の確認（root の包含、reparse point を含まない）を通す。成り立たない写しは消さずに残し、
            // 次の片付けの (4) が Undetermined で報告する（reparse point を自動では消さない）。
            var path = RevisionIndexPath(set, revision);
            if (File.Exists(path) && SafeToDelete(path, out _))
            {
                File.Delete(path);
                ContentCacheLog.Add(Relative(path), "Last unit index copy", renamed: false, removed: true);
            }
            // 単位の記録の写しも同じ時点で消す（写しは installed の単位を 1 つ以上持つ revision にだけ置く）。
            var records = UnitRecordsDirectory(set, revision);
            if (Directory.Exists(records) && SafeToDelete(records, out _))
            {
                Directory.Delete(records, true);
                ContentCacheLog.Add(Relative(records), "Last unit record copies", renamed: false, removed: true);
            }
        }
    }
}
