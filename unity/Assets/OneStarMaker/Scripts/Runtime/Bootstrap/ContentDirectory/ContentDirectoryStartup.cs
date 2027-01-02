#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.ContentResolution;
using OneStarMaker.Runtime.SceneSystem;
using UnityEngine;

namespace OneStarMaker.Runtime
{
    /// <summary>
    /// 1 回の起動の Content Directory の持ち主。Addressables の封じ、登録、要求時解決の配線、close、Play 停止を受け持つ。
    /// <para>
    /// 起動ごとに 1 つ作る（directory を使わない起動でも作り、<see cref="IsDirectory"/> が偽になる）。<see cref="CompletePlayStop"/> の後は
    /// 終端で、登録を始めない。止まった起動の続きが後から動いても、次の起動の登録に触れないためである。
    /// </para>
    /// <para>AssetManagement は持たず、呼ばれるたびに受け取る。所有者は起動処理のままである。</para>
    /// </summary>
    internal sealed class ContentDirectoryStartup
    {
        /// <summary>Addressables を封じた事を示す log の文言（Editor の Play 入口の record が起動の log から探す）。</summary>
        internal const string SealedLogMarker = "Addressables backend sealed";

        private readonly ContentDirectoryStartupConfiguration? _configuration;
        private bool _stopped;

        /// <param name="configuration">決定済みの構成。directory で始めない起動では null。</param>
        /// <param name="playerKind">検証済みの baked の種類。Player の構成でなければ Smoke。</param>
        internal ContentDirectoryStartup(ContentDirectoryStartupConfiguration? configuration, PlayerContentKind playerKind = PlayerContentKind.Smoke)
        {
            _configuration = configuration;
            PlayerKind = playerKind;
        }

        /// <summary>
        /// 構成を決め、directory なら Addressables の取得経路を封じてから持ち主を返す。
        /// 設定の読み込みだけが封じる前の Addressables の利用で、以後の起動（UICommon・SceneResourceMap）は directory の読み口を使う。
        /// </summary>
        /// <exception cref="ContentDirectoryException">設定が規則に合わない（<see cref="ContentDirectoryStartupConfiguration.Decide"/>）。</exception>
        internal static ContentDirectoryStartup Begin(AppConfig config, in ContentDirectoryStartupContext context,
            AssetManagement.AssetManagement assetManagement)
        {
            if (assetManagement == null) throw new ArgumentNullException(nameof(assetManagement));
            var configuration = ContentDirectoryStartupConfiguration.Decide(config, context);
            if (configuration != null)
            {
                assetManagement.SealAddressables();
                // 検証 Play の起動の log で「封じた」ことを確かめる目印でもある。
                Debug.Log("[AppInit] Content directory mode: " + SealedLogMarker + " after reading the configuration. " +
                          "Only Content Directory loads are accepted from here on.");
            }
            return new ContentDirectoryStartup(configuration, context.PlayerKind);
        }

        internal bool IsDirectory => _configuration != null;
        /// <summary>単位に分けた revision から始める構成か。</summary>
        internal bool StartsFromUnits => _configuration?.Units != null;
        internal string BuildIdentity => _configuration?.BuildIdentity ?? string.Empty;
        internal string Representation => _configuration?.Representation ?? string.Empty;
        /// <summary>初回 Scene。directory で始めない起動と、設定に無い時は空。</summary>
        internal string FirstScene => _configuration?.FirstScene ?? string.Empty;
        internal PlayerContentKind PlayerKind { get; }

        /// <summary>登録した session。登録の前と、close・Play 停止の後は null。</summary>
        internal ContentDirectorySession? Session { get; private set; }
        internal bool HasUnitSession => Session?.VerifiedUnits != null;

        /// <summary>要求時解決の loader。配線していない起動では null。</summary>
        internal ContentRequestLoader? Loader { get; private set; }
        internal bool HasSnapshotProvider { get; private set; }

        /// <summary>
        /// 構成の directory を登録し、AssetManagement に install して <see cref="Session"/> に持つ。
        /// 失敗は起動の失敗で、上書きの登録に失敗しても base だけの登録へやり直さない。
        /// </summary>
        /// <exception cref="OperationCanceledException">Play 停止の後に呼ばれた。native には触らない。</exception>
        internal UniTask RegisterAsync(IAssetManagement? assetManagement, CancellationToken cancellationToken)
            => RegisterAsync(assetManagement, _ => new UnityContentDirectoryBackend(),
                (session, origins, store, digest, budget) => new ContentUnitSupply(session, origins, store, digest, budget), cancellationToken);

