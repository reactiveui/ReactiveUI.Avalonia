// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using ReactiveUI.Reactive;
using Splat;

namespace ReactiveUI.Avalonia.Reactive.Tests;

/// <summary>Tests navigation in the System.Reactive package, using views that only an assembly scan knows about.</summary>
public sealed class ReactiveNavigationTests
{
    /// <summary>The number of view models each test starts with.</summary>
    private const int StartDepth = 2;

    /// <summary>Verifies that a routed host shows scanned views, goes back on request and reverses the transition.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task RoutedViewHost_Goes_Back_On_Request()
    {
        var router = CreateRouter();
        var host = new RoutedViewHost { Router = router, NavigateBackOnBackRequested = true };
        var window = new Window { Content = host };
        try
        {
            window.Show();
            await Assert.That(host.Content).IsTypeOf<PageView>();

            var request = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            window.RaiseEvent(request);

            await Assert.That(request.Handled).IsTrue();
            await Assert.That(router.NavigationStack.Count).IsEqualTo(StartDepth - 1);
            await Assert.That(host.IsTransitionReversed).IsTrue();
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Verifies that the navigation page and the router follow each other.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task RoutedNavigationPage_And_Router_Stay_In_Step()
    {
        var router = CreateRouter();
        var page = new RoutedNavigationPage { Router = router, PageTransition = null };
        var window = new Window { Styles = { new FluentTheme() }, Content = page };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            await Assert.That(page.NavigationStack.Count).IsEqualTo(StartDepth);

            router.NavigationStack.Add(new PageViewModel());
            Dispatcher.UIThread.RunJobs();
            await Assert.That(page.NavigationStack.Count).IsEqualTo(StartDepth + 1);
            await Assert.That(page.NavigationStack[^1]).IsTypeOf<PageView>();

            _ = await page.PopAsync();
            await Assert.That(router.NavigationStack.Count).IsEqualTo(StartDepth);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Verifies that the data template builds the scanned view for a view model.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task ViewLocatorDataTemplate_Builds_Scanned_View()
    {
        _ = CreateRouter();
        var viewModel = new PageViewModel();
        var template = new ViewLocatorDataTemplate();

        await Assert.That(template.Match(viewModel)).IsTrue();
        var view = await Assert.That(template.Build(viewModel)).IsTypeOf<PageView>();
        await Assert.That(view!.ViewModel).IsSameReferenceAs(viewModel);
    }

    /// <summary>Scans this assembly for views and creates a router that already holds some view models.</summary>
    /// <returns>The router.</returns>
    private static RoutingState CreateRouter()
    {
        ViewRegistrar.RegisterViews(AppLocator.CurrentMutable, [typeof(ReactiveNavigationTests).Assembly]);
        var router = new RoutingState();
        for (var i = 0; i < StartDepth; i++)
        {
            router.NavigationStack.Add(new PageViewModel());
        }

        return router;
    }

    /// <summary>A routed view model.</summary>
    public sealed class PageViewModel : ReactiveObject, IRoutableViewModel
    {
        /// <inheritdoc/>
        public string? UrlPathSegment => "page";

        /// <inheritdoc/>
        public IScreen HostScreen => null!;
    }

    /// <summary>A page that the source generator skips.</summary>
    [ExcludeFromViewRegistration]
    public sealed class PageView : ReactiveContentPage<PageViewModel>;
}
