// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Avalonia.Controls;

namespace ReactiveUI.Avalonia.Tests.Mocks;

/// <summary>A plain view for <see cref="RoutedTestViewModel"/> that only holds its view model.</summary>
[System.Diagnostics.DebuggerDisplay("RoutedTestView: {ViewModel}")]
public sealed class RoutedTestView : UserControl, IViewFor
{
    /// <inheritdoc/>
    public object? ViewModel { get; set; }
}
