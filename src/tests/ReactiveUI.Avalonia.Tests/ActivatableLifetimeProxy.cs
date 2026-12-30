// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia.Controls.ApplicationLifetimes;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Stands in for the platform's background events, which client code cannot implement directly.</summary>
[System.Diagnostics.DebuggerDisplay("ActivatableLifetimeProxy: {HasHandlers}")]
public class ActivatableLifetimeProxy : DispatchProxy
{
    /// <summary>The handlers of the activated event.</summary>
    private EventHandler<ActivatedEventArgs>? _activated;

    /// <summary>The handlers of the deactivated event.</summary>
    private EventHandler<ActivatedEventArgs>? _deactivated;

    /// <summary>Gets a value indicating whether anything listens to either event.</summary>
    public bool HasHandlers => _activated is not null || _deactivated is not null;

    /// <summary>Creates a lifetime and the proxy that raises its events.</summary>
    /// <returns>The lifetime and its proxy, which are the same object.</returns>
    public static (IActivatableLifetime Lifetime, ActivatableLifetimeProxy Proxy) Create()
    {
        var lifetime = Create<IActivatableLifetime, ActivatableLifetimeProxy>();
        return (lifetime, (ActivatableLifetimeProxy)(object)lifetime);
    }

    /// <summary>Raises the activated event.</summary>
    /// <param name="kind">Why the app was activated.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RaiseActivated(ActivationKind kind) => _activated?.Invoke(this, new(kind));

    /// <summary>Raises the deactivated event.</summary>
    /// <param name="kind">Why the app was deactivated.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RaiseDeactivated(ActivationKind kind) => _deactivated?.Invoke(this, new(kind));

    /// <inheritdoc/>
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        var handler = args is [EventHandler<ActivatedEventArgs> value] ? value : null;
        switch (targetMethod?.Name)
        {
            case "add_Activated":
                {
                    _activated += handler;
                    return null;
                }

            case "remove_Activated":
                {
                    _activated -= handler;
                    return null;
                }

            case "add_Deactivated":
                {
                    _deactivated += handler;
                    return null;
                }

            case "remove_Deactivated":
                {
                    _deactivated -= handler;
                    return null;
                }

            default:
                {
                    return false;
                }
        }
    }
}
