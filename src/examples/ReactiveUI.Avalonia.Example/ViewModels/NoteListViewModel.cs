// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using ReactiveUI;
using ReactiveUI.Primitives;
using Unit = ReactiveUI.Primitives.RxVoid;

namespace ReactiveUI.Avalonia.Example.ViewModels;

/// <summary>The root page of the page demo, which lists the notes.</summary>
[System.Diagnostics.DebuggerDisplay("NoteListViewModel: {SelectedNote}")]
public sealed class NoteListViewModel : PageViewModel
{
    /// <summary>Initializes a new instance of the <see cref="NoteListViewModel"/> class.</summary>
    /// <param name="hostScreen">The screen whose router shows this page.</param>
    [RequiresUnreferencedCode("This showcase uses WhenAnyValue to demonstrate command can-execute.")]
    public NoteListViewModel(IScreen hostScreen)
        : base(hostScreen, "notes", "Notes", "Select a note, then open it.")
    {
        var hasSelection = this.WhenAnyValue(static x => x.SelectedNote, static (NoteViewModel? note) => note is not null);
        OpenNote = Track(ReactiveCommand.Create(OpenSelectedNote, hasSelection));
    }

    /// <summary>Gets the notes.</summary>
    public IReadOnlyList<NoteViewModel> Notes { get; } =
    [
        new("Shopping", "Milk, bread and coffee."),
        new("Garden", "Water the tomatoes in the evening."),
        new("Reading", "Finish the chapter about schedulers."),
    ];

    /// <summary>Gets the command that opens the selected note.</summary>
    public ReactiveCommand<Unit, Unit> OpenNote { get; }

    /// <summary>Gets or sets the selected note.</summary>
    public NoteViewModel? SelectedNote
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Pushes the page for the selected note.</summary>
    private void OpenSelectedNote()
    {
        if (SelectedNote is not { } note)
        {
            return;
        }

        _ = HostScreen.Router.Navigate.Execute(new NoteDetailViewModel(HostScreen, note)).Subscribe();
    }
}
