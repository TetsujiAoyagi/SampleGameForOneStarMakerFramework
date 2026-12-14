// Bake の進行を読む（読むだけ）。
var marker = "__OUT__/bake-__ARG__.done.txt";
return "isRunning=" + UnityEditor.Lightmapping.isRunning + " progress=" + UnityEditor.Lightmapping.buildProgress + " marker=" + System.IO.File.Exists(marker);
