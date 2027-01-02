#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using DebugStudio.Wpf.Foundation.Docking;

namespace DebugStudio.Wpf.Shell;

internal static class ShellLayoutRestorePolicy
{
    internal static bool TryReadIds(string xml, ShellLayoutViewModel shell, out HashSet<string> ids, out string? failure)
    {
        ids = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            var root = XDocument.Parse(xml).Root;
            failure = root?.Name == "LayoutRoot" ? ValidateContent(root, shell, ids) : "Root element is not LayoutRoot.";
        }
        catch (XmlException ex)
        {
            failure = ex.Message;
        }
        return failure == null;
    }

    private static string? ValidateContent(XElement root, ShellLayoutViewModel shell, HashSet<string> ids)
    {
        foreach (var element in root.Descendants())
        {
            if (element.Name.LocalName is not ("LayoutDocument" or "LayoutAnchorable")) continue;
            var kind = element.Name.LocalName == "LayoutDocument"
                ? ToolWindowDockKind.Document
                : ToolWindowDockKind.Anchorable;

            var id = (string?)element.Attribute("ContentId");
            if (string.IsNullOrWhiteSpace(id)) return "Missing ContentId on layout content.";
            if (!shell.TryGetWindow(id, out var window)) return $"Unknown ContentId: {id}";
            if (!ids.Add(id)) return $"Duplicate ContentId: {id}";
            if (window!.Definition.DefaultDockKind != kind) return $"Wrong dock kind: {id}";
        }

        var missing = shell.RequiredIds.Except(ids, StringComparer.Ordinal).ToArray();
        return missing.Length == 0 ? null : $"Missing ContentId: {string.Join(", ", missing)}";
    }
}
