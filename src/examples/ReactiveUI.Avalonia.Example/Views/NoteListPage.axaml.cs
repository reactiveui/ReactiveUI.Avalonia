// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using ReactiveUI.Avalonia.Example.ViewModels;

namespace ReactiveUI.Avalonia.Example.Views;

/// <summary>The content page that lists the notes.</summary>
[System.Diagnostics.DebuggerDisplay("NoteListPage: {ToString(),nq}")]
public sealed partial class NoteListPage : ReactiveContentPage<NoteListViewModel>
{
    /// <summary>Initializes a new instance of the <see cref="NoteListPage"/> class.</summary>
    [RequiresUnreferencedCode("The reactive page wires reflection-based activation.")]
    public NoteListPage() => InitializeComponent();
}
