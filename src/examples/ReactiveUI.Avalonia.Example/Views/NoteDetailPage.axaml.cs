// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using ReactiveUI.Avalonia.Example.ViewModels;

namespace ReactiveUI.Avalonia.Example.Views;

/// <summary>The tabbed page that shows a note on one tab and edits it on the other.</summary>
[System.Diagnostics.DebuggerDisplay("NoteDetailPage: {ToString(),nq}")]
public sealed partial class NoteDetailPage : ReactiveTabbedPage<NoteDetailViewModel>
{
    /// <summary>Initializes a new instance of the <see cref="NoteDetailPage"/> class.</summary>
    [RequiresUnreferencedCode("The reactive page wires reflection-based activation.")]
    public NoteDetailPage() => InitializeComponent();
}
