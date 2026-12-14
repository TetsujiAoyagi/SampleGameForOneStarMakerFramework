// 開いている Scene 群と生成物の参照関係を JSON 行で __OUT__/inspect-__ARG__.jsonl に書く（読むだけ）。
string Esc(string s) { return s == null ? "" : s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", ""); }
string Ref(UnityEngine.Object o) {
  if (o == null) return "null";
  string g; long lid;
  var ok = UnityEditor.AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out g, out lid);
  return "{\"path\":\"" + Esc(UnityEditor.AssetDatabase.GetAssetPath(o)) + "\",\"guid\":\"" + (ok ? g : "") + "\",\"localId\":" + (ok ? lid : 0) + ",\"type\":\"" + o.GetType().Name + "\",\"name\":\"" + Esc(o.name) + "\"}";
}
string HPath(UnityEngine.Transform t) { var p = t.name; while (t.parent != null) { t = t.parent; p = t.name + "/" + p; } return p; }
var lines = new System.Collections.Generic.List<string>();
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
lines.Add("{\"kind\":\"env\",\"unity\":\"" + UnityEngine.Application.unityVersion + "\",\"active\":\"" + Esc(active.path) + "\",\"sceneCount\":" + UnityEngine.SceneManagement.SceneManager.sceneCount + ",\"isRunning\":" + (UnityEditor.Lightmapping.isRunning ? "true" : "false") + ",\"activeLightingData\":" + Ref(UnityEditor.Lightmapping.lightingDataAsset) + "}");
var perScene = typeof(UnityEditor.Lightmapping).GetMethod("GetLightingDataAssetForScene", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var perSceneSettings = typeof(UnityEditor.Lightmapping).GetMethod("GetLightingSettingsForScene", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) {
  var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
  string ld = "\"(api なし)\"", lset = "\"(api なし)\"";
  try { if (perScene != null) ld = Ref(perScene.Invoke(null, new object[] { s }) as UnityEngine.Object); } catch (System.Exception e) { ld = "\"!" + Esc(e.GetBaseException().Message) + "\""; }
  try { if (perSceneSettings != null) lset = Ref(perSceneSettings.Invoke(null, new object[] { s }) as UnityEngine.Object); } catch (System.Exception e) { lset = "\"!" + Esc(e.GetBaseException().Message) + "\""; }
  lines.Add("{\"kind\":\"scene\",\"index\":" + i + ",\"path\":\"" + Esc(s.path) + "\",\"guid\":\"" + UnityEditor.AssetDatabase.AssetPathToGUID(s.path) + "\",\"dirty\":" + (s.isDirty ? "true" : "false") + ",\"lightingData\":" + ld + ",\"lightingSettings\":" + lset + "}");
  foreach (var root in s.GetRootGameObjects()) {
    foreach (var r in root.GetComponentsInChildren<UnityEngine.Renderer>(true)) {
      var flags = UnityEditor.GameObjectUtility.GetStaticEditorFlags(r.gameObject);
      var mr = r as UnityEngine.MeshRenderer;
      var so = r.lightmapScaleOffset;
      lines.Add("{\"kind\":\"renderer\",\"scene\":\"" + Esc(s.path) + "\",\"path\":\"" + Esc(HPath(r.transform)) + "\",\"gid\":\"" + UnityEditor.GlobalObjectId.GetGlobalObjectIdSlow(r) + "\",\"type\":\"" + r.GetType().Name + "\",\"contributeGI\":" + (((flags & UnityEditor.StaticEditorFlags.ContributeGI) != 0) ? "true" : "false") + ",\"receiveGI\":\"" + (mr != null ? mr.receiveGI.ToString() : "") + "\",\"lightmapIndex\":" + r.lightmapIndex + ",\"scaleOffset\":[" + so.x.ToString("R") + "," + so.y.ToString("R") + "," + so.z.ToString("R") + "," + so.w.ToString("R") + "],\"realtimeLightmapIndex\":" + r.realtimeLightmapIndex + "}");
    }
    foreach (var p in root.GetComponentsInChildren<UnityEngine.ReflectionProbe>(true))
      lines.Add("{\"kind\":\"reflectionProbe\",\"scene\":\"" + Esc(s.path) + "\",\"path\":\"" + Esc(HPath(p.transform)) + "\",\"mode\":\"" + p.mode + "\",\"bakedTexture\":" + Ref(p.bakedTexture) + "}");
    foreach (var l in root.GetComponentsInChildren<UnityEngine.Light>(true))
      lines.Add("{\"kind\":\"light\",\"scene\":\"" + Esc(s.path) + "\",\"path\":\"" + Esc(HPath(l.transform)) + "\",\"type\":\"" + l.type + "\",\"lightmapBakeType\":\"" + l.lightmapBakeType + "\",\"bakingOutput\":\"" + l.bakingOutput.isBaked + "/" + l.bakingOutput.lightmapBakeType + "/" + l.bakingOutput.mixedLightingMode + "/" + l.bakingOutput.probeOcclusionLightIndex + "/" + l.bakingOutput.occlusionMaskChannel + "\"}");
  }
}
var lms = UnityEngine.LightmapSettings.lightmaps;
for (int i = 0; i < lms.Length; i++)
  lines.Add("{\"kind\":\"lightmap\",\"index\":" + i + ",\"color\":" + Ref(lms[i].lightmapColor) + ",\"dir\":" + Ref(lms[i].lightmapDir) + ",\"shadowMask\":" + Ref(lms[i].shadowMask) + "}");
var lp = UnityEngine.LightmapSettings.lightProbes;
lines.Add("{\"kind\":\"lightProbes\",\"count\":" + (lp != null ? lp.count : -1) + ",\"asset\":" + Ref(lp) + ",\"lightmapsMode\":\"" + UnityEngine.LightmapSettings.lightmapsMode + "\"}");
// LightingData.asset の sub-object と、SerializedObject の参照を書く
// 出力先は Bake 時の Active Scene で決まるので、固定 path ではなく今の LightingData から引く
var ldPath = UnityEditor.AssetDatabase.GetAssetPath(UnityEditor.Lightmapping.lightingDataAsset);
foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(ldPath)) {
  lines.Add("{\"kind\":\"ldObject\",\"obj\":" + Ref(o) + ",\"main\":" + (UnityEditor.AssetDatabase.IsMainAsset(o) ? "true" : "false") + "}");
  var so2 = new UnityEditor.SerializedObject(o);
  var it = so2.GetIterator();
  int n = 0;
  while (it.Next(true) && n < 20000) {
    n++;
    if (it.propertyType == UnityEditor.SerializedPropertyType.ObjectReference && it.objectReferenceValue != null)
      lines.Add("{\"kind\":\"ldRef\",\"owner\":\"" + Esc(o.name) + "/" + o.GetType().Name + "\",\"prop\":\"" + Esc(it.propertyPath) + "\",\"ref\":" + Ref(it.objectReferenceValue) + "}");
    else if (it.propertyType == UnityEditor.SerializedPropertyType.ArraySize)
      lines.Add("{\"kind\":\"ldArray\",\"owner\":\"" + Esc(o.name) + "/" + o.GetType().Name + "\",\"prop\":\"" + Esc(it.propertyPath) + "\",\"size\":" + it.intValue + "}");
    else if (it.depth <= 3 && (it.propertyType == UnityEditor.SerializedPropertyType.Integer || it.propertyType == UnityEditor.SerializedPropertyType.String || it.propertyType == UnityEditor.SerializedPropertyType.Hash128))
      lines.Add("{\"kind\":\"ldValue\",\"owner\":\"" + Esc(o.name) + "/" + o.GetType().Name + "\",\"prop\":\"" + Esc(it.propertyPath) + "\",\"value\":\"" + Esc(it.propertyType == UnityEditor.SerializedPropertyType.Integer ? it.longValue.ToString() : it.propertyType == UnityEditor.SerializedPropertyType.String ? it.stringValue : it.hash128Value.ToString()) + "\"}");
  }
}
var outPath = "__OUT__/inspect-__ARG__.jsonl";
System.IO.File.WriteAllLines(outPath, lines);
return "wrote " + lines.Count + " lines -> " + outPath;
