// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using Avalonia;
using CsCheck;
using Splat;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Property tests for registration counts, contract values and the resolution fallback.</summary>
public partial class ViewRegistrarTests
{
    /// <summary>The locator behaviour that returns the located instance.</summary>
    private const int LocatorReturnsInstance = 0;

    /// <summary>The locator behaviour that returns nothing.</summary>
    private const int LocatorReturnsNull = 1;

    /// <summary>The assemblies kind that is null.</summary>
    private const int NullAssemblies = 0;

    /// <summary>The assemblies kind that is an empty array.</summary>
    private const int EmptyAssemblies = 1;

    /// <summary>The assemblies kind that holds the test assembly.</summary>
    private const int SomeAssemblies = 2;

    /// <summary>The message of the exception the failing locator throws.</summary>
    private const string LocatorFailure = "locator failed";

    /// <summary>The number of locator behaviours.</summary>
    private const int LocatorBehaviourCount = 3;

    /// <summary>The number of exception kinds the failing locator throws.</summary>
    private const int ExceptionKindCount = 3;

    /// <summary>The most assemblies one registration call receives.</summary>
    private const int MaxAssemblies = 6;

    /// <summary>The number of generated cases for tests that scan large assemblies.</summary>
    private const int ScanIterations = 20;

    /// <summary>The assemblies the registration model draws from.</summary>
    private static readonly Assembly[] _assemblyPool =
    [
        typeof(ViewRegistrarTests).Assembly,
        typeof(ViewModelViewHost).Assembly,
        typeof(ReactiveObject).Assembly,
        typeof(object).Assembly,
    ];

    /// <summary>The view types of each pooled assembly with the view model and contract they register under.</summary>
    private static readonly List<ViewEntry>[] _entriesByAssembly = [.. _assemblyPool.Select(LoadEntries)];

