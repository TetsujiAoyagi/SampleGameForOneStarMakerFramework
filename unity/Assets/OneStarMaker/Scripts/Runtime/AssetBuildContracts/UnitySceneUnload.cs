#nullable enable

using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneStarMaker.Runtime.AssetManagement.Internal
{
    /// <summary>
    /// Unity の Scene を外し、消えた事を確かめる。どの経路で読んだ Scene も、「消えたか」はここで決める。状態を持たない。
    /// </summary>
    /// <remarks>
    /// Unity は、残り 1 つの Scene や、別の unload が走っている Scene では unload を始めず、例外でなく null を返す。その間も Scene は
    /// 残っている。unload の途中の Scene は <c>isLoaded</c> が偽でも残っているので、消えたかは <see cref="Scene.IsValid"/> だけで見る。
    /// </remarks>
    internal static class UnitySceneUnload
    {
        /// <summary>渡された Scene だけを外す（名前で引き直さない）。もう無ければ何もしない。戻った時、Scene は無効である。</summary>
        /// <exception cref="InvalidOperationException">Unity が unload を始めなかったか、完了の後も Scene が残っている。</exception>
        internal static async UniTask RunAsync(Scene scene)
        {
            if (!scene.IsValid())
            {
                return;
            }

            string name = scene.name;
            var operation = SceneManager.UnloadSceneAsync(scene);
            if (operation == null)
            {
                throw new InvalidOperationException(
                    "Unity did not start unloading scene '" + name + "'. It is the last loaded scene, or it is still loading or unloading.");
            }

            await operation;
            ThrowIfRemains(scene);
        }

        /// <summary>unload が完了したはずの Scene が残っていれば、失敗にする。</summary>
        internal static void ThrowIfRemains(Scene scene)
        {
            if (scene.IsValid())
            {
                throw new InvalidOperationException("Scene '" + scene.name + "' is still in Unity after its unload completed.");
            }
        }
    }
}
