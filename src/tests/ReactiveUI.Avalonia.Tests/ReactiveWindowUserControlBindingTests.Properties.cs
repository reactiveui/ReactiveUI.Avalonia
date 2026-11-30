// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Avalonia.Controls;
using CsCheck;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Property tests for the view model and data context sync, checked against a two-cell model.</summary>
public partial class ReactiveWindowUserControlBindingTests
{
    /// <summary>The operation that sets the view model through the typed property.</summary>
    private const int OpSetTypedViewModel = 0;

    /// <summary>The operation that sets the data context.</summary>
    private const int OpSetDataContext = 1;

    /// <summary>The operation that sets the view model through the untyped IViewFor interface.</summary>
    private const int OpSetViewForViewModel = 2;

    /// <summary>The index of the null entry in the value pool.</summary>
    private const int NullIndex = 6;

    /// <summary>The host kind of a typed user control.</summary>
    private const int NodeControlKind = 0;

    /// <summary>The host kind of a typed window.</summary>
    private const int NodeWindowKind = 1;

    /// <summary>The host kind of a non-generic user control.</summary>
    private const int ObjectControlKind = 2;

    /// <summary>The first host kind that applies a predicate, which is also the number of base kinds.</summary>
    private const int PredicateKindStart = 4;

    /// <summary>The number of node entries at the start of the value pool.</summary>
    private const int NodeCount = 4;

    /// <summary>The number of host kinds the generators choose between.</summary>
    private const int HostKindCount = 8;

    /// <summary>The longest random operation sequence.</summary>
    private const int MaxOperations = 24;

    /// <summary>The non-null values the generators draw from: four nodes then two unrelated objects.</summary>
    private static readonly object[] _pool =
    [
        new Node(0),
        new Node(1),
        new SubNode(2),
        new SubNode(3),
        new Stranger(),
        new Stranger(),
    ];

    /// <summary>Generates one random operation as a kind and a pool index.</summary>
    private static readonly Gen<(int Kind, int Index)> _operationGen = Gen.Int[0, 2].Select(Gen.Int[0, NullIndex]);

    /// <summary>Generates a random operation sequence.</summary>
    private static readonly Gen<List<(int Kind, int Index)>> _operationsGen = _operationGen.List[0, MaxOperations];

