// 開いている 7 Scene を 1 件ずつ保存する（制作手順の 8。Save All・SaveAssets はしない）。保存前の dirty を記録する。
var sb = new System.Text.StringBuilder();
if (UnityEditor.Lightmapping.isRunning) return "STOP: Bake 中";
for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) {
  var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
  var dirty = s.isDirty;
  var ok = UnityEditor.SceneManagement.EditorSceneManager.SaveScene(s);
  sb.AppendLine("save " + s.path + " dirtyBefore=" + dirty + " ok=" + ok + " dirtyAfter=" + s.isDirty);
}
return sb.ToString();
