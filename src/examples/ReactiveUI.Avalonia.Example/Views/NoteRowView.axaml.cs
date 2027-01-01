// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using ReactiveUI.Avalonia.Example.ViewModels;

namespace ReactiveUI.Avalonia.Example.Views;

/// <summary>A row in the list of notes, found by the application's view locator data template.</summary>
[System.Diagnostics.DebuggerDisplay("NoteRowView: {ToString(),nq}")]
public sealed partial class NoteRowView : ReactiveUserControl<NoteViewModel>
{
    /// <summary>Initializes a new instance of the <see cref="NoteRowView"/> class.</summary>
    [RequiresUnreferencedCode("The reactive control wires reflection-based activation.")]
    public NoteRowView() => InitializeComponent();
}
