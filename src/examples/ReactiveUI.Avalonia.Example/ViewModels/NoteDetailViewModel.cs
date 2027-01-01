// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveUI;

namespace ReactiveUI.Avalonia.Example.ViewModels;

/// <summary>The page that shows and edits one note.</summary>
[System.Diagnostics.DebuggerDisplay("NoteDetailViewModel: {Note}")]
public sealed class NoteDetailViewModel : PageViewModel
{
    /// <summary>Initializes a new instance of the <see cref="NoteDetailViewModel"/> class.</summary>
    /// <param name="hostScreen">The screen whose router shows this page.</param>
    /// <param name="note">The note to show.</param>
    public NoteDetailViewModel(IScreen hostScreen, NoteViewModel note)
        : base(hostScreen, "note", note.Title, "Read or edit the note.") => Note = note;

    /// <summary>Gets the note.</summary>
    public NoteViewModel Note { get; }
}
