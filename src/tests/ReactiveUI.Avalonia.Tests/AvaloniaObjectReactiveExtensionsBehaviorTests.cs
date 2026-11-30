// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Tests for AvaloniaObjectReactiveExtensions GetSubject and GetBindingSubject behavior.</summary>
public partial class AvaloniaObjectReactiveExtensionsBehaviorTests
{
    /// <summary>The value used by the untyped subject round-trip test.</summary>
    private const int UntypedSubjectValue = 42;

    /// <summary>The value used by the generic subject round-trip test.</summary>
    private const int GenericSubjectValue = 7;

    /// <summary>The value used by the untyped binding-subject test.</summary>
    private const int UntypedBindingValue = 99;

    /// <summary>The value used by the generic binding-subject test.</summary>
    private const int GenericBindingValue = 5;

    /// <summary>The ignored value supplied after signal completion.</summary>
    private const int IgnoredPostCompletionValue = 123;

    /// <summary>Verifies that GetSubject with an untyped AvaloniaProperty writes and observes values.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetSubject_ObjectRoundtrip_WritesAndObserves()
    {
        var ctrl = new TestControl();
        var subject = ctrl.GetSubject((AvaloniaProperty)TestControl.IntPropProperty);
        object? observed = null;
        using var sub = subject.SubscribeSafe(v => observed = v, static error => throw error);

        subject.OnNext(UntypedSubjectValue);

        await Assert.That(ctrl.IntProp).IsEqualTo(UntypedSubjectValue);
        await Assert.That(observed).IsEqualTo(UntypedSubjectValue);
    }

    /// <summary>Verifies that GetSubject with a generic StyledProperty writes and observes values.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetSubject_GenericRoundtrip_WritesAndObserves()
    {
        var ctrl = new TestControl();
        var subject = ctrl.GetSubject(TestControl.IntPropProperty);
        int? observed = null;
        using var sub = subject.SubscribeSafe(v => observed = v, static error => throw error);

        subject.OnNext(GenericSubjectValue);

        await Assert.That(ctrl.IntProp).IsEqualTo(GenericSubjectValue);
        await Assert.That(observed).IsEqualTo(GenericSubjectValue);
    }

    /// <summary>Verifies that GetBindingSubject with an untyped AvaloniaProperty only writes on HasValue.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetBindingSubject_ObjectRoundtrip_WritesOnlyOnHasValue()
    {
        var ctrl = new TestControl();
        var subject = ctrl.GetBindingSubject((AvaloniaProperty)TestControl.IntPropProperty);
        BindingValue<object?>? observed = null;
        using var sub = subject.SubscribeSafe(v => observed = v, static error => throw error);

        subject.OnNext(BindingValue<object?>.DoNothing);
        await Assert.That(ctrl.IntProp).IsEqualTo(default(int));

        subject.OnNext(new(UntypedBindingValue));
        await Assert.That(ctrl.IntProp).IsEqualTo(UntypedBindingValue);
        await Assert.That(observed!.HasValue).IsTrue();
    }

    /// <summary>Verifies that GetBindingSubject with a generic StyledProperty only writes on HasValue.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetBindingSubject_GenericRoundtrip_WritesOnlyOnHasValue()
    {
        var ctrl = new TestControl();
        var subject = ctrl.GetBindingSubject(TestControl.IntPropProperty);
        BindingValue<int>? observed = null;
        using var sub = subject.SubscribeSafe(v => observed = v, static error => throw error);

        subject.OnNext(BindingValue<int>.DoNothing);
        await Assert.That(ctrl.IntProp).IsEqualTo(default(int));

        subject.OnNext(new(GenericBindingValue));
        await Assert.That(ctrl.IntProp).IsEqualTo(GenericBindingValue);
        await Assert.That(observed!.HasValue).IsTrue();
    }

    /// <summary>Verifies signal observer count and disposal state transitions.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetSubject_SignalTracksObserversAndDisposedState()
    {
        var ctrl = new TestControl();
        var subject = ctrl.GetSubject(TestControl.IntPropProperty);

        await Assert.That(subject.HasObservers).IsFalse();
        await Assert.That(subject.IsDisposed).IsFalse();

        using (subject.SubscribeSafe(static _ => { }, static error => throw error))
        {
            await Assert.That(subject.HasObservers).IsTrue();
        }

        await Assert.That(subject.HasObservers).IsFalse();

        subject.OnCompleted();
        subject.OnNext(IgnoredPostCompletionValue);

        await Assert.That(subject.IsDisposed).IsTrue();
        await Assert.That(ctrl.IntProp).IsEqualTo(default(int));
    }

    /// <summary>Verifies that disposing the signal marks it as disposed.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetSubject_SignalDispose_SetsDisposed()
    {
        var ctrl = new TestControl();
        var subject = ctrl.GetSubject(TestControl.IntPropProperty);

        subject.Dispose();

        await Assert.That(subject.IsDisposed).IsTrue();
    }

    /// <summary>Verifies signal error handling for null and non-null errors.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetSubject_SignalOnErrorSetsDisposedAndThrowsNonNullError()
    {
        var ctrl = new TestControl();
        var nullErrorSubject = ctrl.GetSubject(TestControl.IntPropProperty);

        nullErrorSubject.OnError(null!);

        await Assert.That(nullErrorSubject.IsDisposed).IsTrue();

        var errorSubject = ctrl.GetSubject(TestControl.IntPropProperty);

        await Assert.That(() => errorSubject.OnError(new InvalidOperationException("expected"))).ThrowsExactly<InvalidOperationException>();
        await Assert.That(errorSubject.IsDisposed).IsTrue();
    }

    /// <summary>Verifies observer count is restored when subscribing to the backing observable throws.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetSubject_WhenSubscribeThrows_RestoresObserverCount()
    {
        var subject = CreateThrowingSignal();

        await Assert.That(() => subject.SubscribeSafe(static _ => { }, static error => throw error)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(subject.HasObservers).IsFalse();
    }

    /// <summary>Creates an AvaloniaPropertySignal backed by a throwing observable.</summary>
    /// <returns>The created signal.</returns>
    private static AvaloniaObjectReactiveExtensions.AvaloniaPropertySignal<int> CreateThrowingSignal() =>
        new(static _ => { }, new ThrowingObservable());

    /// <summary>An observable that throws when subscribed.</summary>
    private sealed class ThrowingObservable : IObservable<int>
    {
        /// <inheritdoc/>
        public IDisposable Subscribe(IObserver<int> observer) =>
            throw new InvalidOperationException("expected");
    }

    /// <summary>A test control with an integer styled property.</summary>
    private sealed class TestControl : Control
    {
        /// <summary>The styled property for <see cref="IntProp"/>.</summary>
        public static readonly StyledProperty<int> IntPropProperty =
            AvaloniaProperty.Register<TestControl, int>(nameof(IntProp));

        /// <summary>The styled property for <see cref="StringProp"/>.</summary>
        public static readonly StyledProperty<string?> StringPropProperty =
            AvaloniaProperty.Register<TestControl, string?>(nameof(StringProp));

        /// <summary>Gets or sets the string property value.</summary>
        public string? StringProp
        {
            get => GetValue(StringPropProperty);
            set => SetValue(StringPropProperty, value);
        }

        /// <summary>Gets or sets the integer property value.</summary>
        public int IntProp
        {
            get => GetValue(IntPropProperty);
            set => SetValue(IntPropProperty, value);
        }
    }
}
