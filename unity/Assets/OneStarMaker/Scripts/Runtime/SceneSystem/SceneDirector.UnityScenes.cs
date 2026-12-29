#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.ContentResolution;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneStarMaker.Runtime.SceneSystem
{
    // ─── 実体の I/O ───
    // Unity の Scene のロードと unload。いつ呼ぶかは中核が決める（段 PhysicalLoad と PhysicalUnload。SceneStageRunner が呼ぶ）。

    public partial class SceneDirector
    {
        // ─── Protected: Unity Scene Load（テスト時にオーバーライド可能） ───

        /// <summary>
        /// Unity Scene をロードし、RootGameObjects を返す。
        /// テスト時にオーバーライドして Addressables / SceneManager 依存を排除する。
        ///
        /// <para>戻り値の BackendSceneLoaded:</para>
        /// <list type="bullet">
        ///   <item>true — 本メソッド内で LoadSceneAsync した。AssetManagement 経由の unload が必要。</item>
        ///   <item>false — Editor 等で既に SceneManager にロード済み。SceneManager.UnloadSceneAsync でアンロード。</item>
        /// </list>
        ///
        /// <para>読めた後の失敗は <see cref="SceneFailedAfterLoadException"/> で包んで投げる。個体の片付けが、読めた実体を 1 回 unload する。
        /// ここで unload しない（兄弟の片付けの順と、閉鎖の後に何も始めない約束を、中核が守るため）。</para>
        /// </summary>
        protected virtual async UniTask<(bool BackendSceneLoaded, GameObject[] RootObjects)>
            PerformUnitySceneLoad(string sceneIdentify, SceneResource sceneResource, int priority)
        {
#if UNITY_EDITOR
            // 複製が宣言する identity は、load 済みの同名の Scene を名前で再利用する前に loader で読む（由来を確かめずに採ると、
            // record が無く、再要求が directory から読まれる）。宣言に無い identity の順は下のまま変えない。
            if (_contentLoader != null && _contentLoader.DeclaresAlreadyLoadedScene(sceneIdentify))
            {
                var declaredDescription = sceneResource.SceneAssetDescription
                    ?? throw new InvalidOperationException($"Scene reference not found: {sceneIdentify}");
                // payload の無い論理 node の判定は今と同じ順で先に置く。台帳経由の unload の印を付けて返す（台帳に無いので unload は何もしない）。
                if (declaredDescription.Payloads.Count == 0)
                {
                    return (true, Array.Empty<GameObject>());
                }

                return await LoadThroughContentLoaderAsync(
                    sceneIdentify, new SceneLoadOptions(LoadSceneMode.Additive, activateOnLoad: true, priority: priority));
            }

#endif
            var unityScene = SceneManager.GetSceneByName(sceneIdentify);
            if (!unityScene.IsValid() || !unityScene.isLoaded)
            {
                var sceneAssetDescription = sceneResource.SceneAssetDescription;
                if (sceneAssetDescription == null)
                {
                    throw new InvalidOperationException($"Scene reference not found: {sceneIdentify}");
                }

                // Payload を持たない SceneResource は Unity シーン実体を持たない論理ノード
                // （子シーンをまとめる親グループ等）。SceneGraphValidator が空 Payload を Info 扱いで
                // 許容している（R-8）ため、ここでは Addressables ロードを行わず、SceneBase の
                // ライフサイクルだけを進める器として扱う。RootObjects は空を返す。
                if (sceneAssetDescription.Payloads.Count == 0)
                {
                    return (false, Array.Empty<GameObject>());
                }

                // sceneIdentity は呼び出し側（メソッド引数）を正とし、variant には混ぜない。
                var options = new SceneLoadOptions(LoadSceneMode.Additive, activateOnLoad: true, priority: priority);
                if (_contentLoader != null)
                {
                    return await LoadThroughContentLoaderAsync(sceneIdentify, options);
                }

                var sceneHandle = _useContentDirectory
                    ? await _assetManagement.LoadContentSceneAsync(sceneIdentify, _sceneVariant, options, CancellationToken.None)
                    : await _assetManagement.LoadSceneAsync(sceneIdentify, sceneAssetDescription, _sceneVariant, options, CancellationToken.None);
                return (true, RootsOf(sceneHandle));
            }

            try
            {
                return (false, unityScene.GetRootGameObjects());
            }
            catch (Exception ex)
            {
                throw new SceneFailedAfterLoadException(false, ex);
            }
        }

        /// <summary>
        /// 要求時解決の loader で Scene を読み、記録をその個体に入れる。loader が拒んだ時（照合の偽、候補なし）は
        /// 例外をそのまま出し、content 入口を直接呼んで読み直さない（別の経路へ逃げない）。後始末は既存の load の失敗と同じ。
        /// </summary>
        private async UniTask<(bool BackendSceneLoaded, GameObject[] RootObjects)> LoadThroughContentLoaderAsync(
            string sceneIdentify, SceneLoadOptions options)
        {
            // 記録はこの load を始めた個体に入れる。await の間に個体が終わっても、終わった個体に入るだけで、同じ名前の次の個体には付かない。
            var node = _projection.FindScope(sceneIdentify);

            // 起動時の表現は全 Scene に同じ値で、その表現を持たない Scene がある。directory が代わりに返す表現（Full）を
            // fallback に明示する。起動時の表現が空（指定なし）か fallback と同じ時は付けない（要求の constructor が拒む組になる）。
            var fallback = _sceneVariant.Length != 0
                           && _contentFallbackRepresentation.Length != 0
                           && !string.Equals(_sceneVariant, _contentFallbackRepresentation, StringComparison.Ordinal)
                ? _contentFallbackRepresentation
                : null;
            var request = new ContentRequest(sceneIdentify, ContentKind.Scene, _sceneVariant, fallbackRepresentation: fallback);

            // 取消は今までと同じく Unity の Scene の load に渡さない（遷移の commit の後は取り消さない設計）。
            var outcome = await _contentLoader!.LoadSceneAsync(request, options, CancellationToken.None);
            if (node != null)
            {
                node.ContentRecord = outcome.Record;
            }

            return (true, RootsOf(outcome.Handle));
        }

        /// <summary>読めた Scene の根。ここでの失敗は、実体を確保した後の失敗である。</summary>
        private static GameObject[] RootsOf(ISceneHandle handle)
        {
            try
            {
                return handle.GetRootGameObjects();
            }
            catch (Exception ex)
            {
                throw new SceneFailedAfterLoadException(true, ex);
            }
        }

        // ─── Protected: Unity Scene Unload（テスト時にオーバーライド可能） ───

        /// <summary>
        /// Unity Scene をアンロードする。
        /// テスト時にオーバーライドして Addressables / SceneManager 依存を排除する。
        ///
        /// <para>AssetManagement 経由でロードしたシーン（backendSceneLoaded=true）は
        /// AssetManagement.UnloadSceneAsync を呼ぶ。
        /// Editor 既存シーン等（false）は SceneManager.UnloadSceneAsync にフォールバックする。
        /// Payload 空の論理ノードは Unity Scene 実体を持たないため、UnloadSceneAsync を呼ばない。</para>
        /// </summary>
        /// <param name="sceneIdentify">対象シーンの Identity。</param>
        /// <param name="backendSceneLoaded">PerformUnitySceneLoad の戻り値。backend 経由でロード済みなら true。</param>
        protected virtual async UniTask PerformUnitySceneUnload(
            string sceneIdentify, bool backendSceneLoaded)
        {
            if (backendSceneLoaded)
            {
                // Unity Scene の unload だけ。所有アセットは後の段（ScopeRelease）が返す。
                await _assetManagement.UnloadSceneAsync(sceneIdentify);
                return;
            }

            // 空 Payload の論理ノード（InGameScene / InGameSession 等）は
            // PerformUnitySceneLoad が BackendSceneLoaded=false・RootObjects 空で返す。
            // 実体の無い名前で UnloadSceneAsync すると "Scene to unload is invalid" になるためスキップする。
            var unityScene = SceneManager.GetSceneByName(sceneIdentify);
            if (!unityScene.IsValid() || !unityScene.isLoaded)
            {
                return;
            }

            var asyncOp = SceneManager.UnloadSceneAsync(sceneIdentify);
            if (asyncOp != null)
            {
                await asyncOp;
            }
        }
    }
}
