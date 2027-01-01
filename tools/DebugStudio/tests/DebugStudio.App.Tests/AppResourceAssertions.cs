using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using DebugStudio.App.Features.Commands;
using DebugStudio.App.Features.LogViewer;
using DebugStudio.App.Features.Session;
using DebugStudio.App.Features.Shell;
using DebugStudio.App.Features.Telemetry;

namespace DebugStudio.App.Tests;

internal static class AppResourceAssertions
{
    internal static void Verify(ResourceDictionary resources, IReadOnlyList<ToolWindowDescriptorViewModel> inventory)
    {
        Assert.Collection(
            resources.MergedDictionaries,
            common => Assert.Equal("/DebugStudio.Wpf.Foundation;component/Resources/CommonStyles.xaml", common.Source?.OriginalString),
            templates => Assert.Equal("Resources/ViewModelTemplates.xaml", templates.Source?.OriginalString));

        var border = new Border
        {
            Style = Assert.IsType<Style>(resources["WorkbenchPanelBorderStyle"])
        };
        Assert.Equal(Color.FromRgb(0xF8, 0xF9, 0xFB), Assert.IsType<SolidColorBrush>(border.Background).Color);
        Assert.Equal(Color.FromRgb(0xD7, 0xDD, 0xE6), Assert.IsType<SolidColorBrush>(border.BorderBrush).Color);
        Assert.Equal(new Thickness(1), border.BorderThickness);
        Assert.Equal(new CornerRadius(6), border.CornerRadius);
        Assert.Equal(new Thickness(12), border.Padding);

        Assert.Collection(
            inventory,
            session => LoadTemplate<SessionPanel>(resources, session),
            logViewer => LoadTemplate<LogViewerView>(resources, logViewer),
            hierarchy => VerifyItemsSource(resources, hierarchy, "Nodes"),
            inspector => VerifyItemsSource(resources, inspector, "Properties"),
            telemetry => LoadTemplate<TelemetryPanel>(resources, telemetry),
            commands => LoadTemplate<CommandPanel>(resources, commands));
    }

    private static T LoadTemplate<T>(ResourceDictionary resources, ToolWindowDescriptorViewModel window)
        where T : FrameworkElement
    {
        var key = new DataTemplateKey(window.ContentViewModel.GetType());
        var template = Assert.IsType<DataTemplate>(resources[key]);
        return Assert.IsType<T>(template.LoadContent());
    }

    private static void VerifyItemsSource(ResourceDictionary resources, ToolWindowDescriptorViewModel window, string path)
    {
        var panel = LoadTemplate<DockPanel>(resources, window);
        var list = Assert.Single(panel.Children.OfType<ListView>());
        var binding = BindingOperations.GetBinding(list, ItemsControl.ItemsSourceProperty);
        Assert.Equal(path, binding?.Path?.Path);
    }
}
