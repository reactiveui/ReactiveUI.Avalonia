// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia.Controls.ApplicationLifetimes;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Tests saving state when a mobile or browser app goes to the background.</summary>
public class AutoSuspendHelperBackgroundTests
{
    /// <summary>Verifies that going to the background asks for one save and does not wait for it.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Background_Deactivation_Requests_Save_Without_Waiting()
    {
        var (activatable, proxy) = ActivatableLifetimeProxy.Create();
        using var helper = new AutoSuspendHelper(CreateSingleViewLifetime(), activatable);
        var saves = new List<IDisposable>();
        using var subscription = RxSuspension.SuspensionHost.ShouldPersistState.SubscribeSafe(saves.Add, static error => throw error);

        proxy.RaiseDeactivated(ActivationKind.Background);

        await Assert.That(saves.Count).IsEqualTo(1);
        saves[0].Dispose();
    }

    /// <summary>Verifies that returning from the background reports an unpause and does not save.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Background_Activation_Reports_Unpausing()
    {
        var (activatable, proxy) = ActivatableLifetimeProxy.Create();
        using var helper = new AutoSuspendHelper(CreateSingleViewLifetime(), activatable);
        var saves = 0;
        var unpauses = 0;
        using var saving = RxSuspension.SuspensionHost.ShouldPersistState.SubscribeSafe(_ => saves++, static error => throw error);
        using var unpausing = RxSuspension.SuspensionHost.IsUnpausing.SubscribeSafe(_ => unpauses++, static error => throw error);

        proxy.RaiseActivated(ActivationKind.Background);

        await Assert.That(unpauses).IsEqualTo(1);
        await Assert.That(saves).IsEqualTo(0);
    }

    /// <summary>Verifies that activations for other reasons, such as opening a link, are ignored.</summary>
    /// <param name="kind">The reason that is not about the background.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    [Arguments(ActivationKind.OpenUri)]
    [Arguments(ActivationKind.File)]
    [Arguments(ActivationKind.Reopen)]
    public async Task Other_Activation_Kinds_Are_Ignored(ActivationKind kind)
    {
        var (activatable, proxy) = ActivatableLifetimeProxy.Create();
        using var helper = new AutoSuspendHelper(CreateSingleViewLifetime(), activatable);
        var signals = 0;
        using var saving = RxSuspension.SuspensionHost.ShouldPersistState.SubscribeSafe(_ => signals++, static error => throw error);
        using var unpausing = RxSuspension.SuspensionHost.IsUnpausing.SubscribeSafe(_ => signals++, static error => throw error);

        proxy.RaiseActivated(kind);
        proxy.RaiseDeactivated(kind);

        await Assert.That(signals).IsEqualTo(0);
    }

    /// <summary>Verifies that a desktop app saves on exit only, even when the platform reports background changes.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Controlled_Lifetime_Does_Not_Use_Background_Events()
    {
        var (activatable, proxy) = ActivatableLifetimeProxy.Create();
        using var helper = new AutoSuspendHelper(new ClassicDesktopStyleApplicationLifetime(), activatable);

        await Assert.That(proxy.HasHandlers).IsFalse();
    }

    /// <summary>Verifies that disposal stops listening to the platform.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Dispose_Stops_Listening()
    {
        var (activatable, proxy) = ActivatableLifetimeProxy.Create();
        var helper = new AutoSuspendHelper(CreateSingleViewLifetime(), activatable);
        await Assert.That(proxy.HasHandlers).IsTrue();

        helper.Dispose();

        await Assert.That(proxy.HasHandlers).IsFalse();
    }

    /// <summary>Verifies that a single-view app without background events is still reported as unsupported.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task Single_View_Without_Background_Events_Throws() =>
        await Assert.That(static () => new AutoSuspendHelper(CreateSingleViewLifetime(), null)).ThrowsExactly<NotSupportedException>();

    /// <summary>Creates a lifetime that has no exit event.</summary>
    /// <returns>The lifetime.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ISingleViewApplicationLifetime CreateSingleViewLifetime() =>
        DispatchProxy.Create<ISingleViewApplicationLifetime, EmptyProxy>();

    /// <summary>Answers every call with null.</summary>
    [System.Diagnostics.DebuggerDisplay("EmptyProxy")]
    public class EmptyProxy : DispatchProxy
    {
        /// <inheritdoc/>
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => null;
    }
}
