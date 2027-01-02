using System.Text.Json;
using AvalonDock.Layout;

namespace DebugStudio.App.Tests;

internal static class ShellLayoutObservation
{
    // A new outside container is allowed to change the occupied region. Compare the order and
    // stored lengths of old siblings and the model attached to each old ID.
    internal static string Capture(LayoutRoot root, string? excluded = null)
    {
        var old = root.Descendents().OfType<LayoutContent>()
            .Where(content => content.ContentId != excluded)
            .OrderBy(content => content.ContentId, StringComparer.Ordinal);
        return JsonSerializer.Serialize(new
        {
            Active = root.ActiveContent?.ContentId,
            Windows = old.Select(content => new
            {
                Id = content.ContentId,
                Kind = content.GetType().Name,
                content.IsSelected,
                content.IsFloating,
                Hidden = content is LayoutAnchorable { IsHidden: true },
                AutoHidden = content is LayoutAnchorable { IsAutoHidden: true },
                Floating = content.IsFloating ? new[]
                {
                    content.FloatingLeft, content.FloatingTop, content.FloatingWidth, content.FloatingHeight,
                }.Select(value => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture)) : null,
                Containers = Ancestors(content, excluded),
                PreviousContainer = PreviousContainer(content, root, excluded),
                content.PreviousContainerIndex,
            }),
        }, new JsonSerializerOptions { WriteIndented = true });
    }

    private static IEnumerable<object> Ancestors(LayoutElement element, string? excluded)
    {
        for (var parent = element.Parent; parent is LayoutElement current && parent is not LayoutRoot; parent = current.Parent)
        {
            if (IsAddedOuterPanel(parent, excluded)) continue;

            var children = ChildrenKeepingOldContent(parent, excluded);
            yield return new
            {
                Type = parent.GetType().Name,
                Dimensions = Dimensions(current),
                Children = children.Select(child => Parts(child, excluded).ToArray()).ToArray(),
                Selected = (parent as ILayoutContentSelector)?.SelectedContent?.ContentId,
            };
        }
    }

    // The ID alone does not say which pane it names, so record the pane that a hidden, floating or auto-hidden
    // window returns to. No windows means an empty pane. Null means that the window has no pane to return to.
    private static object? PreviousContainer(LayoutContent content, LayoutRoot root, string? excluded)
    {
        // While windows are auto-hidden, AvalonDock keeps this on their group and not on each of them.
        ILayoutElement owner = content.Parent is LayoutAnchorGroup group ? group : content;
        if (Unpublished("ILayoutPreviousContainer", "PreviousContainer", owner) is not LayoutElement pane) return null;

        var inLayout = root.Descendents().Contains(pane);
        return new
        {
            Id = Unpublished("ILayoutPaneSerializable", "Id", pane),
            InLayout = inLayout,
            Type = pane.GetType().Name,
            Dimensions = Dimensions(pane),
            Windows = Parts(pane, excluded),
            Position = inLayout ? Position(pane, excluded) : null,
        };
    }

    // AvalonDock resolves these while it loads a layout, but only its own assembly can name the interfaces.
    private static object? Unpublished(string contract, string property, object element) =>
        typeof(LayoutRoot).Assembly.GetType("AvalonDock.Layout." + contract, throwOnError: true)!
            .GetProperty(property)!.GetValue(element);

    // From the pane up to the layout root: each container, and the place of the previous step among its old children.
    private static IEnumerable<string> Position(ILayoutElement pane, string? excluded)
    {
        for (var child = pane; child.Parent is { } parent; child = parent)
        {
            if (IsAddedOuterPanel(parent, excluded)) continue;
            // The pane keeps its place even if the added window is now all it holds.
            var before = parent.Children.Where(item => ReferenceEquals(item, child) || KeepsOldContent(item, excluded))
                .TakeWhile(item => !ReferenceEquals(item, child)).Count();
            yield return $"{parent.GetType().Name}[{before}]";
        }
    }

    // Adding an outer panel wraps the whole previous root panel. Only that shape may be left out. An inner
    // panel that also has one old child (its documents all float, for example) is an old container.
    private static bool IsAddedOuterPanel(ILayoutContainer parent, string? excluded) =>
        excluded != null && parent is LayoutPanel { Parent: LayoutRoot } && parent.Children.Count() > 1 &&
        ChildrenKeepingOldContent(parent, excluded).ToArray() is [LayoutPanel];

    private static string[] Dimensions(LayoutElement parent) => parent switch
    {
        LayoutPanel panel => [panel.DockWidth.ToString(), panel.DockHeight.ToString(), panel.Orientation.ToString()],
        LayoutAnchorablePaneGroup group => [group.DockWidth.ToString(), group.DockHeight.ToString(), group.Orientation.ToString()],
        LayoutDocumentPaneGroup group => [group.DockWidth.ToString(), group.DockHeight.ToString(), group.Orientation.ToString()],
        LayoutAnchorablePane pane => [pane.DockWidth.ToString(), pane.DockHeight.ToString()],
        LayoutDocumentPane pane => [pane.DockWidth.ToString(), pane.DockHeight.ToString()],
        _ => [],
    };

    // The document area exists before anything is added to it, so it stays listed (as empty) when the
    // added window is all it holds. Any other container holding only that window was added with it.
    private static IEnumerable<ILayoutElement> ChildrenKeepingOldContent(ILayoutContainer parent, string? excluded) =>
        parent.Children.Where(child => KeepsOldContent(child, excluded));

    private static bool KeepsOldContent(ILayoutElement child, string? excluded) => excluded == null ||
        child is LayoutContent item && item.ContentId != excluded ||
        child is ILayoutContainer group && (Parts(group, excluded).Any() ||
            group is LayoutDocumentPaneGroup || !group.Descendents().OfType<LayoutContent>().Any());

    private static IEnumerable<string> Parts(ILayoutElement element, string? excluded) =>
        element is LayoutContent item
            ? item.ContentId != excluded ? [item.ContentId] : []
            : element.Descendents().OfType<LayoutContent>()
                .Where(content => content.ContentId != excluded).Select(content => content.ContentId);
}
