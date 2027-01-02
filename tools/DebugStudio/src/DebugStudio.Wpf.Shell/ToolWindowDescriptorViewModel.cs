#nullable enable

using System;
using DebugStudio.Wpf.Foundation.Docking;

namespace DebugStudio.Wpf.Shell;

/// <summary>
/// shell が扱う 1 つの tool window の runtime wrapper。
/// 静的定義と実 ViewModel インスタンスを束ねて AvalonDock へ渡す。
/// </summary>
public sealed class ToolWindowDescriptorViewModel
{
    public ToolWindowDescriptorViewModel(
        ToolWindowDefinition definition,
        object contentViewModel)
    {
        Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        ContentViewModel = contentViewModel ?? throw new ArgumentNullException(nameof(contentViewModel));
    }

    public ToolWindowDefinition Definition { get; }

    public string Id => Definition.Id;

    public string Title => Definition.Title;

    public string Description => Definition.Description;

    public ToolWindowPlacement Placement => Definition.DefaultPlacement;

    public object ContentViewModel { get; }
}
