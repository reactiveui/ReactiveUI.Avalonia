// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using ReactiveUI;
using ReactiveUI.Primitives;
using Unit = ReactiveUI.Primitives.RxVoid;

namespace ReactiveUI.Avalonia.Example.ViewModels;

/// <summary>The page demo. It has its own router, separate from the shell's, which drives a stack of pages.</summary>
[System.Diagnostics.DebuggerDisplay("PagesViewModel: {Router}")]
public sealed class PagesViewModel : PageViewModel, IScreen
{
    /// <summary>Initializes a new instance of the <see cref="PagesViewModel"/> class.</summary>
    /// <param name="hostScreen">The shell, whose router shows the demo itself.</param>
    private PagesViewModel(IScreen hostScreen)
        : base(hostScreen, "pages", "Page navigation", "A router that drives Avalonia pages, with a navigation bar, a drawer, tabs and a carousel.")
    {
        ShowNotes = Track(ReactiveCommand.Create(OpenNotes));
        ShowTour = Track(ReactiveCommand.Create(OpenTour));
    }

    /// <inheritdoc/>
    public RoutingState Router { get; } = new();

    /// <summary>Gets the root page.</summary>
    public NoteListViewModel Notes { get; private set; } = null!;

    /// <summary>Gets the command that returns to the list of notes.</summary>
    public ReactiveCommand<Unit, Unit> ShowNotes { get; }

    /// <summary>Gets the command that opens the tour.</summary>
    public ReactiveCommand<Unit, Unit> ShowTour { get; }

    /// <summary>Creates the page demo with the list of notes open.</summary>
    /// <param name="hostScreen">The shell, whose router shows the demo itself.</param>
    /// <returns>The view model.</returns>
    [RequiresUnreferencedCode("This showcase uses WhenAnyValue to demonstrate command can-execute.")]
    public static PagesViewModel Create(IScreen hostScreen)
    {
        var viewModel = new PagesViewModel(hostScreen);
        viewModel.Notes = viewModel.Track(new NoteListViewModel(viewModel));
        viewModel.OpenNotes();
        return viewModel;
    }

    /// <summary>Leaves only the list of notes in the router.</summary>
    private void OpenNotes() => _ = Router.NavigateAndReset.Execute(Notes).Subscribe();

    /// <summary>Adds the tour to the router.</summary>
    private void OpenTour() => _ = Router.Navigate.Execute(new TourViewModel(this)).Subscribe();
}
