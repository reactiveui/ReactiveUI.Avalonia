// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Avalonia;
using Avalonia.Data;
using CsCheck;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Property tests for the property signal, checked against simple models.</summary>
public partial class AvaloniaObjectReactiveExtensionsBehaviorTests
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

    /// <summary>The largest operation code in the subscription model, where zero subscribes.</summary>
    private const int MaxSubscriptionOperation = 5;

    /// <summary>The binding priorities the differential test draws from.</summary>
    private static readonly BindingPriority[] _priorities =
    [
        BindingPriority.LocalValue,
        BindingPriority.Style,
        BindingPriority.Template,
        BindingPriority.Animation,
        BindingPriority.StyleTrigger,
    ];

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
                using var subscription = subject.SubscribeSafe(observed.Add, static error => throw error);

                var propertyTracksPushes = true;
                foreach (var value in pushes)
                {
                    subject.OnNext(value);
                    propertyTracksPushes &= control.IntProp == value;
                }

                return propertyTracksPushes && observed.SequenceEqual(ExpectedSequence(0, pushes));
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that the untyped and typed signals observe the same sequence for the same pushes.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetSubject_Untyped_ObservesSameSequenceAsTyped(CancellationToken cancellationToken) =>
        await Assert.That(() => _pushesGen.Sample(
            pushes =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var typedControl = new TestControl();
                var untypedControl = new TestControl();
                var typedObserved = new List<int>();
                var untypedObserved = new List<object?>();
                var typed = typedControl.GetSubject(TestControl.IntPropProperty);
                var untyped = untypedControl.GetSubject((AvaloniaProperty)TestControl.IntPropProperty);
                using var typedSubscription = typed.SubscribeSafe(typedObserved.Add, static error => throw error);
                using var untypedSubscription = untyped.SubscribeSafe(untypedObserved.Add, static error => throw error);

                foreach (var value in pushes)
                {
                    typed.OnNext(value);
                    untyped.OnNext(value);
                }

                return untypedObserved.Cast<int>().SequenceEqual(typedObserved) && untypedControl.IntProp == typedControl.IntProp;
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that null and empty strings round trip through the signal in order.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetSubject_Strings_RoundTripIncludingNullAndEmpty(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, MaxPushed].Select(Gen.String[0, 3], PickString).List[0, MaxSequence].Sample(
            pushes =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var control = new TestControl();
                var observed = new List<string?>();
                var subject = control.GetSubject(TestControl.StringPropProperty);
                using var subscription = subject.SubscribeSafe(observed.Add, static error => throw error);

                var propertyTracksPushes = true;
                foreach (var value in pushes)
                {
                    subject.OnNext(value);
                    propertyTracksPushes &= string.Equals(control.StringProp, value, StringComparison.Ordinal);
                }

                return propertyTracksPushes && observed.SequenceEqual(ExpectedSequence(null, pushes));
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that only entries with a value write to the property in the binding signal.</summary>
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

    /// <summary>Verifies that HasObservers equals the live subscription count, even when a subscription is disposed twice.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetSubject_HasObservers_MatchesLiveSubscriptionCount(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, MaxSubscriptionOperation].List[0, MaxSequence].Sample(
            operations =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var subject = new TestControl().GetSubject(TestControl.IntPropProperty);
                var subscriptions = new List<IDisposable>();
                var live = new List<bool>();

                foreach (var operation in operations)
                {
                    if (operation == 0)
                    {
                        subscriptions.Add(subject.SubscribeSafe(static _ => { }, static error => throw error));
                        live.Add(true);
                    }
                    else if (subscriptions.Count > 0)
                    {
                        var index = operation % subscriptions.Count;
                        subscriptions[index].Dispose();
                        live[index] = false;
                    }

                    if (subject.HasObservers != live.Contains(true))
                    {
                        return false;
                    }
                }

                return true;
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that a completed or disposed signal ignores later pushes.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetSubject_AfterCompletedOrDisposed_IgnoresPushes(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Bool.Select(_pushesGen).Select(_pushesGen).Sample(
            sample =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var ((dispose, before), after) = sample;
                var control = new TestControl();
                var subject = control.GetSubject(TestControl.IntPropProperty);
                var notDisposedYet = !subject.IsDisposed;

                foreach (var value in before)
                {
                    subject.OnNext(value);
                }

                var frozen = control.IntProp;
                if (dispose)
                {
                    subject.Dispose();
                }
                else
                {
                    subject.OnCompleted();
                }

                foreach (var value in after)
                {
                    subject.OnNext(value);
                }

                return notDisposedYet && subject.IsDisposed && control.IntProp == frozen;
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that OnError rethrows the same instance and OnError with null does not throw.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetSubject_OnError_RethrowsSameInstanceAndToleratesNull(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.String[0, 8].Sample(
            message =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var control = new TestControl();
                var failing = control.GetSubject(TestControl.IntPropProperty);
                var error = new InvalidOperationException(message);
                var thrown = Capture(() => failing.OnError(error));

                var tolerant = control.GetSubject(TestControl.IntPropProperty);
                var nullThrown = Capture(() => tolerant.OnError(null!));

                return ReferenceEquals(thrown, error) && failing.IsDisposed && nullThrown is null && tolerant.IsDisposed;
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that pushing at a priority matches setting the value directly at that priority.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetSubject_AtPriority_MatchesDirectSetValue(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, _priorities.Length - 1].Select(_pushedGen).List[0, MaxSequence].Sample(
            steps =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var viaSignal = new TestControl();
                var direct = new TestControl();
                var keepAlive = new List<IDisposable?>();

                foreach (var (priorityIndex, value) in steps)
                {
                    var priority = _priorities[priorityIndex];
                    viaSignal.GetSubject(TestControl.IntPropProperty, priority).OnNext(value);
                    keepAlive.Add(direct.SetValue(TestControl.IntPropProperty, value, priority));
                    if (viaSignal.IntProp != direct.IntProp)
                    {
                        return false;
                    }
                }

                return true;
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Builds the expected observed sequence: the initial value then the pushes without consecutive duplicates.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="initial">The initial property value.</param>
    /// <param name="pushes">The pushed values.</param>
    /// <returns>The expected sequence.</returns>
    private static List<T> ExpectedSequence<T>(T initial, List<T> pushes)
    {
        var expected = new List<T> { initial };
        foreach (var value in pushes)
        {
            if (!EqualityComparer<T>.Default.Equals(expected[^1], value))
            {
                expected.Add(value);
            }
        }

        return expected;
    }

    /// <summary>Picks null, the empty string or the generated text from a kind.</summary>
    /// <param name="kind">The kind from zero to the largest pushed value.</param>
    /// <param name="text">The generated text.</param>
    /// <returns>The chosen string.</returns>
    private static string? PickString(int kind, string text) => kind switch
    {
        0 => null,
        1 => string.Empty,
        _ => text,
    };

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
}
