#nullable enable

using System;
using System.Diagnostics;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OneStarMaker.Foundation.UpdateSystem;
using OneStarMaker.Runtime.InputSystem;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UpdateSystem.Api;
using ZLogger;

namespace SampleGame.InGame.Player
{
    /// <summary>メニューが開いている間に止め、閉じた後に戻す、飛行の入力の口。</summary>
    internal interface IMenuFlight
    {
        bool InputEnabled { get; }

        bool CursorLocked { get; }

        /// <summary>飛行の入力と、Escape による lock の切替を止め、cursor を放す。</summary>
        void SuspendForMenu();

        /// <summary>飛行の入力を有効に戻し、lock を渡した値にする。</summary>
        void ResumeFromMenu(bool cursorLocked);
    }

    /// <summary>
    /// InGame メニューを開く側。Player map の Menu action の押下で <c>InGameSession</c> の子に <c>InGameMenu</c> を開き、
    /// 開いている間だけ UI map に切り替えて飛行の入力を止める。main thread 専用。
    /// </summary>
    /// <remarks>
    /// 作用の形: 保持者は開いた側（この型）、対象は Action Map・飛行の入力・cursor の lock、寿命は開く要求から子の個体の終わりまで。
    /// 戻す契機を子の <see cref="ISceneInstance.WhenEnded"/> の 1 か所にするので、正常・入場の途中・ロードの失敗のどれで終わっても
    /// 対が閉じる。親か開いた側が閉じ始めた後は、終わる飛行の入力を有効に戻さない。
    /// </remarks>
    internal sealed class InGameMenuInput : IUpdateElement, IDisposable
    {
        internal const string MenuIdentity = "InGameMenu";
        internal const string MenuActionName = "Menu";

        private const float PressThreshold = 0.5f;

        private readonly InputManager _input;
        private readonly IScenes _scenes;
        private readonly ISceneInstance _player;
        private readonly ISceneInstance _session;
        private readonly IMenuFlight _flight;
        private readonly ILogger _logger;
        private readonly Func<int> _frame;
        private readonly int _menuAction;

        private Opening? _current;
        private int _openCount;
        private int _armAfterFrame;
        private bool _armed;
        private bool _registered;
        private bool _disposed;

        /// <param name="input">所有権を受け取る。<see cref="Dispose"/> で破棄する。</param>
        /// <param name="player">開く側の個体。閉じ始めたら入力を戻さない。</param>
        /// <param name="session">メニューの親になる個体。</param>
        internal InGameMenuInput(
            InputManager input,
            IScenes scenes,
            ISceneInstance player,
            ISceneInstance session,
            IMenuFlight flight,
            ILogger logger,
            Func<int> frame)
        {
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _scenes = scenes ?? throw new ArgumentNullException(nameof(scenes));
            _player = player ?? throw new ArgumentNullException(nameof(player));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _flight = flight ?? throw new ArgumentNullException(nameof(flight));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _frame = frame ?? throw new ArgumentNullException(nameof(frame));
            if (!_input.TryGetActionIndex(MenuActionName, InputControlMap.Player, out _menuAction))
            {
                throw new InvalidOperationException($"Player map に {MenuActionName} action がありません。");
            }

            _armAfterFrame = _frame();
        }

        /// <summary>メニューのために入力を切っている間か（開く要求から、戻すか手放すまで）。</summary>
        internal bool IsHolding => _current != null;

        /// <summary>採取（order 0）の後に Menu を読む位置で Update に載せる。</summary>
        internal bool TryRegister()
        {
            if (_registered || !_input.TryRegister())
            {
                return false;
            }

            _registered = UpdateSystemRuntime.RegisterElement(
                UpdateLayerIds.Input, this, UpdateLayerIds.InputLayerOrder, executionOrder: 1);
            return _registered;
        }

        public void OnElementStart()
        {
        }

        public void OnElementUpdate(in UpdateFrameContext context)
        {
            // 撤去は遅れて反映されるので、Dispose の後の同じ frame の呼び出しを無害にする。
            if (_disposed)
            {
                return;
            }

            // 操作を受けてよいのは、開く側の個体が Ready で、閉じ始めていない間だけ。値は次の採取から効く。
            var accepted = _input.InteractionState == SceneState.Stable;
            var available = _player.IsAvailable;
            _input.SetInteractionState(available ? SceneState.Stable : SceneState.None);
            if (!accepted || !available)
            {
                // 受け付ける前に採った値は零にされている。「離した」と読むと、押し続けた key で開いてしまう。
                _armed = false;
                _armAfterFrame = _frame();
                return;
            }

            if (_current != null || !ConsumePress())
            {
                return;
            }

            if (!_flight.InputEnabled)
            {
                // 出現の待ち・瞬間移動・参照フライトの間。止めている入力を、メニューの復帰で有効にしない。
                _logger.ZLogInformation($"[UI-SP-1] menu open ignored (flight input is off) frame={_frame()}");
                return;
            }

            Open();
        }

        public void OnElementLateUpdate(in UpdateFrameContext context)
        {
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_registered)
            {
                UpdateSystemRuntime.UnregisterElement(this);
                _registered = false;
            }

