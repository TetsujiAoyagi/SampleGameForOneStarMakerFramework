// 開いている Scene 群を既存の Generate Lighting と同じ非同期 Bake で焼く。完了を marker file に書く。
var marker = "__OUT__/bake-__ARG__.done.txt";
if (System.IO.File.Exists(marker)) return "STOP: marker が既にある: " + marker;
if (UnityEditor.Lightmapping.isRunning) return "STOP: 既に Bake 中";
if (UnityEngine.SceneManagement.SceneManager.sceneCount != 7) return "STOP: 開いている Scene が 7 でない: " + UnityEngine.SceneManagement.SceneManager.sceneCount;
System.Action done = null;
done = () => {
  UnityEditor.Lightmapping.bakeCompleted -= done;
  System.IO.File.WriteAllText(marker, "completedUtc=" + System.DateTime.UtcNow.ToString("o") + "\nisRunning=" + UnityEditor.Lightmapping.isRunning + "\n");
};
UnityEditor.Lightmapping.bakeCompleted += done;
var started = UnityEditor.Lightmapping.BakeAsync();
return "startedUtc=" + System.DateTime.UtcNow.ToString("o") + " BakeAsync=" + started;