        /// <param name="backendFor">登録する層の名前ごとの native の口。名前は単位の名前か、base の build の identity か、上書きの identity。</param>
        /// <param name="createSupply">単位の供給の作り方。</param>
        internal async UniTask RegisterAsync(IAssetManagement? assetManagement, Func<string, IContentNativeDirectory> backendFor,
            Func<ContentDirectorySession, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore, string, long, ContentUnitSupply> createSupply,
            CancellationToken cancellationToken)
        {
            if (_stopped) throw new OperationCanceledException("The startup that owns this content directory has already stopped.");
            var configuration = _configuration
                ?? throw new InvalidOperationException("Content directory configuration is unavailable.");
            if (configuration.Units is { } units)
            {
                // 単位に分けた revision: bootstrap の組を登録して install し、供給を付ける。失敗の時の後片付けは Install が持つ。
                if (assetManagement is not AssetManagement.AssetManagement unitAssets)
                    throw new InvalidOperationException("The configured asset manager cannot install a content directory session.");
                // bootstrap の組を install した直後に session を持つ。上書きの前に残りの単位を待つ間に Play 停止か起動の失敗が来ても、
                // この持ち主の後始末が登録を解除できるようにするため。順は Install が持つ。
                var unitSession = await ContentUnitStartup.Install(units, ContentDirectoryStartupConfiguration.Target, unitAssets,
                    backendFor, createSupply, installed => Session = installed, cancellationToken);
                WarnOnDeclarationMismatch(unitSession.Declaration, configuration);
                Debug.Log(ContentUnitStartup.FormatRegistered(unitSession));
                if (units.Overlay is { } unitOverlay)
                    Debug.Log(ContentOverlayStartup.FormatRegistered(unitOverlay.Identity, units.Revision, unitOverlay.Path));
                return;
            }

            var overlay = configuration.Overlay;
            var verified = configuration.VerifiedRevision;
            if (overlay != null && verified == null)
                throw new InvalidOperationException("A content overlay requires a verified base revision.");
            if (overlay?.Digest != null)
                VerifyOverlayDigest(overlay, verified!);
            var session = overlay != null
                ? ContentDirectorySession.RegisterVerifiedWithOverlay(verified!, backendFor(configuration.BuildIdentity),
                    overlay.Path, overlay.Identity, backendFor(overlay.Identity))
                : verified != null
                ? ContentDirectorySession.RegisterVerified(verified, backendFor(configuration.BuildIdentity))
                : ContentDirectorySession.Register(configuration.Path, configuration.BuildIdentity,
                    ContentDirectoryStartupConfiguration.Target, backendFor(configuration.BuildIdentity));
            if (overlay != null)
                Debug.Log(ContentOverlayStartup.FormatRegistered(overlay.Identity, verified!.Identity, overlay.Path));
            try
            {
                if (assetManagement is not AssetManagement.AssetManagement assets)
                    throw new InvalidOperationException("The configured asset manager cannot install a content directory session.");
                assets.InstallContentDirectory(session);
            }
            catch
            {
                // Session に持つ前の失敗でも、登録済みの directory を閉じる。閉じるのに失敗しても元の起動の失敗を投げ、両方を診断できるようにする。
                try { await session.CloseAsync(); }
                catch (Exception cleanupException)
                { Debug.LogError($"[AppInit] Content directory cleanup after install failure failed: {cleanupException}"); }
                throw;
            }
            Session = session;
            WarnOnDeclarationMismatch(session.Declaration, configuration);
            // 登録の位置を外から読む印（Editor と 2 つの種類の Player のどれでも、登録に成功した時に 1 回）。
            // installed は検証済みの pair、directory は path の指定（Player の同梱の directory を含む）。
            Debug.Log($"[AppInit] Content directory registered: identity={session.BuildIdentity} " +
                      $"from={(verified != null ? "installed" : "directory")}");
        }

