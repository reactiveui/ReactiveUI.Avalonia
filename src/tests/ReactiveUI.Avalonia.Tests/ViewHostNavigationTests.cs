// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using CsCheck;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Property tests for view host navigation, checked against a dictionary-backed view locator model.</summary>
public class ViewHostNavigationTests
{
    /// <summary>The default content shown when nothing is resolved.</summary>
    private const string DefaultContentValue = "default";

    /// <summary>The operation that puts the host back in the visual tree, which is also the largest operation kind.</summary>
    private const int OpAttach = 6;

    /// <summary>The number of step kinds the view model host test alternates between.</summary>
    private const int StepKindCount = 2;

    /// <summary>The index of the contract entry that is replaced by random text.</summary>
    private const int RandomContractIndex = 4;

    /// <summary>The upper bound of the index values the step generators produce.</summary>
    private const int MaxIndex = 29;

    /// <summary>The longest random step sequence.</summary>
    private const int MaxSteps = 16;

    /// <summary>The number of generated cases for tests that create a window each time.</summary>
    private const int WindowIterations = 40;

    /// <summary>The largest number of repeated releases.</summary>
    private const int MaxReleases = 6;

    /// <summary>The number of exception kinds the rethrow test draws from.</summary>
    private const int ExceptionKindCount = 3;

    /// <summary>The contract choices; the entry at <see cref="RandomContractIndex"/> is replaced by generated text.</summary>
    private static readonly string?[] _contracts = [null, string.Empty, "a", "b", "random"];

    /// <summary>The view model pool: mapped A and B instances, unmapped C instances and then null.</summary>
    private static readonly object?[] _pool =
    [
        new RouteA(),
        new RouteA(),
        new RouteB(),
        new RouteB(),
        new RouteC(),
        new RouteC(),
        null,
    ];

    /// <summary>Generates one operation as a kind and an index.</summary>
    private static readonly Gen<(int Kind, int Index)> _stepGen = Gen.Int[0, OpAttach].Select(Gen.Int[0, MaxIndex]);

    /// <summary>Verifies that ViewModelViewHost shows the mapped view or the default content.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task ViewModelViewHost_NavigateToViewModel_MatchesLocatorModel(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, _pool.Length - 1].Select(Gen.Int[0, RandomContractIndex], Gen.String[0, 3]).Sample(
            sample =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (poolIndex, contractIndex, text) = sample;
                var locator = new ModelLocator();
                var host = new ViewModelViewHost { DefaultContent = DefaultContentValue, ViewLocator = locator };
                var viewModel = _pool[poolIndex];
                var contract = ContractAt(contractIndex, text);

                host.NavigateToViewModel(viewModel, contract);

