#nullable enable

using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.InGame.Streaming;
using UnityEngine;
using UnityEngine.InputSystem;
using ZLogger;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace SampleGame.InGame.Player
{
    /// <summary>
    /// Cell Streaming 実証用の飛行コントローラ（New Input System）。
    /// カメラ本体は持たない。視点は CameraSystem の Follow/LookAt に任せ、
    /// ここでは機体 yaw と LookAt ターゲットのローカルピッチだけを更新する。
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class FlyController : MonoBehaviour, IFlightReadModel, IPlayerReadyActor, IMenuFlight
    {
        [SerializeField] private float _moveSpeed = 42f;
        [SerializeField] private float _boostMultiplier = 2.4f;
        [SerializeField] private float _lookSensitivity = 0.12f;
        [SerializeField] private float _verticalSpeed = 32f;
        [SerializeField] private float _lookAtDistance = 8f;
        [SerializeField] private Transform? _lookAtTarget;

        private Rigidbody _body = null!;
        private float _yaw;
        private float _pitch;
        private bool _inputEnabled = true;
        private bool _cursorLocked = true;
        private bool _menuSuspended;
        private int _menuResumeFrame = -1;
        private ILogger? _menuLogger;
        private CancellationTokenSource? _teleportCts;

        /// <inheritdoc />
        public Vector3 Position => transform.position;

        /// <inheritdoc />
        public bool InputEnabled
        {
            get => _inputEnabled;
            set
            {
                _inputEnabled = value;
                // ブートストラップ待ち（入力オフ）中はカーソルをロックしない。
                // 有効化時は飛行操作のためロック、無効化時は UI / 待機用に解除。
                if (isActiveAndEnabled)
                {
                    SetCursorLocked(value);
                }
            }
        }

        /// <inheritdoc />
        public bool CursorLocked => _cursorLocked;

        /// <summary>
        /// シーン配置の LookAt ターゲットを結びつける。
        /// CameraSystem.SetLookAt には同じ Transform を渡す。
        /// </summary>
        public void Configure(Transform lookAtTarget)
        {
            _lookAtTarget = lookAtTarget ?? throw new System.ArgumentNullException(nameof(lookAtTarget));
            ApplyLook();
        }

        /// <summary>
        /// rig を指定の位置へ瞬間移動する。
        /// <para>
        /// 補間つき（<see cref="RigidbodyInterpolation.Interpolate"/>）の Rigidbody では Transform を physics が制御するので、
        /// <c>transform.position</c> だけを書くと次のフレームで Rigidbody の古い位置へ戻される（Start の後に rig が原点へ戻り、
        /// 原点の側の Cell が載った原因）。位置の正本として <c>Rigidbody.position</c> を書く。<c>MovePosition</c> は補間つきの
        /// 移動なので使わない。<c>transform.position</c> も書くのは、同じフレームのうちに Focus が
        /// <see cref="Position"/>（transform）を読むため（<c>PlayerWorldReadySequence</c> は Teleport の直後に Focus を登録する）。
        /// </para>
        /// </summary>
        public void Teleport(Vector3 worldPosition, Vector3 lookForward)
        {
            if (_body != null)
            {
                _body.position = worldPosition;
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }

            transform.position = worldPosition;
            _yaw = Mathf.Atan2(lookForward.x, lookForward.z) * Mathf.Rad2Deg;
            _pitch = 0f;
            ApplyLook();
        }

        /// <inheritdoc />
        public void SuspendForMenu()
        {
            _menuSuspended = true;
            InputEnabled = false;
        }

        /// <inheritdoc />
        public void ResumeFromMenu(bool cursorLocked)
        {
            _menuSuspended = false;
            _menuResumeFrame = Time.frameCount;
            InputEnabled = true;
            // InputEnabled の setter は lock も同じ値にするので、開く前の値を後から書く。
            SetCursorLocked(cursorLocked);
        }

        /// <summary>Escape の作用をメニューの観測に残す。</summary>
        internal void SetMenuLogger(ILogger? logger) => _menuLogger = logger;

        /// <summary>
        /// Escape で lock を切り替えてよいか。メニューが開いている間と、閉じて戻した frame の Escape はメニューの物である。
        /// Update の順序によらず、1 回の押下が「閉じる」と「lock の切替」の両方に効かないようにする。
        /// </summary>
        internal bool ShouldToggleCursorOnEscape(int frame) => !_menuSuspended && frame != _menuResumeFrame;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.useGravity = false;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.constraints = RigidbodyConstraints.FreezeRotation;
            _yaw = transform.eulerAngles.y;
        }

        private void OnEnable()
        {
            // InputEnabled が false の間（Player bootstrap 待ち）はロックしない。
            SetCursorLocked(_inputEnabled);
        }

        private void OnDisable()
        {
            _teleportCts?.Cancel();
            SetCursorLocked(false);
        }

        private void OnDestroy()
        {
            _teleportCts?.Cancel();
            _teleportCts?.Dispose();
            _teleportCts = null;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                var frame = Time.frameCount;
                var toggle = ShouldToggleCursorOnEscape(frame);
                if (toggle)
                {
                    SetCursorLocked(!_cursorLocked);
                }

                _menuLogger?.ZLogInformation($"[UI-SP-1] escape toggled={toggle} lock={_cursorLocked} frame={frame}");
            }

            HandleDebugTeleport(keyboard);

            if (!_inputEnabled || !_cursorLocked)
            {
                return;
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                var delta = mouse.delta.ReadValue();
                _yaw += delta.x * _lookSensitivity;
                _pitch -= delta.y * _lookSensitivity;
                _pitch = Mathf.Clamp(_pitch, -85f, 85f);
                ApplyLook();
            }
        }

        private void FixedUpdate()
        {
            if (!_inputEnabled)
            {
                _body.linearVelocity = Vector3.zero;
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            var input = Vector3.zero;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) input.z += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) input.z -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input.x += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input.x -= 1f;

            var vertical = 0f;
            if (keyboard.spaceKey.isPressed) vertical += 1f;
            if (keyboard.leftCtrlKey.isPressed || keyboard.cKey.isPressed) vertical -= 1f;

            var boost = keyboard.leftShiftKey.isPressed ? _boostMultiplier : 1f;
            var planar = transform.TransformDirection(new Vector3(input.x, 0f, input.z));
            if (planar.sqrMagnitude > 1f)
            {
                planar.Normalize();
            }

            var velocity = planar * (_moveSpeed * boost) + Vector3.up * (vertical * _verticalSpeed * boost);
            _body.linearVelocity = velocity;
        }

        /// <summary>
        /// 機体は yaw のみ。ピッチは LookAt ターゲットを機体前方へ飛ばして表現する。
        /// （旧実装のように CameraPivot をプレイヤー配下で回さない。）
        /// </summary>
        private void ApplyLook()
        {
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (_lookAtTarget == null)
            {
                return;
            }

            var localForward = Quaternion.Euler(_pitch, 0f, 0f) * Vector3.forward;
            _lookAtTarget.localPosition = localForward * _lookAtDistance;
        }

        private void SetCursorLocked(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>
        /// F1〜F4 でグリッド四隅へ瞬間移動する。
        /// セルのロードは Focus 移動後の WorldStreamingController に任せる（Ensure しない）。
        /// </summary>
        private void HandleDebugTeleport(Keyboard? keyboard)
        {
            if (keyboard == null || !_inputEnabled)
            {
                return;
            }

            int? corner = null;
            if (keyboard.f1Key.wasPressedThisFrame) corner = 0;
            else if (keyboard.f2Key.wasPressedThisFrame) corner = 1;
            else if (keyboard.f3Key.wasPressedThisFrame) corner = 2;
            else if (keyboard.f4Key.wasPressedThisFrame) corner = 3;

            if (corner == null)
            {
                return;
            }

            _teleportCts?.Cancel();
            _teleportCts?.Dispose();
            _teleportCts = new CancellationTokenSource();
            DebugTeleportAsync(corner.Value, _teleportCts.Token).Forget();
        }

        private async UniTaskVoid DebugTeleportAsync(int cornerIndex, CancellationToken ct)
        {
            InputEnabled = false;
            try
            {
                // 1 フレーム空けて入力オフを反映してから飛ばす（FixedUpdate との競合緩和）。
                await UniTask.Yield(cancellationToken: ct);
                Teleport(WorldCellCatalog.CornerSpawn(cornerIndex), Vector3.forward);
            }
            catch (System.OperationCanceledException)
            {
                // ignored
            }
            finally
            {
                InputEnabled = true;
            }
        }
    }
}
