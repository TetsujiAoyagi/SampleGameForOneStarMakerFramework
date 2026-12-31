#nullable enable

using System.Threading;
using Cysharp.Threading.Tasks;
using System;
using Microsoft.Extensions.Logging;
using OneStarMaker.Runtime.CameraSystem.Abstractions;
using OneStarMaker.Runtime.CameraSystem.Stacking;
using OneStarMaker.Runtime.InputSystem;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using SampleGame.Common;
using SampleGame.InGame.Player;
using SampleGame.InGame.Streaming;
using UnityEngine;
using UnityEngine.InputSystem;
using ZLogger;

namespace SampleGame.InGame
{
    /// <summary>
    /// 飛行プレイヤーを持つ論理シーン。
    /// Payload の PlayerScene.unity にリグを置き、ここでは参照解決と CameraSystem 配線のみを行う。
    /// 自前 Camera / AudioListener / DontDestroyOnLoad / HUD は持たない。
    /// </summary>
    /// <remarks>
    /// Cell Streaming では Level Ensure を待たない。
    /// WaitUntilWorldReady のあと PlayerWorldReadySequence が Teleport → Focus 登録 → 入力 ON する。
    /// </remarks>
    public sealed class PlayerScene : SceneBase
    {
        private readonly ILogger<PlayerScene> _logger;
        private readonly ICameraSystem _cameraSystem;
        private readonly ReferenceFlightDriver? _referenceFlight;

        private PlayerRigBindings? _rig;
        private FlyController? _flyer;
        private LogicalCamera? _followCamera;
        private CameraStackHandle? _stackHandle;
        private CancellationTokenSource? _bootstrapCts;
        private IInGameSessionServices? _sessionServices;
        private IDisposable? _referenceFlightRig;
        private InputActionAsset? _menuActions;
        private InGameMenuInput? _menuInput;

        public FlyController? Flyer => _flyer;

        public PlayerScene(
            SceneResource sceneResource,
            ISceneQuery sceneQuery,
            ILoggerFactory loggerFactory,
            ICameraSystem cameraSystem,
            ICameraBackgroundApplier cameraBackgroundApplier,
            ReferenceFlightDriver? referenceFlight = null)
            : base(sceneResource, sceneQuery)
        {
            _logger = loggerFactory.CreateLogger<PlayerScene>();
            // CameraSystem は任意依存ではない。Composition Root で失敗を確定させ、破棄済み Host への遅延事故を防ぐ。
            _cameraSystem = cameraSystem ?? throw new System.ArgumentNullException(nameof(cameraSystem));
            // Camera clear は AppInitializer / InGameScene が所有する。ここでは fog を書かない。
            if (cameraBackgroundApplier == null)
            {
                throw new System.ArgumentNullException(nameof(cameraBackgroundApplier));
            }
            _referenceFlight = referenceFlight;
            _logger.ZLogInformation($"Create PlayerScene");
        }

        protected override UniTask OnLoadedImpl(CancellationToken ct)
        {
            // Unity シーン payload から配線コンポーネントを解決する（ランタイム組み立て禁止）。
            _rig = FindRootComponent<PlayerRigBindings>()
                ?? throw new System.InvalidOperationException(
                    "PlayerScene.unity に PlayerRigBindings がありません。Editor メニューでシーンを再生成してください。");

            _flyer = _rig.Flyer;
            if (_flyer == null)
            {
                throw new System.InvalidOperationException("PlayerRigBindings.Flyer が未設定です。");
            }

            _flyer.Configure(_rig.LookAtTarget);
            _flyer.InputEnabled = false;

            BindGameplayCamera(_rig);
            return UniTask.CompletedTask;
        }

        protected override UniTask OnStabledImpl()
        {
            StartMenuInput();

            // 親 Session の OnLoaded（Driver 生成）より先に走り得るため、
            // ここではブロックせずバックグラウンド起動する（デッドロック防止）。
            _bootstrapCts = new CancellationTokenSource();
            BootstrapAsync(_bootstrapCts.Token).Forget();
            return UniTask.CompletedTask;
        }

        protected override UniTask OnPreUnLoadedImpl()
        {
            ReleaseMenuInput();
            ReleaseReferenceFlightRig();
            _bootstrapCts?.Cancel();
            return UniTask.CompletedTask;
        }

        protected override UniTask OnAfterUnLoadedImpl()
        {
            _bootstrapCts?.Dispose();
            _bootstrapCts = null;

            if (_sessionServices != null && _flyer != null)
            {
                _sessionServices.UnregisterFlight(_flyer);
            }

            // Push ハンドルの Dispose = Pop。続けて managed 実体も破棄（Pop だけでは CM GO が残る）。
            _stackHandle?.Dispose();
            _stackHandle = null;
            if (_followCamera != null)
            {
                _cameraSystem.ReleaseManagedCamera(_followCamera);
                _followCamera = null;
            }

            _sessionServices = null;
            _flyer = null;
            _rig = null;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return UniTask.CompletedTask;
        }

        protected override void Dispose(bool disposing)
        {
            // 同期の終了は PreUnload を通らない。
            if (disposing)
            {
                ReleaseMenuInput();
                ReleaseReferenceFlightRig();
            }

            base.Dispose(disposing);
        }

