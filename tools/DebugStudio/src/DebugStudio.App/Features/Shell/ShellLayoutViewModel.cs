#nullable enable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace DebugStudio.App.Features.Shell;

/// <summary>Ordered inventory and the stable identities used to reconnect saved layout content.</summary>
public sealed class ShellLayoutViewModel
{
    private readonly ReadOnlyDictionary<string, ToolWindowDescriptorViewModel> _inventoryById;

    public ShellLayoutViewModel(params ToolWindowDescriptorViewModel[] windows)
    {
        ArgumentNullException.ThrowIfNull(windows);
        var copy = windows.ToArray();
        foreach (var window in copy) ArgumentNullException.ThrowIfNull(window, nameof(windows));
        Inventory = Array.AsReadOnly(copy);
        _inventoryById = new ReadOnlyDictionary<string, ToolWindowDescriptorViewModel>(
            Inventory.ToDictionary(window => window.Id, StringComparer.Ordinal));
    }

    public ReadOnlyCollection<ToolWindowDescriptorViewModel> Inventory { get; }

    public bool TryGetWindow(string contentId, out ToolWindowDescriptorViewModel? window)
    {
        if (string.IsNullOrWhiteSpace(contentId))
        {
            window = null;
            return false;
        }
        return _inventoryById.TryGetValue(contentId, out window);
    }
}
