// Copyright (c) 2019-2026 ReactiveUI Association Incorporated. All rights reserved.
// ReactiveUI Association Incorporated licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using ReactiveUIDemo.ViewModels;

namespace ReactiveUIDemo.Views;

/// <summary>View for the <see cref="FooViewModel"/>.</summary>
internal sealed partial class FooView : UserControl, IViewFor<FooViewModel>
{
    /// <summary>Initializes a new instance of the <see cref="FooView"/> class.</summary>
    public FooView() => InitializeComponent();

    /// <inheritdoc/>
    public FooViewModel? ViewModel { get; set; }

    /// <inheritdoc/>
    object? IViewFor.ViewModel
    {
        get => ViewModel;
        set => ViewModel = (FooViewModel?)value;
    }

    /// <summary>Loads the XAML for this view.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
