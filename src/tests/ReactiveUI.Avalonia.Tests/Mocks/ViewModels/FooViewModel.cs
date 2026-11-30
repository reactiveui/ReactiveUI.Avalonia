// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveUI;

namespace ReactiveUIDemo.ViewModels;

/// <summary>View model for the Foo page in the demo application.</summary>
/// <param name="screen">The host screen for routing.</param>
internal sealed class FooViewModel(IScreen screen) : ReactiveObject, IRoutableViewModel
{
    /// <inheritdoc/>
    public string UrlPathSegment => "Foo";

    /// <inheritdoc/>
    public IScreen HostScreen { get; } = screen;
}
