#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Markup;
using DebugStudio.App.Core.Services;
using DebugStudio.App.Features.Shell;
using DebugStudio.Wpf.Foundation.Docking;

namespace DebugStudio.App.Core.Composition;

internal sealed class ToolWindowComposition
{
    private readonly List<Action> _release = new();
    private readonly Dictionary<Uri, ResourceDictionary> _dictionaries = new();
    private readonly Dictionary<object, object> _keyOwners = new();

    internal IEnumerable<ResourceDictionary> Dictionaries => _dictionaries.Values;

    internal ShellLayoutViewModel Create(IReadOnlyList<ToolWindowRegistration> registrations, SessionService session,
        Action? resetSubscribed)
    {
        Validate(registrations);
        var descriptors = new List<ToolWindowDescriptorViewModel>();
        foreach (var registration in registrations)
        {
            var display = registration.Create();
            _release.Add(display.Release);
            if (display.Reset is { } reset)
            {
                session.DisplayResetting += reset;
                _release.Add(() => session.DisplayResetting -= reset);
                resetSubscribed?.Invoke();
            }

            AddTemplates(registration.Templates, display.ViewModel);
            descriptors.Add(new ToolWindowDescriptorViewModel(registration.Definition, display.ViewModel));
        }
        return new ShellLayoutViewModel(descriptors.ToArray());
    }

    internal void StopDisplay()
    {
        // A partially built window and a normal close both release only the displays acquired by this composition.
        for (var index = _release.Count - 1; index >= 0; index--)
        {
            try { _release[index](); }
            catch (Exception ex) { Trace.TraceError($"Stopping tool window display failed: {ex}"); }
        }
        _release.Clear();
    }

    private void AddTemplates(Uri source, object viewModel)
    {
        if (!_dictionaries.TryGetValue(source, out var dictionary))
        {
            dictionary = new ResourceDictionary { Source = source };
            ClaimKeys(dictionary);
            _dictionaries.Add(source, dictionary);
        }

        if (dictionary[new DataTemplateKey(viewModel.GetType())] is not DataTemplate)
            throw new InvalidOperationException($"Missing template for {viewModel.GetType().FullName} in {source}.");
    }

    /// <summary>Each key belongs to one dictionary. Merge order must never decide between two of them.</summary>
    private void ClaimKeys(ResourceDictionary dictionary)
    {
        var owner = IdentityOf(dictionary);
        foreach (var key in dictionary.Keys)
            if (!_keyOwners.TryAdd(key, owner) && !_keyOwners[key].Equals(owner))
                throw new InvalidOperationException($"Conflicting template resource key: {key}");
        foreach (var merged in dictionary.MergedDictionaries) ClaimKeys(merged);
    }

    // WPF loads a new instance for every merge of the same file, so the instance cannot tell reuse from a conflict.
    // A nested source is relative to the file that merges it. WPF resource paths ignore case.
    private static object IdentityOf(ResourceDictionary dictionary) => dictionary.Source is { } source
        ? new Uri(((IUriContext)dictionary).BaseUri ?? new Uri("pack://application:,,,/"), source).AbsoluteUri.ToUpperInvariant()
        : dictionary;

    private static void Validate(IReadOnlyList<ToolWindowRegistration> registrations)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var registration in registrations)
        {
            var definition = registration.Definition;
            if (string.IsNullOrWhiteSpace(definition.Id) || !ids.Add(definition.Id))
                throw new ArgumentException($"Empty or duplicate tool window ID: {definition.Id}");
            if (definition.CanClose || !HasValidPlacement(definition))
                throw new ArgumentException($"Unsupported tool window definition: {definition.Id}");
        }

        var missing = ShellLayoutRestorePolicy.MissingRequiredIds(ids).ToArray();
        if (missing.Length > 0) throw new ArgumentException($"Missing tool window registration: {string.Join(", ", missing)}");
    }

    private static bool HasValidPlacement(ToolWindowDefinition definition) =>
        (definition.DefaultPlacement, definition.DefaultDockKind, definition.DefaultGroupKey) is
            (ToolWindowPlacement.Left, ToolWindowDockKind.Anchorable, "left-stack") or
            (ToolWindowPlacement.Center, ToolWindowDockKind.Document, "center-documents") or
            (ToolWindowPlacement.Right, ToolWindowDockKind.Anchorable, "right-stack") or
            (ToolWindowPlacement.Bottom, ToolWindowDockKind.Anchorable, "bottom-stack");
}
