// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using CsCheck;
using ReactiveIRoutableViewModel = global::ReactiveUI.Reactive.IRoutableViewModel;
using ReactiveIScreen = global::ReactiveUI.Reactive.IScreen;
using ReactiveRoutingState = global::ReactiveUI.Reactive.RoutingState;

namespace ReactiveUI.Avalonia.Reactive.Tests;

/// <summary>Property tests for the System.Reactive build, checked against the same models as the Primitives build.</summary>
public class ReactiveShimPropertyTests
{
    /// <summary>The binding entry kind that carries a value.</summary>
    private const int EntryValue = 0;

    /// <summary>The binding entry kind that is unset.</summary>
    private const int EntryUnset = 1;

    /// <summary>The binding entry kind that does nothing.</summary>
    private const int EntryDoNothing = 2;

    /// <summary>The binding entry kind that is an error without a value.</summary>
    private const int EntryError = 3;

    /// <summary>The longest random sequence.</summary>
    private const int MaxSequence = 20;

    /// <summary>The smallest pushed integer.</summary>
    private const int MinPushed = -4;

    /// <summary>The largest pushed integer.</summary>
    private const int MaxPushed = 4;

    /// <summary>The number of generated cases for tests that create a window each time.</summary>
    private const int WindowIterations = 40;

    /// <summary>The operation that sets the view model through the typed property.</summary>
    private const int OpSetTypedViewModel = 0;

    /// <summary>The operation that sets the data context.</summary>
    private const int OpSetDataContext = 1;

    /// <summary>The operation that sets the view model through the untyped interface.</summary>
    private const int OpSetViewForViewModel = 2;

    /// <summary>The index of the null entry in the value pool.</summary>
    private const int NullIndex = 3;

    /// <summary>The number of host kinds.</summary>
    private const int HostKindCount = 2;

    /// <summary>The router operation that navigates to a view model.</summary>
    private const int RouterNavigate = 0;

    /// <summary>The router operation that removes the host from the visual tree, which is also the largest router operation.</summary>
    private const int RouterAttachToggle = 4;

    /// <summary>The largest index value the step generators produce.</summary>
    private const int MaxIndex = 29;

    /// <summary>The non-null view model pool values: two nodes and a stranger.</summary>
    private static readonly object[] _pool = [new Node(), new Node(), new Stranger()];

    /// <summary>Generates small integers so consecutive duplicates are common.</summary>
    private static readonly Gen<int> _pushedGen = Gen.Int[MinPushed, MaxPushed];

    /// <summary>Generates a random sequence of small integers.</summary>
    private static readonly Gen<List<int>> _pushesGen = _pushedGen.List[0, MaxSequence];