            if (_current is { } opening)
            {
                _current = null;
                _logger.ZLogInformation($"[UI-SP-1] #{opening.Number} hold released without restore (player leaving) frame={_frame()}");
            }

            _input.Dispose();
        }

        /// <summary>
        /// 公開値は level なので、離した状態を見た後の押下だけを 1 回の押下にする。入力を戻した frame の値は、map の切替で
        /// 零にされた物でありうるので「離した」と読まない。閉じる途中から押し続けた key で開き直さないためである。
        /// </summary>
        // UI-SP 回避 N-12: InputManager は level だけを公開し、押した瞬間を読む口が無い。
        private bool ConsumePress()
        {
            if (_frame() <= _armAfterFrame || !_input.TryRead(_menuAction, out var value))
            {
                return false;
            }

            if (value.X < PressThreshold)
            {
                _armed = true;
                return false;
            }

            var pressed = _armed;
            _armed = false;
            return pressed;
        }

        private void Open()
        {
            var opening = new Opening(++_openCount, _input.ActiveMap, _flight.CursorLocked);
            _current = opening;
            _logger.ZLogInformation(
                $"[UI-SP-1] #{opening.Number} menu press → open frame={_frame()} map={opening.Map.ToString()} lock={opening.CursorLocked} parentSeq={_session.Sequence}");

            ISceneInstance? menu;
            try
            {
                // UI-SP 回避 N-12: map の切替は最後の書き手が勝つので、元の値を開いた側が保存し、子の終わりで戻す。
                _input.TrySetMap(InputControlMap.UI);
                _flight.SuspendForMenu();
                _logger.ZLogInformation(
                    $"[UI-SP-1] #{opening.Number} hold map={_input.ActiveMap.ToString()} flight={_flight.InputEnabled} lock={_flight.CursorLocked}");

                var request = _scenes.AddChild(_session, MenuIdentity);
                menu = request.Instance;
                if (menu == null)
                {
                    _logger.ZLogWarning($"[UI-SP-1] #{opening.Number} rejected {request.Rejection.ToString()}");
                }
                else if (menu.Parent != _session)
                {
                    throw new InvalidOperationException("受理された InGameMenu の親が、要求した InGameSession の個体ではありません。");
                }
            }
            catch (Exception ex)
            {
                _logger.ZLogError(ex, $"[UI-SP-1] #{opening.Number} open failed");
                Restore(opening, "exception");
                return;
            }

            if (menu == null)
            {
                Restore(opening, "rejected");
                return;
            }

            _logger.ZLogInformation($"[UI-SP-1] #{opening.Number} accepted seq={menu.Sequence} parentSeq={menu.Parent!.Sequence}");
            WatchAsync(opening, menu).Forget();
        }

        private async UniTaskVoid WatchAsync(Opening opening, ISceneInstance menu)
        {
            var ready = await menu.WhenReady;
            _logger.ZLogInformation($"[UI-SP-1] #{opening.Number} ready={ready} seq={menu.Sequence} elapsedMs={opening.ElapsedMs} frame={_frame()}");

            var end = await menu.WhenEnded;
            _logger.ZLogInformation(
                $"[UI-SP-1] #{opening.Number} ended reason={end.Reason.ToString()} seq={menu.Sequence} elapsedMs={opening.ElapsedMs} frame={_frame()} map={(_disposed ? "disposed" : _input.ActiveMap.ToString())}");
            Restore(opening, end.Reason.ToString());
        }

        private void Restore(Opening opening, string cause)
        {
            // Dispose が先に手放した保持は戻さない。
            if (_current != opening)
            {
                return;
            }

            _current = null;
            _armed = false;
            _armAfterFrame = _frame();

            // 親の撤去は、開いた側の片付けの hook より先に始まりうる。終わる飛行の入力を有効に戻さない。
            if (!_player.IsAvailable || !_session.IsAvailable)
            {
                _logger.ZLogInformation($"[UI-SP-1] #{opening.Number} not restored (parent leaving) cause={cause} frame={_frame()}");
                return;
            }

            try
            {
                _input.TrySetMap(opening.Map);
            }
            finally
            {
                // map を戻せなくても、飛行の入力と lock は戻す。
                _flight.ResumeFromMenu(opening.CursorLocked);
            }

            _logger.ZLogInformation(
                $"[UI-SP-1] #{opening.Number} restored cause={cause} frame={_frame()} map={_input.ActiveMap.ToString()} flight={_flight.InputEnabled} lock={_flight.CursorLocked}");
        }

        /// <summary>1 回の開く要求と、その時に保存した元の値。</summary>
        private sealed class Opening
        {
            private readonly Stopwatch _clock = Stopwatch.StartNew();

            internal Opening(int number, InputControlMap map, bool cursorLocked)
            {
                Number = number;
                Map = map;
                CursorLocked = cursorLocked;
            }

            internal int Number { get; }

            internal InputControlMap Map { get; }

            internal bool CursorLocked { get; }

            internal long ElapsedMs => _clock.ElapsedMilliseconds;
        }
    }
}
