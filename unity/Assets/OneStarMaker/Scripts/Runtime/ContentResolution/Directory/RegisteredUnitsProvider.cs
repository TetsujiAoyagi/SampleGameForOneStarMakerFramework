#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Runtime.ContentResolution
{
    /// <summary>
    /// 単位に分けた revision から登録した session を、要求時解決の 1 つの供給元として答える。候補は索引が key の単位を答える全ての key に返し
    /// （その単位が登録済みでもまだでも）、採用された候補の単位がまだなら準備（<see cref="IContentCandidatePreparation"/>）で供給に取得・登録させる。
    /// 照合（<see cref="IContentSourceBinding"/>）は、今の層の解決が候補の単位の登録済みの層を指し、identity がその層の検証済みの値と等しい時だけ真。
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="FindAsync"/> は取得しない（副作用を持たない）。採られない候補の単位を取らないため、取得は loader が採った候補の準備だけで行う。
    /// </para>
    /// <para>
    /// 候補の identity は (contentSet、単位の identity、target、索引の単位の manifest の digest)。1 つの session の候補は全て 1 つの索引の digest の
    /// 単位なので、要求をまたぐ revision の一貫は構成で保たれる。事実は索引の Unity の版と root schema の版と、索引の digest
    /// （<see cref="ContentCompatibilityFactKeys.UnitRevisionIndexSha256"/>）。
    /// </para>
    /// <para>
    /// 寿命は session と同じ。session の token を取らず native の load もしない。close・Play 停止・止めた状態の後は
    /// <see cref="ContentAvailabilityStatus.Unavailable"/> を返し、照合は偽になる。
    /// </para>
    /// </remarks>
    internal sealed class RegisteredUnitsProvider : IContentProvider, IContentSourceBinding, IContentCandidatePreparation
    {
        /// <summary>単位の session の供給元の id。</summary>
        internal const string UnitsId = "registered-content-units";

        private readonly ContentDirectorySession _session;

        /// <exception cref="ArgumentException">session が単位の列の登録でない。</exception>
        internal RegisteredUnitsProvider(ContentDirectorySession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            if (session.VerifiedUnits == null)
                throw new ArgumentException("Only a session registered from a revision divided into units can be a units provider.", nameof(session));
        }

        public string Id => UnitsId;

        /// <summary>
        /// 登録した revision の identity（revision と索引の digest）。起動の log の 1 行に出す値で、候補の照合には使わない
        /// （候補は単位ごとの identity と manifest の digest で照合する）。
        /// </summary>
        internal ContentIdentity Identity
        {
            get
            {
                var units = _session.VerifiedUnits!;
                return new ContentIdentity(units.ContentSet, units.Revision, units.Target, units.IndexSha256);
            }
        }

        public ContentSourceKind SourceKind => ContentSourceKind.ContentDirectory;

        public ValueTask<ContentAvailability> FindAsync(ContentRequest request, CancellationToken cancellationToken)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            cancellationToken.ThrowIfCancellationRequested();
            if (!_session.IsAccepting)
                return new ValueTask<ContentAvailability>(new ContentAvailability(
                    ContentAvailabilityStatus.Unavailable, reason: "The registered content directory is no longer accepting loads."));
            if (!TryMapKind(request.Kind, out var kind))
                return NotFound();
            var units = _session.VerifiedUnits!;
            // 上書きを重ねた単位の session: 層の解決（session と共有）が上書きの層を選んだ要求には候補を返さない。上書きの候補は
            // 上書きの供給元（SourceKind が ContentOverlay）が返す。1 つの供給元から 2 種の候補を返すと resolver が捨てる。
            var resolution = _session.ResolveEntry(request.LogicalKey, kind, request.Representation);
            if (resolution.Layer != null && resolution.Layer.IsOverlay)
                return new ValueTask<ContentAvailability>(new ContentAvailability(ContentAvailabilityStatus.NotFound,
                    reason: "The overlay layer holds the entry for this request and was selected."));
            var unitName = units.Index.FindUnitOf(kind, request.LogicalKey, request.Representation);
            if (unitName == null)
                return NotFound();
            string representation;
            if (_session.HasUnit(unitName))
            {
                var entry = resolution.Entry;
                if (entry == null) return NotFound();
                representation = ContentEntryMatch.EffectiveRepresentation(entry.Representation);
            }
            else if (_session.OverlayLayer != null && resolution.UnregisteredUnit == null)
            {
                // 上書きを重ねた session で、解決が未登録の単位を指さない（上書きの Full で答える要求）。単位の候補を出さない。
                return NotFound();
            }
            else
            {
                // まだ登録していない単位: 表現は単位の中の今の規則（要求の表現が無ければ Full）を索引の root の一覧で決める。
                // 登録の後の root の entry の集合が索引と等しいことは、追加の区間の検査が確かめる。
                var requested = ContentEntryMatch.EffectiveRepresentation(request.Representation);
                var kindName = kind.ToString();
                var roots = units.Index.FindUnit(unitName)!.Roots
                    .Where(x => x.logicalKey == request.LogicalKey && x.kind == kindName)
                    .Select(x => ContentEntryMatch.EffectiveRepresentation(x.representation)).ToArray();
                representation = roots.Contains(requested, StringComparer.Ordinal) ? requested : ContentEntryMatch.Full;
            }
            var unit = units.Index.FindUnit(unitName)!;
            var candidate = new ContentCandidate(
                Id,
                SourceKind,
                request.LogicalKey,
                request.Kind,
                representation,
                new ContentIdentity(units.ContentSet, unit.Identity, units.Target, unit.ManifestSha256),
                // 参照は opaque。install 先の path を記録へ出さない。
                null,
                ContentAcceptanceBasis.VerifiedDigest,
                ContentLoadPath.ContentDirectory,
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [ContentCompatibilityFactKeys.EngineVersion] = units.Index.UnityVersion,
                    [ContentCompatibilityFactKeys.RootSchemaVersion] = units.Index.RootSchemaVersion.ToString(CultureInfo.InvariantCulture),
                    [ContentCompatibilityFactKeys.UnitRevisionIndexSha256] = units.IndexSha256,
                });
            return new ValueTask<ContentAvailability>(new ContentAvailability(ContentAvailabilityStatus.Available, candidate));
        }

        /// <summary>
        /// 候補の単位がまだ登録されていなければ、session の供給に取得・検証・登録させて待つ（完了は main thread）。登録済みなら何もしない。
        /// 供給を付けない session の未登録の単位は失敗。
        /// </summary>
        public async UniTask PrepareAsync(ContentCandidate candidate, IAssetManagement assetManagement, CancellationToken cancellationToken)
        {
            if (candidate == null) throw new ArgumentNullException(nameof(candidate));
            cancellationToken.ThrowIfCancellationRequested();
            var unitName = UnitOf(candidate)
                ?? throw new InvalidOperationException("The candidate does not name a unit of the registered revision index.");
            if (_session.HasUnit(unitName)) return;
            var supply = _session.Supply
                ?? throw new InvalidOperationException("Unit " + unitName + " is not registered and no unit supply is attached to the content directory session.");
            await supply.EnsureRegisteredAsync(unitName, cancellationToken);
        }

        /// <inheritdoc />
        public bool IsLoadedBy(ContentCandidate candidate, IAssetManagement assetManagement)
        {
            if (candidate == null || assetManagement == null)
                return false;
            // 実物の AssetManagement だけを信じる。wrapper や別実装が今どの directory を読むかは、ここから確かめられない。
            if (!(assetManagement is AssetManagement.AssetManagement concrete) || !concrete.IsInstalledContentDirectory(_session))
                return false;
            if (!_session.IsAccepting
                || !string.Equals(candidate.ProviderId, Id, StringComparison.Ordinal)
                || candidate.SourceKind != SourceKind
                || candidate.AcceptanceBasis != ContentAcceptanceBasis.VerifiedDigest
                || candidate.LoadPath != ContentLoadPath.ContentDirectory
                || !TryMapKind(candidate.Kind, out var kind))
                return false;
            // 今の層の解決が候補の単位の登録済みの層を指し、identity がその層の検証済みの値と全欄一致すること。未登録の単位の候補は偽。
            var layer = _session.ResolveEntry(candidate.LogicalKey, kind, candidate.Representation).Layer;
            if (layer?.UnitName == null) return false;
            var units = _session.VerifiedUnits!;
            for (var i = 0; i < units.UnitNames.Count; i++)
            {
                if (!string.Equals(units.UnitNames[i], layer.UnitName, StringComparison.Ordinal)) continue;
                var verified = units.Units[i];
                return candidate.Identity.Equals(new ContentIdentity(units.ContentSet, verified.Identity, units.Target, verified.ManifestSha256));
            }
            return false;
        }

        // 候補の key の単位（索引の答え）。候補の identity がその単位の値でなければ null。
        private string? UnitOf(ContentCandidate candidate)
        {
            if (!TryMapKind(candidate.Kind, out var kind)) return null;
            var units = _session.VerifiedUnits!;
            var name = units.Index.FindUnitOf(kind, candidate.LogicalKey, candidate.Representation);
            if (name == null) return null;
            var unit = units.Index.FindUnit(name)!;
            return candidate.Identity.Equals(new ContentIdentity(units.ContentSet, unit.Identity, units.Target, unit.ManifestSha256)) ? name : null;
        }

        private static ValueTask<ContentAvailability> NotFound()
            => new(new ContentAvailability(ContentAvailabilityStatus.NotFound, reason: "No matching entry in the registered revision index."));

        private static bool TryMapKind(ContentKind kind, out BuildContentKind mapped)
        {
            switch (kind)
            {
                case ContentKind.Scene:
                    mapped = BuildContentKind.Scene;
                    return true;
                case ContentKind.Object:
                    mapped = BuildContentKind.Object;
                    return true;
                default:
                    mapped = default;
                    return false;
            }
        }
    }
}
