// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace ReactiveUI.Avalonia.Reactive;
#else
namespace ReactiveUI.Avalonia;
#endif

/// <summary>Provides automatic suspension and state persistence support for Avalonia applications.</summary>
/// <remarks>
/// <para>Use this helper to enable automatic state persistence and restoration in Avalonia applications. Pass
/// the application's lifetime object to the constructor, and call OnFrameworkInitializationCompleted in your
/// App.OnFrameworkInitializationCompleted method to signal application launch. This class integrates with ReactiveUI's
/// RxSuspension system and handles application exit and unhandled exceptions to manage state persistence. It is not
/// intended for use in design mode, where state persistence is disabled.</para>
/// <para>A desktop lifetime saves when the app exits, and exit waits for the save. Android, iOS and browser apps have no
/// exit event, so they save each time the app goes to the background. That save is not waited for, and the platform may
/// stop the app soon after, so the suspension driver should write its state quickly.</para>
/// </remarks>
[System.Diagnostics.DebuggerDisplay("AutoSuspendHelper: {_shouldPersistState}")]
public sealed class AutoSuspendHelper : IEnableLogger, IDisposable
{
    /// <summary>Signals when application state should be persisted.</summary>
    private readonly Signal<IDisposable> _shouldPersistState = new();

    /// <summary>Signals when the application is launching for the first time.</summary>
    private readonly Signal<Unit> _isLaunchingNew = new();

    /// <summary>Signals when process state should be invalidated after an unhandled exception.</summary>
    private readonly Signal<Unit> _shouldInvalidateState = new();

    /// <summary>The controlled lifetime whose exit event is observed.</summary>
    private readonly IControlledApplicationLifetime? _controlledLifetime;

    /// <summary>Signals when the application returns from the background.</summary>
    private readonly Signal<Unit> _isUnpausing = new();

    /// <summary>The lifetime whose background events are observed when there is no exit event.</summary>
    private readonly IActivatableLifetime? _activatableLifetime;

