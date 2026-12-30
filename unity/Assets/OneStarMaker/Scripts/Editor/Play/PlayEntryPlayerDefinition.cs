#nullable enable

namespace OneStarMaker.Editor.Play
{
    /// <summary>遊べる Player の入口と build が使う、ゲームの Player の配置。</summary>
    public sealed class PlayEntryPlayerDefinition
    {
        /// <summary>Player が載せる content の宣言の名前（<see cref="PlayEntryHostDefinition.Declarations"/> の 1 件）。</summary>
        public string Declaration { get; set; } = "";
        /// <summary>遊べる Player の成果物の root（絶対 path。players・transport・overlays を下に置く）。</summary>
        public string ArtifactsRoot { get; set; } = "";
        /// <summary>Player の folder の中の実行 file の名前。</summary>
        public string Executable { get; set; } = "";
        /// <summary>Player の開始 Scene の asset path（指紋に入れる。meta も入れる）。</summary>
        public string StartScene { get; set; } = "";
        public string BuildGuidance { get; set; } = "";
        /// <summary>build が一時に書く Resources の folder（asset path。指紋から外す）。</summary>
        public string MutationAssetRoot { get; set; } = "";
        /// <summary>build が一時に書く StreamingAssets の config（asset path。指紋から外す）。</summary>
        public string MutationRuntimeConfig { get; set; } = "";
        /// <summary>build の一時 folder の自己所有の印の file 名。</summary>
        public string MutationMarker { get; set; } = "";
    }

}
