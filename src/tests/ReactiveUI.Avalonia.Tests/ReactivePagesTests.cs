// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using ReactiveUI.Avalonia.Tests.Mocks;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Tests the reactive page base classes.</summary>
public class ReactivePagesTests
{
    /// <summary>Verifies that the view model and the data context follow each other, and other data contexts are ignored.</summary>
    /// <param name="pageType">The page type to test. The page is created here because it belongs to the UI thread.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    [Arguments(typeof(ReactiveContentPage<RoutedTestViewModel>))]
    [Arguments(typeof(ReactiveNavigationPage<RoutedTestViewModel>))]
    [Arguments(typeof(ReactiveTabbedPage<RoutedTestViewModel>))]
    [Arguments(typeof(ReactiveDrawerPage<RoutedTestViewModel>))]
    [Arguments(typeof(ReactiveCarouselPage<RoutedTestViewModel>))]
    public async Task ViewModel_And_DataContext_Stay_In_Step(Type pageType)
    {
        var page = (Page)Activator.CreateInstance(pageType)!;
        var view = (IViewFor<RoutedTestViewModel>)page;
        var first = new RoutedTestViewModel();
        var second = new RoutedTestViewModel();

        view.ViewModel = first;
        await Assert.That(page.DataContext).IsSameReferenceAs(first);

        page.DataContext = second;
        await Assert.That(view.ViewModel).IsSameReferenceAs(second);
        await Assert.That(((IViewFor)page).ViewModel).IsSameReferenceAs(second);

        page.DataContext = "not a view model";
        await Assert.That(view.ViewModel).IsSameReferenceAs(second);

        ((IViewFor)page).ViewModel = first;
        await Assert.That(view.ViewModel).IsSameReferenceAs(first);
    }

    /// <summary>Verifies that a page already in a <see cref="PageNavigationHost"/>, which makes it its own data context, still follows its view model.</summary>
    /// <param name="throughDataContext">Whether the view model arrives through the data context.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Hosted_Page_Accepts_A_ViewModel(bool throughDataContext)
    {
        var viewModel = new RoutedTestViewModel();
        var page = new ReactiveContentPage<RoutedTestViewModel>();
        var window = new Window { Styles = { new FluentTheme() }, Content = new PageNavigationHost { Page = page } };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            await Assert.That(page.DataContext).IsSameReferenceAs(page);

            if (throughDataContext)
            {
                page.DataContext = viewModel;
            }
            else
            {
                page.ViewModel = viewModel;
            }

            await Assert.That(page.ViewModel).IsSameReferenceAs(viewModel);
            await Assert.That(page.DataContext).IsSameReferenceAs(viewModel);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Verifies that showing a page activates its view model, and closing it deactivates the view model.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Showing_A_Page_Activates_Its_ViewModel()
    {
        using var viewModel = new ActivatableModel();
        var active = new StrongBox<int>();
        viewModel.WhenActivated(disposables =>
        {
            active.Value++;
            disposables.Add(Scope.Create(active, static state => state.Value--));
        });
        var window = new Window { Content = new ReactiveContentPage<ActivatableModel> { ViewModel = viewModel } };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            await Assert.That(active.Value).IsEqualTo(1);

            window.Content = null;
            Dispatcher.UIThread.RunJobs();
            await Assert.That(active.Value).IsEqualTo(0);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>A view model that takes part in activation.</summary>
    private sealed class ActivatableModel : ReactiveObject, IActivatableViewModel, IDisposable
    {
        /// <inheritdoc/>
        public ViewModelActivator Activator { get; } = new();

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => Activator.Dispose();
    }
}
