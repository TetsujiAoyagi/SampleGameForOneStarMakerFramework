// 実行環境と照明の実効設定を読む（読むだけ）。
var sb = new System.Text.StringBuilder();
sb.AppendLine("unityVersion=" + UnityEngine.Application.unityVersion);
sb.AppendLine("dataPath=" + UnityEngine.Application.dataPath);
sb.AppendLine("pid=" + System.Diagnostics.Process.GetCurrentProcess().Id);
sb.AppendLine("graphicsDevice=" + UnityEngine.SystemInfo.graphicsDeviceName + " / " + UnityEngine.SystemInfo.graphicsDeviceType + " / " + UnityEngine.SystemInfo.graphicsDeviceVersion);
sb.AppendLine("cpu=" + UnityEngine.SystemInfo.processorType + " x" + UnityEngine.SystemInfo.processorCount);
sb.AppendLine("isPlaying=" + UnityEditor.EditorApplication.isPlaying + " isCompiling=" + UnityEditor.EditorApplication.isCompiling);
sb.AppendLine("lightmapping.isRunning=" + UnityEditor.Lightmapping.isRunning);
for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) {
  var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
  sb.AppendLine("openScene[" + i + "]=" + s.path + " loaded=" + s.isLoaded + " dirty=" + s.isDirty);
}
sb.AppendLine("activeScene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
foreach (var m in typeof(UnityEditor.Lightmapping).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static))
  if (m.Name.Contains("LightingData") || m.Name.Contains("LightingSettings") || m.Name.Contains("Bake")) sb.AppendLine("api: " + m.Name + "(" + string.Join(",", System.Array.ConvertAll(m.GetParameters(), p => p.ParameterType.Name)) + ") " + (m.IsPublic ? "public" : "internal"));
var ls = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.LightingSettings>("Assets/SampleGame/InGame/InGameSession/Seasons/Spring/Spring_Representative.lighting");
if (ls != null) {
  foreach (var p in typeof(UnityEngine.LightingSettings).GetProperties()) {
    if (p.GetIndexParameters().Length > 0) continue;
    object v; try { v = p.GetValue(ls); } catch (System.Exception e) { v = "!" + e.GetType().Name; }
    sb.AppendLine("lighting." + p.Name + "=" + v);
  }
}
var gs = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
var it = gs.GetIterator();
while (it.NextVisible(true)) if (it.name.Contains("Light") && it.propertyType != UnityEditor.SerializedPropertyType.Generic) sb.AppendLine("graphics." + it.propertyPath + "=" + (it.propertyType == UnityEditor.SerializedPropertyType.Integer ? it.intValue.ToString() : it.propertyType == UnityEditor.SerializedPropertyType.Boolean ? it.boolValue.ToString() : it.propertyType.ToString()));
return sb.ToString();
