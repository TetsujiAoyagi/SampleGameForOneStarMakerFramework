#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using AvalonDock;
using AvalonDock.Layout;
using AvalonDock.Layout.Serialization;
using DebugStudio.Wpf.Foundation.Docking;

namespace DebugStudio.App.Features.Shell;

/// <summary>
/// AvalonDock layout の default 生成・互換性検証・serialize/deserialize を担当する。
///
/// <para>
/// persistence service が file system の責務を持つのに対し、
/// この型は「saved XML が現在の shell inventory と結び直せるか」を判断する。
/// </para>
/// <para>
/// 重要なのは ContentId と live ViewModel の再接続であり、
/// 復元時は shell inventory を正本として unknown/stale pane を通さない。
/// </para>
/// </summary>
public sealed class ShellLayoutSerializerService
{
    /// <summary>
    /// 現在の static shell 定義から default layout を再構築する。
    /// saved XML が読めない時は必ずこの形へ戻るため、fallback UX の正本になる。
    /// </summary>
    public LayoutRoot CreateDefaultLayout(ShellLayoutViewModel shellLayout)
    {
        ArgumentNullException.ThrowIfNull(shellLayout);

        var rootPanel = new LayoutPanel
        {
            Orientation = Orientation.Horizontal,
        };

        rootPanel.Children.Add(CreateAnchorableGroup(shellLayout, "left-stack", new GridLength(360), isVertical: true));
        rootPanel.Children.Add(CreateCenterPanel(shellLayout));
        rootPanel.Children.Add(CreateAnchorableGroup(shellLayout, "right-stack", new GridLength(360), isVertical: false));

        return new LayoutRoot
        {
            RootPanel = rootPanel,
        };
    }

    public bool TryValidateLayoutXml(string layoutXml, ShellLayoutViewModel shellLayout, out string? failureReason) =>
        ShellLayoutRestorePolicy.TryReadIds(layoutXml, shellLayout, out _, out failureReason);

    /// <summary>
    /// 現在の DockingManager layout を XML 化する。
    /// 保存直前の 1 箇所に集約し、serializer API 依存を view 層へ漏らさない。
    /// </summary>
    public string SerializeLayout(DockingManager dockingManager)
    {
        ArgumentNullException.ThrowIfNull(dockingManager);

        var serializer = new XmlLayoutSerializer(dockingManager);
        using var writer = new StringWriter();
        serializer.Serialize(writer);
        return writer.ToString();
    }

    /// <summary>
    /// 保存済み XML から layout を復元する。
    /// callback で ContentId と live ViewModel を結び直し、saved XML 単体では UI を生成させない。
    /// </summary>
    internal bool TryDeserializeLayout(
        DockingManager dockingManager,
        ShellLayoutViewModel shellLayout,
        string layoutXml)
    {
        ArgumentNullException.ThrowIfNull(dockingManager);
        ArgumentNullException.ThrowIfNull(shellLayout);
        ArgumentNullException.ThrowIfNull(layoutXml);

        var serializer = new XmlLayoutSerializer(dockingManager);
        void Bind(object? sender, LayoutSerializationCallbackEventArgs args) => BindContent(shellLayout, args);

        serializer.LayoutSerializationCallback += Bind;
        try
        {
            using var reader = new StringReader(layoutXml);
            serializer.Deserialize(reader);
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError($"Restoring saved layout failed: {ex}");
            return false;
        }
        finally { serializer.LayoutSerializationCallback -= Bind; }
    }

    private static void BindContent(
        ShellLayoutViewModel shellLayout,
        LayoutSerializationCallbackEventArgs args)
    {
        if (!shellLayout.TryGetWindow(args.Model.ContentId, out var descriptor) || descriptor == null)
        {
            args.Cancel = true;
            return;
        }

        args.Content = descriptor.ContentViewModel;
        args.Model.Title = descriptor.Title;

        if (args.Model is LayoutAnchorable anchorable)
        {
            anchorable.CanClose = descriptor.Definition.CanClose;
            anchorable.CanHide = descriptor.Definition.CanHide;
        }
        else if (args.Model is LayoutDocument document)
        {
            document.CanClose = descriptor.Definition.CanClose;
        }
    }

    private static LayoutPanel CreateCenterPanel(ShellLayoutViewModel shellLayout)
    {
        var centerPanel = new LayoutPanel
        {
            Orientation = Orientation.Vertical,
        };

        var documentPaneGroup = new LayoutDocumentPaneGroup();
        var documentPane = new LayoutDocumentPane();
        foreach (var window in GetGroupWindows(shellLayout, "center-documents", ToolWindowDockKind.Document))
        {
            documentPane.Children.Add((LayoutDocument)CreateContent(window));
        }

        documentPaneGroup.Children.Add(documentPane);
        centerPanel.Children.Add(documentPaneGroup);
        centerPanel.Children.Add(CreateAnchorableGroup(shellLayout, "bottom-stack", new GridLength(250), isVertical: false, useHeight: true));
        return centerPanel;
    }

    private static LayoutAnchorablePaneGroup CreateAnchorableGroup(
        ShellLayoutViewModel shellLayout,
        string groupKey,
        GridLength dockLength,
        bool isVertical,
        bool useHeight = false)
    {
        var paneGroup = new LayoutAnchorablePaneGroup
        {
            Orientation = isVertical ? Orientation.Vertical : Orientation.Horizontal,
        };

        if (useHeight)
        {
            paneGroup.DockHeight = dockLength;
        }
        else
        {
            paneGroup.DockWidth = dockLength;
        }

        var pane = new LayoutAnchorablePane();
        foreach (var window in GetGroupWindows(shellLayout, groupKey, ToolWindowDockKind.Anchorable))
        {
            pane.Children.Add((LayoutAnchorable)CreateContent(window));
        }

        paneGroup.Children.Add(pane);
        return paneGroup;
    }

    internal static LayoutContent CreateContent(ToolWindowDescriptorViewModel window)
    {
        LayoutContent content = window.Definition.DefaultDockKind == ToolWindowDockKind.Document
            ? new LayoutDocument()
            : new LayoutAnchorable { CanHide = window.Definition.CanHide };
        content.Title = window.Title;
        content.ContentId = window.Id;
        content.CanClose = window.Definition.CanClose;
        content.Content = window.ContentViewModel;
        return content;
    }

    private static ToolWindowDescriptorViewModel[] GetGroupWindows(
        ShellLayoutViewModel shellLayout,
        string groupKey,
        ToolWindowDockKind dockKind)
    {
        return shellLayout.Inventory
            .Where(window =>
                window.Definition.DefaultDockKind == dockKind &&
                string.Equals(window.Definition.DefaultGroupKey, groupKey, StringComparison.Ordinal))
            .OrderBy(window => window.Definition.DefaultOrder)
            .ThenBy(window => window.Id, StringComparer.Ordinal)
            .ToArray();
    }
}
