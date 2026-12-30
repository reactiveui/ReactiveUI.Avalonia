// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveUI;

namespace ReactiveUI.Avalonia.Example.ViewModels;

/// <summary>A short tour of the page demo that the user swipes through.</summary>
[System.Diagnostics.DebuggerDisplay("TourViewModel: {Title}")]
public sealed class TourViewModel : PageViewModel
{
    /// <summary>Initializes a new instance of the <see cref="TourViewModel"/> class.</summary>
    /// <param name="hostScreen">The screen whose router shows this page.</param>
    public TourViewModel(IScreen hostScreen)
        : base(hostScreen, "tour", "Tour", "Swipe or use the arrow keys.")
    {
    }

    /// <summary>Gets the text of each step.</summary>
    public IReadOnlyList<string> Steps { get; } =
    [
        "The router holds the view models. The navigation page shows one page for each of them.",
        "Open a note and go back with the button in the navigation bar. Its view model leaves the router.",
        "Edit a note, then go back. The list page is still the same one, so your selection is kept.",
    ];
}
