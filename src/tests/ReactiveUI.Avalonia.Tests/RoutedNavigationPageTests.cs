// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using CsCheck;
using ReactiveUI.Avalonia.Tests.Mocks;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Tests that a <see cref="RoutedNavigationPage"/> and its router keep the same stack.</summary>
public class RoutedNavigationPageTests
{
    /// <summary>The number of view models most tests start with.</summary>
    private const int StartDepth = 3;

    /// <summary>The operation that goes back several pages as the user would, which is also the largest operation.</summary>
    private const int OpUserPopToPage = 6;

    /// <summary>The longest random operation sequence.</summary>
    private const int MaxOperations = 20;

    /// <summary>The number of random sequences, each of which opens a window.</summary>
    private const int Iterations = 60;

    /// <summary>Verifies that navigation made before and after the page is shown appears in order.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Router_Navigation_Pushes_Pages()
    {
        using var scenario = new Scenario(StartDepth);
        await Assert.That(scenario.Matches()).IsTrue();

        scenario.Navigate();

        await Assert.That(scenario.Page.NavigationStack.Count).IsEqualTo(StartDepth + 1);
        await Assert.That(scenario.Matches()).IsTrue();
    }

    /// <summary>Verifies that going back keeps the lower pages, so their state survives.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Router_NavigateBack_Reuses_Lower_Pages()
    {
        using var scenario = new Scenario(StartDepth);
        var expected = scenario.Page.NavigationStack.Take(StartDepth - 1).ToList();

        _ = scenario.Router.NavigateBack.Execute().Subscribe();
        Dispatcher.UIThread.RunJobs();

        await Assert.That(scenario.Page.NavigationStack.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Verifies that resetting the router leaves only the new page.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Router_NavigateAndReset_Leaves_One_Page()
    {
        using var scenario = new Scenario(StartDepth);

        _ = scenario.Router.NavigateAndReset.Execute(new RoutedTestViewModel()).Subscribe();
        Dispatcher.UIThread.RunJobs();

        await Assert.That(scenario.Page.NavigationStack.Count).IsEqualTo(1);
        await Assert.That(scenario.Matches()).IsTrue();
    }

    /// <summary>Verifies that a pop made by the user leaves the router with the same stack.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task User_Pop_Updates_The_Router()
    {
        using var scenario = new Scenario(StartDepth);
        var expected = scenario.Router.NavigationStack.Take(StartDepth - 1).ToList();

        _ = await scenario.Page.PopAsync();

        await Assert.That(scenario.Router.NavigationStack.SequenceEqual(expected)).IsTrue();
        await Assert.That(scenario.Matches()).IsTrue();
    }

    /// <summary>Verifies that a pop to the root made by the user leaves the router with the root only.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task User_Pop_To_Root_Updates_The_Router()
    {
        using var scenario = new Scenario(StartDepth);
        var root = scenario.Router.NavigationStack[0];

        await scenario.Page.PopToRootAsync();

        await Assert.That(scenario.Router.NavigationStack.Count).IsEqualTo(1);
        await Assert.That(scenario.Router.NavigationStack[0]).IsSameReferenceAs(root);
    }

    /// <summary>Verifies that the system back button reaches the router when the page is in a <see cref="PageNavigationHost"/>.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task System_Back_Button_Updates_The_Router()
    {
        using var scenario = new Scenario(StartDepth);
        scenario.Window.Content = null;
        scenario.Window.Content = new PageNavigationHost { Page = scenario.Page };
        Dispatcher.UIThread.RunJobs();
        var request = new RoutedEventArgs(TopLevel.BackRequestedEvent);

        scenario.Window.RaiseEvent(request);
        Dispatcher.UIThread.RunJobs();

        await Assert.That(request.Handled).IsTrue();
        await Assert.That(scenario.Router.NavigationStack.Count).IsEqualTo(StartDepth - 1);
        await Assert.That(scenario.Matches()).IsTrue();
    }

    /// <summary>Verifies that a page that cancels leaving stays, and its view model returns to the router.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Cancelled_Navigation_Restores_The_Router()
    {
        using var scenario = new Scenario(StartDepth);
        var expected = scenario.Router.NavigationStack.ToList();
        scenario.Page.NavigationStack[^1].Navigating += static args =>
        {
            args.Cancel = true;
            return Task.CompletedTask;
        };

        _ = scenario.Router.NavigateBack.Execute().Subscribe();
        Dispatcher.UIThread.RunJobs();

        await Assert.That(scenario.Page.NavigationStack.Count).IsEqualTo(StartDepth);
        await Assert.That(scenario.Router.NavigationStack.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Verifies that router changes made during a page transition are applied when it ends.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Changes_During_A_Transition_Are_Applied_Afterwards()
    {
        using var scenario = new Scenario(1);
        var transition = new HeldTransition();
        scenario.Page.PageTransition = transition;

        scenario.Navigate();
        await Assert.That(scenario.Page.IsNavigating).IsTrue();
        scenario.Navigate();
        scenario.Navigate();
        await Assert.That(scenario.Page.NavigationStack.Count).IsLessThan(scenario.Router.NavigationStack.Count);

        scenario.Page.PageTransition = null;
        transition.Finish();
        Dispatcher.UIThread.RunJobs();

        await Assert.That(scenario.Page.NavigationStack.Count).IsEqualTo(StartDepth + 1);
        await Assert.That(scenario.Matches()).IsTrue();
    }

    /// <summary>Verifies that navigating the router while the user is going back keeps both changes.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Router_Navigation_During_A_User_Pop_Keeps_Both()
    {
        using var scenario = new Scenario(StartDepth);
        var kept = scenario.Router.NavigationStack.Take(StartDepth - 1).ToList();
        var transition = new HeldTransition();
        scenario.Page.PageTransition = transition;

        var pop = scenario.Page.PopAsync();
        scenario.Navigate();
        var added = scenario.Router.NavigationStack[^1];
        scenario.Page.PageTransition = null;
        transition.Finish();
        _ = await pop;
        Dispatcher.UIThread.RunJobs();

        await Assert.That(scenario.Router.NavigationStack.SequenceEqual([.. kept, added])).IsTrue();
        await Assert.That(scenario.Matches()).IsTrue();
    }

    /// <summary>Verifies that a view that is a page is used directly, and any other view is placed in a page.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Views_That_Are_Not_Pages_Are_Wrapped()
    {
        const string pageContract = "page";
        using var scenario = new Scenario(1);
        await Assert.That(scenario.Page.NavigationStack[0]).IsTypeOf<ContentPage>();
        await Assert.That(((ContentPage)scenario.Page.NavigationStack[0]).Content).IsTypeOf<RoutedTestView>();

        scenario.Page.ViewLocator = new RoutedTestViewLocator(static contract =>
            contract == pageContract ? new ReactiveContentPage<RoutedTestViewModel>() : null);
        scenario.Page.ViewContract = pageContract;
        Dispatcher.UIThread.RunJobs();

        await Assert.That(scenario.Page.NavigationStack.Count).IsEqualTo(1);
        await Assert.That(scenario.Page.NavigationStack[0]).IsTypeOf<ReactiveContentPage<RoutedTestViewModel>>();
    }

    /// <summary>Verifies that a view model with no view still gets a page, so the stacks keep the same length.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Missing_View_Shows_An_Empty_Page()
    {
        using var scenario = new Scenario(1);
        scenario.Page.ViewLocator = new RoutedTestViewLocator(static _ => null);

        scenario.Navigate();

        var page = await Assert.That(scenario.Page.NavigationStack[^1]).IsTypeOf<ContentPage>();
        await Assert.That(page!.Content).IsNull();
        await Assert.That(scenario.Page.NavigationStack.Count).IsEqualTo(scenario.Router.NavigationStack.Count);
    }

    /// <summary>Verifies that the page catches up with navigation that happened while it was out of the window.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Reattached_Page_Catches_Up()
    {
        using var scenario = new Scenario(StartDepth);
        scenario.Window.Content = null;
        scenario.Navigate();
        await Assert.That(scenario.Page.NavigationStack.Count).IsEqualTo(StartDepth);

        scenario.Window.Content = scenario.Page;
        Dispatcher.UIThread.RunJobs();

        await Assert.That(scenario.Matches()).IsTrue();
    }

    /// <summary>Verifies that any mix of router changes and user pops ends with matching stacks.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Random_Changes_Keep_The_Stacks_Matching(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, OpUserPopToPage].Select(Gen.Int[0, MaxOperations]).List[0, MaxOperations].Sample(
            operations =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var scenario = new Scenario(StartDepth);
                foreach (var (kind, index) in operations)
                {
                    scenario.Apply(kind, index);
                    if (!scenario.Matches())
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: Iterations,
            threads: 1)).ThrowsNothing();

    /// <summary>A page in a themed window, following a router.</summary>
    private sealed class Scenario : IDisposable
    {
        /// <summary>The operation that navigates the router.</summary>
        private const int OpNavigate = 0;

        /// <summary>The operation that resets the router.</summary>
        private const int OpNavigateAndReset = 1;

        /// <summary>The operation that removes any view model from the router.</summary>
        private const int OpRemove = 2;

        /// <summary>The operation that inserts a view model anywhere in the router.</summary>
        private const int OpInsert = 3;

        /// <summary>The operation that moves a view model to the top of the router.</summary>
        private const int OpMoveToTop = 4;

        /// <summary>The operation that goes back as the user would.</summary>
        private const int OpUserPop = 5;

        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        /// <param name="depth">The number of view models in the router when the window opens.</param>
        public Scenario(int depth)
        {
            for (var i = 0; i < depth; i++)
            {
                Router.NavigationStack.Add(new RoutedTestViewModel());
            }

            Page = new() { Router = Router, PageTransition = null, ViewLocator = new RoutedTestViewLocator(static _ => new RoutedTestView()) };

            // Content added before the theme does not get a template.
            Window = new() { Styles = { new FluentTheme() }, Content = Page };
            Window.Show();
            Dispatcher.UIThread.RunJobs();
        }

        /// <summary>Gets the router.</summary>
        public RoutingState Router { get; } = new();

        /// <summary>Gets the page under test.</summary>
        public RoutedNavigationPage Page { get; }

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Navigates the router to a new view model.</summary>
        public void Navigate()
        {
            _ = Router.Navigate.Execute(new RoutedTestViewModel()).Subscribe();
            Dispatcher.UIThread.RunJobs();
        }

        /// <summary>Applies one random operation.</summary>
        /// <param name="kind">The kind of operation.</param>
        /// <param name="index">Picks the view model or page to act on.</param>
        public void Apply(int kind, int index)
        {
            var stack = Router.NavigationStack;
            Action change = kind switch
            {
                OpNavigate => () => _ = Router.Navigate.Execute(new RoutedTestViewModel()).Subscribe(),
                OpNavigateAndReset => () => _ = Router.NavigateAndReset.Execute(new RoutedTestViewModel()).Subscribe(),
                OpRemove when stack.Count > 1 => () => stack.RemoveAt(index % stack.Count),
                OpInsert => () => stack.Insert(index % (stack.Count + 1), new RoutedTestViewModel()),
                OpMoveToTop => () => stack.Move(index % stack.Count, stack.Count - 1),
                OpUserPop => () => _ = Page.PopAsync(),
                OpUserPopToPage => () => _ = Page.PopToPageAsync(Page.NavigationStack[index % Page.NavigationStack.Count]),
                _ => static () => { },
            };
            change();
            Dispatcher.UIThread.RunJobs();
        }

        /// <summary>Compares the view models shown by the pages with the router's stack.</summary>
        /// <returns><see langword="true"/> when they are the same, in the same order.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Matches() =>
            Page.NavigationStack
                .Select(static page => ((page as ContentPage)?.Content as RoutedTestView)?.ViewModel)
                .SequenceEqual(Router.NavigationStack);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => Window.Close();
    }

    /// <summary>A transition that runs until the test ends it.</summary>
    private sealed class HeldTransition : IPageTransition
    {
        /// <summary>Completes when the test ends the transition.</summary>
        private readonly TaskCompletionSource _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Ends the transition.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Finish() => _finished.SetResult();

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken) => _finished.Task;
    }
}
