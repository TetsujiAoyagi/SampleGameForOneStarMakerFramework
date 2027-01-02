#nullable enable

using System;
using DebugStudio.Wpf.Foundation.Docking;

namespace DebugStudio.App.Core.Composition;

/// <summary>A definition and the App-owned recipe for one live display lifetime.</summary>
internal sealed record ToolWindowRegistration(
    ToolWindowDefinition Definition,
    Uri Templates,
    Func<ToolWindowDisplay> Create)
{
    internal static ToolWindowRegistration For<T>(ToolWindowDefinition definition, string feature,
        Func<T> create, Action<T> release, Action<T>? reset = null) where T : class =>
        new(definition, new Uri($"/DebugStudio.App;component/Features/{feature}/Templates.xaml", UriKind.Relative),
            () =>
            {
                var viewModel = create();
                return new ToolWindowDisplay(viewModel, () => release(viewModel),
                    reset == null ? null : () => reset(viewModel));
            });
}

internal sealed record ToolWindowDisplay(object ViewModel, Action Release, Action? Reset = null);
