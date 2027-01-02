#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Markup;
using DebugStudio.App.Core.Infrastructure;
using DebugStudio.App.Core.Services;
using DebugStudio.Wpf.Shell;

namespace DebugStudio.App.Core.Composition;

internal sealed class ToolWindowComposition
{
    // A layout saved by an earlier release contains these six. A window registered later stays optional,
    // or every layout saved before it existed would fall back to the default.
    private static readonly string[] RequiredIds =
        ["session", "logviewer", "hierarchy", "inspector", "telemetry", "commands"];

    private readonly List<Action> _release = new();
    private readonly Dictionary<Uri, ResourceDictionary> _dictionaries = new();
    private readonly Dictionary<object, object> _keyOwners = new();

    internal IEnumerable<ResourceDictionary> Dictionaries => _dictionaries.Values;

    internal ShellLayoutViewModel Create(IReadOnlyList<ToolWindowRegistration> registrations, SessionService session,
        Action? resetSubscribed)
    {
        // Before the first factory runs, so a wrong registration leaves nothing to release.
        ShellLayoutViewModel.ValidateDefinitions(registrations.Select(registration => registration.Definition), RequiredIds);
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
        return new ShellLayoutViewModel(RequiredIds, descriptors.ToArray());
    }

    internal void StopDisplay()
    {
        // A partially built window and a normal close both release only the displays acquired by this composition.
        for (var index = _release.Count - 1; index >= 0; index--)
        {
            try { _release[index](); }
            catch (Exception ex) { ReleaseSteps.ReportError($"Stopping tool window display failed: {ex}"); }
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
}
