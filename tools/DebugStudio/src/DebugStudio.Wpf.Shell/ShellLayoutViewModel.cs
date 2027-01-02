#nullable enable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using DebugStudio.Wpf.Foundation.Docking;

namespace DebugStudio.Wpf.Shell;

/// <summary>Ordered inventory and the stable identities used to reconnect saved layout content.</summary>
public sealed class ShellLayoutViewModel
{
    private readonly ReadOnlyDictionary<string, ToolWindowDescriptorViewModel> _inventoryById;

    /// <param name="requiredIds">
    /// IDs that a saved layout must contain to be restored. A registered window outside this set is optional:
    /// a layout saved before it existed stays valid, and the window is added to it.
    /// </param>
    public ShellLayoutViewModel(IEnumerable<string> requiredIds, params ToolWindowDescriptorViewModel[] windows)
    {
        ArgumentNullException.ThrowIfNull(requiredIds);
        ArgumentNullException.ThrowIfNull(windows);
        var copy = windows.ToArray();
        foreach (var window in copy) ArgumentNullException.ThrowIfNull(window, nameof(windows));
        RequiredIds = Array.AsReadOnly(requiredIds.ToArray());
        ValidateDefinitions(copy.Select(window => window.Definition), RequiredIds);
        Inventory = Array.AsReadOnly(copy);
        _inventoryById = new ReadOnlyDictionary<string, ToolWindowDescriptorViewModel>(
            Inventory.ToDictionary(window => window.Id, StringComparer.Ordinal));
    }

    public ReadOnlyCollection<ToolWindowDescriptorViewModel> Inventory { get; }

    internal ReadOnlyCollection<string> RequiredIds { get; }

    /// <summary>
    /// Rejects what the default layout could not show. The constructor applies it too. The application calls it
    /// first, so that a wrong registration fails before any view model is created.
    /// </summary>
    public static void ValidateDefinitions(IEnumerable<ToolWindowDefinition> definitions, IEnumerable<string> requiredIds)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(requiredIds);

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var definition in definitions)
        {
            if (string.IsNullOrWhiteSpace(definition.Id) || !ids.Add(definition.Id))
                throw new ArgumentException($"Empty or duplicate tool window ID: {definition.Id}");
            if (definition.CanClose || !HasValidPlacement(definition))
                throw new ArgumentException($"Unsupported tool window definition: {definition.Id}");
        }

        var required = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in requiredIds)
        {
            if (string.IsNullOrWhiteSpace(id) || !required.Add(id))
                throw new ArgumentException($"Empty or duplicate required tool window ID: {id}");
            if (!ids.Contains(id)) throw new ArgumentException($"Missing tool window registration: {id}");
        }
    }

    public bool TryGetWindow(string contentId, out ToolWindowDescriptorViewModel? window)
    {
        if (string.IsNullOrWhiteSpace(contentId))
        {
            window = null;
            return false;
        }
        return _inventoryById.TryGetValue(contentId, out window);
    }

    // The groups that ShellLayoutSerializerService.CreateDefaultLayout builds. It would silently drop any other window.
    private static bool HasValidPlacement(ToolWindowDefinition definition) =>
        (definition.DefaultPlacement, definition.DefaultDockKind, definition.DefaultGroupKey) is
            (ToolWindowPlacement.Left, ToolWindowDockKind.Anchorable, "left-stack") or
            (ToolWindowPlacement.Center, ToolWindowDockKind.Document, "center-documents") or
            (ToolWindowPlacement.Right, ToolWindowDockKind.Anchorable, "right-stack") or
            (ToolWindowPlacement.Bottom, ToolWindowDockKind.Anchorable, "bottom-stack");
}
