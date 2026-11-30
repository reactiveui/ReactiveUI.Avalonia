// Copyright (c) 2019-2026 ReactiveUI Association Incorporated. All rights reserved.
// ReactiveUI Association Incorporated licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using ReactiveUI;

namespace ReactiveUIDemo.ViewModels;

/// <summary>View model for the routed view host page in the demo application.</summary>
internal sealed class RoutedViewHostPageViewModel : ReactiveObject, IScreen
{
    /// <summary>Observes navigation results without requiring System.Reactive convenience overloads.</summary>
    private static readonly NavigationObserver Observer = new();

    /// <summary>Initializes a new instance of the <see cref="RoutedViewHostPageViewModel"/> class.</summary>
    private RoutedViewHostPageViewModel()
    {
    }

    /// <inheritdoc/>
    public RoutingState Router { get; } = new();

    /// <summary>Gets the Foo view model.</summary>
    internal FooViewModel Foo { get; private set; } = null!;

    /// <summary>Gets the Bar view model.</summary>
    internal BarViewModel Bar { get; private set; } = null!;

    /// <summary>Creates an initialized routed view-host page view model.</summary>
    /// <returns>The initialized view model.</returns>
    internal static RoutedViewHostPageViewModel Create()
    {
        var viewModel = new RoutedViewHostPageViewModel();
        viewModel.Initialize();
        return viewModel;
    }

    /// <summary>Navigates to the Foo view.</summary>
    internal void ShowFoo() => _ = Router.Navigate.Execute(Foo).Subscribe(Observer);

    /// <summary>Navigates to the Bar view.</summary>
    internal void ShowBar() => _ = Router.Navigate.Execute(Bar).Subscribe(Observer);

    /// <summary>Initializes routing after construction has completed.</summary>
    private void Initialize()
    {
        Foo = new(this);
        Bar = new(this);
        _ = Router.Navigate.Execute(Foo).Subscribe(Observer);
    }

    /// <summary>Forwards navigation errors while otherwise observing command completion.</summary>
    private sealed class NavigationObserver : IObserver<IRoutableViewModel>
    {
        /// <inheritdoc/>
        public void OnCompleted()
        {
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();

        /// <inheritdoc/>
        public void OnNext(IRoutableViewModel value)
        {
        }
    }
}
