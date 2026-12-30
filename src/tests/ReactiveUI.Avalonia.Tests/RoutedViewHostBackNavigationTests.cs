// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using ReactiveUI.Avalonia.Tests.Mocks;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Tests the system back button and the transition direction of <see cref="RoutedViewHost"/>.</summary>
public class RoutedViewHostBackNavigationTests
{
    /// <summary>The stack depth after two navigations.</summary>
    private const int TwoPages = 2;

    /// <summary>Verifies that a back request navigates back once and is marked as handled.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task BackRequested_Navigates_Back_When_Enabled()
    {
        var router = CreateRouter(TwoPages);
        var window = new Window { Content = CreateHost(router, true) };
        try
        {
            window.Show();

            var handled = RequestBack(window);

            await Assert.That(handled).IsTrue();
            await Assert.That(router.NavigationStack.Count).IsEqualTo(1);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Verifies that the platform keeps the request when the host is off or has nothing to go back to.</summary>
    /// <param name="isEnabled">Whether the host may handle requests.</param>
    /// <param name="depth">The router's stack depth.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    [Arguments(false, TwoPages)]
    [Arguments(true, 1)]
    [Arguments(true, 0)]
    public async Task BackRequested_Is_Left_To_The_Platform(bool isEnabled, int depth)
    {
        var router = CreateRouter(depth);
        var window = new Window { Content = CreateHost(router, isEnabled) };
        try
        {
            window.Show();

            var handled = RequestBack(window);

            await Assert.That(handled).IsFalse();
            await Assert.That(router.NavigationStack.Count).IsEqualTo(depth);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Verifies that a host stops listening once it leaves the window.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task BackRequested_Is_Ignored_After_Detach()
    {
        var router = CreateRouter(TwoPages);
        var window = new Window { Content = CreateHost(router, true) };
        try
        {
            window.Show();
            window.Content = null;

            await Assert.That(RequestBack(window)).IsFalse();
            await Assert.That(router.NavigationStack.Count).IsEqualTo(TwoPages);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Verifies that nested hosts go back from the inside out.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task BackRequested_Prefers_The_Innermost_Host()
    {
        var outerRouter = CreateRouter(TwoPages);
        var innerRouter = CreateRouter(TwoPages);
        var outer = CreateHost(outerRouter, true);
        outer.ViewLocator = new RoutedTestViewLocator(_ => new RoutedTestView { Content = CreateHost(innerRouter, true) });

        // The hosts only nest in the visual tree once a theme gives them templates.
        var window = new Window { Styles = { new FluentTheme() }, Content = outer };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            await Assert.That(RequestBack(window)).IsTrue();
            await Assert.That(innerRouter.NavigationStack.Count).IsEqualTo(1);
            await Assert.That(outerRouter.NavigationStack.Count).IsEqualTo(TwoPages);

            await Assert.That(RequestBack(window)).IsTrue();
            await Assert.That(outerRouter.NavigationStack.Count).IsEqualTo(1);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Verifies that pages inside a routed host go back, once per request, before the host does.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task BackRequested_Prefers_Inner_Pages()
    {
        const int innerDepth = 3;
        var outerRouter = CreateRouter(TwoPages);
        var innerRouter = CreateRouter(innerDepth);
        var outer = CreateHost(outerRouter, true);
        outer.ViewLocator = new RoutedTestViewLocator(_ => new RoutedTestView { Content = CreatePageHost(innerRouter) });
        var window = new Window { Styles = { new FluentTheme() }, Content = outer };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            for (var depth = innerDepth - 1; depth > 0; depth--)
            {
                await Assert.That(RequestBack(window)).IsTrue();
                Dispatcher.UIThread.RunJobs();
                await Assert.That(innerRouter.NavigationStack.Count).IsEqualTo(depth);
                await Assert.That(outerRouter.NavigationStack.Count).IsEqualTo(TwoPages);
            }

            await Assert.That(RequestBack(window)).IsTrue();
            await Assert.That(outerRouter.NavigationStack.Count).IsEqualTo(1);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Verifies that the transition is reversed going back and plays forward otherwise.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Transition_Is_Reversed_Only_When_Going_Back()
    {
        var router = CreateRouter(TwoPages);
        var host = CreateHost(router, false);
        var window = new Window { Content = host };
        try
        {
            window.Show();
            await Assert.That(host.IsTransitionReversed).IsFalse();

            _ = router.NavigateBack.Execute().Subscribe();
            await Assert.That(host.IsTransitionReversed).IsTrue();

            _ = router.Navigate.Execute(new RoutedTestViewModel()).Subscribe();
            await Assert.That(host.IsTransitionReversed).IsFalse();

            _ = router.NavigateAndReset.Execute(new RoutedTestViewModel()).Subscribe();
            await Assert.That(host.IsTransitionReversed).IsFalse();
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Verifies that switching to a router with a shorter stack is not treated as going back.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Transition_Is_Not_Reversed_When_The_Router_Changes()
    {
        var host = CreateHost(CreateRouter(TwoPages), false);
        var window = new Window { Content = host };
        try
        {
            window.Show();

            host.Router = CreateRouter(1);

            await Assert.That(host.IsTransitionReversed).IsFalse();
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Creates a page host whose pages follow a router without transitions.</summary>
    /// <param name="router">The router to follow.</param>
    /// <returns>The page host.</returns>
    private static PageNavigationHost CreatePageHost(RoutingState router)
    {
        var locator = new RoutedTestViewLocator(static _ => new RoutedTestView());
        return new() { Page = new RoutedNavigationPage { Router = router, PageTransition = null, ViewLocator = locator } };
    }

    /// <summary>Raises the event the platform raises for its back button.</summary>
    /// <param name="topLevel">The window that receives the request.</param>
    /// <returns><see langword="true"/> when something handled it.</returns>
    private static bool RequestBack(TopLevel topLevel)
    {
        var args = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        topLevel.RaiseEvent(args);
        return args.Handled;
    }

    /// <summary>Creates a router that already holds some view models.</summary>
    /// <param name="depth">The number of view models.</param>
    /// <returns>The router.</returns>
    private static RoutingState CreateRouter(int depth)
    {
        var router = new RoutingState();
        for (var i = 0; i < depth; i++)
        {
            router.NavigationStack.Add(new RoutedTestViewModel());
        }

        return router;
    }

    /// <summary>Creates a host with a view for every view model.</summary>
    /// <param name="router">The router to follow.</param>
    /// <param name="isEnabled">Whether back requests are handled.</param>
    /// <returns>The host.</returns>
    private static RoutedViewHost CreateHost(RoutingState router, bool isEnabled) =>
        new() { Router = router, NavigateBackOnBackRequested = isEnabled, ViewLocator = new RoutedTestViewLocator(static _ => new RoutedTestView()) };
}
