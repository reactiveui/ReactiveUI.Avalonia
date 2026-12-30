// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Avalonia.VisualTree;

#if REACTIVE_SHIM
namespace ReactiveUI.Avalonia.Reactive;
#else
namespace ReactiveUI.Avalonia;
#endif

/// <summary>Hosts the view associated with the current ReactiveUI routing state.</summary>
/// <remarks>
/// <para>
/// ReactiveUI routing consists of an IScreen containing a RoutingState, several IRoutableViewModels, and a
/// platform-specific RoutedViewHost control.
/// </para>
/// <para>
/// RoutingState manages the view-model navigation stack. RoutedViewHost monitors that state and embeds the view for the
/// current view model.
/// </para>
/// <para>Bind IScreen.Router to RoutedViewHost.Router in a view whose view model implements IScreen.</para>
/// <para>
/// The host sets <see cref="TransitioningContentControl.IsTransitionReversed"/> on each navigation, so the page transition
/// plays backwards when the navigation stack gets shorter.
/// </para>
/// <para>
/// See <see href="https://reactiveui.net/docs/handbook/routing/">ReactiveUI routing documentation</see>.
/// </para>
/// </remarks>
[System.Diagnostics.DebuggerDisplay("RoutedViewHost: {Router}")]
public class RoutedViewHost : TransitioningContentControl, IActivatableView, IEnableLogger
{
    /// <summary>Identifies the Router styled property for the associated RoutedViewHost control.</summary>
    /// <remarks>
    /// Bind or observe this property to update navigation-aware controls when the routing state changes.
    /// </remarks>
    public static readonly StyledProperty<RoutingState?> RouterProperty =
        AvaloniaProperty.Register<RoutedViewHost, RoutingState?>(nameof(Router));

    /// <summary>Identifies the ViewContract styled property used to resolve views in the routed view host.</summary>
    /// <remarks>
    /// The contract distinguishes multiple views registered for the same view-model type. A null contract selects the
    /// default view.
    /// </remarks>
    public static readonly StyledProperty<string?> ViewContractProperty =
        AvaloniaProperty.Register<RoutedViewHost, string?>(nameof(ViewContract));

    /// <summary>Identifies the default content property for the <see cref="RoutedViewHost"/> control.</summary>
    /// <remarks>
    /// Use this in XAML to set or bind the content shown when no view is available for the current view model.
    /// </remarks>
    public static readonly StyledProperty<object?> DefaultContentProperty =
        ViewModelViewHost.DefaultContentProperty.AddOwner<RoutedViewHost>();

    /// <summary>Identifies the <see cref="NavigateBackOnBackRequested"/> styled property.</summary>
    public static readonly StyledProperty<bool> NavigateBackOnBackRequestedProperty =
        AvaloniaProperty.Register<RoutedViewHost, bool>(nameof(NavigateBackOnBackRequested));

    /// <summary>Stores the active navigation subscriptions while the host is attached to the visual tree.</summary>
    private CompositeDisposable? _navigationDisposables;

    /// <summary>The router whose stack was last shown.</summary>
    private RoutingState? _shownRouter;

    /// <summary>The number of view models in the stack when it was last shown.</summary>
    private int _shownDepth;

    /// <summary>Gets or sets the current routing state for the router, if available.</summary>
    public RoutingState? Router
    {
        get => GetValue(RouterProperty);
        set => SetValue(RouterProperty, value);
    }

    /// <summary>Gets or sets the name of the view contract associated with this element.</summary>
    public string? ViewContract
    {
        get => GetValue(ViewContractProperty);
        set => SetValue(ViewContractProperty, value);
    }

    /// <summary>Gets or sets the default content to display when no explicit content is provided.</summary>
    public object? DefaultContent
    {
        get => GetValue(DefaultContentProperty);
        set => SetValue(DefaultContentProperty, value);
    }

    /// <summary>Gets or sets the view locator used to resolve views for view models.</summary>
    /// <remarks>
    /// Assign an <see cref="IViewLocator"/> to customize view resolution. A null value uses the default locator.
    /// </remarks>
    public IViewLocator? ViewLocator { get; set; }

    /// <summary>Gets or sets a value indicating whether the system back button navigates the router back.</summary>
    /// <remarks>
    /// This is off by default. When it is on, the host handles <see cref="TopLevel.BackRequested"/> while the router has a
    /// view model to go back to. Otherwise the platform handles the request, which on Android leaves the app. When hosts
    /// are nested, the innermost one that can go back does so.
    /// </remarks>
    public bool NavigateBackOnBackRequested
    {
        get => GetValue(NavigateBackOnBackRequestedProperty);
        set => SetValue(NavigateBackOnBackRequestedProperty, value);
    }

    /// <inheritdoc/>
    protected override Type StyleKeyOverride => typeof(TransitioningContentControl);

    /// <summary>Gets a value indicating whether this host would act on a back request.</summary>
    private bool CanHandleBackRequest =>
        NavigateBackOnBackRequested && IsEffectivelyVisible && Router is { NavigationStack.Count: > 1 };