    /// <summary>Verifies that the typed signal observes the initial value then the pushes without consecutive duplicates.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetSubject_Typed_ObservesDistinctPushesAndWritesLast(CancellationToken cancellationToken) =>
        await Assert.That(() => _pushesGen.Sample(
            pushes =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var control = new TestControl();
                var observed = new List<int>();
                var subject = control.GetSubject(TestControl.IntPropProperty);
                using var subscription = subject.Subscribe(observed.Add);

                var propertyTracksPushes = true;
                foreach (var value in pushes)
                {
                    subject.OnNext(value);
                    propertyTracksPushes &= control.IntProp == value;
                }

                return propertyTracksPushes && observed.SequenceEqual(ExpectedSequence(pushes));
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that the untyped signal observes the same sequence as the typed one.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetSubject_Untyped_ObservesSameSequenceAsTyped(CancellationToken cancellationToken) =>
        await Assert.That(() => _pushesGen.Sample(
            pushes =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var control = new TestControl();
                var observed = new List<object?>();
                var subject = control.GetSubject((AvaloniaProperty)TestControl.IntPropProperty);
                using var subscription = subject.Subscribe(observed.Add);

                foreach (var value in pushes)
                {
                    subject.OnNext(value);
                }

                return observed.Cast<int>().SequenceEqual(ExpectedSequence(pushes));
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that only binding entries with a value write to the property.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetBindingSubject_WritesOnlyEntriesWithValue(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[EntryValue, EntryError].Select(_pushedGen).List[0, MaxSequence].Sample(
            entries =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var typedControl = new TestControl();
                var untypedControl = new TestControl();
                var typed = typedControl.GetBindingSubject(TestControl.IntPropProperty);
                var untyped = untypedControl.GetBindingSubject((AvaloniaProperty)TestControl.IntPropProperty);
                var expected = 0;

                foreach (var (kind, value) in entries)
                {
                    typed.OnNext(CreateEntry(kind, value));
                    untyped.OnNext(CreateObjectEntry(kind, value));
                    expected = kind == EntryValue ? value : expected;
                    if (typedControl.IntProp != expected || untypedControl.IntProp != expected)
                    {
                        return false;
                    }
                }

                return true;
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that the typed user control and window follow the two-cell view model and data context model.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task TypedHosts_FollowTwoCellModel_ForRandomOperations(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, HostKindCount - 1].Select(Gen.Int[0, OpSetViewForViewModel].Select(Gen.Int[0, NullIndex]).List[0, MaxSequence]).Sample(
            sample =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (kind, operations) = sample;
                return FollowsTwoCellModel(CreateHost(kind), operations);
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that RoutedViewHost follows the router stack through the System.Reactive switch path.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task RoutedViewHost_Attached_FollowsRouterStackModel(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[RouterNavigate, RouterAttachToggle].Select(Gen.Int[0, MaxIndex]).List[0, MaxSequence].Sample(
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

    /// <summary>Builds the expected observed sequence: the initial value then the pushes without consecutive duplicates.</summary>
    /// <param name="pushes">The pushed values.</param>
    /// <returns>The expected sequence.</returns>
    private static List<int> ExpectedSequence(List<int> pushes)
    {
        var expected = new List<int> { 0 };
        foreach (var value in pushes.Where(value => value != expected[^1]))
        {
            expected.Add(value);
        }

        return expected;
    }

    /// <summary>Creates a typed binding entry of the given kind.</summary>
    /// <param name="kind">The entry kind.</param>
    /// <param name="value">The value used by value entries.</param>
    /// <returns>The binding entry.</returns>
    private static BindingValue<int> CreateEntry(int kind, int value) => kind switch
    {
        EntryValue => new BindingValue<int>(value),
        EntryUnset => BindingValue<int>.Unset,
        EntryDoNothing => BindingValue<int>.DoNothing,
        _ => BindingValue<int>.BindingError(new InvalidOperationException("binding error")),
    };

    /// <summary>Creates an untyped binding entry of the given kind.</summary>
    /// <param name="kind">The entry kind.</param>
    /// <param name="value">The value used by value entries.</param>
    /// <returns>The binding entry.</returns>
    private static BindingValue<object?> CreateObjectEntry(int kind, int value) => kind switch
    {
        EntryValue => new BindingValue<object?>(value),
        EntryUnset => BindingValue<object?>.Unset,
        EntryDoNothing => BindingValue<object?>.DoNothing,
        _ => BindingValue<object?>.BindingError(new InvalidOperationException("binding error")),
    };

    /// <summary>Gets the pool value for an index, where the null index yields null.</summary>
    /// <param name="index">The pool index.</param>
    /// <returns>The pooled value or null.</returns>
    private static object? ValueAt(int index) => index == NullIndex ? null : _pool[index];

    /// <summary>Creates a typed user control or window host.</summary>
    /// <param name="kind">Zero for a user control, otherwise a window.</param>
    /// <returns>The host adapter.</returns>
    private static SyncHost CreateHost(int kind)
    {
        if (kind == 0)
        {
            var control = new NodeControl();
            return new(
                () => control.ViewModel,
                value => control.ViewModel = (Node?)value,
                value => ((IViewFor)control).ViewModel = value,
                () => control.DataContext,
                value => control.DataContext = value);
        }

        var window = new NodeWindow();
        return new(
            () => window.ViewModel,
            value => window.ViewModel = (Node?)value,
            value => ((IViewFor)window).ViewModel = value,
            () => window.DataContext,
            value => window.DataContext = value);
    }

    /// <summary>Runs random operations against a host and compares it with the two-cell model after each one.</summary>
    /// <param name="host">The host under test.</param>
    /// <param name="operations">The operations to apply.</param>
    /// <returns><see langword="true"/> when the host matched the model after every operation.</returns>
    private static bool FollowsTwoCellModel(SyncHost host, List<(int Kind, int Index)> operations)
    {
        var model = new TwoCellModel();

        foreach (var (operation, index) in operations)
        {
            if (!ApplyOperation(host, model, operation, ValueAt(index))
                || !model.Matches(host.GetViewModel(), host.GetDataContext()))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Applies one operation to the host and the model.</summary>
    /// <param name="host">The host under test.</param>
    /// <param name="model">The model that mirrors the host.</param>
    /// <param name="operation">The operation kind.</param>
    /// <param name="value">The value the operation sets.</param>
    /// <returns><see langword="false"/> when a typed host did not reject a value of the wrong type.</returns>
    private static bool ApplyOperation(SyncHost host, TwoCellModel model, int operation, object? value)
    {
        if (operation == OpSetDataContext)
        {
            host.SetDataContext(value);
            model.DataContextSet(value, value is null or Node);
            return true;
        }

        if (value is not (null or Node))
        {
            return operation != OpSetViewForViewModel || ThrowsInvalidCast(host.SetViewForViewModel, value);
        }

        if (operation == OpSetTypedViewModel)
        {
            host.SetTypedViewModel(value);
        }
        else
        {
            host.SetViewForViewModel(value);
        }

        _ = model.ViewModelSet(value);
        return true;
    }

    /// <summary>Determines whether setting a value throws an invalid cast exception.</summary>
    /// <param name="setter">The setter to call.</param>
    /// <param name="value">The value to set.</param>
    /// <returns><see langword="true"/> when an <see cref="InvalidCastException"/> was thrown.</returns>
    private static bool ThrowsInvalidCast(Action<object?> setter, object? value)
    {
        try
        {
            setter(value);
        }
        catch (InvalidCastException)
        {
            return true;
        }

        return false;
    }

    /// <summary>The expected view model and data context, which stay coupled only while they are the same reference.</summary>
    private sealed class TwoCellModel
    {
        /// <summary>Gets the expected view model.</summary>
        public object? ViewModel { get; private set; }

        /// <summary>Gets the expected data context.</summary>
        public object? DataContext { get; private set; }

        /// <summary>Applies a data context change, which updates the view model only when coupled and accepted.</summary>
        /// <param name="value">The new data context.</param>
        /// <param name="accepted">Whether the host accepts the value as a view model.</param>
        public void DataContextSet(object? value, bool accepted)
        {
            if (ReferenceEquals(DataContext, value))
            {
                return;
            }

            var follows = ReferenceEquals(DataContext, ViewModel) && accepted;
            DataContext = value;
            ViewModel = follows ? value : ViewModel;
        }

        /// <summary>Applies a view model change, which updates the data context only when coupled.</summary>
        /// <param name="value">The new view model.</param>
        /// <returns><see langword="true"/> when the data context was updated too.</returns>
        public bool ViewModelSet(object? value)
        {
            if (ReferenceEquals(ViewModel, value))
            {
                return false;
            }

            var coupled = ReferenceEquals(DataContext, ViewModel);
            DataContext = coupled ? value : DataContext;
            ViewModel = value;
            return coupled;
        }

        /// <summary>Determines whether the observed values are the expected references.</summary>
        /// <param name="viewModel">The observed view model.</param>
        /// <param name="dataContext">The observed data context.</param>
        /// <returns><see langword="true"/> when both match by reference.</returns>
        public bool Matches(object? viewModel, object? dataContext) =>
            ReferenceEquals(ViewModel, viewModel) && ReferenceEquals(DataContext, dataContext);
    }

    /// <summary>A view model type that typed hosts accept.</summary>
    private sealed class Node
    {
        /// <summary>Gets or sets a label that distinguishes instances.</summary>
        public int Tag { get; set; }
    }

    /// <summary>A type typed hosts must never accept as a view model.</summary>
    private sealed class Stranger
    {
        /// <summary>Gets or sets a label that distinguishes instances.</summary>
        public int Label { get; set; }
    }

    /// <summary>A typed user control.</summary>
    private sealed class NodeControl : ReactiveUserControl<Node>;

    /// <summary>A typed window.</summary>
    private sealed class NodeWindow : ReactiveWindow<Node>;

    /// <summary>A test control with an integer styled property.</summary>
    private sealed class TestControl : Control
    {
        /// <summary>The styled property for <see cref="IntProp"/>.</summary>
        public static readonly StyledProperty<int> IntPropProperty =
            AvaloniaProperty.Register<TestControl, int>(nameof(IntProp));

        /// <summary>Gets or sets the integer property value.</summary>
        public int IntProp
        {
            get => GetValue(IntPropProperty);
            set => SetValue(IntPropProperty, value);
        }
    }

    /// <summary>A routable view model.</summary>
    private sealed class Routable : ReactiveObject, ReactiveIRoutableViewModel
    {
        /// <summary>Gets the URL path segment.</summary>
        public string? UrlPathSegment => "route";

        /// <summary>Gets the host screen.</summary>
        public ReactiveIScreen HostScreen { get; } = new Screen();
    }

    /// <summary>A screen that owns a router.</summary>
    private sealed class Screen : ReactiveObject, ReactiveIScreen
    {
        /// <summary>Gets the routing state.</summary>
        public ReactiveRoutingState Router { get; } = new();
    }

    /// <summary>A view that records the view model it was given.</summary>
    private sealed class ModelView : UserControl, IViewFor
    {
        /// <inheritdoc/>
        public object? ViewModel { get; set; }
    }

    /// <summary>A locator that maps every routable view model to a new view.</summary>
    private sealed class ModelLocator : IViewLocator
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        IViewFor? IViewLocator.ResolveView<TViewModel>(TViewModel viewModel, string? contract) =>
            Resolve(viewModel);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        IViewFor? IViewLocator.ResolveView(object? viewModel, string? contract) =>
            Resolve(viewModel);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Test locator implementation mirrors the runtime-type service lookup.")]
        IViewFor? IViewLocator.ResolveViewUnsafe(object? viewModel, string? contract) =>
            ((IViewLocator)this).ResolveView(viewModel, contract);

        /// <summary>Creates a view for a routable view model.</summary>
        /// <param name="viewModel">The view model.</param>
        /// <returns>A new view, or null for other view models.</returns>
        private static ModelView? Resolve(object? viewModel) => viewModel is Routable ? new() : null;
    }

    /// <summary>A RoutedViewHost in a shown window together with the model that predicts its content.</summary>
    private sealed class RoutedScenario : IDisposable
    {
        /// <summary>The default content shown when nothing is resolved.</summary>
        private const string DefaultContentValue = "default";

        /// <summary>The router operation that navigates back.</summary>
        private const int RouterBack = 1;

        /// <summary>The router operation that resets the stack to a view model.</summary>
        private const int RouterReset = 2;

        /// <summary>The router operation that replaces the router.</summary>
        private const int RouterReplace = 3;

        /// <summary>The router choice that clears the router.</summary>
        private const int RouterNone = 0;

        /// <summary>The router choice that assigns a fresh empty router.</summary>
        private const int RouterFresh = 1;

        /// <summary>The number of router choices.</summary>
        private const int RouterChoiceCount = 3;

        /// <summary>The routable view models the scenario navigates to.</summary>
        private static readonly Routable[] _routables = [new(), new(), new()];

        /// <summary>The host under test.</summary>
        private readonly RoutedViewHost _host;

        /// <summary>The window that holds the host while it is attached.</summary>
        private readonly Window _window;

        /// <summary>Whether the host is currently in the visual tree.</summary>
        private bool _attached = true;

        /// <summary>The view model the host showed the last time it was attached, or null for the default content.</summary>
        private object? _shown;

        /// <summary>Initializes a new instance of the <see cref="RoutedScenario"/> class.</summary>
        public RoutedScenario()
        {
            _host = new() { DefaultContent = DefaultContentValue, ViewLocator = new ModelLocator(), Router = new() };
            _window = new() { Content = _host };
            _window.Show();
        }

        /// <summary>Applies one operation and updates the model.</summary>
        /// <param name="kind">The operation kind.</param>
        /// <param name="index">The index that picks the operand.</param>
        public void Apply(int kind, int index)
        {
            switch (kind)
            {
                case RouterNavigate:
                {
                    _ = _host.Router?.Navigate.Execute(RoutableAt(index)).Subscribe();
                    break;
                }

                case RouterBack:
                {
                    NavigateBack();
                    break;
                }

                case RouterReset:
                {
                    _ = _host.Router?.NavigateAndReset.Execute(RoutableAt(index)).Subscribe();
                    break;
                }

                case RouterReplace:
                {
                    _host.Router = CreateRouter(index);
                    break;
                }

                default:
                {
                    Toggle();
                    break;
                }
            }

            if (_attached)
            {
                _shown = CurrentTop();
            }
        }

        /// <summary>Determines whether the host content matches what the model last predicted.</summary>
        /// <returns><see langword="true"/> when the content matches.</returns>
        public bool ContentMatches() =>
            _shown is null
                ? Equals(_host.Content, DefaultContentValue)
                : _host.Content is ModelView view && ReferenceEquals(view.ViewModel, _shown) && ReferenceEquals(view.DataContext, _shown);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => _window.Close();

        /// <summary>Gets a routable view model from the pool for an index.</summary>
        /// <param name="index">The index.</param>
        /// <returns>A pooled routable view model.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Routable RoutableAt(int index) => _routables[index % _routables.Length];

        /// <summary>Creates the router a replace operation assigns.</summary>
        /// <param name="index">The index that picks none, fresh or pre-populated.</param>
        /// <returns>The router, or null to clear it.</returns>
        private static ReactiveRoutingState? CreateRouter(int index)
        {
            var choice = index % RouterChoiceCount;
            if (choice == RouterNone)
            {
                return null;
            }

            var router = new ReactiveRoutingState();
            if (choice != RouterFresh)
            {
                _ = router.Navigate.Execute(RoutableAt(index)).Subscribe();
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

        /// <summary>Moves the host out of or back into the visual tree.</summary>
        private void Toggle()
        {
            _attached = !_attached;
            _window.Content = _attached ? _host : null;
        }

        /// <summary>Gets the view model on top of the current router's stack, when it maps to a view.</summary>
        /// <returns>The top view model, or null when there is no router or the stack is empty.</returns>
        private object? CurrentTop()
        {
            var stack = _host.Router?.NavigationStack;
            return stack is { Count: > 0 } ? stack[^1] : null;
        }
    }

    /// <summary>A reactive view seen through delegates so one model can drive both host kinds.</summary>
    /// <param name="GetViewModel">Reads the view model.</param>
    /// <param name="SetTypedViewModel">Sets the view model through the typed property.</param>
    /// <param name="SetViewForViewModel">Sets the view model through the untyped interface.</param>
    /// <param name="GetDataContext">Reads the data context.</param>
    /// <param name="SetDataContext">Sets the data context.</param>
    private sealed record SyncHost(
        Func<object?> GetViewModel,
        Action<object?> SetTypedViewModel,
        Action<object?> SetViewForViewModel,
        Func<object?> GetDataContext,
        Action<object?> SetDataContext);
}
