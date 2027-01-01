// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

#if REACTIVE_SHIM
namespace ReactiveUI.Avalonia.Reactive;
#else
namespace ReactiveUI.Avalonia;
#endif

/// <summary>A <see cref="NavigationPage"/> that shows one page for each view model in a <see cref="RoutingState"/>.</summary>
/// <remarks>
/// <para>
/// The two stacks follow each other. Navigating the router pushes or pops pages. When the user goes back with the back
/// button, a swipe or the system back button, the matching view model leaves the router. If a page cancels the
/// navigation, the router is put back to match the pages. The system back button only reaches the page inside a
/// <see cref="PageNavigationHost"/>.
/// </para>
/// <para>
/// A view that is a <see cref="Page"/> is used as it is. Any other view is placed in a <see cref="ContentPage"/>. Each
/// entry needs its own page, so do not register these views as single instances.
/// </para>
/// <para>
/// Navigate with the router. Pages pushed directly onto this control are removed the next time the router changes. A
/// navigation page cannot be empty, so the last page stays when the router's stack is cleared.
/// </para>
/// </remarks>
[System.Diagnostics.DebuggerDisplay("RoutedNavigationPage: {Router}")]
public class RoutedNavigationPage : NavigationPage, IActivatableView, IEnableLogger
{
    /// <summary>Identifies the <see cref="Router"/> styled property.</summary>
    public static readonly StyledProperty<RoutingState?> RouterProperty =
        RoutedViewHost.RouterProperty.AddOwner<RoutedNavigationPage>();

    /// <summary>Identifies the <see cref="ViewContract"/> styled property.</summary>
    public static readonly StyledProperty<string?> ViewContractProperty =
        RoutedViewHost.ViewContractProperty.AddOwner<RoutedNavigationPage>();

    /// <summary>The pages this control created, with the root first.</summary>
    private List<RoutedPage> _routedPages = [];

    /// <summary>The router subscription held while the control is in the visual tree.</summary>
    private CompositeDisposable? _navigationDisposables;

    /// <summary>Whether the pages are being changed to match the router.</summary>
    private bool _isShowingRouterStack;

    /// <summary>Whether the router is being changed to match the pages.</summary>
    private bool _isUpdatingRouter;

    /// <summary>Whether the router changed since the pages last matched it.</summary>
    private bool _hasRouterChanged;

    /// <summary>Initializes a new instance of the <see cref="RoutedNavigationPage"/> class.</summary>
    public RoutedNavigationPage()
    {
        Popped += (_, e) => OnPageLeft(e.Page);
        PageRemoved += (_, e) => OnPageLeft(e.Page);
    }

    /// <summary>Gets or sets the router whose navigation stack is shown.</summary>
    public RoutingState? Router
    {
        get => GetValue(RouterProperty);
        set => SetValue(RouterProperty, value);
    }

    /// <summary>Gets or sets the contract that picks between several views for one view model.</summary>
    /// <remarks>Changing the contract replaces every page.</remarks>
    public string? ViewContract
    {
        get => GetValue(ViewContractProperty);
        set => SetValue(ViewContractProperty, value);
    }

