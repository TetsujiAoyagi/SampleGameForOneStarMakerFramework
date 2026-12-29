#nullable enable

using System;
using UnityEngine.SceneManagement;

namespace OneStarMaker.Editor.Play
{
    internal static class PlayTestRunner
    {
        private const string ControllerName =
            "UnityEngine.TestTools.TestRunner.PlaymodeTestsController, UnityEngine.TestRunner";

        internal static bool IsActive()
        {
            for (var index = 0; index < SceneManager.sceneCount; index++)
                if (IsRunnerScene(SceneManager.GetSceneAt(index))) return true;
            return false;
        }

        internal static bool IsRunnerScene(Scene scene)
        {
            if (!scene.isLoaded || !scene.name.StartsWith("InitTestScene", StringComparison.Ordinal)) return false;
            var controller = Type.GetType(ControllerName, throwOnError: false);
            if (controller == null) return false;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren(controller, includeInactive: true) != null) return true;
            return false;
        }
    }
}
