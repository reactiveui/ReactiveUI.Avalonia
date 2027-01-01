// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using ReactiveUI.Avalonia.Example.ViewModels;

namespace ReactiveUI.Avalonia.Example.Views;

/// <summary>The routed view that hosts the page demo inside the shell.</summary>
[System.Diagnostics.DebuggerDisplay("PagesView: {ToString(),nq}")]
public sealed partial class PagesView : ReactiveUserControl<PagesViewModel>
{
    /// <summary>Initializes a new instance of the <see cref="PagesView"/> class.</summary>
    [RequiresUnreferencedCode("The reactive control wires reflection-based activation.")]
    public PagesView() => InitializeComponent();
}
