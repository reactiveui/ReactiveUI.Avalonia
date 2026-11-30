// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Avalonia.Controls;
using CsCheck;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Property tests for layout reuse and parenting, checked against a layout key model.</summary>
public partial class LayoutViewHostTests
{
    /// <summary>The kind of view model whose view names the authentication layout.</summary>
    private const int LoginKind = 0;

    /// <summary>The kind of second view model whose view names the authentication layout.</summary>
    private const int RegisterKind = 1;

    /// <summary>The kind of view model that names one layout while its view names another.</summary>
    private const int SettingsKind = 2;

    /// <summary>The kind of view model without a layout.</summary>
    private const int HomeKind = 3;

    /// <summary>The kind of view model that declares the layout for its view.</summary>
    private const int ProfileKind = 4;

    /// <summary>The kind of view model whose layout is not a content control.</summary>
    private const int BrokenKind = 5;

    /// <summary>The kind that is replaced by a null view model.</summary>
    private const int NullKind = 6;

    /// <summary>The longest random navigation sequence.</summary>
    private const int MaxNavigations = 16;

    /// <summary>The number of generated cases for tests that create a window each time.</summary>
    private const int WindowIterations = 40;

    /// <summary>Generates a random navigation sequence of view model kinds, where the last kind is null.</summary>
    private static readonly Gen<List<int>> _navigationsGen = Gen.Int[0, NullKind].List[0, MaxNavigations];

    /// <summary>The types the attribute property draws from.</summary>
    private static readonly Type[] _attributeTypes = [.. typeof(LayoutViewHostTests).Assembly.GetTypes().Where(static t => t.IsPublic || t.IsNestedPublic)];

