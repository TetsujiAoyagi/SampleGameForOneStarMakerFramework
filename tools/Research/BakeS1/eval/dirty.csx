// Assets 配下の Dirty な永続 object を列挙する（Editor 終了時に書かれうる物。読むだけ）。
var sb = new System.Text.StringBuilder();
var sw = System.Diagnostics.Stopwatch.StartNew();
foreach (var o in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Object>()) {
  if (!UnityEditor.EditorUtility.IsPersistent(o) || !UnityEditor.EditorUtility.IsDirty(o)) continue;
  var p = UnityEditor.AssetDatabase.GetAssetPath(o);
  if (!p.StartsWith("Assets/") && !p.StartsWith("ProjectSettings/")) continue;
  sb.AppendLine("dirty " + p + " " + o.GetType().Name + " " + o.name);
}
sb.AppendLine("elapsedMs=" + sw.ElapsedMilliseconds);
for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) {
  var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
  sb.AppendLine("scene " + s.path + " dirty=" + s.isDirty);
}
return sb.ToString();