                return ContentMatches(host.Content, Expect(locator, viewModel, contract));
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that RoutedViewHost without a router or view model shows the default content.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task RoutedViewHost_NavigateToViewModel_MatchesLocatorModel(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, _pool.Length - 1].Select(Gen.Int[0, RandomContractIndex], Gen.Bool).Sample(
            sample =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (poolIndex, contractIndex, hasRouter) = sample;
                var locator = new ModelLocator();
                var host = new RoutedViewHost { DefaultContent = DefaultContentValue, ViewLocator = locator, Router = hasRouter ? new RoutingState() : null };
                var viewModel = _pool[poolIndex];
                var contract = ContractAt(contractIndex, "text");

                host.NavigateToViewModel(viewModel, contract);

                var expected = hasRouter ? Expect(locator, viewModel, contract) : Expectation.Default;
                return ContentMatches(host.Content, expected);
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that ViewModelViewHost follows the latest view model and contract after each step.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task ViewModelViewHost_Attached_FollowsLatestViewModelAndContract(CancellationToken cancellationToken) =>
        await Assert.That(() => _stepGen.List[0, MaxSteps].Sample(
            steps =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return ViewModelHostFollowsModel(steps);
            },
            iter: WindowIterations,
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that RoutedViewHost follows the router stack, contract, router replacement and attachment.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task RoutedViewHost_Attached_FollowsRouterStackModel(CancellationToken cancellationToken) =>
        await Assert.That(() => _stepGen.List[0, MaxSteps].Sample(
            steps =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var scenario = new RoutedScenario();
                foreach (var (kind, index) in steps)
                {
                    scenario.Apply(kind, index);
                    if (!scenario.ContentMatches())
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: WindowIterations,
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that releasing navigation subscriptions any number of times disposes them once and clears the reference.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Release_IsIdempotent_ForRepeatedCalls(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[1, MaxReleases].Sample(
            releases =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var counter = new DisposeCounter();
                MultipleDisposable? disposables = new() { Scope.Create(counter, static state => state.Count++) };

                for (var i = 0; i < releases; i++)
                {
                    ViewHostNavigation.Release(ref disposables);
                }

                return disposables is null && counter.Count == 1;
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that Subscribe forwards every navigation target in order and rethrows errors as the same instance.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Subscribe_ForwardsTargetsInOrder_AndRethrowsSameError(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, _pool.Length - 1].Select(Gen.Int[0, RandomContractIndex]).List[0, MaxSteps].Sample(
            targets =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var source = new Signal<NavigationTarget>();
                var received = new List<NavigationTarget>();
                using var subscription = ViewHostNavigation.Subscribe(source, (viewModel, contract) => received.Add(new(viewModel, contract)));
                var expected = targets.Select(static t => new NavigationTarget(_pool[t.Item1], _contracts[t.Item2])).ToList();

                foreach (var target in expected)
                {
                    source.OnNext(target);
                }

                var error = new InvalidOperationException("expected");
                var thrown = Capture(() => source.OnError(error));

                return received.SequenceEqual(expected) && ReferenceEquals(thrown, error);
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that SubscriptionErrors.Throw rethrows the same instance and keeps its original stack frames.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task SubscriptionErrors_Throw_RethrowsSameInstanceKeepingStack(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, ExceptionKindCount - 1].Sample(
            kind =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var error = CreateThrownException(kind);
                var thrown = Capture(() => SubscriptionErrors.Throw(error));

                return ReferenceEquals(thrown, error)
                    && error.StackTrace!.Contains(nameof(CreateThrownException), StringComparison.Ordinal);
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that NavigationTarget equality and hashing agree with a reference and ordinal tuple model.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task NavigationTarget_EqualityAndHash_MatchTupleModel(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, _pool.Length - 1].Select(Gen.Int[0, RandomContractIndex], Gen.Int[0, _pool.Length - 1], Gen.Int[0, RandomContractIndex]).Sample(
            sample =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (firstVm, firstContract, secondVm, secondContract) = sample;
                var first = new NavigationTarget(_pool[firstVm], _contracts[firstContract]);
                var second = new NavigationTarget(_pool[secondVm], _contracts[secondContract]);
                var modelEqual = ReferenceEquals(_pool[firstVm], _pool[secondVm])
                    && string.Equals(_contracts[firstContract], _contracts[secondContract], StringComparison.Ordinal);

                return first.Equals(second) == modelEqual && (!modelEqual || first.GetHashCode() == second.GetHashCode());
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Gets the contract for an index, where the random index yields the generated text.</summary>
    /// <param name="index">The contract index.</param>
    /// <param name="text">The generated text used for the random index.</param>
    /// <returns>The contract.</returns>
    private static string? ContractAt(int index, string text) => index == RandomContractIndex ? text : _contracts[index];

    /// <summary>Works out what a host should show for a view model and contract.</summary>
    /// <param name="locator">The locator the host uses.</param>
    /// <param name="viewModel">The view model.</param>
    /// <param name="contract">The contract.</param>
    /// <returns>The expected content.</returns>
    private static Expectation Expect(ModelLocator locator, object? viewModel, string? contract) =>
        locator.IsMapped(viewModel, contract) ? new(viewModel, contract, false) : Expectation.Default;

    /// <summary>Determines whether a host's content matches an expectation.</summary>
    /// <param name="content">The host content.</param>
    /// <param name="expected">The expected content.</param>
    /// <returns><see langword="true"/> when the content matches.</returns>
    private static bool ContentMatches(object? content, Expectation expected) =>
        expected.IsDefault
            ? Equals(content, DefaultContentValue)
            : content is ModelView view
                && ReferenceEquals(view.ViewModel, expected.ViewModel)
                && ReferenceEquals(view.DataContext, expected.ViewModel)
                && string.Equals(view.Contract, expected.Contract, StringComparison.Ordinal);

    /// <summary>Runs random view model and contract steps against an attached ViewModelViewHost.</summary>
    /// <param name="steps">The steps, where an even kind sets the view model and an odd kind sets the contract.</param>
    /// <returns><see langword="true"/> when the content matched the model after every step.</returns>
    private static bool ViewModelHostFollowsModel(List<(int Kind, int Index)> steps)
    {
        var locator = new ModelLocator();
        var host = new ViewModelViewHost { DefaultContent = DefaultContentValue, ViewLocator = locator };
        var window = new Window { Content = host };

        try
        {
            window.Show();
            foreach (var (kind, index) in steps)
            {
                if (kind % StepKindCount == 0)
                {
                    host.ViewModel = _pool[index % _pool.Length];
                }
                else
                {
                    host.ViewContract = _contracts[index % _contracts.Length];
                }

                if (!ContentMatches(host.Content, Expect(locator, host.ViewModel, host.ViewContract)))
                {
                    return false;
                }
            }

            return true;
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Creates an exception of a kind and throws it so it carries a stack trace.</summary>
    /// <param name="kind">The exception kind.</param>
    /// <returns>The thrown exception.</returns>
    private static Exception CreateThrownException(int kind)
    {
        try
        {
            throw kind switch
            {
                0 => new ArgumentException("argument"),
                1 => new InvalidOperationException("operation"),
                _ => new CustomException(),
            };
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    /// <summary>Runs an action and returns the exception it threw.</summary>
    /// <param name="action">The action to run.</param>
    /// <returns>The thrown exception, or null when none was thrown.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            return ex;
        }

        return null;
    }

    /// <summary>What a host is expected to show.</summary>
    /// <param name="ViewModel">The view model the shown view holds.</param>
    /// <param name="Contract">The contract the shown view was resolved with.</param>
    /// <param name="IsDefault">Whether the default content is expected.</param>
    private readonly record struct Expectation(object? ViewModel, string? Contract, bool IsDefault)
    {
        /// <summary>Gets the expectation for the default content.</summary>
        public static Expectation Default => new(null, null, true);
    }

    /// <summary>Counts how many times a disposable was disposed.</summary>
    private sealed class DisposeCounter
    {
        /// <summary>Gets or sets the number of disposals.</summary>
        public int Count { get; set; }
    }

    /// <summary>An exception type that is not part of the framework.</summary>
    private sealed class CustomException : Exception
    {
        /// <summary>Initializes a new instance of the <see cref="CustomException"/> class.</summary>
        public CustomException()
        {
        }

        /// <summary>Initializes a new instance of the <see cref="CustomException"/> class.</summary>
        /// <param name="message">The message.</param>
        public CustomException(string message)
            : base(message)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="CustomException"/> class.</summary>
        /// <param name="message">The message.</param>
        /// <param name="innerException">The inner exception.</param>
        public CustomException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    /// <summary>A routable view model that has a mapped view.</summary>
    private sealed class RouteA : RouteBase;

    /// <summary>A routable view model that has a mapped view for other contracts.</summary>
    private sealed class RouteB : RouteBase;

    /// <summary>A routable view model that never has a mapped view.</summary>
    private sealed class RouteC : RouteBase;

    /// <summary>A routable view model base.</summary>
    private class RouteBase : ReactiveObject, IRoutableViewModel
    {
        /// <summary>Gets the URL path segment.</summary>
        public string? UrlPathSegment => "route";

        /// <summary>Gets the host screen.</summary>
        public IScreen HostScreen { get; } = new Screen();
    }

    /// <summary>A screen that owns a router.</summary>
    private sealed class Screen : ReactiveObject, IScreen
    {
        /// <summary>Gets the routing state.</summary>
        public RoutingState Router { get; } = new();
    }

    /// <summary>A view that records the contract it was resolved with.</summary>
    /// <param name="contract">The contract the view was resolved with.</param>
    private sealed class ModelView(string? contract) : UserControl, IViewFor
    {
        /// <summary>Gets the contract the view was resolved with.</summary>
        public string? Contract { get; } = contract;

        /// <inheritdoc/>
        public object? ViewModel { get; set; }
    }

    /// <summary>A locator backed by a fixed set of type and contract keys.</summary>
    private sealed class ModelLocator : IViewLocator
    {
        /// <summary>The view model type and contract pairs that resolve to a view.</summary>
        private readonly HashSet<(Type ViewModelType, string? Contract)> _mapped =
        [
            (typeof(RouteA), null),
            (typeof(RouteA), "a"),
            (typeof(RouteB), string.Empty),
            (typeof(RouteB), "b"),
        ];

        /// <summary>Determines whether a view model and contract resolve to a view.</summary>
        /// <param name="viewModel">The view model.</param>
        /// <param name="contract">The contract.</param>
        /// <returns><see langword="true"/> when a view is mapped.</returns>
        public bool IsMapped(object? viewModel, string? contract) =>
            viewModel is not null && _mapped.Contains((viewModel.GetType(), contract));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        IViewFor? IViewLocator.ResolveView<TViewModel>(TViewModel viewModel, string? contract) =>
            Resolve(viewModel, contract);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        IViewFor? IViewLocator.ResolveView(object? viewModel, string? contract) =>
            Resolve(viewModel, contract);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Test locator implementation mirrors the runtime-type service lookup.")]
        IViewFor? IViewLocator.ResolveViewUnsafe(object? viewModel, string? contract) =>
            ((IViewLocator)this).ResolveView(viewModel, contract);

        /// <summary>Creates a view when the view model and contract are mapped.</summary>
        /// <param name="viewModel">The view model.</param>
        /// <param name="contract">The contract.</param>
        /// <returns>A new view, or null when unmapped.</returns>
        private ModelView? Resolve(object? viewModel, string? contract) =>
            IsMapped(viewModel, contract) ? new(contract) : null;
    }

    /// <summary>A RoutedViewHost in a shown window together with the model that predicts its content.</summary>
    private sealed class RoutedScenario : IDisposable
    {
        /// <summary>The router operation that navigates to a view model.</summary>
        private const int OpNavigate = 0;

        /// <summary>The router operation that navigates back.</summary>
        private const int OpNavigateBack = 1;

        /// <summary>The router operation that resets the stack to a view model.</summary>
        private const int OpNavigateAndReset = 2;

        /// <summary>The operation that changes the view contract.</summary>
        private const int OpSetContract = 3;

        /// <summary>The operation that replaces the router.</summary>
        private const int OpSetRouter = 4;

        /// <summary>The router choice that clears the router.</summary>
        private const int RouterNone = 0;

        /// <summary>The router choice that assigns a fresh empty router.</summary>
        private const int RouterFresh = 1;

        /// <summary>The number of router choices.</summary>
        private const int RouterChoiceCount = 3;

        /// <summary>The locator the host resolves views with.</summary>
        private readonly ModelLocator _locator = new();

        /// <summary>The host under test.</summary>
        private readonly RoutedViewHost _host;

        /// <summary>The window that holds the host while it is attached.</summary>
        private readonly Window _window;

        /// <summary>Whether the host is currently in the visual tree.</summary>
        private bool _attached = true;

        /// <summary>What the host showed the last time it was attached.</summary>
        private Expectation _shown;

        /// <summary>Initializes a new instance of the <see cref="RoutedScenario"/> class.</summary>
        public RoutedScenario()
        {
            _host = new() { DefaultContent = DefaultContentValue, ViewLocator = _locator, Router = new() };
            _window = new() { Content = _host };
            _window.Show();
            _shown = Expect();
        }

        /// <summary>Applies one operation and updates the model.</summary>
        /// <param name="kind">The operation kind.</param>
        /// <param name="index">The index that picks the operand.</param>
        public void Apply(int kind, int index)
        {
            switch (kind)
            {
                case OpNavigate:
                {
                    _ = _host.Router?.Navigate.Execute((IRoutableViewModel)RoutableAt(index)).Subscribe();
                    break;
                }

                case OpNavigateBack:
                {
                    NavigateBack();
                    break;
                }

                case OpNavigateAndReset:
                {
                    _ = _host.Router?.NavigateAndReset.Execute((IRoutableViewModel)RoutableAt(index)).Subscribe();
                    break;
                }

                case OpSetContract:
                {
                    _host.ViewContract = _contracts[index % _contracts.Length];
                    break;
                }

                case OpSetRouter:
                {
                    _host.Router = CreateRouter(index);
                    break;
                }

                default:
                {
                    SetAttached(kind == OpAttach);
                    break;
                }
            }

            if (_attached)
            {
                _shown = Expect();
            }
        }

        /// <summary>Determines whether the host content matches what the model last predicted.</summary>
        /// <returns><see langword="true"/> when the content matches.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ContentMatches() => ViewHostNavigationTests.ContentMatches(_host.Content, _shown);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => _window.Close();

        /// <summary>Gets a routable view model from the pool for an index.</summary>
        /// <param name="index">The index.</param>
        /// <returns>A pooled routable view model.</returns>
        private static object RoutableAt(int index) => _pool[index % (_pool.Length - 1)]!;

        /// <summary>Creates the router a replace operation assigns.</summary>
        /// <param name="index">The index that picks fresh, empty or pre-populated.</param>
        /// <returns>The router, or null to clear it.</returns>
        private static RoutingState? CreateRouter(int index)
        {
            var choice = index % RouterChoiceCount;
            if (choice == RouterNone)
            {
                return null;
            }

            var router = new RoutingState();
            if (choice != RouterFresh)
            {
                _ = router.Navigate.Execute((IRoutableViewModel)RoutableAt(index)).Subscribe();
            }

            return router;
        }

        /// <summary>Navigates back when the stack has more than one entry.</summary>
        private void NavigateBack()
        {
            if (_host.Router is { NavigationStack.Count: > 1 } router)
            {
                _ = router.NavigateBack.Execute().Subscribe();
            }
        }

        /// <summary>Moves the host into or out of the visual tree.</summary>
        /// <param name="attach">Whether to attach the host.</param>
        private void SetAttached(bool attach)
        {
            if (attach == _attached)
            {
                return;
            }

            _window.Content = attach ? _host : null;
            _attached = attach;
        }

        /// <summary>Works out what the host should show for its current router and contract.</summary>
        /// <returns>The expected content.</returns>
        private Expectation Expect()
        {
            var stack = _host.Router?.NavigationStack;
            object? top = stack is { Count: > 0 } ? stack[^1] : null;
            return ViewHostNavigationTests.Expect(_locator, top, _host.ViewContract);
        }
    }
}
