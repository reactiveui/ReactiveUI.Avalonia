// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace ReactiveUI.Avalonia.Tests.Mocks;

/// <summary>A view locator that asks a delegate for a new view each time.</summary>
/// <param name="create">Creates the view for a contract, or returns null when there is none.</param>
[System.Diagnostics.DebuggerDisplay("RoutedTestViewLocator")]
public sealed class RoutedTestViewLocator(Func<string?, IViewFor?> create) : IViewLocator
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    IViewFor? IViewLocator.ResolveView<TViewModel>(TViewModel viewModel, string? contract) => create(contract);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    IViewFor? IViewLocator.ResolveView(object? viewModel, string? contract) => create(contract);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Matches the interface member.")]
    IViewFor? IViewLocator.ResolveViewUnsafe(object? viewModel, string? contract) => ((IViewLocator)this).ResolveView(viewModel, contract);
}
