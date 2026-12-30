// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using ReactiveUI.Avalonia.Example.ViewModels;
using ReactiveUI.Binding;

namespace ReactiveUI.Avalonia.Example.Views;

/// <summary>A modal page with its own navigation bar, shown on top of the routed pages.</summary>
/// <remarks><see cref="PagesShell"/> creates this page, so it is not the registered view for its view model.</remarks>
[ExcludeFromViewRegistration]
[System.Diagnostics.DebuggerDisplay("HelpPage: {ToString(),nq}")]
public sealed partial class HelpPage : ReactiveNavigationPage<PagesViewModel>
{
    /// <summary>Initializes a new instance of the <see cref="HelpPage"/> class.</summary>
    [RequiresUnreferencedCode("The reactive page wires reflection-based activation.")]
    public HelpPage()
    {
        InitializeComponent();
        CloseButton.Click += async (_, _) =>
        {
            if (Navigation is { } owner)
            {
                _ = await owner.PopModalAsync();
            }
        };
    }
}
