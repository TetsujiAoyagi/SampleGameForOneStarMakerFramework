// 既存の制作手順（S-4c HANDOFF B5 の 6）の順で 7 Scene を開く。未保存の Scene があれば開かずに止める。
var G = "Assets/SampleGame/InGame/InGameSession/Seasons/Spring";
var first = G + "/Cells/Spring_Cell_4_2/Spring_Cell_4_2.unity";
string[] rest = {
  G + "/Spring_Lighting/Spring_Lighting.unity",
  G + "/Cells/Spring_Cell_4_2/Spring_Environment_4_2/Spring_Environment_4_2.unity",
  G + "/Cells/Spring_Cell_4_2/Spring_Lighting_4_2/Spring_Lighting_4_2.unity",
  G + "/Cells/Spring_Cell_5_2/Spring_Cell_5_2.unity",
  G + "/Cells/Spring_Cell_5_2/Spring_Environment_5_2/Spring_Environment_5_2.unity",
  G + "/Cells/Spring_Cell_5_2/Spring_Lighting_5_2/Spring_Lighting_5_2.unity" };
for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) {
  var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
  if (s.isDirty) return "STOP: 未保存の Scene がある: " + s.path;
}
var sb = new System.Text.StringBuilder();
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(first, UnityEditor.SceneManagement.OpenSceneMode.Single);
foreach (var p in rest) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(p, UnityEditor.SceneManagement.OpenSceneMode.Additive);
for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) {
  var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
  sb.AppendLine("openScene[" + i + "]=" + s.path + " guid=" + UnityEditor.AssetDatabase.AssetPathToGUID(s.path) + " loaded=" + s.isLoaded + " dirty=" + s.isDirty);
}
sb.AppendLine("activeScene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
sb.AppendLine("sceneCount=" + UnityEngine.SceneManagement.SceneManager.sceneCount);
return sb.ToString();
