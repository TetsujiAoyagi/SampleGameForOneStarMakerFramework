// 追試 S1b: 開いている 7 Scene の中の __ARG__ を Active にし、実効の Active Scene と LightingSettings を返す。
var sb = new System.Text.StringBuilder();
string Desc(UnityEngine.LightingSettings ls) { return ls == null ? "null" : UnityEditor.AssetDatabase.GetAssetPath(ls) + "#" + ls.name + " lightmapper=" + ls.lightmapper + " bakedGI=" + ls.bakedGI + " realtimeGI=" + ls.realtimeGI + " mixed=" + ls.mixedBakeMode + " res=" + ls.lightmapResolution + " max=" + ls.lightmapMaxSize + " autoGenerate=" + ls.autoGenerate; }
UnityEngine.LightingSettings cur;
sb.AppendLine("before.active=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
sb.AppendLine("before.effective=" + (UnityEditor.Lightmapping.TryGetLightingSettings(out cur) ? Desc(cur) : "none"));
var target = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("__ARG__");
sb.AppendLine("target.valid=" + target.IsValid() + " loaded=" + target.isLoaded);
var ok = target.IsValid() && UnityEngine.SceneManagement.SceneManager.SetActiveScene(target);
sb.AppendLine("SetActiveScene=" + ok);
sb.AppendLine("after.active=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
sb.AppendLine("after.effective=" + (UnityEditor.Lightmapping.TryGetLightingSettings(out cur) ? Desc(cur) : "none"));
sb.AppendLine("after.lightingDataAsset=" + UnityEditor.AssetDatabase.GetAssetPath(UnityEditor.Lightmapping.lightingDataAsset));
for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) {
  var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
  sb.AppendLine("scene " + s.path + " dirty=" + s.isDirty + " settings=" + Desc(UnityEditor.Lightmapping.GetLightingSettingsForScene(s)));
}
return sb.ToString();
