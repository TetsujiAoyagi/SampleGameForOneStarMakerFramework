#nullable enable

using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OneStarMaker.Editor.Build.Content
{
    /// <summary>
    /// 今の Editor と project から <see cref="BuildEnvironmentRecord.Capture"/> の入力を集めて渡す。判断は持たない。main thread で呼ぶ。
    /// </summary>
    internal static class UnityBuildEnvironment
    {
        internal static BuildEnvironmentCapture Capture() => BuildEnvironmentRecord.Capture(
            Path.GetDirectoryName(Application.dataPath)!,
            Application.unityVersion,
            EditorApplication.isCompiling,
            EditorUtility.scriptCompilationFailed,
            ClosureOf);

        // 先頭が GUID の指す asset の path（解決しなければ空文字）、続きがその依存の閉包。
        internal static string[] ClosureOf(string guid)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            return new[] { path }.Concat(AssetDatabase.GetDependencies(path, true)).ToArray();
        }
    }
}
