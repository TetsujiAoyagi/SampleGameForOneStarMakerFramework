// 7 Scene に対する AssetDatabase.GetDependencies（recursive と直接）を __OUT__/deps-__ARG__.json に書く（読むだけ）。
string Esc(string s) { return s == null ? "" : s.Replace("\\", "\\\\").Replace("\"", "\\\""); }
var G = "Assets/SampleGame/InGame/InGameSession/Seasons/Spring";
string[] scenes = {
  G + "/Spring_Lighting/Spring_Lighting.unity",
  G + "/Cells/Spring_Cell_4_2/Spring_Cell_4_2.unity",
  G + "/Cells/Spring_Cell_4_2/Spring_Environment_4_2/Spring_Environment_4_2.unity",
  G + "/Cells/Spring_Cell_4_2/Spring_Lighting_4_2/Spring_Lighting_4_2.unity",
  G + "/Cells/Spring_Cell_5_2/Spring_Cell_5_2.unity",
  G + "/Cells/Spring_Cell_5_2/Spring_Environment_5_2/Spring_Environment_5_2.unity",
  G + "/Cells/Spring_Cell_5_2/Spring_Lighting_5_2/Spring_Lighting_5_2.unity" };
string Entry(string p) {
  var t = UnityEditor.AssetDatabase.GetMainAssetTypeAtPath(p);
  return "{\"path\":\"" + Esc(p) + "\",\"guid\":\"" + UnityEditor.AssetDatabase.AssetPathToGUID(p) + "\",\"type\":\"" + (t != null ? t.Name : "") + "\"}";
}
var sw = System.Diagnostics.Stopwatch.StartNew();
var rec = UnityEditor.AssetDatabase.GetDependencies(scenes, true);
var recMs = sw.ElapsedMilliseconds;
var sb = new System.Text.StringBuilder();
sb.Append("{\"recursiveMs\":" + recMs + ",\"recursive\":[");
for (int i = 0; i < rec.Length; i++) sb.Append((i > 0 ? "," : "") + Entry(rec[i]));
sb.Append("],\"direct\":{");
for (int k = 0; k < scenes.Length; k++) {
  var d = UnityEditor.AssetDatabase.GetDependencies(scenes[k], false);
  sb.Append((k > 0 ? "," : "") + "\"" + Esc(scenes[k]) + "\":[");
  for (int i = 0; i < d.Length; i++) sb.Append((i > 0 ? "," : "") + Entry(d[i]));
  sb.Append("]");
}
sb.Append("},\"settingsDirect\":{");
string[] others = { G + "/Spring_Representative.lighting", "Assets/SampleGame/InGame/InGameSession/Seasons/Materials/DemoCellLit.mat", G + "/Spring_Lighting/Spring_Lighting/LightingData.asset" };
for (int k = 0; k < others.Length; k++) {
  var d = UnityEditor.AssetDatabase.GetDependencies(others[k], false);
  sb.Append((k > 0 ? "," : "") + "\"" + Esc(others[k]) + "\":[");
  for (int i = 0; i < d.Length; i++) sb.Append((i > 0 ? "," : "") + Entry(d[i]));
  sb.Append("]");
}
sb.Append("}}");
var outPath = "__OUT__/deps-__ARG__.json";
System.IO.File.WriteAllText(outPath, sb.ToString());
return "recursive=" + rec.Length + " ms=" + recMs + " -> " + outPath;
