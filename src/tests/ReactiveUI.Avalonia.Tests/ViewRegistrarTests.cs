// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using CsCheck;
using Splat;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Property tests for <see cref="ViewRegistrar"/> reflection helpers and registration.</summary>
public partial class ViewRegistrarTests
{
    /// <summary>The assembly whose types feed the generators.</summary>
    private static readonly Assembly _sourceAssembly = typeof(ViewRegistrarTests).Assembly;

    /// <summary>Every type of the source assembly that the view scanner can see.</summary>
    private static readonly Type[] _allTypes = _sourceAssembly.GetTypes();

    /// <summary>Generates any type of the source assembly.</summary>
    private static readonly Gen<Type> _typeGen = Gen.Int[0, _allTypes.Length - 1].Select(static index => _allTypes[index]);

    /// <summary>Verifies that FindViewForInterface returns an IViewFor{T} interface exactly when the type implements one.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task FindViewForInterface_ReturnsViewForInterface_ExactlyWhenImplemented(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _typeGen.SampleAsync(
            async type =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var found = ViewRegistrar.FindViewForInterface(type);
                var implementsViewFor = type.GetInterfaces().Any(static i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IViewFor<>));

                await Assert.That(found is not null).IsEqualTo(implementsViewFor);
                if (found is not null)
                {
                    await Assert.That(found.GetGenericTypeDefinition()).IsEqualTo(typeof(IViewFor<>));
                    await Assert.That(found.IsAssignableFrom(type)).IsTrue();
                }
            });
    }

    /// <summary>Verifies that GetViewContract only yields a contract for types that declare a ViewContractAttribute.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetViewContract_ReturnsContract_OnlyWhenAttributeDeclared(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _typeGen.SampleAsync(
            async type =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var contract = ViewRegistrar.GetViewContract(type);
                var declares = type.GetCustomAttributes(true).Any(static a => a.GetType().Name == "ViewContractAttribute");

                if (!declares)
                {
                    await Assert.That(contract).IsNull();
                }
            });
    }

    /// <summary>Verifies that repeating the same assemblies never registers a view more than once.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task RegisterViewsInternal_RepeatedAssemblies_RegistersSameAsSingleAssembly(CancellationToken cancellationToken)
    {
        var serviceType = typeof(IViewFor<>).MakeGenericType(typeof(AppBuilderExtensionsRegistrationTests.TestVm));
        var baseline = new ModernDependencyResolver();
        ViewRegistrar.RegisterViewsInternal(baseline, [_sourceAssembly]);
        var expected = baseline.GetServices(serviceType)!.Count();

        await Gen.Int[1, 8].SampleAsync(
            async repeats =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var resolver = new ModernDependencyResolver();
                var assemblies = Enumerable.Repeat(_sourceAssembly, repeats).ToArray();
                ViewRegistrar.RegisterViewsInternal(resolver, assemblies);

                await Assert.That(resolver.GetServices(serviceType)!.Count()).IsEqualTo(expected);
            });
    }

    /// <summary>Verifies that RegisterViews leaves the resolver untouched when no assemblies are supplied.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task RegisterViews_WithoutAssemblies_RegistersNothing(CancellationToken cancellationToken)
    {
        var serviceType = typeof(IViewFor<>).MakeGenericType(typeof(AppBuilderExtensionsRegistrationTests.TestVm));

        await Gen.Int[0, 1].SampleAsync(
            async useNull =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var resolver = new ModernDependencyResolver();
                ViewRegistrar.RegisterViews(resolver, useNull == 0 ? null : []);

                await Assert.That(resolver.GetServices(serviceType)!.Any()).IsFalse();
            });
    }

    /// <summary>Verifies that CreateViewWithActivator builds an instance of a type with a public parameterless constructor and throws otherwise.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task CreateViewWithActivator_BuildsInstance_OnlyForConstructibleTypes(CancellationToken cancellationToken)
    {
        var candidates = _allTypes
            .Where(static t => t.IsClass && !t.IsAbstract && !t.ContainsGenericParameters && t.DeclaringType == typeof(AppBuilderExtensionsRegistrationTests))
            .ToArray();
        var gen = Gen.Int[0, candidates.Length - 1].Select(index => candidates[index]);

        await gen.SampleAsync(
            async type =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var hasConstructor = type.GetConstructor(Type.EmptyTypes) is not null;
                if (hasConstructor)
                {
                    await Assert.That(ViewRegistrar.CreateViewWithActivator(type).GetType()).IsEqualTo(type);
                }
                else
                {
                    await Assert.That(() => ViewRegistrar.CreateViewWithActivator(type)).Throws<MissingMethodException>();
                }
            });
    }
}
