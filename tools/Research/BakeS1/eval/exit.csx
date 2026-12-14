// 自分で起動した Editor を、未保存の Scene が無い時だけ終える（editor-eval-facts.md）。応答は返らない。
for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) {
  var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
  if (s.isDirty) return "STOP: 未保存の Scene: " + s.path;
}
if (UnityEditor.Lightmapping.isRunning) return "STOP: Bake 中";
UnityEditor.EditorApplication.Exit(0);
return "exit requested";
