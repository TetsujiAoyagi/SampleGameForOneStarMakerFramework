#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Telemetry;
using R3;

namespace OneStarMaker.Runtime.SceneSystem
{
    // ─── Instances ───
    // 寿命の公開の入口。引数の誤りをここで例外にし、受理から先は SceneKernelHost へ渡す。

    public partial class SceneDirector : IScenes
    {
        // ─── IScenes ───

        /// <inheritdoc />
        Observable<SceneEvent> IScenes.Events => _sceneEventSubject;

        /// <inheritdoc />
        public SceneRequest Add(string identity, CancellationToken ct = default, SceneAddOptions? options = null)
        {
            if (identity == null)
            {
                throw new ArgumentNullException(nameof(identity));
            }

            if (!_closed && _sceneResourceMap.GetSceneResource(identity) == null)
            {
                throw new ArgumentException("SceneResource not found: " + identity, nameof(identity));
            }

            return _kernelHost.Add(new SceneAddCall(identity, ct, options), null);
        }

        /// <inheritdoc />
        public SceneRequest AddChild(ISceneInstance parent, string identity, CancellationToken ct = default, SceneAddOptions? options = null)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            if (identity == null)
            {
                throw new ArgumentNullException(nameof(identity));
            }

            var parentInstance = OwnInstance(parent, nameof(parent));
            if (!_closed)
            {
                var resource = _sceneResourceMap.GetSceneResource(identity);
                // SceneResource は UnityEngine.Object。破棄済みを ?. で素通しさせない。
                if (resource == null)
                {
                    throw new ArgumentException("SceneResource not found: " + identity, nameof(identity));
                }

                var resourceParent = resource.Parent;
                if (resourceParent == null || !string.Equals(resourceParent.Identity, parentInstance.Identity, StringComparison.Ordinal))
                {
                    throw new ArgumentException(
                        "'" + identity + "' is not a direct child of '" + parentInstance.Identity + "'.", nameof(identity));
                }
            }

            return _kernelHost.Add(new SceneAddCall(identity, ct, options), parentInstance);
        }

        /// <inheritdoc />
        public SceneRemoval Remove(ISceneInstance scene, CancellationToken ct = default, SceneRemoveOptions? options = null)
        {
            if (scene == null)
            {
                throw new ArgumentNullException(nameof(scene));
            }

            return _kernelHost.Remove(OwnInstance(scene, nameof(scene)), ct, options?.TelemetryLevel ?? TelemetryLevel.Summary);
        }

        /// <inheritdoc />
        public SceneRemoval Remove(string identity, CancellationToken ct = default, SceneRemoveOptions? options = null)
        {
            if (identity == null)
            {
                throw new ArgumentNullException(nameof(identity));
            }

            var found = _kernelHost.Find(identity);
            if (found == null)
            {
                var none = new SceneRemoval(null) { WaitToken = ct };
                if (_closed)
                {
                    none.CompleteClosed();
                }
                else
                {
                    none.Complete(new SceneEnd(SceneEndReason.None, false, null));
                }

                return none;
            }

            return _kernelHost.Remove(found, ct, options?.TelemetryLevel ?? TelemetryLevel.Summary);
        }

        /// <inheritdoc />
        public UniTask<bool> RetryRelease(ISceneInstance scene, CancellationToken ct = default)
        {
            if (scene == null)
            {
                throw new ArgumentNullException(nameof(scene));
            }

            return _kernelHost.RetryRelease(OwnInstance(scene, nameof(scene)), ct);
        }

        /// <inheritdoc />
        public ISceneInstance? Find(string identity)
        {
            if (identity == null)
            {
                throw new ArgumentNullException(nameof(identity));
            }

            return _kernelHost.Find(identity);
        }

        /// <summary>この Director が作った個体か。別の Director の個体や偽の実装は、名前で引き直さずに引数の誤りにする。</summary>
        private SceneInstance OwnInstance(ISceneInstance scene, string parameterName)
        {
            if (scene is SceneInstance instance && ReferenceEquals(instance.Owner, this))
            {
                return instance;
            }

            throw new ArgumentException("The scene instance was not created by this SceneDirector.", parameterName);
        }
    }
}
