// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if REACTIVE_SHIM
namespace ReactiveUI.Avalonia.Reactive;
#else
namespace ReactiveUI.Avalonia;
#endif

/// <summary>Pairs a view model in a router's stack with the page that shows it.</summary>
/// <param name="ViewModel">The routed view model.</param>
/// <param name="Contract">The contract the page was resolved with.</param>
/// <param name="Page">The page in the navigation page's stack.</param>
internal sealed record RoutedPage(IRoutableViewModel ViewModel, string? Contract, Page Page);
