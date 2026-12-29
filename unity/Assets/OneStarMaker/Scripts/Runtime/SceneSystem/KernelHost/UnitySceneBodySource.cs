#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.AssetManagement.Internal;
using OneStarMaker.Runtime.ContentResolution;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// 製品の実体の供給元。起動の設定と Scene の定義から読み方を選び、読んだ所へ返す実体を作る。供給元ごとの違いは、
    /// ここと下の 3 種類の実体だけに在る。
    /// </summary>
    internal sealed class UnitySceneBodySource : ISceneBodySource
    {
        private readonly IAssetManagement _assets;
        private readonly string _sceneVariant;
        private readonly bool _useContentDirectory;
        private readonly ContentRequestLoader? _contentLoader;
        private readonly string _contentFallbackRepresentation;

        /// <param name="assetManagement">Scene の load と unload の台帳。</param>
        /// <param name="sceneVariant">起動時に固定された Scene payload の Variant。空文字は default。</param>
        /// <param name="useContentDirectory">Content Directory から読むか。偽なら Addressables。</param>
        /// <param name="contentLoader">
        /// 要求時解決の loader。起動の配線が検証済みの directory の Play でだけ渡す。null なら content 入口を直接呼ぶ。
        /// </param>
        /// <param name="contentFallbackRepresentation">loader の要求に明示する fallback の表現。</param>
        /// <exception cref="ArgumentException">
        /// loader が在るのに Content Directory から読まない組。黙って Addressables の経路で読み、記録の無い Scene を作らないために拒む。
        /// </exception>
        internal UnitySceneBodySource(
            IAssetManagement assetManagement,
            string sceneVariant,
            bool useContentDirectory = false,
            ContentRequestLoader? contentLoader = null,
            string contentFallbackRepresentation = "")
        {
            if (contentLoader != null && !useContentDirectory)
                throw new ArgumentException("A content request loader needs the content directory mode.", nameof(contentLoader));

            _assets = assetManagement ?? throw new ArgumentNullException(nameof(assetManagement));
            _sceneVariant = sceneVariant ?? throw new ArgumentNullException(nameof(sceneVariant));
            _useContentDirectory = useContentDirectory;
            _contentLoader = contentLoader;
            _contentFallbackRepresentation = contentFallbackRepresentation
                ?? throw new ArgumentNullException(nameof(contentFallbackRepresentation));
        }

        /// <inheritdoc/>
        public async UniTask<ISceneBody> Load(string identity, SceneResource resource, int priority)
        {
#if UNITY_EDITOR
            // 複製が宣言する identity は、load 済みの同名の Scene を名前で再利用する前に loader で読む（由来を確かめずに採ると、
            // record が無く、再要求が directory から読まれる）。宣言に無い identity の順は下のまま変えない。
            if (_contentLoader != null && _contentLoader.DeclaresAlreadyLoadedScene(identity))
            {
                var declaredDescription = resource.SceneAssetDescription
                    ?? throw new InvalidOperationException($"Scene reference not found: {identity}");
                // payload の無い論理 node も、宣言が在れば台帳経由で返す（台帳に無いので unload は何もしない）。
                if (declaredDescription.Payloads.Count == 0)
                {
                    return new RegistryBody(_assets, identity, null, null);
                }

                return await LoadThroughContentLoaderAsync(identity, priority);
            }

#endif
            var openScene = SceneManager.GetSceneByName(identity);
            if (openScene.IsValid() && openScene.isLoaded)
            {
                return new AdoptedBody(openScene);
            }

            var description = resource.SceneAssetDescription;
            if (description == null)
            {
                throw new InvalidOperationException($"Scene reference not found: {identity}");
            }

            // Payload を持たない SceneResource は Unity シーン実体を持たない論理ノード
            // （子シーンをまとめる親グループ等）。SceneGraphValidator が空 Payload を Info 扱いで
            // 許容している（R-8）ため、ここでは Addressables ロードを行わず、SceneBase の
            // ライフサイクルだけを進める器として扱う。
            if (description.Payloads.Count == 0)
            {
                return LogicalBody.Instance;
            }

            if (_contentLoader != null)
            {
                return await LoadThroughContentLoaderAsync(identity, priority);
            }

            // identity は呼び出し側（メソッド引数）を正とし、variant には混ぜない。
            // 取消は Unity の Scene の load に渡さない（遷移の commit の後は取り消さない設計）。
            var options = OptionsFor(priority);
            var handle = _useContentDirectory
                ? await _assets.LoadContentSceneAsync(identity, _sceneVariant, options, CancellationToken.None)
                : await _assets.LoadSceneAsync(identity, description, _sceneVariant, options, CancellationToken.None);
            return new RegistryBody(_assets, identity, handle, null);
        }

        /// <summary>
        /// 要求時解決の loader で Scene を読む。loader が拒んだ時（照合の偽、候補なし）は例外をそのまま出し、content 入口を
        /// 直接呼んで読み直さない（別の経路へ逃げない）。
        /// </summary>
        private async UniTask<ISceneBody> LoadThroughContentLoaderAsync(string identity, int priority)
        {
            // 起動時の表現は全 Scene に同じ値で、その表現を持たない Scene がある。directory が代わりに返す表現（Full）を
            // fallback に明示する。起動時の表現が空（指定なし）か fallback と同じ時は付けない（要求の constructor が拒む組になる）。
            var fallback = _sceneVariant.Length != 0
                           && _contentFallbackRepresentation.Length != 0
                           && !string.Equals(_sceneVariant, _contentFallbackRepresentation, StringComparison.Ordinal)
                ? _contentFallbackRepresentation
                : null;
            var request = new ContentRequest(identity, ContentKind.Scene, _sceneVariant, fallbackRepresentation: fallback);

            var outcome = await _contentLoader!.LoadSceneAsync(request, OptionsFor(priority), CancellationToken.None);
            return new RegistryBody(_assets, identity, outcome.Handle, outcome.Record);
        }

        private static SceneLoadOptions OptionsFor(int priority)
            => new(LoadSceneMode.Additive, activateOnLoad: true, priority: priority);

        /// <summary>
        /// AssetManagement の Scene の台帳経由で返す実体（Addressables・Content Directory・Editor の Play の複製から読んだ Scene と、
        /// 複製の宣言が在る論理 node）。
        /// </summary>
        internal sealed class RegistryBody : ISceneBody
        {
            private readonly IAssetManagement _assets;
            private readonly string _identity;
            private readonly ISceneHandle? _handle;

            internal RegistryBody(IAssetManagement assets, string identity, ISceneHandle? handle, ContentLoadRecord? record)
            {
                _assets = assets;
                _identity = identity;
                _handle = handle;
                Record = record;
            }

            public ContentLoadRecord? Record { get; }

            public GameObject[] GetRoots() => _handle != null ? _handle.GetRootGameObjects() : Array.Empty<GameObject>();

            // Unity Scene の unload だけ。所有アセットは後の段（ScopeRelease）が返す。
            public UniTask Unload() => _assets.UnloadSceneAsync(_identity);
        }

        /// <summary>
        /// SceneManager に既に在って引き取った Scene。返す時は控えたその Scene だけを外し、名前で引き直さない
        /// （外で閉じられた後に同じ名前で開いた、別の Scene を外さない）。
        /// </summary>
        internal sealed class AdoptedBody : ISceneBody
        {
            private readonly Scene _scene;

            internal AdoptedBody(Scene scene) => _scene = scene;

            public ContentLoadRecord? Record => null;

            public GameObject[] GetRoots() => _scene.GetRootGameObjects();

            public UniTask Unload() => UnitySceneUnload.RunAsync(_scene);
        }

        /// <summary>payload の無い論理 node。返す物が無い。</summary>
        internal sealed class LogicalBody : ISceneBody
        {
            internal static readonly LogicalBody Instance = new();

            private LogicalBody()
            {
            }

            public ContentLoadRecord? Record => null;

            public GameObject[] GetRoots() => Array.Empty<GameObject>();

            public UniTask Unload() => UniTask.CompletedTask;
        }
    }
}
