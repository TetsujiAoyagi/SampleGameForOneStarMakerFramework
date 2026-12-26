#nullable enable

using System;
using OneStarMaker.Foundation.UpdateSystem;
using OneStarMaker.Foundation.UpdateSystem.World;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.Telemetry;
using R3;
using UnityEngine;

namespace OneStarMaker.Runtime.UpdateSystem.Hosting
{
    /// <summary>
    /// Unity PlayerLoop と UpdateCoordinator の橋渡しを行う host。
    /// runtime 側の install、scene 安定待ち、driver 管理を集約する。
    /// </summary>
    public class UpdateSystemHost : IDisposable
    {
        private readonly UpdaterDriver _driver;
        private SceneDirector? _sceneDirector;
        private IDisposable? _sceneEventSubscription;
        private bool _activationRequested = true;
        private ActivationGateProbe? _activationProbe;
        private bool _disposed;

        public UpdateSystemHost()
        {
            Coordinator = new UpdateCoordinator();

            var host = new GameObject("[UpdaterHost]");
            // EditMode テストでは DontDestroyOnLoad を呼べない。再生時だけ常駐化し、
            // テスト側は Dispose によって生成した Host を明示的に破棄する。
            if (Application.isPlaying)
            {
                UnityEngine.Object.DontDestroyOnLoad(host);
            }

            _driver = host.AddComponent<UpdaterDriver>();
            _driver.Initialize(this);

            Api.UpdateSystemRuntime.Install(this);
        }

        public UpdateCoordinator Coordinator { get; }

        internal void RequestActivation()
        {
            if (_sceneDirector != null && _activationProbe == null && AppTelemetry.IsEnabled)
                _activationProbe = new ActivationGateProbe("Registration", LoadProbeTelemetry.Capture());
            _activationRequested = true;
        }

        internal bool ActivatePendingRegistrations()
        {
            if (!TryConsumeActivationRequest()) return false;
            var probe = _activationProbe;
            _activationProbe = null;
            var activated = 0;
            var success = false;
            try
            {
                activated = Coordinator.ActivatePendingRegistrations();
                success = true;
            }
            finally
            {
                if (probe != null) probe.Complete(activated, success, LoadProbeTelemetry.Capture());
            }
            return true;
        }

        internal bool TryConsumeActivationRequest()
        {
            // SceneDirector が未接続の間と閉鎖の後は、ロード済みシーン由来 Element の安定性を判定できない。
            // Application 常駐サービス（CameraSystem など）は Bootstrap が Coordinator を直接操作して
            // 明示的に active 化するが、通常の RegisterElement はここで止めて遷移途中の実行を防ぐ。
            // 印を先に見るので、印が無い frame では Director の辞書を数えない。
            var sceneDirector = _sceneDirector;
            if (sceneDirector == null || !_activationRequested)
            {
                return false;
            }

            // 遷移の途中かは、通知の写しではなく Director が今持っている事実から読む。
            // 写しは、終わりの通知を出さない終わり方（解放の失敗の隔離など）が 1 つでも在ると古いまま残る。
            if (sceneDirector.Closed.IsCancellationRequested || sceneDirector.HasSceneInTransition)
            {
                if (_activationProbe != null) _activationProbe.ClosedUpdates++;
                return false;
            }

            _activationRequested = false;
            return true;
        }

        public void BindSceneDirector(SceneDirector sceneDirector)
        {
            if (sceneDirector == null)
            {
                throw new ArgumentNullException(nameof(sceneDirector));
            }

            _sceneEventSubscription?.Dispose();
            _sceneEventSubscription = sceneDirector.OnSceneEvent.Subscribe(OnSceneEvent);
            // 既に pending の Element があるため、SceneDirector 接続後の最初の安定フレームで
            // activation を再評価する。遷移の途中の Scene が在れば、gate が Director を読んで止める。
            // 接続し直した時は新しい Director だけに従う。
            _sceneDirector = sceneDirector;
            _activationProbe = null;
            _activationRequested = true;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _sceneEventSubscription?.Dispose();
            _sceneEventSubscription = null;
            _sceneDirector = null;
            Api.UpdateSystemRuntime.Uninstall(this);

            // 破棄済み UnityEngine.Object を踏まないよう == で判定する。
            // ?. は Unity の == オーバーロードを迂回するため使わない。
            if (_driver == null)
            {
                return;
            }

            var host = _driver.gameObject;

            // コンストラクタの DontDestroyOnLoad と対になる分岐。
            // EditMode では Destroy が「edit mode から呼ぶな」とエラーログを出すため使えない。
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(host);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        private void OnSceneEvent(SceneEvent sceneEvent)
        {
            // 新しい Scene の登録で、その Scene の Element の活性化を再評価する。
            // UpdateSystemRuntime.Coordinator へ直接登録した Element は、次の Added か次の RegisterElement で活性化される。
            if (sceneEvent.Type == SceneEventType.Added)
            {
                if (_activationProbe == null && AppTelemetry.IsEnabled)
                    _activationProbe = new ActivationGateProbe("SceneAdded", LoadProbeTelemetry.Capture());
                _activationRequested = true;
            }
        }
    }
}
