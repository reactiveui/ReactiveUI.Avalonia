// Copyright (c) 2019-2026 ReactiveUI Association Incorporated. All rights reserved.
// ReactiveUI Association Incorporated licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Rendering;
using Splat;

using ReactiveIRoutableViewModel = global::ReactiveUI.Reactive.IRoutableViewModel;
using ReactiveIScreen = global::ReactiveUI.Reactive.IScreen;
using ReactiveRoutingState = global::ReactiveUI.Reactive.RoutingState;

namespace ReactiveUI.Avalonia.Reactive.Tests;

/// <summary>Test infrastructure for <see cref="ReactiveShimFullCoverageTests"/>.</summary>
public partial class ReactiveShimFullCoverageTests
{
    /// <summary>Returns whether private registration helpers produced their expected outcomes.</summary>
    /// <param name="nullResolverFactoryCalled">Whether the null resolver factory ran.</param>
    /// <param name="containerConfigured">Whether the container configuration ran.</param>
    /// <param name="locatorResolved">Whether the locator resolved the registered view.</param>
    /// <param name="fallbackAfterThrow">Whether the view factory used its fallback after resolution failed.</param>
    /// <param name="invalidCreateThrows">Whether invalid view creation throws.</param>
    /// <param name="nullBuilderThrows">Whether a null builder throws.</param>
    /// <returns><see langword="true"/> when all helper outcomes are valid; otherwise, <see langword="false"/>.</returns>
    private static bool IsPrivateHelperSetupValid(
        bool nullResolverFactoryCalled,
        bool containerConfigured,
        bool locatorResolved,
        bool fallbackAfterThrow,
        bool invalidCreateThrows,
        bool nullBuilderThrows) =>
        !nullResolverFactoryCalled
        && containerConfigured
        && locatorResolved
        && fallbackAfterThrow
        && invalidCreateThrows
        && nullBuilderThrows;

    /// <summary>Invokes the private view factory used by assembly view registration.</summary>
    /// <param name="viewType">The view type to create.</param>
    /// <returns>The created view instance.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static object InvokePrivateCreateView(Type viewType) => ViewRegistrar.CreateView(viewType);

    /// <summary>Invokes the private Activator-based view factory.</summary>
    /// <param name="viewType">The view type to create.</param>
    /// <returns>The created view instance.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static object InvokePrivateCreateViewWithActivator(Type viewType) => ViewRegistrar.CreateViewWithActivator(viewType);

    /// <summary>Invokes the private resolver-failure fallback view factory.</summary>
    /// <param name="viewType">The view type to create.</param>
    /// <returns>The created view instance.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static object InvokePrivateCreateViewAfterResolutionFailure(Type viewType) =>
        ViewRegistrar.CreateViewAfterResolutionFailure(viewType, new InvalidOperationException("expected"));

    /// <summary>Invokes the private view-contract attribute helper.</summary>
    /// <param name="viewType">The view type to inspect.</param>
    /// <returns>The reflected contract value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string? InvokePrivateGetViewContract(Type viewType) => ViewRegistrar.GetViewContract(viewType);

    /// <summary>Invokes the private entry-assembly view registration helper.</summary>
    /// <param name="builder">The builder instance.</param>
    /// <param name="entryAssembly">The entry assembly.</param>
    /// <returns>The returned builder.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static AppBuilder InvokePrivateRegisterReactiveUIViewsFromEntryAssembly(AppBuilder builder, Assembly? entryAssembly) =>
        AppBuilderExtensions.RegisterReactiveUIViewsFromEntryAssembly(builder, entryAssembly);

    /// <summary>Invokes the private guarded view registration helper.</summary>
    /// <param name="resolver">The resolver instance.</param>
    /// <param name="assemblies">The assemblies to scan.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void InvokePrivateRegisterReactiveUIViews(IMutableDependencyResolver? resolver, Assembly[]? assemblies) =>
        ViewRegistrar.RegisterViews(resolver, assemblies);

