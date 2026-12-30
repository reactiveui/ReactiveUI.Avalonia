// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Avalonia.Controls;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ReactiveUI.Avalonia.Tests.Mocks;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Tests for <see cref="ViewLocatorDataTemplate"/>.</summary>
public class ViewLocatorDataTemplateTests
{
    /// <summary>Verifies that a content control shows the located view with its view model.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task ContentControl_Shows_Located_View()
    {
        var viewModel = new RoutedTestViewModel();
        var template = new ViewLocatorDataTemplate { ViewLocator = new RoutedTestViewLocator(static _ => new RoutedTestView()) };
        var window = new Window { Styles = { new FluentTheme() }, DataTemplates = { template }, Content = new ContentControl { Content = viewModel } };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var view = window.GetVisualDescendants().OfType<RoutedTestView>().SingleOrDefault();
            await Assert.That(view).IsNotNull();
            await Assert.That(view!.ViewModel).IsSameReferenceAs(viewModel);
            await Assert.That(view.DataContext).IsSameReferenceAs(viewModel);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Verifies that only reactive view models are handled, so text and other values keep their templates.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Match_Accepts_Only_Reactive_Objects()
    {
        var template = new ViewLocatorDataTemplate();

        await Assert.That(template.Match(new RoutedTestViewModel())).IsTrue();
        await Assert.That(template.Match("text")).IsFalse();
        await Assert.That(template.Match(null)).IsFalse();
    }

    /// <summary>Verifies that the contract reaches the locator.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Build_Uses_The_Contract()
    {
        const string contract = "compact";
        var requested = new List<string?>();
        var locator = new RoutedTestViewLocator(value =>
        {
            requested.Add(value);
            return new RoutedTestView();
        });
        var template = new ViewLocatorDataTemplate { ViewContract = contract, ViewLocator = locator };

        await Assert.That(template.Build(new RoutedTestViewModel())).IsTypeOf<RoutedTestView>();
        await Assert.That(requested.Count).IsEqualTo(1);
        await Assert.That(requested[0]).IsEqualTo(contract);
    }

    /// <summary>Verifies that a view model with no view is shown as text, and no view model shows nothing.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Build_Without_A_View_Shows_Text()
    {
        var viewModel = new RoutedTestViewModel();
        var template = new ViewLocatorDataTemplate { ViewLocator = new RoutedTestViewLocator(static _ => null) };

        var control = await Assert.That(template.Build(viewModel)).IsTypeOf<TextBlock>();

        await Assert.That(control!.Text).IsEqualTo(viewModel.ToString());
        await Assert.That(template.Build(null)).IsNull();
    }
}
