// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace ReactiveUI.Avalonia.Tests.Mocks;

/// <summary>A routed view model with no screen, for tests that drive a router directly.</summary>
[System.Diagnostics.DebuggerDisplay("RoutedTestViewModel: {UrlPathSegment}")]
public sealed class RoutedTestViewModel : ReactiveObject, IRoutableViewModel
{
    /// <inheritdoc/>
    public string? UrlPathSegment => "test";

    /// <inheritdoc/>
    public IScreen HostScreen => null!;
}
