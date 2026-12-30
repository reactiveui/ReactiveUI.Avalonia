// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using ReactiveUI.Avalonia.Tests.Mocks;
using Splat;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Tests that the hosts show views only an assembly scan knows about, as in F#, VB and prebuilt assemblies.</summary>
public class ScannedViewServicesTests
{
    /// <summary>The contract of the second scanned view.</summary>
    private const string CompactContract = "compact";

    /// <summary>The content shown when a host finds no view.</summary>
    private const string DefaultContentValue = "default";

    /// <summary>Verifies that <see cref="ViewModelViewHost"/> shows a scanned view, with and without a contract.</summary>
    /// <param name="contract">The contract to ask for.</param>
    /// <param name="expected">The view type that should be shown.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    [Arguments(null, typeof(ScannedView))]
    [Arguments("", typeof(ScannedView))]
    [Arguments(CompactContract, typeof(CompactScannedView))]
    public async Task ViewModelViewHost_Shows_Scanned_View(string? contract, Type expected)
    {
        ScanTestAssembly();
        var viewModel = new ScannedViewModel();
        var host = new ViewModelViewHost { DefaultContent = DefaultContentValue };

        host.NavigateToViewModel(viewModel, contract);

        await Assert.That(host.Content?.GetType()).IsEqualTo(expected);
        await Assert.That(((IViewFor)host.Content!).ViewModel).IsSameReferenceAs(viewModel);
    }

    /// <summary>Verifies that <see cref="RoutedViewHost"/> shows a scanned view.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task RoutedViewHost_Shows_Scanned_View()
    {
        ScanTestAssembly();
        var host = new RoutedViewHost { DefaultContent = DefaultContentValue, Router = new() };

        host.NavigateToViewModel(new ScannedViewModel(), null);

        await Assert.That(host.Content).IsTypeOf<ScannedView>();
    }

    /// <summary>Verifies that a contract with no scanned view shows the default content.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Unknown_Contract_Shows_Default_Content()
    {
        ScanTestAssembly();
        var host = new ViewModelViewHost { DefaultContent = DefaultContentValue };

        host.NavigateToViewModel(new ScannedViewModel(), "missing");

        await Assert.That(host.Content).IsEqualTo(DefaultContentValue);
    }

    /// <summary>Verifies that a custom locator's answer is final when it finds no view.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Custom_Locator_Is_Not_Overridden()
    {
        ScanTestAssembly();
        var host = new ViewModelViewHost { DefaultContent = DefaultContentValue, ViewLocator = new RoutedTestViewLocator(static _ => null) };

        host.NavigateToViewModel(new ScannedViewModel(), null);

        await Assert.That(host.Content).IsEqualTo(DefaultContentValue);
    }

    /// <summary>Registers the views in this assembly by scanning it.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ScanTestAssembly() =>
        ViewRegistrar.RegisterViews(AppLocator.CurrentMutable, [typeof(ScannedViewServicesTests).Assembly]);

    /// <summary>A view model whose views the source generator skips.</summary>
    public sealed class ScannedViewModel : ReactiveObject;

    /// <summary>The default view, found only by the scan.</summary>
    [ExcludeFromViewRegistration]
    public sealed class ScannedView : ReactiveUserControl<ScannedViewModel>;

    /// <summary>A view under a contract, found only by the scan.</summary>
    [ExcludeFromViewRegistration]
    [ViewContract(CompactContract)]
    public sealed class CompactScannedView : ReactiveUserControl<ScannedViewModel>;
}
