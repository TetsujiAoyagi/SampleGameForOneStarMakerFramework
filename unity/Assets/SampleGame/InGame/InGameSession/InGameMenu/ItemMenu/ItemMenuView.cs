#nullable enable

namespace SampleGame.InGame.Menu
{
    /// <summary>アイテムの画面の View。今は枠だけで、出入りと移動は共通の View が持つ。</summary>
    public sealed class ItemMenuView : InGameMenuChildView
    {
        /// <inheritdoc />
        protected override InGameMenuItem Next => InGameMenuItem.Status;
    }
}
