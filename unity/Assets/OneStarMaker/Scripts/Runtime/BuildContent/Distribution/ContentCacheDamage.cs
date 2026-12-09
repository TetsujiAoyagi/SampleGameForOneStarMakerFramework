#nullable enable

using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>
    /// cache の 1 つの物（installed の entry、<c>control/</c> の記録）の判定。
    /// <see cref="Confirmed"/> だけが自動で消してよい物で、<see cref="Undetermined"/> と <see cref="Foreign"/> は消さず、使わず、次の機会に判定し直す。
    /// </summary>
    internal enum ContentCacheVerdict
    {
        /// <summary>判定した段の全てを通った。どの段まで見たか（構造だけか、全 hash まで）は呼び手が決め、正常の意味はその段に限る。</summary>
        Valid,
        /// <summary>bytes を読み切った上の不一致か、親の列挙で確かめた不在（確定した破損）。</summary>
        Confirmed,
        /// <summary>一時的な読みの失敗、reparse point、取消、lease・lock が取れない、分類できない例外と code。</summary>
        Undetermined,
        /// <summary>別の版の OSM が書いた物かもしれない（receipt の version 2 以上、未知の target、manifest の互換の不一致、未知の control の file）。</summary>
        Foreign,
        /// <summary>同じ revision の名前で digest が違い、receipt と <c>transport.json</c> がそれ自身として一致する（破損ではない）。</summary>
        IdentityCollision,
    }

    /// <summary>
    /// reparse point を見つけた失敗の inner に置く印。外側の <see cref="ContentDeliveryException"/> の code は今のまま残し
    /// （既存の呼び手と test の期待を変えない）、判定は inner を辿ってこの印を見つけ、判定できない物に倒す。
    /// </summary>
    internal sealed class ContentReparsePointException : IOException
    {
        internal ContentReparsePointException(string path) : base("A reparse point was found: " + path) { }
    }

    /// <summary>
    /// 何を壊れと確定してよいかの 1 か所の policy（HANDOFF S4-3c-2 の §2.1 と A1-1）。状態を持たない。
    /// 分類できない物は判定できないに倒す。例外は inner を辿って分類し、包んだ側の code だけで確定しない
    /// （<see cref="ContentDeliveryFiles.ReadJson{T}"/> や installer は I/O の失敗を包んで投げるので、外側の code だけでは共有違反と構文の誤りを区別できない）。
    /// </summary>
    internal static class ContentCacheDamage
    {
        internal const string SupportedTarget = "StandaloneWindows64-Player";

        /// <summary>
        /// 例外の分類。<paramref name="confirmAbsent"/> は「file が無い」の例外を見た時だけ呼び、親の directory の列挙に成功して名前が無い時に真を返す関数
        /// （例外だけでは別の process の途中の操作による一時的な消失と区別できないので、列挙で確かめ直す）。
        /// </summary>
        internal static ContentCacheVerdict ClassifyFailure(Exception failure, Func<bool>? confirmAbsent = null)
        {
            if (failure == null) throw new ArgumentNullException(nameof(failure));
            var chain = Chain(failure);
            // 判定できない理由が鎖のどこかに在れば、外側の code に依らず判定できない（P10: 包んだ側の code だけで確定しない）。
            var absent = false;
            foreach (var item in chain)
            {
                switch (item)
                {
                    case ContentReparsePointException:
                    case OperationCanceledException:
                    case UnauthorizedAccessException:
                    case ContentDirectoryException:
                        return ContentCacheVerdict.Undetermined;
                    case FileNotFoundException:
                    case DirectoryNotFoundException:
                        absent = true;
                        break;
                    case IOException:
                        return ContentCacheVerdict.Undetermined;
                }
            }
            if (absent)
            {
                try { return confirmAbsent != null && confirmAbsent() ? ContentCacheVerdict.Confirmed : ContentCacheVerdict.Undetermined; }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return ContentCacheVerdict.Undetermined; }
            }
            foreach (var item in chain)
            {
                if (item is ContentDeliveryException delivery)
                    return delivery.Code switch
                    {
                        // content の検証の段の不一致（bytes を読めた上の失敗）。I/O の inner は上で判定できないに倒している。
                        ContentDeliveryFailureCode.InvalidManifest or ContentDeliveryFailureCode.IntegrityMismatch
                            or ContentDeliveryFailureCode.MissingFile or ContentDeliveryFailureCode.IdentityMismatch => ContentCacheVerdict.Confirmed,
                        // transport の版・Unity の版・root schema・target の不一致は、別の checkout では有効でありうる。
                        ContentDeliveryFailureCode.CompatibilityMismatch or ContentDeliveryFailureCode.TargetMismatch => ContentCacheVerdict.Foreign,
                        _ => ContentCacheVerdict.Undetermined,
                    };
            }
            // 包まれていない例外は、型が構文の誤りに見えても（FormatException・ArgumentException）判定できない。
            // 構文の誤りを読んだ所（ReadJson・verifier）は InvalidManifest に包んで投げるので、包みの無い物はどこで起きたか分からない
            // （path の組み立てや想定外の経路の ArgumentException を破損と読んで消さない）。
            return ContentCacheVerdict.Undetermined;
        }

        /// <summary>
        /// receipt の値を置き場の path（<paramref name="set"/>・<paramref name="revision"/> は directory の名前）に照らす。
        /// digest の比較はしない（期待の digest との比較は <c>transport.json</c> との自己一致の後で、<see cref="ClassifyDigests"/> が行う）。
        /// </summary>
        internal static ContentCacheVerdict ClassifyReceipt(ContentInstallReceipt? receipt, string set, string revision)
        {
            if (receipt == null || receipt.version < 1) return ContentCacheVerdict.Confirmed;
            if (receipt.version >= 2) return ContentCacheVerdict.Foreign;
            if (string.IsNullOrWhiteSpace(receipt.target)) return ContentCacheVerdict.Confirmed;
            if (!string.Equals(receipt.target, SupportedTarget, StringComparison.Ordinal)) return ContentCacheVerdict.Foreign;
            if (!ContentManifestValidation.Segment(set) || !ContentManifestValidation.Segment(revision)
                || !string.Equals(receipt.contentSet, set, StringComparison.Ordinal)
                || !string.Equals(receipt.revision, revision, StringComparison.Ordinal)
                || !ContentManifestValidation.Hash(receipt.manifestSha256)
                || !DateTime.TryParse(receipt.installedUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _))
                return ContentCacheVerdict.Confirmed;
            return ContentCacheVerdict.Valid;
        }

        /// <summary>
        /// 判定の順の 2 段目と 3 段目: receipt の digest と <c>transport.json</c> の自己一致、その後に期待の digest との比較。
        /// 自己一致まで通って期待と違えば、木を見ずに identity の衝突とする（payload が壊れていても衝突。置き換えない）。
        /// </summary>
        internal static ContentCacheVerdict ClassifyDigests(string receiptDigest, string transportDigest, string? expectedDigest)
        {
            if (!string.Equals(receiptDigest, transportDigest, StringComparison.Ordinal)) return ContentCacheVerdict.Confirmed;
            if (expectedDigest != null && !string.Equals(receiptDigest, expectedDigest, StringComparison.Ordinal))
                return ContentCacheVerdict.IdentityCollision;
            return ContentCacheVerdict.Valid;
        }

        /// <summary>
        /// <c>control/</c> の版つきの記録の版の分類（<c>roots.json</c>・<c>usage.json</c>・<c>budget.json</c>・<c>last-sweep.json</c>）。版が 1 で中身の検査を通れば
        /// <see cref="ContentCacheVerdict.Valid"/>、版が 2 以上なら別の版、それ以外（版が 1 未満、中身の誤り）は確定した破損。
        /// </summary>
        internal static ContentCacheVerdict ClassifyRecord(int version, bool contentValid)
        {
            if (version >= 2) return ContentCacheVerdict.Foreign;
            if (version < 1 || !contentValid) return ContentCacheVerdict.Confirmed;
            return ContentCacheVerdict.Valid;
        }

        /// <summary><c>control/</c> の直下の file 名の扱い。この版が知らない file（<c>*.tmp</c> を除く）は別の版の物として消さない。</summary>
        internal static ContentControlFile ClassifyControlName(string name)
        {
            if (string.Equals(name, "transaction.lock", StringComparison.OrdinalIgnoreCase)) return ContentControlFile.Lock;
            if (string.Equals(name, ContentRetentionRecords.RootsName, StringComparison.OrdinalIgnoreCase)) return ContentControlFile.Roots;
            if (string.Equals(name, ContentRetentionRecords.UsageName, StringComparison.OrdinalIgnoreCase)) return ContentControlFile.Usage;
            if (string.Equals(name, ContentRetentionRecords.BudgetName, StringComparison.OrdinalIgnoreCase)) return ContentControlFile.Budget;
            if (string.Equals(name, ContentRetentionRecords.RetiredKnownGoodName, StringComparison.OrdinalIgnoreCase)) return ContentControlFile.Retired;
            if (string.Equals(name, LastSweepName, StringComparison.OrdinalIgnoreCase)) return ContentControlFile.LastSweep;
            if (name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) return ContentControlFile.Temporary;
            return ContentControlFile.Foreign;
        }

        internal const string LastSweepName = "last-sweep.json";

        /// <summary>親の directory の列挙に成功し、その結果に <paramref name="name"/> が無い時だけ真（大小文字を区別しない）。列挙の失敗は投げる。</summary>
        internal static bool AbsentByListing(string parent, string name)
        {
            if (!Directory.Exists(parent))
            {
                // 親も無いなら、その親の列挙で確かめる（entry の directory ごと消えた時）。
                var grand = Path.GetDirectoryName(parent.TrimEnd(Path.DirectorySeparatorChar));
                return grand != null && AbsentByListing(grand, Path.GetFileName(parent.TrimEnd(Path.DirectorySeparatorChar)));
            }
            return !Directory.GetFileSystemEntries(parent)
                .Any(x => string.Equals(Path.GetFileName(x), name, StringComparison.OrdinalIgnoreCase));
        }

        private static Exception[] Chain(Exception failure)
        {
            var items = new System.Collections.Generic.List<Exception>();
            for (var current = failure; current != null && items.Count < 16; current = current.InnerException)
            {
                if (current is AggregateException aggregate && aggregate.InnerExceptions.Count == 1)
                {
                    items.Add(aggregate);
                    current = aggregate.InnerExceptions[0];
                    items.Add(current);
                    continue;
                }
                items.Add(current);
            }
            return items.ToArray();
        }
    }

    /// <summary><c>control/</c> の直下の file の種別。<see cref="Retired"/> はこの版が退役させた名前（前の版の <c>known-good.json</c>）で、片付けが消す。</summary>
    internal enum ContentControlFile { Lock, Roots, Usage, Budget, LastSweep, Retired, Temporary, Foreign }
}
