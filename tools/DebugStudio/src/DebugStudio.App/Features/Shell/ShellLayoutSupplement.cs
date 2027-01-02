#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using AvalonDock.Layout;
using DebugStudio.Wpf.Foundation.Docking;

namespace DebugStudio.App.Features.Shell;

internal static class ShellLayoutSupplement
{
    internal static void AddMissing(LayoutRoot root, ShellLayoutViewModel shell, HashSet<string> restoredIds)
    {
        var missing = shell.Inventory.Where(window => !restoredIds.Contains(window.Id))
            .OrderBy(window => window.Definition.DefaultOrder)
            .ThenBy(window => window.Id, StringComparer.Ordinal)
            .ToArray();
        if (missing.Length == 0) return;

        // Only descendants of the main panel are eligible. Floating, auto-hide and hidden
        // content belongs elsewhere on LayoutRoot, even if it has a docked previous container.
        var docked = root.RootPanel.Descendents().OfType<LayoutContent>()
            .Where(content => content is LayoutAnchorable { Parent: LayoutAnchorablePane } ||
                              content is LayoutDocument { Parent: LayoutDocumentPane })
            .Select(content =>
            {
                shell.TryGetWindow(content.ContentId, out var window);
                return (Window: window!, Pane: (ILayoutContainer)content.Parent);
            })
            .OrderBy(item => item.Window.Definition.DefaultOrder)
            .ThenBy(item => item.Window.Id, StringComparer.Ordinal)
            .ToLookup(item => item.Window.Definition.DefaultGroupKey, item => item.Pane, StringComparer.Ordinal);

        // An empty pane has no choice to keep, and the window added to it must become the selected one.
        var selected = root.Descendents().OfType<ILayoutContentSelector>()
            .Where(pane => pane is ILayoutContainer { ChildrenCount: > 0 })
            .Select(pane => (Pane: pane, Index: pane.SelectedContentIndex)).ToArray();
        var active = root.ActiveContent;
        var lastFocused = root.LastFocusedDocument;

        var panes = new Dictionary<string, ILayoutContainer>(StringComparer.Ordinal);
        var mainOrientation = root.RootPanel.Orientation;
        foreach (var definition in missing.Select(window => window.Definition)
                     .DistinctBy(definition => definition.DefaultGroupKey)
                     .OrderBy(definition => NeedsOuterPanel(definition.DefaultPlacement, mainOrientation)))
        {
            panes.Add(definition.DefaultGroupKey, docked[definition.DefaultGroupKey].FirstOrDefault()
                ?? CreatePane(root, definition.DefaultPlacement));
        }

        foreach (var window in missing)
        {
            var content = ShellLayoutSerializerService.CreateContent(window);
            var pane = panes[window.Definition.DefaultGroupKey];
            if (pane is LayoutDocumentPane documents) documents.Children.Add(content);
            else ((LayoutAnchorablePane)pane).Children.Add((LayoutAnchorable)content);
        }

        // Reparenting can clear the root's focus references. Restoring the document first
        // also preserves it when the active content is in an anchorable pane.
        if (lastFocused != null && root.LastFocusedDocument != lastFocused)
        {
            var lastActivation = lastFocused.LastActivationTimeStamp;
            root.ActiveContent = lastFocused;
            lastFocused.LastActivationTimeStamp = lastActivation;
        }
        if (active != root.ActiveContent)
        {
            var lastActivation = active?.LastActivationTimeStamp;
            root.ActiveContent = active;
            if (active != null) active.LastActivationTimeStamp = lastActivation;
        }
        foreach (var (pane, index) in selected) pane.SelectedContentIndex = index;
    }

    private static bool NeedsOuterPanel(ToolWindowPlacement placement, Orientation orientation) => placement switch
    {
        ToolWindowPlacement.Center => false,
        ToolWindowPlacement.Bottom => orientation != Orientation.Vertical,
        _ => orientation != Orientation.Horizontal,
    };

    private static ILayoutContainer CreatePane(LayoutRoot root, ToolWindowPlacement placement)
    {
        if (placement == ToolWindowPlacement.Center)
        {
            // While every document floats, AvalonDock keeps one empty pane as the document area. Use it: with a second
            // pane beside it, AvalonDock drops the empty one on the next load and the saved layout would change.
            var vacant = root.RootPanel.Descendents().OfType<LayoutDocumentPane>()
                .FirstOrDefault(candidate => candidate.ChildrenCount == 0);
            if (vacant != null) return vacant;

            var pane = new LayoutDocumentPane();
            var group = root.RootPanel.Descendents().OfType<LayoutDocumentPaneGroup>().FirstOrDefault();
            if (group != null)
            {
                group.Children.Add(pane);
            }
            else
            {
                group = new LayoutDocumentPaneGroup();
                group.Children.Add(pane);
                var centralPane = root.RootPanel.Descendents().OfType<LayoutDocumentPane>().FirstOrDefault();
                if (centralPane?.Parent is LayoutPanel parent)
                    parent.Children.Insert(parent.Children.IndexOf(centralPane) + 1, group);
                else
                    root.RootPanel.Children.Insert(Math.Min(1, root.RootPanel.Children.Count), group);
            }
            return pane;
        }

        var anchorables = new LayoutAnchorablePane();
        var paneGroup = new LayoutAnchorablePaneGroup
        {
            Orientation = placement == ToolWindowPlacement.Left ? Orientation.Vertical : Orientation.Horizontal,
        };
        paneGroup.Children.Add(anchorables);
        if (placement == ToolWindowPlacement.Bottom)
        {
            paneGroup.DockHeight = new GridLength(250);
            AddAtEdge(root, paneGroup, Orientation.Vertical, first: false);
        }
        else
        {
            paneGroup.DockWidth = new GridLength(360);
            AddAtEdge(root, paneGroup, Orientation.Horizontal, first: placement == ToolWindowPlacement.Left);
        }
        return anchorables;
    }

    private static void AddAtEdge(LayoutRoot root, ILayoutPanelElement item, Orientation orientation, bool first)
    {
        var panel = root.RootPanel;
        if (panel.Orientation != orientation)
        {
            var oldPanel = panel;
            panel = new LayoutPanel { Orientation = orientation };
            root.RootPanel = panel;
            panel.Children.Add(oldPanel);
        }
        panel.Children.Insert(first ? 0 : panel.Children.Count, item);
    }
}
