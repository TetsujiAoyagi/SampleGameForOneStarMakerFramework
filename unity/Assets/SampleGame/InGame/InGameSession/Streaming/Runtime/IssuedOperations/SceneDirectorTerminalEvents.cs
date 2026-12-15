#nullable enable

using System;
using OneStarMaker.Runtime.SceneSystem;
using R3;

namespace SampleGame.InGame.Streaming
{
    /// <summary>
    /// Director の通知（<see cref="IScenes.Events"/>）を <see cref="ISceneTerminalEvents"/> へ適応する。
    /// 具象 SceneDirector には依らない（composition は SceneBase に注入された口から渡す）。
    /// </summary>
    internal sealed class SceneDirectorTerminalEvents : ISceneTerminalEvents, IDisposable
    {
        private readonly IDisposable _subscription;
        private Action<SceneTerminalEvent>? _handlers;
        private bool _disposed;

        /// <param name="sceneEvents">Director の通知（<see cref="IScenes.Events"/>、または <see cref="SceneDirector.OnSceneEvent"/>）。</param>
        internal SceneDirectorTerminalEvents(Observable<SceneEvent> sceneEvents)
        {
            if (sceneEvents == null)
            {
                throw new ArgumentNullException(nameof(sceneEvents));
            }

            _subscription = sceneEvents.Subscribe(OnSceneEvent);
        }

        public IDisposable Subscribe(Action<SceneTerminalEvent> handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            _handlers += handler;
            return new Unsubscriber(this, handler);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _handlers = null;
            _subscription.Dispose();
        }

        private void OnSceneEvent(SceneEvent sceneEvent)
        {
            SceneTerminalKind kind;
            switch (sceneEvent.Type)
            {
                case SceneEventType.Removed:
                    kind = SceneTerminalKind.Removed;
                    break;
                case SceneEventType.CancelCleanedUp:
                    kind = SceneTerminalKind.CancelCleanedUp;
                    break;
                default:
                    return;
            }

            _handlers?.Invoke(new SceneTerminalEvent(sceneEvent.SceneIdentify, kind));
        }

        private sealed class Unsubscriber : IDisposable
        {
            private SceneDirectorTerminalEvents? _owner;
            private readonly Action<SceneTerminalEvent> _handler;

            internal Unsubscriber(SceneDirectorTerminalEvents owner, Action<SceneTerminalEvent> handler)
            {
                _owner = owner;
                _handler = handler;
            }

            public void Dispose()
            {
                if (_owner == null)
                {
                    return;
                }

                _owner._handlers -= _handler;
                _owner = null;
            }
        }
    }
}