        /// <summary>
        /// メニューを開く入力を起こす。<see cref="InputManager"/> は渡した asset の Player / UI map を排他的に有効・無効にするので、
        /// UI Toolkit も使う project 全体の actions そのものではなく、複製を渡す。
        /// </summary>
        private void StartMenuInput()
        {
            var actions = UnityEngine.InputSystem.InputSystem.actions;
            var session = Self.Parent;
            if (actions == null || _flyer == null || session == null)
            {
                _logger.ZLogError($"[InGameMenu] input is not started actions={actions != null} flyer={_flyer != null} parent={session != null}");
                return;
            }

            _menuActions = UnityEngine.Object.Instantiate(actions);
            InputManager? input = null;
            try
            {
                input = new InputManager(_menuActions);
                _menuInput = new InGameMenuInput(input, Scenes, Self, session, _flyer, _logger, () => Time.frameCount);
            }
            catch (Exception ex)
            {
                // メニューが使えなくても、この後の bootstrap（飛行の開始）は止めない。
                _logger.ZLogError(ex, $"[InGameMenu] input could not be created");
                input?.Dispose();
                ReleaseMenuInput();
                return;
            }

            if (!_menuInput.TryRegister())
            {
                _logger.ZLogError($"[InGameMenu] input could not be registered to the update system");
            }
        }

        private void ReleaseMenuInput()
        {
            _menuInput?.Dispose();
            _menuInput = null;
            if (_menuActions != null)
            {
                UnityEngine.Object.Destroy(_menuActions);
            }

            _menuActions = null;
        }

        private void ReleaseReferenceFlightRig()
        {
            _referenceFlightRig?.Dispose();
            _referenceFlightRig = null;
        }

        private async UniTaskVoid LeaveToTitleAsync()
        {
            _sessionServices?.StopWorldOperations();
            var result = await SceneFlow.EnterOutGameAfterArrival(Transitions, Self, SceneIds.Title, null);
            if (result is { } settled && settled.Status != SceneTransitionStatus.Completed)
            {
                _logger.ZLogError(settled.Failure ?? settled.DisplayFailure, $"Player → Title 失敗 {settled}");
            }
        }

        /// <summary>
        /// CameraSystem に Gameplay 論理カメラを積み、Follow/LookAt をシーン内 Transform へ結ぶ。
        /// View_Main 以外の Unity Camera は生成しない。
        /// </summary>
        private void BindGameplayCamera(PlayerRigBindings rig)
        {
            _followCamera = _cameraSystem.CreateManagedCamera(_cameraSystem.MainView, "player-follow");
            // 生成時 Configure はデフォルト値。書き換え後は ApplyLens で CM 実体へ再反映する。
            _followCamera.FieldOfViewDegrees = 70f;
            _followCamera.NearClip = 0.2f;
            _followCamera.FarClip = 2000f;
            _cameraSystem.ApplyLens(_followCamera);

            _cameraSystem.SetFollow(_followCamera, rig.FollowTarget);
            _cameraSystem.SetLookAt(_followCamera, rig.LookAtTarget);

            _stackHandle = _cameraSystem.MainView.Push(
                _followCamera,
                CameraLayer.Gameplay,
                CameraBlendSpec.Cut);

            _logger.ZLogInformation($"Gameplay camera pushed (Follow/LookAt bound)");
        }

        private async UniTaskVoid BootstrapAsync(CancellationToken ct)
        {
            try
            {
                // NecessaryAlways の子の OnStabled は親の OnLoaded（controller の生成）より先に走る。hook の中では待たず、
                // この継続で親の service の公開（親の Stable）を待つ。親の Ready は待たない（子の Ready を妨げない）。
                // 15 秒上限は付けない。失敗時も入力は上げない。
                var parent = ParentScene
                    ?? throw new InvalidOperationException("PlayerScene には InGameSession の親が要ります。");
                try
                {
                    _sessionServices = await parent.WaitService<IInGameSessionServices>(ct);
                }
                catch (SceneServiceUnavailableException)
                {
                    // 公開の前に親の撤去・失敗が始まった。入力は上げない。
                    return;
                }

                if (_flyer == null)
                {
                    return;
                }

                await _sessionServices.WaitUntilWorldReady(ct);
                PlayerWorldReadySequence.Run(
                    _sessionServices,
                    _flyer,
                    WorldCellCatalog.SpawnPosition());

                // Vector3 をログの値に渡さない。App のログの JSON formatter は値を System.Text.Json で書き、Vector3 の
                // normalized の循環で例外になって行ごと黙って落ちる（formatter 側の欠落は Foundation の Logging の後続）。
                // 3 成分を float の値として渡す。文言 "Player ready at Cell stream spawn" は判定の照合が探すので変えない。
                var spawn = WorldCellCatalog.SpawnPosition();
                _logger.ZLogInformation($"Player ready at Cell stream spawn ({spawn.x:F1}, {spawn.y:F1}, {spawn.z:F1})");

                if (_referenceFlight != null)
                {
                    var flyer = _flyer;
                    _referenceFlightRig = _referenceFlight.AttachRig(
                        flyer, () => flyer != null, () => LeaveToTitleAsync().Forget());
                }
            }
            catch (OperationCanceledException)
            {
                if (_flyer != null)
                {
                    _flyer.InputEnabled = false;
                }
            }
            catch (Exception ex)
            {
                // 失敗 / キャンセルでも入力 ON には戻さない。完全フリーズ回避を入力解禁で済ませない。
                _logger.ZLogError(ex, $"Player bootstrap failed");
                if (_flyer != null)
                {
                    _flyer.InputEnabled = false;
                }
            }
        }
    }
}
