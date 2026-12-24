#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OneStarMaker.SceneKernelCost
{
    /// <summary>Editor の batch の入口。IL2CPP の Player の Build と、設定の読み戻し。</summary>
    public static class WiringBuild
    {
        private const string ScenePath = "Assets/Cost.unity";

        public static void Run()
        {
            int code = 1;
            string dir = Require("-costOut");
            try
            {
                code = Build(dir, Require("-costSource"), Require("-costPlayer")) ? 0 : 1;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }

            File.WriteAllText(Path.Combine(dir, "editor-done.txt"), "exit=" + code + "\n");
            EditorApplication.Exit(code);
        }

        private static string Require(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : throw new ArgumentException(name + " が無い");
        }

        private static bool Build(string dir, string source, string player)
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            // 製品の Build が上書きする 2 つ（PlayerBuildProjectMutation）。ほかは写した ProjectSettings.asset のまま。
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.High);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene), ScenePath);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = player, target = BuildTarget.StandaloneWindows64,
                subtarget = (int)StandaloneBuildSubtarget.Player, options = BuildOptions.DetailedBuildReport,
                extraScriptingDefines = Array.Empty<string>(),
            };
            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
            NamedBuildTarget t = NamedBuildTarget.Standalone;
            var text = new StringBuilder();
            void Line(string name, object value) => text.Append(name).Append('=').Append(value).Append('\n');
            Line("source", source);
            Line("result", summary.result);
            Line("errors", summary.totalErrors);
            Line("target", summary.platform);
            Line("buildOptions", summary.options);
            Line("scriptingBackend", PlayerSettings.GetScriptingBackend(t));
            Line("managedStrippingLevel", PlayerSettings.GetManagedStrippingLevel(t));
            Line("il2CppCompilerConfiguration", PlayerSettings.GetIl2CppCompilerConfiguration(t));
            Line("il2CppCodeGeneration", PlayerSettings.GetIl2CppCodeGeneration(t));
            Line("apiCompatibilityLevel", PlayerSettings.GetApiCompatibilityLevel(t));
            Line("additionalIl2CppArgs", PlayerSettings.GetAdditionalIl2CppArgs());
            Line("scriptingDefineSymbols", PlayerSettings.GetScriptingDefineSymbols(t));
            Line("gcIncremental", PlayerSettings.gcIncremental);
            Line("stripEngineCode", PlayerSettings.stripEngineCode);
            Line("developmentBuild", EditorUserBuildSettings.development);
            Line("packages", string.Join(" ", UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().Select(p => p.name + "@" + p.version)));
            File.WriteAllText(Path.Combine(dir, "settings-readback.txt"), text.ToString());
            return summary.result == BuildResult.Succeeded;
        }
    }
}