    /// <summary>Verifies that GetViewContract returns the declared contract value, or null when none is declared.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetViewContract_ReturnsDeclaredValue_MatchingReflectionOracle(CancellationToken cancellationToken) =>
        await Assert.That(() => _typeGen.Sample(
            type =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return string.Equals(ViewRegistrar.GetViewContract(type), DeclaredContract(type), StringComparison.Ordinal);
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that registered view counts match the model for any selection, order and repeat of assemblies.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task RegisterViewsInternal_CountsMatchModel_ForAnyAssemblySelection(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, _assemblyPool.Length - 1].List[1, MaxAssemblies].Sample(
            picks =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return CountsMatchModel(picks);
            },
            iter: ScanIterations,
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that resolving a view falls back to the activator without throwing when the locator returns nothing or fails.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task CreateView_FallsBackToActivator_WhenLocatorFails(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, LocatorBehaviourCount - 1].Select(Gen.Int[0, ExceptionKindCount - 1]).Sample(
            sample =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (behaviour, exceptionKind) = sample;
                return CreateViewFollowsLocator(behaviour, exceptionKind);
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that RegisterViews registers only when both a resolver and assemblies are supplied, and never throws.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task RegisterViews_RegistersOnlyWithResolverAndAssemblies(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Bool.Select(Gen.Int[NullAssemblies, SomeAssemblies]).Sample(
            sample =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (hasResolver, assembliesKind) = sample;
                var resolver = new ModernDependencyResolver();
                var assemblies = assembliesKind switch
                {
                    NullAssemblies => null,
                    EmptyAssemblies => Array.Empty<Assembly>(),
                    _ => new[] { _assemblyPool[0] },
                };

                ViewRegistrar.RegisterViews(hasResolver ? resolver : null, assemblies);

                var serviceType = typeof(IViewFor<>).MakeGenericType(typeof(ContractVm));
                var registered = resolver.GetServices(serviceType, "alpha")!.Any();
                return registered == (hasResolver && assembliesKind == SomeAssemblies);
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Reads the contract a view type declares through its view contract attribute.</summary>
    /// <param name="type">The view type.</param>
    /// <returns>The declared contract, or null when none is declared.</returns>
    private static string? DeclaredContract(Type type)
    {
        // The registrar matches the attribute by name so views can declare their own copy; the oracle follows suit.
        var attribute = type.GetCustomAttributes(true).FirstOrDefault(static a => a.GetType().Name == "ViewContractAttribute");
        return attribute?.GetType().GetProperty("Contract")?.GetValue(attribute) as string;
    }

    /// <summary>Lists the registrable view types of an assembly with their view model and contract.</summary>
    /// <param name="assembly">The assembly to scan.</param>
    /// <returns>The entries.</returns>
    private static List<ViewEntry> LoadEntries(Assembly assembly)
    {
        var entries = new List<ViewEntry>();
        foreach (var type in assembly.GetTypes())
        {
            var viewFor = type.GetInterfaces().FirstOrDefault(static i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IViewFor<>));
            if (type.IsAbstract || type.IsInterface || viewFor is null)
            {
                continue;
            }

            entries.Add(new(type, viewFor.GetGenericArguments()[0], DeclaredContract(type)));
        }

        return entries;
    }

    /// <summary>Registers a random selection of assemblies and compares the registered view types with the model.</summary>
    /// <param name="picks">The pool indexes of the assemblies to register, which may repeat.</param>
    /// <returns><see langword="true"/> when every checkable group matched the model.</returns>
    private static bool CountsMatchModel(List<int> picks)
    {
        var resolver = new ModernDependencyResolver();
        ViewRegistrar.RegisterViewsInternal(resolver, [.. picks.Select(static index => _assemblyPool[index])]);

        var groups = picks.Distinct()
            .SelectMany(static index => _entriesByAssembly[index])
            .GroupBy(static entry => (entry.ViewModelType, entry.Contract));

        foreach (var group in groups)
        {
            var views = group.Select(static entry => entry.ViewType).Distinct().ToList();
            if (!views.TrueForAll(IsConstructible))
            {
                continue;
            }

            var serviceType = typeof(IViewFor<>).MakeGenericType(group.Key.ViewModelType);
            var resolved = resolver.GetServices(serviceType, group.Key.Contract)!.Select(static service => service.GetType()).OrderBy(static t => t.FullName, StringComparer.Ordinal);
            if (!resolved.SequenceEqual(views.OrderBy(static t => t.FullName, StringComparer.Ordinal)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether a view type can be created by the activator without a UI platform.</summary>
    /// <param name="type">The view type.</param>
    /// <returns><see langword="true"/> when the type has a public parameterless constructor and is not an Avalonia object.</returns>
    private static bool IsConstructible(Type type) =>
        !type.ContainsGenericParameters
        && type.GetConstructor(Type.EmptyTypes) is not null
        && !typeof(AvaloniaObject).IsAssignableFrom(type);

    /// <summary>Stubs the service locator for a view type, creates the view and checks the outcome for the behaviour.</summary>
    /// <param name="behaviour">The locator behaviour: instance, null or exception.</param>
    /// <param name="exceptionKind">The exception kind thrown for the failing behaviour.</param>
    /// <returns><see langword="true"/> when the created view matches the behaviour.</returns>
    private static bool CreateViewFollowsLocator(int behaviour, int exceptionKind)
    {
        var located = new FallbackView();
        AppLocator.CurrentMutable.Register(() => behaviour switch
        {
            LocatorReturnsInstance => located,
            LocatorReturnsNull => null!,
            _ => throw CreateException(exceptionKind),
        });

        try
        {
            var created = ViewRegistrar.CreateView(typeof(FallbackView));
            return behaviour == LocatorReturnsInstance
                ? ReferenceEquals(created, located)
                : created is FallbackView && !ReferenceEquals(created, located);
        }
        finally
        {
            AppLocator.CurrentMutable.UnregisterAll<FallbackView>();
        }
    }

    /// <summary>Creates the exception the failing locator throws.</summary>
    /// <param name="kind">The exception kind.</param>
    /// <returns>The exception.</returns>
    private static Exception CreateException(int kind) => kind switch
    {
        0 => new InvalidOperationException(LocatorFailure),
        1 => new ArgumentException(LocatorFailure),
        _ => new NotSupportedException(LocatorFailure),
    };

    /// <summary>A view model for the contract views.</summary>
    private sealed class ContractVm
    {
        /// <summary>Gets or sets an identifier that distinguishes instances.</summary>
        public int Id { get; set; }
    }

    /// <summary>A view with a view contract declared on it.</summary>
    [ViewContract("alpha")]
    private sealed class AlphaView : IViewFor<ContractVm>
    {
        /// <inheritdoc/>
        public ContractVm? ViewModel { get; set; }

        /// <inheritdoc/>
        object? IViewFor.ViewModel
        {
            get => ViewModel;
            set => ViewModel = (ContractVm?)value;
        }
    }

    /// <summary>A view with another view contract declared on it.</summary>
    [ViewContract("beta")]
    private sealed class BetaView : IViewFor<ContractVm>
    {
        /// <inheritdoc/>
        public ContractVm? ViewModel { get; set; }

        /// <inheritdoc/>
        object? IViewFor.ViewModel
        {
            get => ViewModel;
            set => ViewModel = (ContractVm?)value;
        }
    }

    /// <summary>A view the service locator stub produces or fails for.</summary>
    private sealed class FallbackView
    {
        /// <summary>Gets or sets an identifier that distinguishes instances.</summary>
        public int Id { get; set; }
    }

    /// <summary>A registrable view type with the view model and contract it registers under.</summary>
    /// <param name="ViewType">The view type.</param>
    /// <param name="ViewModelType">The view model type of the first view interface.</param>
    /// <param name="Contract">The declared contract.</param>
    private sealed record ViewEntry(Type ViewType, Type ViewModelType, string? Contract);
}
