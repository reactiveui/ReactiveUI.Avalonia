// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveUI;

namespace ReactiveUI.Avalonia.Example.ViewModels;

/// <summary>An editable note. The list shows it through the application's view locator data template.</summary>
[System.Diagnostics.DebuggerDisplay("NoteViewModel: {Title}")]
public sealed class NoteViewModel : ReactiveObject
{
    /// <summary>Initializes a new instance of the <see cref="NoteViewModel"/> class.</summary>
    /// <param name="title">The note's title.</param>
    /// <param name="text">The note's text.</param>
    public NoteViewModel(string title, string text)
    {
        Title = title;
        Text = text;
    }

    /// <summary>Gets the note's title.</summary>
    public string Title { get; }

    /// <summary>Gets or sets the note's text.</summary>
    public string Text
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
