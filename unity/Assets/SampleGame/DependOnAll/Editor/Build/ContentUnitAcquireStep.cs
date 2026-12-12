#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>取得の操作の worker の結果: 目的 build の取得の結果と、単位の段に入った時だけの単位の段の結果。</summary>
    internal sealed class ContentAcquireWork
    {
        private IDisposable? _held;

        /// <param name="held">取得が検証した entry の読みの lease の保持（成功した取得の時だけ。持ち主はこの結果）。</param>
        internal ContentAcquireWork(ContentAcquisitionResult? whole, ContentUnitStepResult? units, IDisposable? held = null)
        {
            if (whole == null && units == null) throw new ArgumentException("A work result needs a result.");
            Whole = whole;
            Units = units;
            _held = held;
        }

        /// <summary>保持を持つか（まだ返していない）。</summary>
        internal bool Holding => _held != null;

        /// <summary>
        /// 保持を返す（何度呼んでもよく、どの thread からでもよい）。完了の処理が選択の根の宣言の呼び出しが返った後に、宣言の状態に依らず呼ぶ。
        /// 完了の処理を通らない経路（取消、例外、reload）でも呼ぶ。返せなかった lease は process の終わりで外れるので、投げない。
        /// </summary>
        internal void ReleaseHeld()
        {
            try { System.Threading.Interlocked.Exchange(ref _held, null)?.Dispose(); }
            catch (Exception) { /* 保持の返却の失敗で取得の結果を変えない */ }
        }

        /// <summary>今の取得（<see cref="ContentAcquisition.AcquireAsync"/>）の結果。単位の pin で単位の段に入った時は null。</summary>
        internal ContentAcquisitionResult? Whole { get; }
        /// <summary>単位の段の結果（単位の pin が索引を指した、または調停が <see cref="ContentAcquisitionState.UnitRevision"/> を返した時だけ）。</summary>
        internal ContentUnitStepResult? Units { get; }
    }

    /// <summary>単位の段の結果。<see cref="State"/> は索引の探しの失敗か単位の組の取得の状態の名前。</summary>
    internal sealed class ContentUnitStepResult
    {
        internal ContentUnitStepResult(string state, string reason, string revision, string indexSha256, string targetOriginId,
            ContentDigestAuthority authority, ContentUnitIndexSearchResult search, ContentUnitAcquisitionResult? acquisition,
            ContentUnitRecordsResult? records = null)
        {
            State = state; Reason = reason; Revision = revision; IndexSha256 = indexSha256; TargetOriginId = targetOriginId;
            Authority = authority; Search = search; Acquisition = acquisition; Records = records;
        }

        internal string State { get; }
        internal string Reason { get; }
        internal string Revision { get; }
        internal string IndexSha256 { get; }
        /// <summary>head で選んだ時の取得元の id（pin の時は空）。</summary>
        internal string TargetOriginId { get; }
        internal ContentDigestAuthority Authority { get; }
        internal ContentUnitIndexSearchResult Search { get; }
        /// <summary>組の取得の結果（索引を見つけた時だけ）。</summary>
        internal ContentUnitAcquisitionResult? Acquisition { get; }
        internal bool Acquired => Acquisition?.State == ContentUnitAcquisitionState.Acquired;
        /// <summary>単位の記録の写しの結果（組を取れた時だけ。<see cref="State"/> を変えない）。</summary>
        internal ContentUnitRecordsResult? Records { get; }
    }

    /// <summary>
    /// 取得の操作の単位の段。きっかけ（Manual・PlayEntry・Request）に依らず、取得の操作の worker がここを通る。
    /// <list type="bullet">
    /// <item>pin があれば、まず索引を pin の revision と digest で探す。見つかれば単位の段、どこにも無ければ今の目的 build の取得（pin）、
    /// 索引が壊れている・別の revision の物・取消なら取得の失敗（全体の取得を呼ばない）。</item>
    /// <item>pin が無ければ今の取得を呼び、調停が単位の revision を返した時だけ、その revision と索引の digest で索引を探して単位の段へ進む。</item>
    /// <item>単位の段は bootstrap の組を取る。単位の段に入った後の失敗は取得の失敗で終わり、目的 build の取得や下位の取得元の head へ移らない。</item>
    /// <item>組を取れた時（<see cref="ContentUnitAcquisitionState.Acquired"/>）だけ、続けて索引の全ての単位の記録の写しを置く（上書きの計画が読む）。
    /// 選んでいない単位の content は取らず、transport.json だけを読む。写しの失敗と取消は組の取得の結果を変えない（呼び手が注意と attempt に残す）。</item>
    /// </list>
    /// 索引の source の列は取得元の設定と同じ順（手元 → LAN）で、port（<see cref="ContentAcquirePorts.ArtifactSources"/>）が作る。
    /// 記録（選んだ base）の保存はしない（呼び手が結果の欄を作る時に、組を取れた時だけ書く）。
    /// <para>
    /// 取得は保持つきの口（<see cref="ContentAcquisition.AcquireHeldAsync"/>・<see cref="ContentUnitAcquisition.AcquireHeldAsync"/>）で行い、成功した
    /// 取得の保持を <see cref="ContentAcquireWork"/> に載せて main thread の完了の処理へ運ぶ（取得から選択の根の宣言までの間、取得した entry を
    /// 別の process の確保から守る）。ここで投げる時は、持っている保持を返してから投げる。
    /// </para>
    /// </summary>
    internal static class ContentUnitAcquireStep
    {
        internal static async Task<ContentAcquireWork> RunAsync(ContentAcquirePorts ports, ContentAcquireSettings settings, ContentAcquisitionRequest request,
            IProgress<ContentAcquisitionProgress> progress, IProgress<ContentUnitAcquisitionProgress> unitProgress, CancellationToken token)
        {
            var store = new ContentCacheStore(settings.CacheRoot);
            if (request.Pin != null)
            {
                var sources = ports.ArtifactSources(settings);
                try
                {
                    var search = await ContentUnitAcquisition.FindIndexAsync(sources, request.ContentSet, request.Target, request.Pin.Revision,
                        request.Pin.ManifestSha256, token);
                    if (search.State == ContentUnitIndexSearchState.NotFound)
                    {
                        var held = await ports.Acquire(request, settings.Origins, store, progress, token);
                        return new ContentAcquireWork(held.Result, null, held);
                    }
                    if (search.State != ContentUnitIndexSearchState.Found)
                        return new ContentAcquireWork(null, Failed(search, request.Pin.Revision, request.Pin.ManifestSha256, "", ContentDigestAuthority.Pinned));
                    var (units, unitsHeld) = await AcquireSetAsync(ports, settings, request, store, search, sources, request.Pin.Revision,
                        request.Pin.ManifestSha256, "", ContentDigestAuthority.Pinned, unitProgress, token);
                    return new ContentAcquireWork(null, units, unitsHeld);
                }
                finally { Dispose(sources); }
            }

            var wholeHeld = await ports.Acquire(request, settings.Origins, store, progress, token);
            var whole = wholeHeld.Result;
            if (whole.State != ContentAcquisitionState.UnitRevision) return new ContentAcquireWork(whole, null, wholeHeld);
            // 単位の revision を指した head の結果は install していないので何も持たない。
            wholeHeld.Dispose();
            var revision = whole.Revision!;
            var digest = whole.IndexSha256!;
            var headSources = ports.ArtifactSources(settings);
            try
            {
                var search = await ContentUnitAcquisition.FindIndexAsync(headSources, request.ContentSet, request.Target, revision, digest, token);
                if (search.State != ContentUnitIndexSearchState.Found)
                    return new ContentAcquireWork(whole, Failed(search, revision, digest, whole.TargetOriginId ?? "", ContentDigestAuthority.Declared));
                var (units, unitsHeld) = await AcquireSetAsync(ports, settings, request, store, search, headSources, revision, digest,
                    whole.TargetOriginId ?? "", ContentDigestAuthority.Declared, unitProgress, token);
                return new ContentAcquireWork(whole, units, unitsHeld);
            }
            finally { Dispose(headSources); }
        }

        private static async Task<(ContentUnitStepResult Step, IDisposable Held)> AcquireSetAsync(ContentAcquirePorts ports, ContentAcquireSettings settings,
            ContentAcquisitionRequest request, ContentCacheStore store, ContentUnitIndexSearchResult search, IReadOnlyList<IContentArtifactSource> sources,
            string revision, string digest, string targetOrigin, ContentDigestAuthority authority, IProgress<ContentUnitAcquisitionProgress> unitProgress,
            CancellationToken token)
        {
            // 祖先の単位は組の取得が足すので、選ぶのは bootstrap の単位だけ。
            var unitRequest = new ContentUnitAcquisitionRequest(request.ContentSet, request.Target, request.UnityVersion, request.RootSchemaVersion,
                revision, digest, new[] { search.Index!.BootstrapUnit }, request.DiskBudgetBytes);
            var held = await ports.AcquireUnits(unitRequest, search.Source!, settings.Origins, store, unitProgress, token);
            try
            {
                var result = held.Result;
                ContentUnitRecordsResult? records = null;
                if (result.State == ContentUnitAcquisitionState.Acquired)
                {
                    // 写しの予約は取った組を追い出さない。失敗・取消は取得の状態を変えない。
                    records = await ports.StoreUnitRecords(sources, store, result.Index!, request.DiskBudgetBytes, result.Selected, token);
                }
                return (new ContentUnitStepResult(result.State.ToString(), result.Reason, revision, digest, targetOrigin, authority, search, result, records), held);
            }
            catch
            {
                held.Dispose();
                throw;
            }
        }

        private static ContentUnitStepResult Failed(ContentUnitIndexSearchResult search, string revision, string digest, string targetOrigin,
            ContentDigestAuthority authority) =>
            new(search.State.ToString(), "The revision index of " + revision + " was not usable: " + search.Reason, revision, digest, targetOrigin,
                authority, search, null);

        private static void Dispose(IReadOnlyList<IContentArtifactSource> sources)
        {
            foreach (var source in sources)
            {
                try { source.Dispose(); }
                catch (Exception) { /* 取得口の破棄の失敗は取得の結果を変えない */ }
            }
        }

        /// <summary>既定の索引の source の列: 取得元の設定と同じ順（手元の root → 使える LAN の URL）。</summary>
        internal static IReadOnlyList<IContentArtifactSource> DefaultSources(ContentAcquireSettings settings)
        {
            var sources = new List<IContentArtifactSource>();
            if (!string.IsNullOrWhiteSpace(settings.OriginRoot)) sources.Add(new LocalContentArtifactSource(settings.OriginRoot));
            if (!string.IsNullOrWhiteSpace(settings.LanBaseUrl) && ContentOriginSettings.TryLanUri(settings.LanBaseUrl, out var lan))
                sources.Add(new HttpContentArtifactSource(lan));
            return sources;
        }
    }
}