    /// <summary>Verifies layout reuse, content placement and view parenting for random navigation with fresh or cached views.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task LayoutViewHost_RandomNavigation_FollowsLayoutKeyModel(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Bool.Select(_navigationsGen).Sample(
            sample =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (cached, kinds) = sample;
                return NavigationFollowsModel(cached, kinds);
            },
            iter: WindowIterations,
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that the attribute keeps the type it was given.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task ViewLayoutAttribute_KeepsLayoutType_ForAnyType(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, _attributeTypes.Length - 1].Sample(
            index =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var type = _attributeTypes[index];
                return new ViewLayoutAttribute(type).LayoutType == type;
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Gets the layout key a view model kind leads to, where the view declaration wins over the view model's.</summary>
    /// <param name="kind">The view model kind.</param>
    /// <returns>The layout view type, or null when the view is shown directly.</returns>
    private static Type? LayoutTypeOf(int kind) => kind switch
    {
        LoginKind or RegisterKind => typeof(AuthLayoutView),
        SettingsKind or ProfileKind => typeof(PlainLayout),
        _ => null,
    };

    /// <summary>Gets the view type shown for a view model kind.</summary>
    /// <param name="kind">The view model kind.</param>
    /// <returns>The view type.</returns>
    private static Type ViewTypeOf(int kind) => kind switch
    {
        LoginKind => typeof(LoginView),
        RegisterKind => typeof(RegisterView),
        SettingsKind => typeof(SettingsView),
        HomeKind => typeof(HomeView),
        ProfileKind => typeof(ProfileView),
        _ => typeof(BrokenView),
    };

    /// <summary>Creates a view model for a kind.</summary>
    /// <param name="kind">The view model kind.</param>
    /// <returns>The view model, or null for the null kind.</returns>
    private static object? CreateViewModel(int kind) => kind switch
    {
        LoginKind => new LoginVm(),
        RegisterKind => new RegisterVm(),
        SettingsKind => new SettingsVm(),
        HomeKind => new HomeVm(),
        ProfileKind => new ProfileVm(),
        BrokenKind => new BrokenVm(),
        _ => null,
    };

    /// <summary>Creates a host whose locator knows every test view, optionally handing back one cached view per type.</summary>
    /// <param name="cached">Whether the locator caches the routed views.</param>
    /// <returns>The host under test.</returns>
    private static LayoutViewHost CreateHost(bool cached)
    {
        var cache = new Dictionary<Type, IViewFor>();
        var locator = new MappingViewLocator()
            .Map<AuthLayoutVm>(static () => new AuthLayoutView())
            .Map<BrokenLayoutVm>(static () => new BrokenLayoutView())
            .Map<LoginVm>(() => Provide<LoginView>(cache, cached))
            .Map<RegisterVm>(() => Provide<RegisterView>(cache, cached))
            .Map<SettingsVm>(() => Provide<SettingsView>(cache, cached))
            .Map<HomeVm>(() => Provide<HomeView>(cache, cached))
            .Map<ProfileVm>(() => Provide<ProfileView>(cache, cached))
            .Map<BrokenVm>(() => Provide<BrokenView>(cache, cached));

        return new() { DefaultContent = DefaultContentValue, Router = new(), ViewLocator = locator };
    }

    /// <summary>Provides a new view or the cached one for the view type.</summary>
    /// <typeparam name="TView">The view type.</typeparam>
    /// <param name="cache">The cache of views.</param>
    /// <param name="cached">Whether to reuse the cached view.</param>
    /// <returns>The view.</returns>
    private static IViewFor Provide<TView>(Dictionary<Type, IViewFor> cache, bool cached)
        where TView : IViewFor, new()
    {
        if (!cached)
        {
            return new TView();
        }

        if (cache.TryGetValue(typeof(TView), out var view))
        {
            return view;
        }

        var created = new TView();
        cache[typeof(TView)] = created;
        return created;
    }

    /// <summary>Navigates a shown host through a random sequence and compares it with the model after every step.</summary>
    /// <param name="cached">Whether the locator hands back cached views.</param>
    /// <param name="kinds">The view model kinds to navigate to.</param>
    /// <returns><see langword="true"/> when the host matched the model after every step.</returns>
    private static bool NavigationFollowsModel(bool cached, List<int> kinds)
    {
        var host = CreateHost(cached);
        var window = new Window { Content = host };
        var state = new LayoutState();

        try
        {
            window.Show();
            foreach (var kind in kinds)
            {
                host.NavigateToViewModel(CreateViewModel(kind), null);
                if (!state.Accepts(host, kind))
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

    /// <summary>Remembers the layouts a host produced so reuse and replacement can be checked.</summary>
    private sealed class LayoutState
    {
        /// <summary>The most recent layout instance for each layout type.</summary>
        private readonly Dictionary<Type, ContentControl> _lastByType = [];

        /// <summary>Every layout the host has shown.</summary>
        private readonly List<ContentControl> _seen = [];

        /// <summary>The layout type of the previous step, or null when it had none.</summary>
        private Type? _previousType;

        /// <summary>The layout instance of the previous step, or null when it had none.</summary>
        private ContentControl? _previousLayout;

        /// <summary>Checks the host after navigating to a view model kind and records the layout.</summary>
        /// <param name="host">The host under test.</param>
        /// <param name="kind">The view model kind that was navigated to.</param>
        /// <returns><see langword="true"/> when the host matches the model.</returns>
        public bool Accepts(LayoutViewHost host, int kind)
        {
            if (kind == NullKind)
            {
                Reset();
                return Equals(host.Content, DefaultContentValue);
            }

            var layoutType = LayoutTypeOf(kind);
            if (layoutType is null)
            {
                Reset();
                return host.Content?.GetType() == ViewTypeOf(kind) && !_seen.Exists(layout => ReferenceEquals(layout.Content, host.Content));
            }

            return AcceptsLayout(host, kind, layoutType);
        }

        /// <summary>Forgets the remembered layout, as navigating without a layout does.</summary>
        private void Reset()
        {
            _previousType = null;
            _previousLayout = null;
        }

        /// <summary>Checks a step that shows its view inside a layout.</summary>
        /// <param name="host">The host under test.</param>
        /// <param name="kind">The view model kind.</param>
        /// <param name="layoutType">The expected layout type.</param>
        /// <returns><see langword="true"/> when the layout, its content and its reuse match the model.</returns>
        private bool AcceptsLayout(LayoutViewHost host, int kind, Type layoutType)
        {
            if (host.Content is not ContentControl layout || layout.GetType() != layoutType || layout.Content?.GetType() != ViewTypeOf(kind))
            {
                return false;
            }

            var isReference = _previousType == layoutType
                ? ReferenceEquals(layout, _previousLayout)
                : !_lastByType.TryGetValue(layoutType, out var older) || !ReferenceEquals(layout, older);
            var holdsExclusively = !_seen.Exists(other => !ReferenceEquals(other, layout) && ReferenceEquals(other.Content, layout.Content));

            _previousType = layoutType;
            _previousLayout = layout;
            _lastByType[layoutType] = layout;
            if (!_seen.Contains(layout))
            {
                _seen.Add(layout);
            }

            return isReference && holdsExclusively;
        }
    }
}
