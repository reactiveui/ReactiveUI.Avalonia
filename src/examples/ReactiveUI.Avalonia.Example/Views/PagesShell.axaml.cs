// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using ReactiveUI.Avalonia.Example.ViewModels;
using ReactiveUI.Binding;

namespace ReactiveUI.Avalonia.Example.Views;

/// <summary>A drawer page whose menu drives the router, and whose content shows the router's pages.</summary>
/// <remarks><see cref="PagesView"/> creates this page, so it is not the registered view for its view model.</remarks>
[ExcludeFromViewRegistration]
[System.Diagnostics.DebuggerDisplay("PagesShell: {ToString(),nq}")]
public sealed partial class PagesShell : ReactiveDrawerPage<PagesViewModel>
{
    /// <summary>Initializes a new instance of the <see cref="PagesShell"/> class.</summary>
    [RequiresUnreferencedCode("The reactive page wires reflection-based activation.")]
    public PagesShell()
    {
        InitializeComponent();
        NotesButton.Click += (_, _) => IsOpen = false;
        TourButton.Click += (_, _) => IsOpen = false;
        HelpButton.Click += async (_, _) =>
        {
            IsOpen = false;
            await Pages.PushModalAsync(new HelpPage { ViewModel = ViewModel });
        };
    }
}
