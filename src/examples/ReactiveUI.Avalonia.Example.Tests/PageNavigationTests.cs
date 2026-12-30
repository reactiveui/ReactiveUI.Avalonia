// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ReactiveUI.Avalonia.Example.Services;
using ReactiveUI.Avalonia.Example.ViewModels;
using ReactiveUI.Avalonia.Example.Views;

namespace ReactiveUI.Avalonia.Example.Tests;

/// <summary>Tests the page demo in the real shell window.</summary>
public sealed class PageNavigationTests
{
    /// <summary>The router's depth with the list and one other page open.</summary>
    private const int TwoPages = 2;

    /// <summary>Verifies that the list box shows a located view for each note, without an item template.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Note_List_Shows_A_View_For_Each_Note()
    {
        using var demo = new Demo();

        var list = await Assert.That(demo.Pages.CurrentPage).IsTypeOf<NoteListPage>();

        await Assert.That(list!.Header).IsEqualTo("Notes");
        await Assert.That(demo.Window.GetVisualDescendants().OfType<NoteRowView>().Count()).IsEqualTo(demo.ViewModel.Notes.Notes.Count);
    }

    /// <summary>Verifies that a selected note opens in tabs, and an edit is still there after going back.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Note_Opens_In_Tabs_And_Goes_Back_To_The_Same_List()
    {
        const string edited = "Oat milk.";
        using var demo = new Demo();
        var list = (NoteListPage)demo.Pages.CurrentPage!;
        var open = list.FindControl<Button>("OpenButton")!;
        await Assert.That(open.IsEffectivelyEnabled).IsFalse();
        var note = demo.ViewModel.Notes.Notes[0];

        list.FindControl<ListBox>("NoteList")!.SelectedItem = note;
        Demo.Run(open.Command!);

        var detail = await Assert.That(demo.Pages.CurrentPage).IsTypeOf<NoteDetailPage>();
        await Assert.That(detail!.Header).IsEqualTo(note.Title);
        await Assert.That(detail.FindControl<TextBlock>("ReadText")!.Text).IsEqualTo(note.Text);
        detail.SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();
        detail.FindControl<TextBox>("EditText")!.Text = edited;
        await Assert.That(note.Text).IsEqualTo(edited);

        _ = await demo.Pages.PopAsync();

        await Assert.That(demo.Pages.CurrentPage).IsSameReferenceAs(list);
        await Assert.That(demo.ViewModel.Router.NavigationStack.Count).IsEqualTo(1);
        await Assert.That(demo.ViewModel.Notes.SelectedNote).IsSameReferenceAs(note);
    }

    /// <summary>Verifies that the back button leaves the open page first, then the whole demo.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Back_Button_Leaves_The_Page_Before_The_Demo()
    {
        using var demo = new Demo();
        Demo.Run(demo.ViewModel.ShowTour);
        await Assert.That(demo.Pages.CurrentPage).IsTypeOf<TourPage>();
        await Assert.That(demo.ViewModel.Router.NavigationStack.Count).IsEqualTo(TwoPages);

        demo.RequestBack();
        await Assert.That(demo.ViewModel.Router.NavigationStack.Count).IsEqualTo(1);
        await Assert.That(demo.Shell.Router.NavigationStack[^1]).IsSameReferenceAs(demo.ViewModel);

        demo.RequestBack();
        await Assert.That(demo.Shell.Router.NavigationStack[^1]).IsNotSameReferenceAs(demo.ViewModel);
    }

    /// <summary>Verifies that the tour shows its steps, and the menu returns to the notes.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Tour_Shows_Steps_And_Menu_Returns_To_Notes()
    {
        using var demo = new Demo();
        Demo.Run(demo.ViewModel.ShowTour);
        var tour = (TourPage)demo.Pages.CurrentPage!;
        var firstStep = tour.ViewModel!.Steps[0];

        await Assert.That(tour.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == firstStep)).IsTrue();

        Demo.Run(demo.ViewModel.ShowNotes);
        await Assert.That(demo.Pages.NavigationStack.Count).IsEqualTo(1);
        await Assert.That(demo.Pages.CurrentPage).IsTypeOf<NoteListPage>();
    }

    /// <summary>Verifies that the help page opens over the pages, leaves the router alone and closes itself.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Help_Opens_As_A_Modal_Page_And_Closes()
    {
        using var demo = new Demo();
        demo.Pages.ModalTransition = null;

        Click(demo.Drawer.FindControl<Button>("HelpButton")!);

        await Assert.That(demo.Pages.ModalStack.Count).IsEqualTo(1);
        var help = await Assert.That(demo.Pages.ModalStack[0]).IsTypeOf<HelpPage>();
        await Assert.That(help!.ViewModel).IsSameReferenceAs(demo.ViewModel);
        await Assert.That(demo.ViewModel.Router.NavigationStack.Count).IsEqualTo(1);

        Click(help.FindControl<Button>("CloseButton")!);
        await Assert.That(demo.Pages.ModalStack.Count).IsEqualTo(0);
    }

    /// <summary>Raises a button's click event and lets the result settle.</summary>
    /// <param name="button">The button to click.</param>
    private static void Click(Button button)
    {
        button.RaiseEvent(new(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>The shell window with the page demo open.</summary>
    private sealed class Demo : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="Demo"/> class.</summary>
        public Demo()
        {
            Shell = MainViewModel.Create(new BrowserMachineMetricsService());
            Window = new() { ViewModel = Shell };
            Window.Show();
            Dispatcher.UIThread.RunJobs();
            Run(Shell.ShowPages);
            Drawer = Window.GetVisualDescendants().OfType<PagesShell>().Single();
            Pages = Drawer.FindControl<RoutedNavigationPage>(nameof(Pages))!;
            Pages.PageTransition = null;
        }

        /// <summary>Gets the shell view model.</summary>
        public MainViewModel Shell { get; }

        /// <summary>Gets the shell window.</summary>
        public MainWindow Window { get; }

        /// <summary>Gets the demo's drawer page.</summary>
        public PagesShell Drawer { get; }

        /// <summary>Gets the page that follows the demo's router.</summary>
        public RoutedNavigationPage Pages { get; }

        /// <summary>Gets the demo's view model.</summary>
        public PagesViewModel ViewModel => Shell.Pages;

        /// <summary>Runs a command and lets the result settle.</summary>
        /// <param name="command">The command to run.</param>
        public static void Run(ICommand command)
        {
            command.Execute(null);
            Dispatcher.UIThread.RunJobs();
        }

        /// <summary>Raises the event the platform raises for its back button.</summary>
        public void RequestBack()
        {
            Window.RaiseEvent(new(TopLevel.BackRequestedEvent));
            Dispatcher.UIThread.RunJobs();
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            Window.Close();
            Shell.Dispose();
        }
    }
}
