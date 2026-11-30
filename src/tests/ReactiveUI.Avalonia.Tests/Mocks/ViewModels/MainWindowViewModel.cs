// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveUI;

namespace ReactiveUIDemo.ViewModels;

/// <summary>View model for the main window of the demo application.</summary>
internal sealed class MainWindowViewModel : ReactiveObject
{
    /// <summary>Gets the routed view host page view model.</summary>
    internal RoutedViewHostPageViewModel RoutedViewHost { get; } = RoutedViewHostPageViewModel.Create();
}
