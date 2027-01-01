#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Runtime.CameraSystem.Abstractions;
using OneStarMaker.Runtime.CameraSystem.Hosting;
using OneStarMaker.Runtime.ContentResolution;
using OneStarMaker.Runtime.Rendering.Environments;
using OneStarMaker.Runtime.Rendering.Vfx;
using OneStarMaker.Runtime.SceneSystem;
using SampleGame.InGame.Player;
using SampleGame.InGame.World;
using SampleGame.InGame.Streaming;
using SampleGame.OutGame.Scenes;
using SampleGame.OutGame.Title;

namespace SampleGame.DependOnAll
{
    /// <summary>
    /// SceneResource の Identity から具体的な SceneBase を生成するファクトリ。
    /// DependOnAll に配置し、全 Game 層の SceneBase を知る唯一のクラス。
    /// </summary>
    public sealed class GameSceneFactory : ISceneFactory
    {
        private readonly ILoggerFactory _loggerFactory;
        private readonly ICameraBackgroundApplier _cameraBackgroundApplier;
        private readonly ICameraSystem _cameraSystem;
        private readonly CellCompanionSet _companionSet;
        private readonly IRenderEnvironment _renderEnvironment;
        private readonly IVfxSystem _vfx;
        private readonly Func<CancellationToken, UniTask<ContentReadiness.Result>>? _ensureContentReady;
        private readonly ReferenceFlightDriver? _referenceFlight;

        /// <summary>
        /// Bootstrap が構成した唯一の <see cref="ILoggerFactory"/> を受け取る。
        /// Game 層で <see cref="OneStarMaker.Foundation.Logging.AppLoggerFactory"/> を再生成すると、
        /// rolling file と DebugSocket への出力経路が分断される。
        /// </summary>
        /// <param name="loggerFactory">アプリ起動時に一度だけ構成された logger factory。</param>
        /// <param name="vfx">
        /// 配置済み VFX を登録する Scene class へ渡す。非対応・未構成の環境でも Framework が非 null を返す。
        /// </param>
        /// <param name="referenceFlight">設定が在る時だけ渡す。Title と PlayerScene に、開始の口と rig を渡させる。</param>
        public GameSceneFactory(
            ILoggerFactory loggerFactory,
            ICameraSystem cameraSystem,
            ICameraBackgroundApplier backgroundApplier,
            CellCompanionSet companionSet,
            IRenderEnvironment renderEnvironment,
            IVfxSystem vfx,
            ContentReadiness? contentReadiness = null,
            ReferenceFlightDriver? referenceFlight = null)
        {
            _loggerFactory = loggerFactory ?? throw new System.ArgumentNullException(nameof(loggerFactory));
            // OutGame は MainView の背景を初期化するため、CameraSystem と applier は任意依存ではない。
            // null を許して Scene 生成まで遅延させると、初期化失敗後に破棄済み Host を使う事故を
            // 原因から遠い OutGameScene で起こす。Composition Root で失敗を確定させる。
            _cameraSystem = cameraSystem ?? throw new System.ArgumentNullException(nameof(cameraSystem));
            _cameraBackgroundApplier = backgroundApplier ?? throw new System.ArgumentNullException(nameof(backgroundApplier));
            _companionSet = companionSet;
            _renderEnvironment = renderEnvironment ?? throw new System.ArgumentNullException(nameof(renderEnvironment));
            _vfx = vfx ?? throw new System.ArgumentNullException(nameof(vfx));
            if (contentReadiness != null) _ensureContentReady = contentReadiness.EnsureAllAsync;
            _referenceFlight = referenceFlight;
        }