    /// <summary>Verifies that every host kind follows the two-cell model after each random operation.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task SyncHosts_FollowTwoCellModel_ForRandomOperations(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, HostKindCount - 1].Select(Gen.Int[0, 127]).Select(_operationsGen).Sample(
            sample =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var ((kind, mask), operations) = sample;
                return FollowsTwoCellModel(CreateHost(kind, mask), operations);
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that a wrong-typed data context never reaches a typed view model and that a bad cast changes nothing.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task TypedHosts_NeverExposeWrongTypedViewModel_AndRejectBadCastsAtomically(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, 1].Select(_operationsGen).Sample(
            sample =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (kind, operations) = sample;
                return RejectsBadCastsAtomically(CreateHost(kind, 0), operations);
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that a decoupled view model and data context stay apart until they are equal again.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task TypedHosts_DecoupledState_DoesNotSyncUntilEqualAgain(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, 1].Select(Gen.Int[0, NodeCount - 1].List[1, 8]).Sample(
            sample =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (kind, nodeIndexes) = sample;
                return StaysDecoupledUntilEqual(CreateHost(kind, 0), nodeIndexes);
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that an inherited data context follows the same rule as an assigned one.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task UserControl_InheritedDataContext_FollowsTwoCellModel(CancellationToken cancellationToken) =>
        await Assert.That(() => _operationsGen.Sample(
            operations =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return InheritedContextFollowsModel(operations);
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that IsViewModelOrNull matches a null or type check for mixed values.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task IsViewModelOrNull_MatchesNullOrTypeCheck_ForMixedValues(CancellationToken cancellationToken)
    {
        object?[] mixed = [null, "text", 5, 1.5, _pool[0], _pool[2], _pool[4], new List<int>()];
        var gen = Gen.Int[0, mixed.Length - 1];

        await gen.SampleAsync(
            async index =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var value = mixed[index];

                await Assert.That(ViewModelPropertySync.IsViewModelOrNull<Node>(value)).IsEqualTo(value is null or Node);
                await Assert.That(ViewModelPropertySync.IsViewModelOrNull<SubNode>(value)).IsEqualTo(value is null or SubNode);
            });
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
            model.DataContextSet(value, host.IsValid(value));
            return true;
        }

        if (host.Typed && value is not (null or Node))
        {
            return operation != OpSetViewForViewModel || ThrowsInvalidCast(host.SetViewForViewModel, value);
        }

        host.SetViewModel(operation, value);
        _ = model.ViewModelSet(value);
        return true;
    }

    /// <summary>Applies random values to a typed host and checks bad casts change nothing and the view model keeps its type.</summary>
    /// <param name="host">The typed host under test.</param>
    /// <param name="operations">The operations whose pool indexes pick the values.</param>
    /// <returns><see langword="true"/> when every invariant held.</returns>
    private static bool RejectsBadCastsAtomically(SyncHost host, List<(int Kind, int Index)> operations)
    {
        foreach (var (_, index) in operations)
        {
            var value = ValueAt(index);
            var beforeViewModel = host.GetViewModel();
            var beforeDataContext = host.GetDataContext();
            if (value is Stranger)
            {
                var rejected = ThrowsInvalidCast(host.SetViewForViewModel, value)
                    && ReferenceEquals(host.GetViewModel(), beforeViewModel)
                    && ReferenceEquals(host.GetDataContext(), beforeDataContext);
                if (!rejected)
                {
                    return false;
                }

                host.SetDataContext(value);
            }
            else
            {
                host.SetViewForViewModel(value);
            }

            if (host.GetViewModel() is not (null or Node))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks that a view model change leaves a different data context alone until the two are equal again.</summary>
    /// <param name="host">The typed host under test.</param>
    /// <param name="nodeIndexes">The pool indexes of the nodes to assign as the view model.</param>
    /// <returns><see langword="true"/> when the data context stayed put and later resynced.</returns>
    private static bool StaysDecoupledUntilEqual(SyncHost host, List<int> nodeIndexes)
    {
        var stranger = _pool[NodeCount];
        host.SetDataContext(stranger);

        foreach (var index in nodeIndexes)
        {
            host.SetTypedViewModel(_pool[index]);
            if (!ReferenceEquals(host.GetDataContext(), stranger))
            {
                return false;
            }
        }

        host.SetDataContext(host.GetViewModel());
        host.SetTypedViewModel(null);

        return host.GetDataContext() is null;
    }

    /// <summary>Applies random operations to a control under a parent and compares it with the two-cell model.</summary>
    /// <param name="operations">The operations to apply, where data context operations target the parent.</param>
    /// <returns><see langword="true"/> when the control matched the model after every operation.</returns>
    private static bool InheritedContextFollowsModel(List<(int Kind, int Index)> operations)
    {
        var child = new NodeControl();
        var parent = new ContentControl { Content = child };
        var model = new TwoCellModel();
        var inherited = true;

        foreach (var (operation, index) in operations)
        {
            var value = ValueAt(index);
            if (operation == OpSetDataContext)
            {
                parent.DataContext = value;
                if (inherited)
                {
                    model.DataContextSet(value, value is null or Node);
                }
            }
            else if (value is null or Node)
            {
                child.ViewModel = (Node?)value;

                // A coupled view model change writes a local data context, which stops inheritance.
                inherited &= !model.ViewModelSet(value);
            }

            if (!model.Matches(child.ViewModel, child.DataContext))
            {
                return false;
            }
        }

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

    /// <summary>Gets the pool value for an index, where the null index yields null.</summary>
    /// <param name="index">The pool index.</param>
    /// <returns>The pooled value or null.</returns>
    private static object? ValueAt(int index) => index == NullIndex ? null : _pool[index];

    /// <summary>Creates one of the eight host kinds with a predicate derived from the mask.</summary>
    /// <param name="kind">The host kind from zero to seven.</param>
    /// <param name="mask">The bit mask selecting which pool values and null the predicate accepts.</param>
    /// <returns>The host adapter.</returns>
    private static SyncHost CreateHost(int kind, int mask)
    {
        Func<object?, bool>? accepts = kind >= PredicateKindStart
            ? value => (mask & (1 << (value is null ? NullIndex : Array.IndexOf(_pool, value)))) != 0
            : null;

        return (kind % PredicateKindStart) switch
        {
            NodeControlKind => CreateNodeControlHost(accepts),
            NodeWindowKind => CreateNodeWindowHost(accepts),
            ObjectControlKind => CreateObjectControlHost(accepts),
            _ => CreateObjectWindowHost(accepts),
        };
    }

    /// <summary>Creates the adapter for a typed user control.</summary>
    /// <param name="accepts">The optional view model predicate.</param>
    /// <returns>The host adapter.</returns>
    private static SyncHost CreateNodeControlHost(Func<object?, bool>? accepts)
    {
        var control = new NodeControl { Accepts = accepts };
        return new(
            true,
            accepts,
            () => control.ViewModel,
            value => control.ViewModel = (Node?)value,
            value => ((IViewFor)control).ViewModel = value,
            () => control.DataContext,
            value => control.DataContext = value);
    }

    /// <summary>Creates the adapter for a typed window.</summary>
    /// <param name="accepts">The optional view model predicate.</param>
    /// <returns>The host adapter.</returns>
    private static SyncHost CreateNodeWindowHost(Func<object?, bool>? accepts)
    {
        var window = new NodeWindow { Accepts = accepts };
        return new(
            true,
            accepts,
            () => window.ViewModel,
            value => window.ViewModel = (Node?)value,
            value => ((IViewFor)window).ViewModel = value,
            () => window.DataContext,
            value => window.DataContext = value);
    }

    /// <summary>Creates the adapter for a non-generic user control.</summary>
    /// <param name="accepts">The optional view model predicate.</param>
    /// <returns>The host adapter.</returns>
    private static SyncHost CreateObjectControlHost(Func<object?, bool>? accepts)
    {
        var control = new ObjectControl { Accepts = accepts };
        return new(
            false,
            accepts,
            () => ((IViewFor)control).ViewModel,
            value => ((IViewFor)control).ViewModel = value,
            value => ((IViewFor)control).ViewModel = value,
            () => control.DataContext,
            value => control.DataContext = value);
    }

    /// <summary>Creates the adapter for a non-generic window.</summary>
    /// <param name="accepts">The optional view model predicate.</param>
    /// <returns>The host adapter.</returns>
    private static SyncHost CreateObjectWindowHost(Func<object?, bool>? accepts)
    {
        var window = new ObjectWindow { Accepts = accepts };
        return new(
            false,
            accepts,
            () => ((IViewFor)window).ViewModel,
            value => ((IViewFor)window).ViewModel = value,
            value => ((IViewFor)window).ViewModel = value,
            () => window.DataContext,
            value => window.DataContext = value);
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
    /// <param name="tag">A label for the node.</param>
    private class Node(int tag)
    {
        /// <summary>Gets the label of the node.</summary>
        public int Tag { get; } = tag;
    }

    /// <summary>A node subclass that typed hosts also accept.</summary>
    /// <param name="tag">A label for the node.</param>
    private sealed class SubNode(int tag) : Node(tag);

    /// <summary>A type typed hosts must never accept as a view model.</summary>
    private sealed class Stranger
    {
        /// <summary>Gets the label of the stranger.</summary>
        public int Label { get; init; }
    }

    /// <summary>A typed user control with an optional narrowing predicate.</summary>
    private sealed class NodeControl : ReactiveUserControl<Node>
    {
        /// <summary>Gets or sets the optional predicate that narrows the accepted view models.</summary>
        public Func<object?, bool>? Accepts { get; set; }

        /// <inheritdoc/>
        protected override bool IsValidViewModelValue(object? value) =>
            base.IsValidViewModelValue(value) && (Accepts is null || Accepts(value));
    }

    /// <summary>A typed window with an optional narrowing predicate.</summary>
    private sealed class NodeWindow : ReactiveWindow<Node>
    {
        /// <summary>Gets or sets the optional predicate that narrows the accepted view models.</summary>
        public Func<object?, bool>? Accepts { get; set; }

        /// <inheritdoc/>
        protected override bool IsValidViewModelValue(object? value) =>
            base.IsValidViewModelValue(value) && (Accepts is null || Accepts(value));
    }

    /// <summary>A non-generic user control with an optional predicate.</summary>
    private sealed class ObjectControl : ReactiveUserControlBase
    {
        /// <summary>Gets or sets the optional predicate that decides which values become the view model.</summary>
        public Func<object?, bool>? Accepts { get; set; }

        /// <inheritdoc/>
        protected override bool IsValidViewModelValue(object? value) => Accepts is null || Accepts(value);
    }

    /// <summary>A non-generic window with an optional predicate.</summary>
    private sealed class ObjectWindow : ReactiveWindowBase
    {
        /// <summary>Gets or sets the optional predicate that decides which values become the view model.</summary>
        public Func<object?, bool>? Accepts { get; set; }

        /// <inheritdoc/>
        protected override bool IsValidViewModelValue(object? value) => Accepts is null || Accepts(value);
    }

    /// <summary>A reactive view seen through delegates so one model can drive every host kind.</summary>
    /// <param name="Typed">Whether the host has a typed view model that rejects other types.</param>
    /// <param name="Accepts">The optional view model predicate the host applies.</param>
    /// <param name="GetViewModel">Reads the view model.</param>
    /// <param name="SetTypedViewModel">Sets the view model through the typed property.</param>
    /// <param name="SetViewForViewModel">Sets the view model through IViewFor.</param>
    /// <param name="GetDataContext">Reads the data context.</param>
    /// <param name="SetDataContext">Sets the data context.</param>
    private sealed record SyncHost(
        bool Typed,
        Func<object?, bool>? Accepts,
        Func<object?> GetViewModel,
        Action<object?> SetTypedViewModel,
        Action<object?> SetViewForViewModel,
        Func<object?> GetDataContext,
        Action<object?> SetDataContext)
    {
        /// <summary>Determines whether the host would accept a data context value as its view model.</summary>
        /// <param name="value">The value to check.</param>
        /// <returns><see langword="true"/> when the host accepts the value.</returns>
        public bool IsValid(object? value) =>
            (!Typed || value is null or Node) && (Accepts is null || Accepts(value));

        /// <summary>Sets the view model through the typed property or the IViewFor interface.</summary>
        /// <param name="operation">The operation kind that picks the setter.</param>
        /// <param name="value">The value to set.</param>
        public void SetViewModel(int operation, object? value)
        {
            if (operation == OpSetTypedViewModel)
            {
                SetTypedViewModel(value);
                return;
            }

            SetViewForViewModel(value);
        }
    }
}
