#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    public enum ContentUnitIndexSearchState
    {
        /// <summary>digest の合う索引を見つけ、構造と contentSet・revision・target を確かめた。</summary>
        Found,
        /// <summary>どの source にも digest の合う <c>&lt;revision&gt;/revision.json</c> が無い（目的 build の pin の時はこれになる）。</summary>
        NotFound,
        /// <summary>digest の合う bytes が索引として読めない（構造・版の失敗）。同じ digest の bytes はどの source でも同じなので、次の source を見ない。</summary>
        IndexInvalid,
        /// <summary>digest の合う索引の contentSet・revision・target が要求と違う。次の source を見ない。</summary>
        IdentityMismatch,
        /// <summary>呼び手の取消。</summary>
        Canceled,
    }

    /// <summary><see cref="ContentUnitAcquisition.FindIndexAsync"/> の結果。</summary>
    public sealed class ContentUnitIndexSearchResult
    {
        internal ContentUnitIndexSearchResult(ContentUnitIndexSearchState state, string reason, ContentRevisionIndex? index,
            IContentArtifactSource? source, int sourcePosition)
        { State = state; Reason = reason; Index = index; Source = source; SourcePosition = sourcePosition; }

        public ContentUnitIndexSearchState State { get; }
        public string Reason { get; }
        /// <summary>検証済みの索引（<see cref="ContentUnitIndexSearchState.Found"/> の時だけ）。</summary>
        public ContentRevisionIndex? Index { get; }
        /// <summary>索引を読んだ source（呼び手が渡した物そのもの。<see cref="ContentUnitIndexSearchState.Found"/> の時だけ）。破棄は呼び手の仕事。</summary>
        public IContentArtifactSource? Source { get; }
        /// <summary>索引を読んだ source の、渡した列の中の位置（0 から。見つからなければ -1）。</summary>
        public int SourcePosition { get; }
    }

    /// <summary><see cref="ContentUnitAcquisition.VerifyInstalledSet"/> の結果。成功は利用権ではなく、起動の登録は同じ検証をやり直す。</summary>
    public sealed class ContentUnitSetVerification
    {
        internal ContentUnitSetVerification(bool isValid, string reason, ContentRevisionIndex? index, IReadOnlyList<string> units,
            string? bootstrapManifestPath)
        { IsValid = isValid; Reason = reason; Index = index; Units = units; BootstrapManifestPath = bootstrapManifestPath; }

        public bool IsValid { get; }
        public string Reason { get; }
        /// <summary>検証した索引（成功の時だけ）。</summary>
        public ContentRevisionIndex? Index { get; }
        /// <summary>検証した単位（登録の順）。失敗の時は空。</summary>
        public IReadOnlyList<string> Units { get; }
        /// <summary>bootstrap の単位の installed の <c>transport.json</c> の絶対 path（成功の時だけ）。宣言の照合と表現・runtime 既定値の出所。</summary>
        public string? BootstrapManifestPath { get; }
    }

    // 索引の探し方と、installed の組の検証の公開の口。単位の組の取得（ContentUnitAcquisition.cs）と同じ変更理由で、file の行数のためだけに分けている。
    public static partial class ContentUnitAcquisition
    {
        /// <summary>
        /// 索引（<c>&lt;revision&gt;/revision.json</c>）を source の列から渡された順に探す。無い・読めない（不在・不通・例外・上限を超える大きさ）と
        /// bytes の digest の違い（目的 build の pin や別の bytes）は次の source へ進む。digest の合った bytes は以後の source を見ずに確定し、
        /// 索引の構造の検証に落ちれば <see cref="ContentUnitIndexSearchState.IndexInvalid"/>、contentSet・revision・target が要求と違えば
        /// <see cref="ContentUnitIndexSearchState.IdentityMismatch"/> で止まる（同じ digest の bytes はどの source でも同じなので、次の source で直らない）。
        /// </summary>
        /// <remarks>
        /// source は呼び手が作って渡し、ここでは作らない（test が記録の包みを渡せる）。破棄も呼び手の仕事。取得と登録はそれぞれ自分の段で
        /// 索引の文脈との照合を持ち続ける（ここで確かめたことを後の段の根拠にしない）。
        /// </remarks>
        public static async Task<ContentUnitIndexSearchResult> FindIndexAsync(IReadOnlyList<IContentArtifactSource> sources, string contentSet,
            string target, string revision, string digest, CancellationToken cancellationToken)
        {
            if (sources == null || sources.Any(x => x == null)) throw new ArgumentNullException(nameof(sources));
            ContentOriginQuery.RequireSegment(contentSet, nameof(contentSet));
            ContentOriginQuery.RequireSegment(target, nameof(target));
            ContentOriginQuery.RequireSegment(revision, nameof(revision));
            if (!ContentManifestValidation.Hash(digest)) throw new ArgumentException("The digest must be 64 lowercase hex characters.", nameof(digest));
            var path = revision + "/" + ContentRevisionIndex.FileName;
            var skipped = new List<string>();
            for (var i = 0; i < sources.Count; i++)
            {
                if (cancellationToken.IsCancellationRequested) return Canceled();
                byte[] bytes;
                try { bytes = await ReadIndexAsync(sources[i], path, cancellationToken); }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { return Canceled(); }
                catch (Exception ex)
                {
                    // 不在・不通・上限を超える大きさ・取得口の例外は、この source に索引が無いのと同じく次へ進む。
                    skipped.Add("source " + i + ": " + ex.Message);
                    continue;
                }
                if (!string.Equals(ContentDeliveryFiles.Sha256(bytes), digest, StringComparison.Ordinal))
                {
                    skipped.Add("source " + i + ": the bytes have another digest");
                    continue;
                }
                var index = ContentRevisionIndex.Read(bytes, digest);
                if (!index.IsValid)
                    return new ContentUnitIndexSearchResult(ContentUnitIndexSearchState.IndexInvalid,
                        "The revision index with digest " + digest + " is invalid: " + index.Failure + ": " + index.Detail, null, null, -1);
                var mismatch = !string.Equals(index.ContentSet, contentSet, StringComparison.Ordinal) ? "content set"
                    : !string.Equals(index.Revision, revision, StringComparison.Ordinal) ? "revision"
                    : !string.Equals(index.Target, target, StringComparison.Ordinal) ? "target"
                    : null;
                if (mismatch != null)
                    return new ContentUnitIndexSearchResult(ContentUnitIndexSearchState.IdentityMismatch,
                        "The revision index with digest " + digest + " does not match the requested " + mismatch + ".", null, null, -1);
                return new ContentUnitIndexSearchResult(ContentUnitIndexSearchState.Found, "Found " + path + " in source " + i + ".", index, sources[i], i);
            }
            return new ContentUnitIndexSearchResult(ContentUnitIndexSearchState.NotFound,
                "No source has " + path + " with digest " + digest + (skipped.Count == 0 ? "." : " (" + string.Join("; ", skipped) + ")."), null, null, -1);

            static ContentUnitIndexSearchResult Canceled() =>
                new(ContentUnitIndexSearchState.Canceled, "Canceled by the caller.", null, null, -1);
        }

        /// <summary>
        /// installed の単位の組を、呼び手が渡した索引の digest で検証する（cache の索引の写しを digest で照合し直し、各単位の receipt と manifest の
        /// digest が索引の値と一致し、祖先が組にあること）。<paramref name="units"/> が null なら索引の bootstrap の組（bootstrap の単位とその祖先）を検証する。
        /// 検証の規則は起動の登録と同じ物で、host に写させない。
        /// </summary>
        public static ContentUnitSetVerification VerifyInstalledSet(ContentCacheStore store, string contentSet, string target, string revision,
            string indexSha256, IEnumerable<string>? units)
        {
            if (store == null) throw new ArgumentNullException(nameof(store));
            try
            {
                var verified = units == null
                    ? InstalledRevisionUnits.VerifyBootstrap(store, contentSet, revision, indexSha256, target)
                    : InstalledRevisionUnits.Verify(store, contentSet, revision, indexSha256, units, target);
                var bootstrap = Array.IndexOf(verified.UnitNames.ToArray(), verified.Index.BootstrapUnit);
                var manifest = bootstrap < 0 ? null : Path.Combine(verified.Units[bootstrap].RevisionRoot, "transport.json");
                return new ContentUnitSetVerification(true, string.Empty, verified.Index, verified.UnitNames, manifest);
            }
            catch (ContentDeliveryException ex)
            {
                return new ContentUnitSetVerification(false, ex.Code + ": " + ex.Message, null, Array.Empty<string>(), null);
            }
            catch (ArgumentException ex)
            {
                return new ContentUnitSetVerification(false, "InvalidManifest: " + ex.Message, null, Array.Empty<string>(), null);
            }
        }
    }
}
