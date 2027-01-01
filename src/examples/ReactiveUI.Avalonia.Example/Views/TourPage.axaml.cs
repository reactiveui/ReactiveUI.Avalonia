// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using ReactiveUI.Avalonia.Example.ViewModels;

namespace ReactiveUI.Avalonia.Example.Views;

/// <summary>The carousel page that shows one step of the tour at a time.</summary>
[System.Diagnostics.DebuggerDisplay("TourPage: {ToString(),nq}")]
public sealed partial class TourPage : ReactiveCarouselPage<TourViewModel>
{
    /// <summary>Initializes a new instance of the <see cref="TourPage"/> class.</summary>
    [RequiresUnreferencedCode("The reactive page wires reflection-based activation.")]
    public TourPage() => InitializeComponent();
}
