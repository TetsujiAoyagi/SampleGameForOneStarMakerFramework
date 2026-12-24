#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OneStarMaker.SceneKernelCost
{
    /// <summary>Editor の batch の入口。Mono の正しさの run と所要の run（-costTiming 1 の時）、Player の Build と設定の読み戻し。</summary>
    public static class CostEditor
    {
        private const string ScenePath = "Assets/Cost.unity";

        public static void Run()
        {
            int code = 1;
            string dir = CostArguments.Require("-costOut");
            try
            {
                code = Execute(dir) ? 0 : 1;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }

            File.WriteAllText(Path.Combine(dir, "editor-done.txt"), "exit=" + code + "\n");
            EditorApplication.Exit(code);
        }

        private static bool Execute(string dir)
        {
            string source = CostArguments.Require("-costSource");
            List<CostScene> scenes = CostScenes.All(File.ReadAllLines(CostArguments.Require("-costDefs")));
            bool ok = CostCorrectness.Run(scenes, source, Path.Combine(dir, "correctness-editor.csv"), "");
            if (CostArguments.Find("-costTiming") == "1")
            {
                var runner = new CostRunner(scenes, 0);
                while (runner.Step())
                {
                }

                runner.WriteCsv(Path.Combine(dir, "timing-editor-1.csv"), source, "editor", 1);
            }

            File.WriteAllText(Path.Combine(dir, "runtime-editor.txt"), "source=" + source + "\n" + CostArguments.DescribeRuntime()
                + "codeOptimization=" + CompilationPipeline.codeOptimization + "\n");
            return Build(dir, source, CostArguments.Require("-costPlayer")) && ok;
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
