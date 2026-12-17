#nullable enable

namespace SampleGame.DependOnAll
{
    /// <summary>
    /// SampleGame の起動の config の置き場と環境変数の接頭辞。<see cref="AppInitializer"/> の起動と、Editor の Play 入口の登録が同じ値を使う
    /// （Editor は登録を通して読み、機構は値を持たない）。
    /// </summary>
    internal static class LaunchDefaults
    {
        internal const string ConfigFilePath = "Assets/SampleGame/Config/app-config.json";
        internal const string EnvironmentVariablePrefix = "SAMPLEGAME_";
    }
}