    /// <summary>Gets or sets the view locator. A null value uses the default locator.</summary>
    public IViewLocator? ViewLocator { get; set; }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _navigationDisposables ??= FollowRouter();
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        ViewHostNavigation.Release(ref _navigationDisposables);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);

        // NavigationPage ignores calls made during a navigation, so a router change that arrived in one is applied now.
        if (change.Property == IsNavigatingProperty && _hasRouterChanged)
        {
            ShowRouterStack();
        }
    }

    /// <summary>Finds a page by reference.</summary>
    /// <param name="pages">The pages to search.</param>
    /// <param name="page">The page to find.</param>
    /// <returns>The index of the page, or -1.</returns>
    private static int IndexOf(IReadOnlyList<Page> pages, Page page)
    {
        for (var i = 0; i < pages.Count; i++)
        {
            if (ReferenceEquals(pages[i], page))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Watches the router, its stack and the view contract.</summary>
    /// <returns>The subscription.</returns>
    private CompositeDisposable FollowRouter()
    {
        var stackChanges = this.GetObservable(RouterProperty)
            .Select(static router => router is null
                ? Observable.Return<object?>(null)
                : Observable.Return<object?>(null).Merge(router.NavigationStackChanged.Select(static _ => (object?)null)));
        var changes = ViewHostNavigation.FollowLatest(stackChanges)
            .CombineLatest(this.GetObservable(ViewContractProperty), static (viewModel, contract) => new NavigationTarget(viewModel, contract));

        return ViewHostNavigation.Subscribe(changes, (_, _) => OnRouterChanged());
    }

    /// <summary>Records that the router changed and updates the pages.</summary>
    private void OnRouterChanged()
    {
        if (_isUpdatingRouter)
        {
            return;
        }

        _hasRouterChanged = true;
        ShowRouterStack();
    }

    /// <summary>Starts updating the pages, unless an update or another navigation is running.</summary>
    /// <remarks>A running update picks up the change itself, and the end of another navigation calls this again.</remarks>
    private void ShowRouterStack()
    {
        if (_isShowingRouterStack || IsNavigating)
        {
            return;
        }

        _ = ShowRouterStackAsync();
    }

    /// <summary>Updates the pages until they match the router.</summary>
    /// <returns>A task that ends when the pages match or another navigation has started.</returns>
    private async Task ShowRouterStackAsync()
    {
        _isShowingRouterStack = true;
        try
        {
            while (_hasRouterChanged && !IsNavigating)
            {
                _hasRouterChanged = false;

                // NavigateAndReset empties the stack before it adds the new view model, so an empty stack is not shown.
                if (Router is { NavigationStack.Count: > 0 } router)
                {
                    await ShowStackAsync(router);
                }
            }
        }
        catch (Exception error)
        {
            RxState.DefaultExceptionHandler.OnNext(error);
        }
        finally
        {
            _isShowingRouterStack = false;
        }
    }

    /// <summary>Makes the pages match the router's current stack, with one transition at most.</summary>
    /// <param name="router">The router to match.</param>
    /// <returns>A task that ends when the transition does.</returns>
    private async Task ShowStackAsync(RoutingState router)
    {
        var target = CreateTarget(router);
        var top = target[^1].Page;
        var index = IndexOf(NavigationStack, top);
        if (index < 0)
        {
            await PushAsync(top);
        }
        else if (index < NavigationStack.Count - 1)
        {
            await PopToPageAsync(top);
        }

        if (IsNavigating)
        {
            // Another navigation started first, so this one has to be tried again when that ends.
            _hasRouterChanged = true;
            return;
        }

        if (ReferenceEquals(NavigationStack[^1], top))
        {
            AlignLowerPages(target);
            _routedPages = target;
        }
        else
        {
            await RestoreRouterAsync(router);
        }
    }

    /// <summary>Works out the page for each view model, reusing the pages already shown.</summary>
    /// <param name="router">The router to match.</param>
    /// <returns>The pages in stack order.</returns>
    private List<RoutedPage> CreateTarget(RoutingState router)
    {
        var contract = ViewContract;
        var reusable = new List<RoutedPage>(_routedPages);
        var target = new List<RoutedPage>(router.NavigationStack.Count);
        foreach (var viewModel in router.NavigationStack)
        {
            var index = reusable.FindIndex(entry =>
                ReferenceEquals(entry.ViewModel, viewModel) && string.Equals(entry.Contract, contract, StringComparison.Ordinal));
            if (index < 0)
            {
                target.Add(new(viewModel, contract, CreatePage(viewModel, contract)));
                continue;
            }

            target.Add(reusable[index]);
            reusable.RemoveAt(index);
        }

        return target;
    }

    /// <summary>Creates the page for a view model.</summary>
    /// <param name="viewModel">The view model to show.</param>
    /// <param name="contract">The optional view contract.</param>
    /// <returns>The view when it is a page, otherwise a page that holds it. The page is empty when there is no view.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Page CreatePage(IRoutableViewModel viewModel, string? contract)
    {
        var view = ViewHostNavigation.ResolveView(this, viewModel, contract, ViewLocator);
        return view as Page ?? new ContentPage { Content = view };
    }

    /// <summary>Removes, adds and reorders the pages below the top one, which needs no transition.</summary>
    /// <param name="target">The wanted pages. The last one is already on top.</param>
    private void AlignLowerPages(List<RoutedPage> target)
    {
        for (var i = NavigationStack.Count - 1; i >= 0; i--)
        {
            var page = NavigationStack[i];
            if (!target.Exists(entry => ReferenceEquals(entry.Page, page)))
            {
                RemovePage(page);
            }
        }

        for (var i = target.Count - 1; i > 0; i--)
        {
            var above = target[i].Page;
            var page = target[i - 1].Page;
            var index = IndexOf(NavigationStack, page);
            if (index >= 0 && index == IndexOf(NavigationStack, above) - 1)
            {
                continue;
            }

            if (index >= 0)
            {
                RemovePage(page);
            }

            InsertPage(page, above);
        }
    }

    /// <summary>Takes a view model out of the router when its page left for a reason other than the router.</summary>
    /// <param name="page">The page that left.</param>
    private void OnPageLeft(Page page)
    {
        if (_isShowingRouterStack)
        {
            return;
        }

        var index = _routedPages.FindIndex(entry => ReferenceEquals(entry.Page, page));
        if (index < 0)
        {
            return;
        }

        var viewModel = _routedPages[index].ViewModel;
        _routedPages.RemoveAt(index);
        if (Router is not { } router)
        {
            return;
        }

        for (var i = router.NavigationStack.Count - 1; i >= 0; i--)
        {
            if (!ReferenceEquals(router.NavigationStack[i], viewModel))
            {
                continue;
            }

            UpdateRouter((router, i), static state => state.router.NavigationStack.RemoveAt(state.i));
            return;
        }
    }

    /// <summary>Puts the router back to the pages that are shown, after a page cancelled the navigation.</summary>
    /// <param name="router">The router to restore.</param>
    /// <returns>A task that ends when the router matches the pages, or has changed again.</returns>
    private async Task RestoreRouterAsync(RoutingState router)
    {
        // This can run inside the router's own change notification, where its stack must not be changed again.
        await Task.Yield();
        if (_hasRouterChanged)
        {
            return;
        }

        _ = _routedPages.RemoveAll(entry => IndexOf(NavigationStack, entry.Page) < 0);
        UpdateRouter((router, _routedPages), static state =>
        {
            var (router, pages) = state;
            var stack = router.NavigationStack;
            var shared = 0;
            while (shared < stack.Count && shared < pages.Count && ReferenceEquals(stack[shared], pages[shared].ViewModel))
            {
                shared++;
            }

            while (stack.Count > shared)
            {
                stack.RemoveAt(stack.Count - 1);
            }

            for (var i = shared; i < pages.Count; i++)
            {
                stack.Add(pages[i].ViewModel);
            }
        });
    }

    /// <summary>Changes the router without the change coming back to the pages.</summary>
    /// <typeparam name="TState">The state type.</typeparam>
    /// <param name="state">The state to pass to the change.</param>
    /// <param name="change">The change to make.</param>
    private void UpdateRouter<TState>(TState state, Action<TState> change)
    {
        _isUpdatingRouter = true;
        try
        {
            change(state);
        }
        finally
        {
            _isUpdatingRouter = false;
        }
    }
}