    /// <summary>Invokes the private dependency-injection container helper.</summary>
    /// <typeparam name="TContainer">The container type.</typeparam>
    /// <param name="resolver">The mutable resolver.</param>
    /// <param name="containerFactory">The container factory.</param>
    /// <param name="containerConfig">The container configuration action.</param>
    /// <param name="dependencyResolverFactory">The dependency resolver factory.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void InvokePrivateConfigureReactiveUIDIContainer<TContainer>(
        IMutableDependencyResolver? resolver,
        Func<TContainer> containerFactory,
        Action<TContainer> containerConfig,
        Func<TContainer, IDependencyResolver> dependencyResolverFactory)
        where TContainer : class =>
        StartupConfiguration.ConfigureReactiveUIDIContainer(
            resolver,
            containerFactory,
            containerConfig,
            dependencyResolverFactory);

    /// <summary>Returns whether the action throws exactly the requested exception type.</summary>
    /// <typeparam name="TException">The expected exception type.</typeparam>
    /// <param name="action">The action to invoke.</param>
    /// <returns><see langword="true"/> when the exact exception type is thrown; otherwise, <see langword="false"/>.</returns>
    private static bool ThrowsExactly<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (Exception error)
        {
            return error.GetType() == typeof(TException);
        }

        return false;
    }

    /// <summary>Creates an observed change for the Items property of an ItemsControl.</summary>
    /// <param name="items">The items control instance.</param>
    /// <returns>An observed change representing the Items property.</returns>
    private static ObservedChange<object, object> ItemsObservedChange(ItemsControl items)
    {
        var param = Expression.Parameter(typeof(ItemsControl), "x");
        var member = Expression.Property(param, nameof(ItemsControl.Items));
        return new(items, member, items.Items!);
    }

    /// <summary>Creates an observed change for the ItemsSource property of an ItemsControl.</summary>
    /// <param name="items">The items control instance.</param>
    /// <returns>An observed change representing the ItemsSource property.</returns>
    private static ObservedChange<object, object> ItemsSourceObservedChange(ItemsControl items)
    {
        var param = Expression.Parameter(typeof(ItemsControl), "x");
        var member = Expression.Property(param, nameof(ItemsControl.ItemsSource));
        return new(items, member, items.ItemsSource!);
    }

    /// <summary>Creates an observed change for the Tag property of a control.</summary>
    /// <param name="control">The control instance.</param>
    /// <returns>An observed change representing the Tag property.</returns>
    private static ObservedChange<object, object> TagObservedChange(Control control)
    {
        var param = Expression.Parameter(typeof(Control), "x");
        var member = Expression.Property(param, nameof(Control.Tag));
        return new(control, member, control.Tag!);
    }

    /// <summary>Creates an observed change for the Text property of a text block.</summary>
    /// <param name="text">The text block instance.</param>
    /// <returns>An observed change representing the Text property.</returns>
    private static ObservedChange<object, object> TextObservedChange(TextBlock text)
    {
        var param = Expression.Parameter(typeof(TextBlock), "x");
        var member = Expression.Property(param, nameof(TextBlock.Text));
        return new(text, member, text.Text!);
    }

    /// <summary>Creates a runtime-only lifetime implementation to exercise unsupported lifetime behavior.</summary>
    /// <returns>An unsupported application lifetime.</returns>
    private static IApplicationLifetime CreateUnsupportedLifetime()
    {
        var assemblyName = new AssemblyName("ReactiveUI.Avalonia.Tests.ReactiveDynamicLifetime");
        var assembly = AssemblyBuilder.DefineDynamicAssembly(assemblyName, AssemblyBuilderAccess.Run);
        var module = assembly.DefineDynamicModule("Main");
        var type = module.DefineType("ReactiveUnsupportedLifetime", TypeAttributes.Sealed);
        type.AddInterfaceImplementation(typeof(IApplicationLifetime));

        var lifetimeType = type.CreateType();
        return (IApplicationLifetime)Activator.CreateInstance(lifetimeType)!;
    }

    /// <summary>Gets a real presentation source from a headless window.</summary>
    /// <returns>The owner window and presentation source.</returns>
    private static (Window Window, IPresentationSource Source) GetPresentationSource()
    {
        IPresentationSource? source = null;
        var control = new Control();
        control.AttachedToVisualTree += (_, args) => source = args.PresentationSource;
        var window = new Window { Content = control };
        window.Show();
        return (window, source!);
    }

    /// <summary>Container for a view-contract-shaped attribute that exposes no Contract property.</summary>
    public static class NoContractAttributeContainer
    {
        /// <summary>Attribute with the expected type name and no Contract property.</summary>
        [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
        public sealed class ViewContractAttribute : Attribute;
    }

    /// <summary>Attribute to specify a view contract name.</summary>
    /// <param name="contract">The contract name.</param>
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class ViewContractAttribute(string contract) : Attribute
    {
        /// <summary>Gets the contract name.</summary>
        public string Contract { get; } = contract;
    }

    /// <summary>A layout that the host creates directly.</summary>
    /// <remarks>Public because the host creates it through its parameterless constructor, not from test code.</remarks>
    public sealed class ShimLayout : ContentControl;

    /// <summary>A recording observer used to avoid Subscribe extension overload ambiguity.</summary>
    /// <typeparam name="T">The observed value type.</typeparam>
    /// <param name="onNext">The observed-value action.</param>
    private sealed class RecordingObserver<T>(Action<T> onNext) : IObserver<T>
    {
        /// <summary>The action invoked for observed values.</summary>
        private readonly Action<T> _onNext = onNext;

        /// <inheritdoc/>
        public void OnCompleted()
        {
        }

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnNext(T value) => _onNext(value);
    }

    /// <summary>A button that implements IActivatableView for testing activation.</summary>
    private sealed class ActivatableButton : Button, IActivatableView;

    /// <summary>An activatable view that is not an Avalonia visual.</summary>
    private sealed class ActivatableOnly : IActivatableView;

    /// <summary>A control that can host raw visual children.</summary>
    private sealed class VisualHost : Control
    {
        /// <summary>Adds a raw visual child.</summary>
        /// <param name="visual">The visual to add.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AddChild(Visual visual) =>
            VisualChildren.Add(visual);

        /// <summary>Removes a raw visual child.</summary>
        /// <param name="visual">The visual to remove.</param>
        public void RemoveChild(Visual visual) =>
            _ = VisualChildren.Remove(visual);
    }

    /// <summary>An activatable non-control visual.</summary>
    private sealed class ActivatableVisual : Visual, IActivatableView;

    /// <summary>A test view model.</summary>
    private sealed class ShimVm : ReactiveObject;

    /// <summary>A reactive shim user control for testing.</summary>
    private sealed class ReactiveControl : ReactiveUserControl<ShimVm>;

    /// <summary>A reactive shim window for testing.</summary>
    private sealed class ReactiveWindow : ReactiveWindow<ShimVm>;

    /// <summary>A reactive shim base user control for testing.</summary>
    private sealed class ReactiveBaseControl : ReactiveUserControlBase;

    /// <summary>A reactive shim base window for testing.</summary>
    private sealed class ReactiveBaseWindow : ReactiveWindowBase;

    /// <summary>A testable reactive ViewModelViewHost that exposes protected members.</summary>
    private sealed class TestableReactiveViewModelViewHost : ViewModelViewHost
    {
        /// <summary>Gets the protected style key override.</summary>
        public Type ExposedStyleKey => StyleKeyOverride;

        /// <summary>Raises the attached-to-visual-tree hook.</summary>
        /// <param name="source">The presentation source.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Attach(IPresentationSource source) =>
            OnAttachedToVisualTree(new(this, source));

        /// <summary>Raises the detached-from-visual-tree hook.</summary>
        /// <param name="source">The presentation source.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Detach(IPresentationSource source) =>
            OnDetachedFromVisualTree(new(this, source));
    }

    /// <summary>A testable reactive RoutedViewHost that exposes protected members.</summary>
    private sealed class TestableReactiveRoutedViewHost : RoutedViewHost
    {
        /// <summary>Gets the protected style key override.</summary>
        public Type ExposedStyleKey => StyleKeyOverride;

        /// <summary>Raises the attached-to-visual-tree hook.</summary>
        /// <param name="source">The presentation source.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Attach(IPresentationSource source) =>
            OnAttachedToVisualTree(new(this, source));

        /// <summary>Raises the detached-from-visual-tree hook.</summary>
        /// <param name="source">The presentation source.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Detach(IPresentationSource source) =>
            OnDetachedFromVisualTree(new(this, source));
    }

    /// <summary>A minimal view locator for host tests.</summary>
    /// <param name="view">The view to return.</param>
    /// <param name="contract">The optional contract to match.</param>
    private sealed class StaticViewLocator(IViewFor? view, string? contract = null) : IViewLocator
    {
        /// <summary>The view returned for matching contracts.</summary>
        private readonly IViewFor? _view = view;

        /// <summary>The contract that must match.</summary>
        private readonly string? _contract = contract;

        IViewFor? IViewLocator.ResolveView<TViewModel>(TViewModel viewModel, string? contract) =>
            IsMatch(contract) ? _view : null;

        IViewFor? IViewLocator.ResolveView(object? viewModel, string? contract) =>
            IsMatch(contract) ? _view : null;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Test locator implementation mirrors the runtime-type service lookup.")]
        IViewFor? IViewLocator.ResolveViewUnsafe(object? viewModel, string? contract) =>
            ((IViewLocator)this).ResolveView(viewModel, contract);

        /// <summary>Returns whether the requested contract matches this locator.</summary>
        /// <param name="contract">The requested contract.</param>
        /// <returns><see langword="true"/> when the contract matches; otherwise, <see langword="false"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool IsMatch(string? contract) =>
            string.Equals(_contract, contract, StringComparison.Ordinal);
    }

    /// <summary>A routable view model for testing.</summary>
    private sealed class VmA : ReactiveObject, ReactiveIRoutableViewModel
    {
        /// <summary>Initializes a new instance of the <see cref="VmA"/> class.</summary>
        /// <param name="screen">The host screen.</param>
        public VmA(ReactiveIScreen screen) => HostScreen = screen;

        /// <summary>Gets the URL path segment.</summary>
        public string? UrlPathSegment => "A";

        /// <summary>Gets the host screen.</summary>
        public ReactiveIScreen HostScreen { get; }
    }

    /// <summary>A simple view model for testing non-routable navigation.</summary>
    private sealed class VmB : ReactiveObject;

    /// <summary>An unregistered view model for default locator fallbacks.</summary>
    private sealed class UnregisteredVm : ReactiveObject;

    /// <summary>A view for VmA.</summary>
    private sealed class ViewA : UserControl, IViewFor<VmA>
    {
        /// <summary>Gets or sets the view model.</summary>
        public VmA? ViewModel { get; set; }

        /// <inheritdoc/>
        object? IViewFor.ViewModel
        {
            get => ViewModel;
            set => ViewModel = (VmA?)value;
        }

        /// <inheritdoc/>
        public override string ToString() => nameof(ViewA);
    }

    /// <summary>A view for VmB.</summary>
    private sealed class ViewB : UserControl, IViewFor<VmB>
    {
        /// <summary>Gets or sets the view model.</summary>
        public VmB? ViewModel { get; set; }

        /// <inheritdoc/>
        object? IViewFor.ViewModel
        {
            get => ViewModel;
            set => ViewModel = (VmB?)value;
        }

        /// <inheritdoc/>
        public override string ToString() => nameof(ViewB);
    }

    /// <summary>A screen implementation for testing routing.</summary>
    private sealed class ScreenImpl : ReactiveObject, ReactiveIScreen
    {
        /// <summary>Gets the routing state.</summary>
        public ReactiveRoutingState Router { get; } = new();
    }

    /// <summary>A view model that declares the layout for its view.</summary>
    [ViewLayout(typeof(ShimLayout))]
    private sealed class ShimLayoutVm : ReactiveObject;

    /// <summary>A view shown inside the layout its view model declares.</summary>
    private sealed class ShimLayoutView : UserControl, IViewFor
    {
        /// <inheritdoc/>
        public object? ViewModel { get; set; }
    }

    /// <summary>A shim registration view model.</summary>
    private sealed class ShimRegistrationVm : ReactiveObject;

    /// <summary>A default shim registration view.</summary>
    private sealed class ShimRegistrationView : UserControl, IViewFor<ShimRegistrationVm>
    {
        /// <summary>Gets or sets the view model.</summary>
        public ShimRegistrationVm? ViewModel { get; set; }

        /// <inheritdoc/>
        object? IViewFor.ViewModel
        {
            get => ViewModel;
            set => ViewModel = (ShimRegistrationVm?)value;
        }
    }

    /// <summary>A shim registration view created through Activator fallback.</summary>
    private sealed class ActivatorCreatedShimRegistrationView : UserControl, IViewFor<ShimRegistrationVm>
    {
        /// <summary>Gets or sets the view model.</summary>
        public ShimRegistrationVm? ViewModel { get; set; }

        /// <inheritdoc/>
        object? IViewFor.ViewModel
        {
            get => ViewModel;
            set => ViewModel = (ShimRegistrationVm?)value;
        }
    }

    /// <summary>A shim registration view returned by the service locator.</summary>
    private sealed class LocatorCreatedShimRegistrationView : UserControl, IViewFor<ShimRegistrationVm>
    {
        /// <summary>Gets or sets the view model.</summary>
        public ShimRegistrationVm? ViewModel { get; set; }

        /// <inheritdoc/>
        object? IViewFor.ViewModel
        {
            get => ViewModel;
            set => ViewModel = (ShimRegistrationVm?)value;
        }
    }

    /// <summary>A contracted shim registration view.</summary>
    [ViewContract("shim")]
    private sealed class ContractedShimRegistrationView : UserControl, IViewFor<ShimRegistrationVm>
    {
        /// <summary>Gets or sets the view model.</summary>
        public ShimRegistrationVm? ViewModel { get; set; }

        /// <inheritdoc/>
        object? IViewFor.ViewModel
        {
            get => ViewModel;
            set => ViewModel = (ShimRegistrationVm?)value;
        }
    }

    /// <summary>A shim registration view with a matching attribute name but no Contract property.</summary>
    [NoContractAttributeContainer.ViewContract]
    private sealed class ShimRegistrationViewWithoutContractProperty : UserControl;

    /// <summary>A resolver that throws during concrete view resolution.</summary>
    private sealed class ThrowingResolver : IDependencyResolver
    {
        /// <inheritdoc/>
        public void Dispose()
        {
        }

        /// <inheritdoc/>
        public object? GetService(Type? serviceType) =>
            serviceType == typeof(ILogManager)
                ? new FuncLogManager(static _ => new WrappingFullLogger(new NullLogger()))
                : throw new InvalidOperationException($"Cannot resolve {serviceType}.");

        /// <inheritdoc/>
        public object? GetService(Type? serviceType, string? contract) =>
            throw new InvalidOperationException($"Cannot resolve {serviceType} for {contract}.");

        /// <inheritdoc/>
        public T? GetService<T>() =>
            typeof(T) == typeof(ILogManager)
                ? (T)(object)new FuncLogManager(static _ => new WrappingFullLogger(new NullLogger()))
                : default;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T? GetService<T>(string? contract) =>
            GetService<T>();

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerable<object> GetServices(Type? serviceType) =>
            GetServices<object>();

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerable<object> GetServices(Type? serviceType, string? contract) =>
            GetServices(serviceType);

        /// <inheritdoc/>
        public IEnumerable<T> GetServices<T>() =>
            [];

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerable<T> GetServices<T>(string? contract) =>
            GetServices<T>();

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool HasRegistration(Type? serviceType) =>
            false;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool HasRegistration(Type? serviceType, string? contract) =>
            false;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool HasRegistration<T>() =>
            HasRegistration(typeof(T));

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool HasRegistration<T>(string? contract) =>
            HasRegistration(typeof(T), contract);

        /// <inheritdoc/>
        public void Register(Func<object?> factory, Type? serviceType) =>
            _ = factory;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Register(Func<object?> factory, Type? serviceType, string? contract) =>
            Register(factory, serviceType);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Register<T>(Func<T?> factory) =>
            Register(() => factory(), typeof(T));

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Register<T>(Func<T?> factory, string? contract) =>
            Register(() => factory(), typeof(T), contract);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Register<TService, TImplementation>()
            where TService : class
            where TImplementation : class, TService, new() =>
            Register<TImplementation>(static () => new());

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Register<TService, TImplementation>(string? contract)
            where TService : class
            where TImplementation : class, TService, new() =>
            Register<TImplementation>(static () => new(), contract);

        /// <inheritdoc/>
        public void UnregisterCurrent(Type? serviceType) =>
            _ = serviceType;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void UnregisterCurrent(Type? serviceType, string? contract) =>
            UnregisterCurrent(serviceType);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void UnregisterCurrent<T>() =>
            UnregisterCurrent(typeof(T));

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void UnregisterCurrent<T>(string? contract) =>
            UnregisterCurrent(typeof(T), contract);

        /// <inheritdoc/>
        public void UnregisterAll(Type? serviceType)
        {
            if (serviceType is null)
            {
                return;
            }

            UnregisterCurrent(serviceType);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void UnregisterAll(Type? serviceType, string? contract) =>
            UnregisterCurrent(serviceType, contract);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void UnregisterAll<T>() =>
            UnregisterCurrent<T>();

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void UnregisterAll<T>(string? contract) =>
            UnregisterCurrent<T>(contract);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IDisposable ServiceRegistrationCallback(Type serviceType, Action<IDisposable> callback) =>
            EmptyDisposable.Instance;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IDisposable ServiceRegistrationCallback(Type serviceType, string? contract, Action<IDisposable> callback) =>
            EmptyDisposable.Instance;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IDisposable ServiceRegistrationCallback<T>(Action<IDisposable> callback) =>
            ServiceRegistrationCallback(typeof(T), callback);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IDisposable ServiceRegistrationCallback<T>(string? contract, Action<IDisposable> callback) =>
            ServiceRegistrationCallback(typeof(T), contract, callback);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void RegisterConstant<T>(T? value)
            where T : class =>
            Register(() => value, typeof(T));

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void RegisterConstant<T>(T? value, string? contract)
            where T : class =>
            Register(() => value, typeof(T), contract);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void RegisterLazySingleton<T>(Func<T?> valueFactory)
            where T : class =>
            Register(() => valueFactory(), typeof(T));

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void RegisterLazySingleton<T>(Func<T?> valueFactory, string? contract)
            where T : class =>
            Register(() => valueFactory(), typeof(T), contract);
    }
}
