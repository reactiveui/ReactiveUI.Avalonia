// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace ReactiveUI.Avalonia.Reactive;
#else
namespace ReactiveUI.Avalonia;
#endif

/// <summary>A data template that shows the ReactiveUI view registered for a view model.</summary>
/// <remarks>
/// Add it to <c>Application.DataTemplates</c>, and any content control or items control can show a view model without a
/// <see cref="ViewModelViewHost"/>. A template set on the control itself still wins. A view model with no view is shown
/// as text, as it would be without this template.
/// </remarks>
[System.Diagnostics.DebuggerDisplay("ViewLocatorDataTemplate: {ViewContract}")]
public class ViewLocatorDataTemplate : IDataTemplate, IEnableLogger
{
    /// <summary>Gets or sets the contract that picks between several views for one view model.</summary>
    public string? ViewContract { get; set; }

    /// <summary>Gets or sets the view locator. A null value uses the default locator.</summary>
    public IViewLocator? ViewLocator { get; set; }

    /// <summary>Determines whether this template handles a value.</summary>
    /// <param name="data">The value to display.</param>
    /// <returns><see langword="true"/> when the value is an <see cref="IReactiveObject"/>.</returns>
    /// <remarks>Override this when your view models do not implement <see cref="IReactiveObject"/>.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public virtual bool Match(object? data) => data is IReactiveObject;

    /// <summary>Creates the view for a view model.</summary>
    /// <param name="param">The view model.</param>
    /// <returns>The view, a text block when the view model has no view, or null when there is no view model.</returns>
    public Control? Build(object? param) =>
        param is null
            ? null
            : ViewHostNavigation.ResolveView(this, param, ViewContract, ViewLocator) as Control ?? new TextBlock { Text = param.ToString() };
}