    /// <summary>Initializes a new instance of the <see cref="AutoSuspendHelper"/> class.</summary>
    /// <param name="lifetime">The application lifetime object used to determine how application exit and state persistence events are handled.
    /// Must not be null.</param>
    /// <exception cref="NotSupportedException">Thrown if the lifetime has no exit event and the platform does not report when the app goes to the background.</exception>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="lifetime"/> is null.</exception>
    /// <remarks>If the application is running in design mode, state persistence is disabled. For supported
    /// lifetimes, application exit or background events are wired to enable state persistence. This constructor should be
    /// called after Avalonia application initialization is completed.</remarks>
    public AutoSuspendHelper(IApplicationLifetime lifetime)
        : this(lifetime, Application.Current?.TryGetFeature(typeof(IActivatableLifetime)) as IActivatableLifetime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AutoSuspendHelper"/> class.</summary>
    /// <param name="lifetime">The application lifetime.</param>
    /// <param name="activatableLifetime">The platform's background events, or null when it has none.</param>
    /// <exception cref="NotSupportedException">Thrown if neither argument reports when to save.</exception>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="lifetime"/> is null.</exception>
    internal AutoSuspendHelper(IApplicationLifetime lifetime, IActivatableLifetime? activatableLifetime)
    {
        RxSuspension.SuspensionHost.IsResuming = Observable.Never<Unit>();
        RxSuspension.SuspensionHost.IsLaunchingNew = _isLaunchingNew;

        if (Design.IsDesignMode)
        {
            this.Log().Debug("Design mode detected. AutoSuspendHelper won't persist app state.");
            RxSuspension.SuspensionHost.ShouldPersistState = Observable.Never<IDisposable>();
        }
        else if (lifetime is IControlledApplicationLifetime controlled)
        {
            this.Log().Debug("Using IControlledApplicationLifetime events to handle app exit.");
            _controlledLifetime = controlled;
            controlled.Exit += OnControlledApplicationLifetimeExit;
            RxSuspension.SuspensionHost.ShouldPersistState = _shouldPersistState;
        }
        else if (lifetime is not null && activatableLifetime is not null)
        {
            this.Log().Debug("Using IActivatableLifetime events to handle the app going to the background.");
            _activatableLifetime = activatableLifetime;
            activatableLifetime.Deactivated += OnDeactivated;
            activatableLifetime.Activated += OnActivated;
            RxSuspension.SuspensionHost.IsUnpausing = _isUnpausing;
            RxSuspension.SuspensionHost.ShouldPersistState = _shouldPersistState;
        }
        else if (lifetime is not null)
        {
            var type = lifetime.GetType().FullName;
            var message = $"Don't know how to detect app exit event for {type}.";
            throw new NotSupportedException(message);
        }
        else
        {
            const string message = "ApplicationLifetime is null. "
                          + "Ensure you are initializing AutoSuspendHelper "
                          + "after Avalonia application initialization is completed.";
            throw new ArgumentNullException(nameof(lifetime), message);
        }

        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        RxSuspension.SuspensionHost.ShouldInvalidateState = _shouldInvalidateState;
    }

    /// <summary>Signals that the framework initialization process has completed.</summary>
    /// <remarks>This method should be called once all necessary framework setup is finished and the
    /// application is ready to proceed. It notifies observers that initialization is complete, which may trigger
    /// subsequent application logic. Typically used in application startup routines.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnFrameworkInitializationCompleted() => _isLaunchingNew.OnNext(Unit.Default);

    /// <summary>Releases all resources used by the current instance.</summary>
    /// <remarks>Call this method when you are finished using the instance to ensure that all unmanaged and
    /// managed resources are properly released. After calling Dispose, the instance should not be used.</remarks>
    public void Dispose()
    {
        if (_controlledLifetime is not null)
        {
            _controlledLifetime.Exit -= OnControlledApplicationLifetimeExit;
        }

        if (_activatableLifetime is not null)
        {
            _activatableLifetime.Deactivated -= OnDeactivated;
            _activatableLifetime.Activated -= OnActivated;
        }

        AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
        _shouldPersistState.Dispose();
        _isUnpausing.Dispose();
        _isLaunchingNew.Dispose();
        _shouldInvalidateState.Dispose();
    }

    /// <summary>Handles unhandled process exceptions by invalidating persisted state.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The unhandled exception event data.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void OnUnhandledException(object? sender, UnhandledExceptionEventArgs args) =>
        _shouldInvalidateState.OnNext(Unit.Default);

    /// <summary>Asks for the state to be saved when the app goes to the background.</summary>
    /// <param name="sender">The lifetime raising the event.</param>
    /// <param name="args">Why the app was deactivated.</param>
    private void OnDeactivated(object? sender, ActivatedEventArgs args)
    {
        if (args.Kind != ActivationKind.Background)
        {
            return;
        }

        // A browser cannot block its only thread, and an asynchronous save may need this one, so nothing waits here.
        this.Log().Debug("The app went to the background.");
        _shouldPersistState.OnNext(Disposable.Empty);
    }

    /// <summary>Reports that the app returned from the background.</summary>
    /// <param name="sender">The lifetime raising the event.</param>
    /// <param name="args">Why the app was activated.</param>
    private void OnActivated(object? sender, ActivatedEventArgs args)
    {
        if (args.Kind != ActivationKind.Background)
        {
            return;
        }

        _isUnpausing.OnNext(Unit.Default);
    }

    /// <summary>Handles the exit event for a controlled application lifetime, ensuring that any required state persistence actions are completed before shutdown.</summary>
    /// <param name="sender">The lifetime raising the exit event.</param>
    /// <param name="args">The application exit arguments.</param>
    /// <remarks>This method blocks until all registered state persistence actions have finished executing. It
    /// should be called during application shutdown to guarantee that state is saved reliably. Calling this method from
    /// a non-shutdown context may result in the application waiting indefinitely.</remarks>
    private void OnControlledApplicationLifetimeExit(object? sender, ControlledApplicationLifetimeExitEventArgs args)
    {
        this.Log().Debug("Received IControlledApplicationLifetime exit event.");
        if (!_shouldPersistState.HasObservers)
        {
            return;
        }

        using var manual = new ManualResetEvent(false);
        _shouldPersistState.OnNext(Disposable.Create(manual, static state => _ = state.Set()));

        _ = manual.WaitOne();
        this.Log().Debug("Completed actions on IControlledApplicationLifetime exit event.");
    }
}