        public SceneBase? CreateSceneClass(SceneResource sceneResource, ISceneQuery sceneQuery)
        {
            if (sceneResource.StreamByDistance)
            {
                return new InGame.World.DemoCellScene(sceneResource, sceneQuery, _loggerFactory);
            }

            if (sceneResource.Parent != null && sceneResource.Parent.StreamByDistance)
            {
                return new InGame.World.CellCompanionScene(sceneResource, sceneQuery, _loggerFactory, _vfx);
            }

            if (IsSeasonAtmosphereVfx(sceneResource))
            {
                return new InGame.World.SeasonAtmosphereVfxScene(sceneResource, sceneQuery, _loggerFactory, _vfx);
            }

            if (IsSeasonMajorEvent(sceneResource))
            {
                return new InGame.World.SeasonMajorEventScene(sceneResource, sceneQuery, _loggerFactory, _vfx);
            }

            return sceneResource.Identity switch
            {
                "Title" => new TitleScene(
                    sceneResource,
                    sceneQuery,
                    _loggerFactory,
                    _ensureContentReady,
                    offerStart: _referenceFlight == null ? null : _referenceFlight.OfferStart),
                "OutGameScene" => new OutGame.OutGameScene(sceneResource, sceneQuery, _loggerFactory, _cameraBackgroundApplier, _cameraSystem),
                "OutGameSession" => new OutGame.OutGameSession(sceneResource, sceneQuery, _loggerFactory),
                "HomeScene" => new OutGame.Home.HomeScene(sceneResource, sceneQuery, _loggerFactory),
                "InGameScene" => new InGame.InGameScene(sceneResource, sceneQuery, _loggerFactory, _cameraBackgroundApplier, _cameraSystem),
                "InGameSession" => new InGame.InGameSession(
                    sceneResource,
                    sceneQuery,
                    _loggerFactory,
                    _companionSet),
                // PlayerScene は描画オーナーを CameraSystem に委ねるため、背景 applier と system を必須注入する。
                "PlayerScene" => new InGame.PlayerScene(
                    sceneResource,
                    sceneQuery,
                    _loggerFactory,
                    _cameraSystem,
                    _cameraBackgroundApplier,
                    _referenceFlight),
                "InGameUI" => new InGame.InGameUI(sceneResource, sceneQuery, _loggerFactory),
                "InGameMenu" => new InGame.Menu.InGameMenuScene(sceneResource, sceneQuery, _loggerFactory),
                "EquipmentMenu" => new InGame.Menu.InGameMenuChildScene(sceneResource, sceneQuery, _loggerFactory),
                "ItemMenu" => new InGame.Menu.ItemMenuScene(sceneResource, sceneQuery, _loggerFactory),
                "ItemDetail" => new InGame.Menu.ItemDetailScene(sceneResource, sceneQuery, _loggerFactory),
                // 季節枝。構造分類（StreamByDistance / companion）は上の分岐で先に見る。
                "Season_Spring" => new InGame.World.SeasonScene(sceneResource, sceneQuery, _loggerFactory),
                "Season_Summer" => new InGame.World.SeasonScene(sceneResource, sceneQuery, _loggerFactory),
                "Season_Autumn" => new InGame.World.SeasonScene(sceneResource, sceneQuery, _loggerFactory),
                "Season_Winter" => new InGame.World.SeasonScene(sceneResource, sceneQuery, _loggerFactory),
                "Spring_Lighting" => new InGame.World.SeasonLightingScene(sceneResource, sceneQuery, _loggerFactory, _renderEnvironment),
                "Summer_Lighting" => new InGame.World.SeasonLightingScene(sceneResource, sceneQuery, _loggerFactory, _renderEnvironment),
                "Autumn_Lighting" => new InGame.World.SeasonLightingScene(sceneResource, sceneQuery, _loggerFactory, _renderEnvironment),
                "Winter_Lighting" => new InGame.World.SeasonLightingScene(sceneResource, sceneQuery, _loggerFactory, _renderEnvironment),
                "Result" => new InGame.Result.ResultScene(sceneResource, sceneQuery, _loggerFactory),
                "HpGauge" => new HpGaugeScene(sceneResource, sceneQuery, _loggerFactory),
                "ConfirmDialog" => new ConfirmDialogScene(sceneResource, sceneQuery, _loggerFactory),
                _ => null,
            };
        }

        // World Workspace の作成の道具（WorldCompanionCreationPlan.CreateSeasonAtmosphere）と同じ命名規則。
        // 道具で作れる季節の Atmosphere がロード時に "SceneFactory returned null" で落ちないよう、
        // identity を 1 件ずつ列挙せず規則で分類する。構造だけでは Season_X の Lighting と区別できない。
        private static bool IsSeasonAtmosphereVfx(SceneResource sceneResource)
        {
            const string suffix = "_AtmosphereVFX";
            var identity = sceneResource.Identity;
            var parent = sceneResource.Parent;
            if (parent == null || parent.StreamByDistance || !identity.EndsWith(suffix, System.StringComparison.Ordinal))
            {
                return false;
            }

            var season = identity.Substring(0, identity.Length - suffix.Length);
            return season.Length > 0
                && season.IndexOf('_') < 0
                && string.Equals(parent.Identity, "Season_" + season, System.StringComparison.Ordinal);
        }

        // Season 直下の major Event。名前（{Season}_Event_{slug}）・親（同じ Season、非 streaming）・OnDemand の全部で分類する。
        // 構造だけでは Lighting など他の Season の子を飲み込み、名前だけでは誤った authoring（NecessaryAlways 等）を通す。
        // 分類されない誤設定は、ロード時に factory の null（"SceneFactory returned null"）で表に出る。
        private static bool IsSeasonMajorEvent(SceneResource sceneResource)
        {
            var parent = sceneResource.Parent;
            return parent != null
                && !parent.StreamByDistance
                && sceneResource.LoadType == OneStarMaker.Runtime.AssetDescriptions.LoadType.OnDemand
                && SeasonCellNames.TryParseMajorEvent(sceneResource.Identity, out var season, out _)
                && string.Equals(parent.Identity, SeasonCellNames.Season(season), System.StringComparison.Ordinal);
        }
    }
}
