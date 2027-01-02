#nullable enable

using System.Windows;

namespace DebugStudio.App.Features.Shell;

/// <summary>Shell inventory and the content contributed to the workbench header and status area.</summary>
public sealed class MainWindowViewModel
{
    internal MainWindowViewModel(ShellLayoutViewModel shell, object? headerContent, DataTemplate? headerTemplate,
        object? statusContent, DataTemplate? statusTemplate)
    {
        Shell = shell;
        HeaderContent = headerContent;
        HeaderTemplate = headerTemplate;
        StatusContent = statusContent;
        StatusTemplate = statusTemplate;
    }

    public ShellLayoutViewModel Shell { get; }
    public object? HeaderContent { get; }
    public DataTemplate? HeaderTemplate { get; }
    public object? StatusContent { get; }
    public DataTemplate? StatusTemplate { get; }
}