    /// <summary>Navigates to the view associated with the specified view model and contract.</summary>
    /// <param name="viewModel">The view model to display, or null to display the default content.</param>
    /// <param name="contract">The optional view contract used during resolution.</param>
    /// <remarks>
    /// Missing routers, view models, or views display the default content. A resolved view receives the supplied view
    /// model through both ViewModel and DataContext when supported.
    /// </remarks>
    internal void NavigateToViewModel(object? viewModel, string? contract)
    {
        UpdateTransitionDirection();

        if (Router is null)
        {
            this.Log().Warn("Router property is null. Falling back to default content.");
            ShowView(null);
            return;
        }

        if (viewModel is null)
        {
            this.Log().Info("ViewModel is null. Falling back to default content.");
            ShowView(null);
            return;
        }

        ShowView(ViewHostNavigation.ResolveView(this, viewModel, contract, ViewLocator));
    }

    /// <summary>Disposes the active navigation subscriptions when they exist.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void DisposeNavigationDisposables() => ViewHostNavigation.Release(ref _navigationDisposables);

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e) =>
        _navigationDisposables ??= CreateNavigationDisposables(e);

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        DisposeNavigationDisposables();
    }

    /// <summary>Displays a resolved view, or the default content when there is none.</summary>
    /// <param name="view">The resolved view, already given its view model, or null when nothing was resolved.</param>
    private protected virtual void ShowView(IViewFor? view) => Content = view ?? DefaultContent;

    /// <summary>Gets the current routed view model from the navigation stack.</summary>
    /// <param name="router">The router to inspect.</param>
    /// <returns>The current routed view model, or null when the stack is empty.</returns>
    private static object? GetCurrentViewModel(RoutingState router) =>
        router.NavigationStack.Count == 0 ? null : router.NavigationStack[router.NavigationStack.Count - 1];

    /// <summary>Creates a stream that begins with the router's current view model and then follows future navigation.</summary>
    /// <param name="router">The router to observe.</param>
    /// <returns>The current and future routed view models.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IObservable<object?> CreateRouterViewModelObservable(RoutingState router) =>
        Observable.Return(GetCurrentViewModel(router))
            .Merge(router.CurrentViewModel.Select(static viewModel => (object?)viewModel));

    /// <summary>Plays the next transition backwards when the router's stack is shorter than when it was last shown.</summary>
    private void UpdateTransitionDirection()
    {
        var router = Router;
        var depth = router?.NavigationStack.Count ?? 0;

        // The control reads this at its next layout pass, so it has to be right before the content changes.
        SetCurrentValue(IsTransitionReversedProperty, ReferenceEquals(router, _shownRouter) && depth < _shownDepth);
        _shownRouter = router;
        _shownDepth = depth;
    }

    /// <summary>Navigates the router back when the user asks to go back.</summary>
    /// <param name="sender">The top level raising the event.</param>
    /// <param name="e">The request, which is marked as handled when the router goes back.</param>
    private void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        // An outer host hears the request before the hosts inside it, so it has to give way to them.
        if (e.Handled || !CanHandleBackRequest || LeaveToInnerHost(e))
        {
            return;
        }

        // A repeated request that arrives while the router is still going back must not reach the platform.
        e.Handled = true;
        ICommand navigateBack = Router!.NavigateBack;
        if (navigateBack.CanExecute(null))
        {
            navigateBack.Execute(null);
        }
    }

    /// <summary>Lets a host inside this one act on a back request.</summary>
    /// <param name="e">The request, which is marked as handled when a page host acts on it.</param>
    /// <returns><see langword="true"/> when an inner host has acted or will act.</returns>
    private bool LeaveToInnerHost(RoutedEventArgs e)
    {
        foreach (var visual in this.GetVisualDescendants())
        {
            if (visual is RoutedViewHost { CanHandleBackRequest: true })
            {
                return true;
            }

            if (visual is not PageNavigationHost { IsEffectivelyVisible: true, Page: { } page })
            {
                continue;
            }

            // Only the pages know whether they can go back, so they are asked now. The page host skips a handled request.
            var pageRequest = new RoutedEventArgs(Page.PageNavigationSystemBackButtonPressedEvent);
            page.RaiseEvent(pageRequest);
            if (!pageRequest.Handled)
            {
                continue;
            }

            e.Handled = true;
            return true;
        }

        return false;
    }

    /// <summary>Creates the active navigation subscriptions for an attached host.</summary>
    /// <param name="e">The visual tree attachment event arguments.</param>
    /// <returns>The created navigation subscriptions.</returns>
    private CompositeDisposable CreateNavigationDisposables(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        var routerChanges = this.GetObservable(RouterProperty);
        var viewContract = this.GetObservable(ViewContractProperty);
        var viewModelSources = routerChanges
            .Select(static router => router is null ? Observable.Return<object?>(null) : CreateRouterViewModelObservable(router));
        var navigation = ViewHostNavigation.FollowLatest(viewModelSources)
            .CombineLatest(viewContract, static (viewModel, contract) => new NavigationTarget(viewModel, contract));

        var disposables = ViewHostNavigation.Subscribe(navigation, NavigateToViewModel);
        if (TopLevel.GetTopLevel(this) is { } topLevel)
        {
            topLevel.BackRequested += OnBackRequested;
            disposables.Add(Disposable.Create((Host: this, TopLevel: topLevel), static state => state.TopLevel.BackRequested -= state.Host.OnBackRequested));
        }

        return disposables;
    }
}
