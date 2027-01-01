// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace ReactiveUI.Avalonia.Reactive;
#else
namespace ReactiveUI.Avalonia;
#endif

/// <summary>Remembers which service type an assembly scan registered for each view model type.</summary>
/// <remarks>
/// A host only knows its view model as an object, and the default view locator does not ask the service locator for
/// those. The scan already closes <c>IViewFor&lt;TViewModel&gt;</c>, so keeping that type lets a host ask for the view
/// without building a generic type at runtime. The service locator still decides which view it returns.
/// </remarks>
internal static class ScannedViewServices
{
    /// <summary>The closed <c>IViewFor&lt;TViewModel&gt;</c> type for each scanned view model type.</summary>
    /// <remarks>The keys are held weakly, so a scan does not keep a collectible assembly loaded.</remarks>
    private static readonly ConditionalWeakTable<Type, Type> _serviceTypes = [];

    /// <summary>Records the service type a view was registered under.</summary>
    /// <param name="viewModelType">The view model type the view displays.</param>
    /// <param name="serviceType">The closed <c>IViewFor&lt;TViewModel&gt;</c> type.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Add(Type viewModelType, Type serviceType) => _serviceTypes.AddOrUpdate(viewModelType, serviceType);

    /// <summary>Asks the current service locator for the scanned view of a view model.</summary>
    /// <param name="viewModel">The view model to display.</param>
    /// <param name="contract">The optional view contract. An empty contract means the default view.</param>
    /// <returns>The view, or null when no scan registered one or the locator no longer has it.</returns>
    internal static IViewFor? Resolve(object viewModel, string? contract) =>
        _serviceTypes.TryGetValue(viewModel.GetType(), out var serviceType)
            ? AppLocator.Current.GetService(serviceType, string.IsNullOrEmpty(contract) ? null : contract) as IViewFor
            : null;
}
