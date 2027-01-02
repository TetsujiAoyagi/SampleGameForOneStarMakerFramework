using System.Text.Json;
using System.Xml.Linq;
using DebugStudio.App.Features.Shell;
using AvalonDock.Layout;

namespace DebugStudio.App.Tests;

internal static class ShellLayoutObservation
{
    // A new outside container is allowed to change the occupied region. Compare the order and
    // stored lengths of old siblings and the model attached to each old ID.
    internal static string Capture(LayoutRoot root, string? excluded = null)
    {
        var xml = XDocument.Parse(new ShellLayoutSerializerService().SerializeLayout(root.Manager));
        var priorContainers = xml.Descendants()
            .Where(node => node.Attribute("ContentId") != null)
            .ToDictionary(node => (string)node.Attribute("ContentId")!, node => (string?)node.Attribute("PreviousContainerId"));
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
                PreviousContainer = priorContainers[content.ContentId],
                content.PreviousContainerIndex,
            }),
        }, new JsonSerializerOptions { WriteIndented = true });
    }

    private static IEnumerable<object> Ancestors(LayoutElement element, string? excluded)
    {
        for (var parent = element.Parent; parent is LayoutElement current && parent is not LayoutRoot; parent = current.Parent)
        {
            var children = ChildrenKeepingOldContent(parent, excluded).ToArray();
            // Adding an outer panel wraps the whole previous root panel. Only that shape may be left out. An inner
            // panel that also has one old child (its documents all float, for example) is an old container.
            if (excluded != null && parent is LayoutPanel { Parent: LayoutRoot } && children is [LayoutPanel] &&
                parent.Children.Count() > 1) continue;

            yield return new
            {
                Type = parent.GetType().Name,
                Dimensions = Dimensions(current),
                Children = children.Select(child => Parts(child, excluded).ToArray()).ToArray(),
                Selected = (parent as ILayoutContentSelector)?.SelectedContent?.ContentId,
            };
        }
    }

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
        parent.Children.Where(child => excluded == null ||
            child is LayoutContent item && item.ContentId != excluded ||
            child is ILayoutContainer group && (Parts(group, excluded).Any() ||
                group is LayoutDocumentPaneGroup || !group.Descendents().OfType<LayoutContent>().Any()));

    private static IEnumerable<string> Parts(ILayoutElement element, string? excluded) =>
        element is LayoutContent item
            ? item.ContentId != excluded ? [item.ContentId] : []
            : element.Descendents().OfType<LayoutContent>()
                .Where(content => content.ContentId != excluded).Select(content => content.ContentId);
}