        /// <summary>登録した session を要求時解決の供給元にし、SceneDirector が要求に明示する fallback の表現を返す（配線しない時は空）。</summary>
        internal string WireContentResolution(IAssetManagement? assetManagement)
        {
            if (assetManagement is not AssetManagement.AssetManagement assets)
                throw new InvalidOperationException("The configured asset manager cannot serve content resolution.");
            var configuration = _configuration
                ?? throw new InvalidOperationException("Content directory configuration is unavailable.");
            var session = Session ?? throw new InvalidOperationException("The content directory is not registered.");
            var result = ContentResolutionWiring.Wire(session, assets, configuration.ExpectsEditorSnapshots);
            Loader = result.Loader;
            HasSnapshotProvider = result.HasSnapshotProvider;
            return result.FallbackRepresentation;
        }

        /// <summary>Player の初回 Scene の後の、単位の cache の記録と先読み（<see cref="PlayerUnitCacheStartup.ContinueAsync"/>）。</summary>
        internal UniTask ContinuePlayerCacheAsync(ISceneInstance? firstScene, string dataPath, CancellationToken cancellationToken, Action<string> report)
            => PlayerUnitCacheStartup.ContinueAsync(firstScene, Session, _configuration?.Units, dataPath, cancellationToken, report,
                session =>
                {
                    // 記録を待つ間に止まった起動は先読みを始めない。
                    if (ReferenceEquals(session, Session)) ContentUnitStartup.StartPrefetch(session);
                });

        /// <summary>
        /// directory を閉じ、成功した時だけ <see cref="Session"/> を手放す。失敗した時は持ち続け、Play 停止が解除をやり直す。
        /// 待つ間に起動が取消されたかは、呼び手が確かめる。
        /// </summary>
        internal async UniTask CloseAsync(AssetManagement.AssetManagement assetManagement)
        {
            await assetManagement.CloseContentDirectoryAsync();
            Session = null;
        }

        /// <summary>
        /// Play 停止。登録していれば同じ呼び出しの中で解除し、native の load の終わりを待たない。この後の instance は終端で、2 回目は何もしない。
        /// 呼び手は AssetManagement の全解放の後、参照を手放す前に呼ぶ。
        /// </summary>
        internal void CompletePlayStop(IAssetManagement? assetManagement)
        {
            if (_stopped) return;
            _stopped = true;
            if (Session != null)
            {
                if (assetManagement is AssetManagement.AssetManagement assets) assets.CompleteContentDirectoryPlayStop();
                else Session.BeginSynchronousShutdown();
            }
            Session = null;
            Loader = null;
            HasSnapshotProvider = false;
        }

        /// <summary>
        /// 上書きの directory の digest を取り直し、起動の設定の値と比べる。native の登録より前に呼ぶので、違えば上書きの中身を
        /// 1 つも load しないまま起動の失敗になる。path は登録と同じ正規化を通し、不正な path は登録と同じ失敗にする
        /// （digest を別の path で取ると、照合した directory と登録した directory が食い違いうる）。
        /// 取り直しから native の登録までの間の書き換えは見分けない（開発用の Player では受け入れる窓）。
        /// </summary>
        private static void VerifyOverlayDigest(ContentOverlayStartupDecision overlay, VerifiedInstalledRevision baseRevision)
        {
            if (!ContentRevisionGate.TryNormalize(overlay.Identity, baseRevision.Target, overlay.Path, out var normalized))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Overlay content directory path or identity is invalid.", baseRevision.Identity, baseRevision.Target);
            if (!Directory.Exists(normalized))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Overlay content directory path must exist.", baseRevision.Identity, baseRevision.Target);
            if (!string.Equals(ContentOverlayDigest.Compute(normalized), overlay.Digest, StringComparison.Ordinal))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    ContentOverlayStartup.DigestMismatchReason, baseRevision.Identity, baseRevision.Target);
        }

        /// <summary>
        /// root の宣言（runtime 既定値と表現の主値）と起動の設定・実効表現を比べ、違いを Warning 1 行で出す。
        /// Framework は key を解釈しない。宣言の無い root は何も出さない。目的違いの directory を Play したことを
        /// Scene の欠落ではなく起動時の 1 行で分かるようにする。
        /// </summary>
        private static void WarnOnDeclarationMismatch(BuildContentDeclaration? declaration, ContentDirectoryStartupConfiguration configuration)
        {
            if (declaration == null) return;
            var differences = ContentDeclarationMismatch.Find(declaration, configuration.ReadStartupValue, configuration.Representation);
            if (differences.Count == 0) return;
            Debug.LogWarning($"[AppInit] Content directory declaration '{declaration.Name}' differs from the startup configuration: " +
                             ContentDeclarationMismatch.Format(differences));
        }
    }
}
