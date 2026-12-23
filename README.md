<div align="center">

<a href="https://github.com/reactiveui/ReactiveUI.Avalonia"><img src="https://raw.githubusercontent.com/reactiveui/styleguide/master/logo/logo.svg" alt="ReactiveUI.Avalonia" width="128"></a>

# ReactiveUI for Avalonia UI

[![Build](https://img.shields.io/github/actions/workflow/status/reactiveui/ReactiveUI.Avalonia/ci-build.yml?branch=main&label=build&logo=githubactions&logoColor=white)](https://github.com/reactiveui/ReactiveUI.Avalonia/actions/workflows/ci-build.yml)
[![NuGet](https://img.shields.io/nuget/v/ReactiveUI.Avalonia?label=nuget&logo=nuget&logoColor=white&color=004880)](https://www.nuget.org/packages/ReactiveUI.Avalonia)
[![Downloads](https://img.shields.io/nuget/dt/ReactiveUI.Avalonia?label=downloads&logo=nuget&logoColor=white&color=004880)](https://www.nuget.org/packages/ReactiveUI.Avalonia)
[![Coverage](https://img.shields.io/codecov/c/github/reactiveui/ReactiveUI.Avalonia?label=coverage&logo=codecov&logoColor=white)](https://codecov.io/gh/reactiveui/ReactiveUI.Avalonia)
[![License](https://img.shields.io/github/license/reactiveui/ReactiveUI.Avalonia?color=blue)](https://github.com/reactiveui/ReactiveUI.Avalonia/blob/main/LICENSE)
[![Discussions](https://img.shields.io/badge/discussions-ask%20a%20question-8A2BE2?logo=github&logoColor=white)](https://github.com/reactiveui/ReactiveUI.Avalonia/discussions)

</div>

This package provides [ReactiveUI](https://reactiveui.net/) bindings and helpers for the [Avalonia UI](https://avaloniaui.net/) framework, enabling you to build composable, cross-platform model-view-viewmodel (MVVM) applications for Windows, macOS, and Linux.

## Packages

Install the packages that match your preferred dependency injection container. The core package is always required.

- Core
  - [![ReactiveUI.Avalonia](https://img.shields.io/nuget/v/ReactiveUI.Avalonia.svg)](https://www.nuget.org/packages/ReactiveUI.Avalonia/)
- DI integrations
  - [![ReactiveUI.Avalonia.Autofac](https://img.shields.io/nuget/v/ReactiveUI.Avalonia.Autofac.svg)](https://www.nuget.org/packages/ReactiveUI.Avalonia.Autofac)
  - [![ReactiveUI.Avalonia.DryIoc](https://img.shields.io/nuget/v/ReactiveUI.Avalonia.DryIoc.svg)](https://www.nuget.org/packages/ReactiveUI.Avalonia.DryIoc)
  - [![ReactiveUI.Avalonia.Microsoft.Extensions.DependencyInjection](https://img.shields.io/nuget/v/ReactiveUI.Avalonia.Microsoft.Extensions.DependencyInjection.svg)](https://www.nuget.org/packages/ReactiveUI.Avalonia.Microsoft.Extensions.DependencyInjection)
  - [![ReactiveUI.Avalonia.Ninject](https://img.shields.io/nuget/v/ReactiveUI.Avalonia.Ninject.svg)](https://www.nuget.org/packages/ReactiveUI.Avalonia.Ninject)

All libraries target .NET 10 and 11. The core and DI packages also have `.Reactive` variants for applications using System.Reactive; new applications can use the lean packages backed by ReactiveUI.Primitives.

## Runnable showcase

The [example application](src/examples/ReactiveUI.Avalonia.Example/README.md) demonstrates navigation, reactive bindings, commands, activation, interactions, reusable metric cards, and live local process measurements using the lean packages.

From `src`, run:

```powershell
dotnet run --project examples/ReactiveUI.Avalonia.Example.Desktop -f net11.0 -c Release
```

The example includes headless TUnit tests so its behavior can be checked alongside the package tests.

[Camelotia](src/examples/Camelotia/README.md) is a larger example: a cloud storage file manager with validation, reactive collections, saved app state and real network clients.

```powershell
dotnet run --project examples/Camelotia/Camelotia.Presentation.Avalonia -f net11.0 -c Release
```

To try one of the four container adapters without opening a window, run the [container startup example](src/examples/ContainerStartup/Program.cs). It registers the application's clock, starts Avalonia and checks that Splat resolves the same instance.

```sh
dotnet run --project examples/ContainerStartup -f net11.0 -- autofac
dotnet run --project examples/ContainerStartup.Reactive -f net11.0 -- microsoft
```

The example accepts `autofac`, `dryioc`, `microsoft` and `ninject`.

## Recommended setup (ReactiveUIBuilder)

The recommended approach for new projects is to use the `ReactiveUIBuilder` via the `UseReactiveUI` and `UseReactiveUIWith...` extensions. This ensures consistent registration of schedulers, activation/binding hooks, and view discovery.

Namespaces to import in your startup:

```csharp
using Avalonia; // AppBuilder
using ReactiveUI.Avalonia; // UseReactiveUI, RegisterReactiveUIViews* (core)
using ReactiveUI.Avalonia.Splat; // Autofac, DryIoc, Ninject, Microsoft.Extensions.DependencyInjection integrations
```

Minimal setup (no external DI container):

```csharp
public static class Program
{
    public static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp() => AppBuilder
        .Configure<App>()
        .UsePlatformDetect()
        .UseReactiveUI(rxui =>
        {
            // Optional: add custom registration here via rxui.WithRegistration(...)
        })
        .RegisterReactiveUIViewsFromEntryAssembly();
}
```

With Autofac:

```csharp
public static AppBuilder BuildAvaloniaApp() => AppBuilder
    .Configure<App>()
    .UsePlatformDetect()
    .UseReactiveUIWithAutofac(
        container =>
        {
            // Register your services/view models
            // container.RegisterType<MainViewModel>();
        },
        withResolver: resolver =>
        {
            // Optional: access the Autofac resolver/lifetime scope
        },
        withReactiveUIBuilder: rxui =>
        {
            // Optional: add ReactiveUI customizations
        })
    .RegisterReactiveUIViewsFromEntryAssembly();
```

With DryIoc:

```csharp
public static AppBuilder BuildAvaloniaApp() => AppBuilder
    .Configure<App>()
    .UsePlatformDetect()
    .UseReactiveUIWithDryIoc(
        container =>
        {
            // container.Register<MainViewModel>(Reuse.Singleton);
        },
        withReactiveUIBuilder: rxui =>
        {
            // Optional ReactiveUI customizations
        })
    .RegisterReactiveUIViewsFromEntryAssembly();
```

With Microsoft.Extensions.DependencyInjection:

```csharp
public static AppBuilder BuildAvaloniaApp() => AppBuilder
    .Configure<App>()
    .UsePlatformDetect()
    .UseReactiveUIWithMicrosoftDependencyResolver(
        services =>
        {
            // services.AddSingleton<MainViewModel>();
        },
        withResolver: sp =>
        {
            // Optional: access ServiceProvider
        })
    ;
```

Note: `UseReactiveUIWithMicrosoftDependencyResolver(...)` builds the `ServiceProvider` during setup, so make sure you register all services (including any `IViewFor<T>` views) in the `services => { ... }` callback.

With Ninject:

```csharp
public static AppBuilder BuildAvaloniaApp() => AppBuilder
    .Configure<App>()
    .UsePlatformDetect()
    .UseReactiveUIWithNinject(
        kernel =>
        {
            // kernel.Bind<MainViewModel>().ToSelf().InSingletonScope();
        },
        withReactiveUIBuilder: rxui =>
        {
            // Optional ReactiveUI customizations
        })
    .RegisterReactiveUIViewsFromEntryAssembly();
```

Notes
- `UseReactiveUI` registers the package-owned Avalonia scheduler from `ReactiveUI.Primitives.Avalonia` (or `ReactiveUI.Primitives.Avalonia.Reactive`) as ReactiveUI's main-thread sequencer/scheduler, and registers the Avalonia-specific activation and binding services.
- `RegisterReactiveUIViewsFromEntryAssembly()` scans your entry assembly and registers any types implementing `IViewFor<TViewModel>` for view location/navigation.
- For existing apps, you can keep using `UseReactiveUI()` without a DI container and register services into `Splat` directly if you prefer.

## Manual setup (without container mixins)

You can configure a custom container using the generic `UseReactiveUIWithDIContainer` if you don’t use one of the provided integrations:

```csharp
AppBuilder
    .Configure<App>()
    .UseReactiveUIWithDIContainer(
        containerFactory: () => new MyContainer(),
        containerConfig: container =>
        {
            // configure container
        },
        dependencyResolverFactory: container => new MySplatResolver(container))
    .RegisterReactiveUIViewsFromEntryAssembly();
```

## Quick example: first reactive view

```csharp
// View model
using ReactiveUI;

public class MyViewModel : ReactiveObject
{
    private string _greeting = "Hello, Reactive World!";
    public string Greeting
    {
        get => _greeting;
        set => this.RaiseAndSetIfChanged(ref _greeting, value);
    }
}
```

```xml
<!-- MainView.axaml -->
<UserControl x:Class="MyAvaloniaApp.Views.MainView"
             xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:rxui="using:ReactiveUI.Avalonia">
    <StackPanel HorizontalAlignment="Center" VerticalAlignment="Center">
        <TextBlock x:Name="GreetingTextBlock" FontSize="24"/>
    </StackPanel>
</UserControl>
```

```csharp
// MainView.axaml.cs
using ReactiveUI;
using ReactiveUI.Avalonia;
using System.Reactive.Disposables;

public partial class MainView : ReactiveUserControl<MyViewModel>
{
    public MainView()
    {
        InitializeComponent();
        ViewModel = new MyViewModel();

        this.WhenActivated(disposables =>
        {
            this.OneWayBind(ViewModel, vm => vm.Greeting, v => v.GreetingTextBlock.Text)
                .DisposeWith(disposables);
        });
    }
}
```

## API reference

### ReactiveUI.Avalonia (core)

Key extension methods on `AppBuilder`:
- `UseReactiveUI()` — initialize ReactiveUI for Avalonia (scheduler, activation, bindings)
- `UseReactiveUI(Action<ReactiveUIBuilder>)` — initialize with the `ReactiveUIBuilder` for additional configuration
- `RegisterReactiveUIViews(params Assembly[])` — scan and register views implementing `IViewFor<T>`
- `RegisterReactiveUIViewsFromEntryAssembly()` — convenience overload to scan the entry assembly
- `RegisterReactiveUIViewsFromAssemblyOf<TMarker>()` — scan a specific assembly
- `UseReactiveUIWithDIContainer<TContainer>(...)` — bring-your-own container integration via an `IDependencyResolver`

Important types registered by default:
- `IActivationForViewFetcher` ? `AvaloniaActivationForViewFetcher`
- `IPropertyBindingHook` ? `AutoDataTemplateBindingHook`
- `AvaloniaBindingModule` from `ReactiveUI.Binding.Avalonia`, which registers the property observer, the command binder and the view thread invoker. Those types live in that package; see its [threading page](https://www.reactiveui.net/docs/binding/threading/avalonia/).
- The main-thread sequencer/scheduler set to the matching `ReactiveUI.Primitives.Avalonia.*` `AvaloniaScheduler.Instance`

Controls and helpers:
- `RoutedViewHost` — view host that displays the view for the current `RoutingState`
- `LayoutViewHost` — a `RoutedViewHost` that wraps the routed view in the layout named by `[ViewLayout]`
- `ViewLayoutAttribute` — names the layout for a view, on the view or on its view model
- `ReactiveUserControl<TViewModel>`, `ReactiveWindow<TViewModel>` — base classes for reactive views

### ReactiveUI.Avalonia.Autofac

Extension methods on `AppBuilder` (namespace `Avalonia.ReactiveUI.Splat`):
- `UseReactiveUIWithAutofac(Action<ContainerBuilder> containerConfig, Action<AutofacDependencyResolver>? withResolver = null)`
- `UseReactiveUIWithAutofac(Action<ContainerBuilder> containerConfig, Action<AutofacDependencyResolver>? withResolver = null, Action<ReactiveUIBuilder>? withReactiveUIBuilder = null)`

What it does:
- Sets up `Splat` with Autofac, initializes ReactiveUI for Avalonia, builds your container, and optionally exposes the Autofac resolver.

### ReactiveUI.Avalonia.DryIoc

Extension methods on `AppBuilder` (namespace `ReactiveUI.Avalonia.Splat`):
- `UseReactiveUIWithDryIoc(Action<Container> containerConfig)`
- `UseReactiveUIWithDryIoc(Action<Container> containerConfig, Action<ReactiveUIBuilder>? withReactiveUIBuilder = null)`

What it does:
- Wires `Splat` to DryIoc, initializes ReactiveUI for Avalonia, and lets you register services on the container.

### ReactiveUI.Avalonia.Microsoft.Extensions.DependencyInjection

Extension methods on `AppBuilder` (namespace `ReactiveUI.Avalonia.Splat`):
- `UseReactiveUIWithMicrosoftDependencyResolver(Action<IServiceCollection> containerConfig, Action<IServiceProvider?>? withResolver = null)`
- `UseReactiveUIWithMicrosoftDependencyResolver(Action<IServiceCollection> containerConfig, Action<IServiceProvider?>? withResolver = null, Action<ReactiveUIBuilder>? withReactiveUIBuilder = null)`

What it does:
- Sets up `Splat` using `IServiceCollection`/`ServiceProvider`, initializes ReactiveUI for Avalonia, and exposes the built provider if you need it.

### ReactiveUI.Avalonia.Ninject

Extension methods on `AppBuilder` (namespace `ReactiveUI.Avalonia.Splat`):
- `UseReactiveUIWithNinject(Action<StandardKernel> containerConfig)`
- `UseReactiveUIWithNinject(Action<StandardKernel> containerConfig, Action<ReactiveUIBuilder>? withReactiveUIBuilder = null)`

What it does:
- Wires `Splat` to Ninject, initializes ReactiveUI for Avalonia, and lets you configure bindings on the kernel.

## Tutorial: Mastering ReactiveUI with Avalonia

Welcome to the `ReactiveUI.Avalonia` guide! This tutorial walks you through setting up an Avalonia app with ReactiveUI. We start with the basics and build up to a reactive application.

`ReactiveUI.Avalonia` provides the necessary bindings and helpers to seamlessly integrate the ReactiveUI MVVM framework with your Avalonia projects, enabling elegant, testable, and maintainable code.

### Chapter 1: Getting Started - Your First Reactive View

#### 1. Installation

Add the `ReactiveUI.Avalonia` package to your Avalonia application project file.

```xml
<PackageReference Include="ReactiveUI.Avalonia" Version="11.3.0" />
```

#### 2. Initialization (recommended)

Use the builder-based setup shown above (see "Recommended setup"). For a minimal variant:

```csharp
AppBuilder.Configure<App>()
    .UsePlatformDetect()
    .UseReactiveUI()
    .RegisterReactiveUIViewsFromEntryAssembly();
```

#### 3. Create a ViewModel

```csharp
using ReactiveUI;

public class MyViewModel : ReactiveObject
{
    private string _greeting;

    public string Greeting
    {
        get => _greeting;
        set => this.RaiseAndSetIfChanged(ref _greeting, value);
    }

    public MyViewModel() => Greeting = "Hello, Reactive World!";
}
```

#### 4. Create a Reactive View

```xml
<!-- MainView.axaml -->
<UserControl x:Class="MyAvaloniaApp.Views.MainView"
             xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:rxui="using:ReactiveUI.Avalonia">
    <StackPanel HorizontalAlignment="Center" VerticalAlignment="Center">
        <TextBlock x:Name="GreetingTextBlock" FontSize="24"/>
    </StackPanel>
</UserControl>
```

```csharp
// MainView.axaml.cs
using ReactiveUI;
using ReactiveUI.Avalonia;
using System.Reactive.Disposables;

public partial class MainView : ReactiveUserControl<MyViewModel>
{
    public MainView()
    {
        InitializeComponent();
        ViewModel = new MyViewModel();

        this.WhenActivated(disposables =>
        {
            this.OneWayBind(ViewModel, vm => vm.Greeting, v => v.GreetingTextBlock.Text)
                .DisposeWith(disposables);
        });
    }
}
```

### Chapter 2: Handling User Interaction with ReactiveCommands

Add a command to the view model and bind it in the view.

```csharp
using ReactiveUI;
using System;
using System.Reactive;

public class MyViewModel : ReactiveObject
{
    public ReactiveCommand<Unit, Unit> GenerateGreetingCommand { get; }

    private string _greeting = "Hello, Reactive World!";
    public string Greeting
    {
        get => _greeting;
        set => this.RaiseAndSetIfChanged(ref _greeting, value);
    }

    public MyViewModel()
    {
        GenerateGreetingCommand = ReactiveCommand.Create(() =>
        {
            Greeting = $"Hello from Avalonia! The time is {DateTime.Now.ToLongTimeString()}";
        });
    }
}
```

```xml
<StackPanel HorizontalAlignment="Center" VerticalAlignment="Center">
    <TextBlock x:Name="GreetingTextBlock" FontSize="24"/>
    <Button x:Name="GenerateGreetingButton" Content="Generate" Margin="0,20,0,0"/>
</StackPanel>
```

```csharp
this.WhenActivated(disposables =>
{
    this.OneWayBind(ViewModel, vm => vm.Greeting, v => v.GreetingTextBlock.Text)
        .DisposeWith(disposables);

    this.BindCommand(ViewModel, vm => vm.GenerateGreetingCommand, v => v.GenerateGreetingButton)
        .DisposeWith(disposables);
});
```

### Chapter 3: Navigating with `RoutedViewHost`

Set up a router and display views based on navigation state.

```csharp
using ReactiveUI;

public class AppViewModel : ReactiveObject, IScreen
{
    public RoutingState Router { get; } = new RoutingState();

    public AppViewModel() => _ = Router.Navigate.Execute(new MyViewModel()).Subscribe();
}
```

`ReactiveCommand.Execute` returns a cold observable. Subscribe to or await the result; discarding it does not perform
the navigation.

```xml
<!-- MainWindow.axaml -->
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:rxui="using:ReactiveUI.Avalonia"
        x:Class="MyAvaloniaApp.MainWindow">
    <Grid>
        <rxui:RoutedViewHost Router="{Binding Router}" />
    </Grid>
</Window>
```

Register views manually or scan assemblies:

```csharp
using ReactiveUI;
using ReactiveUI.Avalonia;
using Splat;

Locator.CurrentMutable.Register(() => new MainView(), typeof(IViewFor<MyViewModel>));
// or:
AppBuilder.Configure<App>().UseReactiveUI().RegisterReactiveUIViewsFromEntryAssembly();
```

### Chapter 4: Sharing a layout with `LayoutViewHost`

Several routed views often share the same chrome, such as a header and footer around every sign-in page.
`LayoutViewHost` works like `RoutedViewHost`, and also wraps each routed view in the layout the view asks for.

Name the layout with `[ViewLayout]` on the view or on its view model. An attribute on the view wins.

```csharp
[ViewLayout(typeof(AuthLayoutViewModel))]
public partial class LoginView : ReactiveUserControl<LoginViewModel>
{
}
```

```xml
<rxui:LayoutViewHost Router="{Binding Router}" />
```

The attribute takes one of two kinds of type:

- A layout view model type. The host gets the view model, then finds its view through the `IViewLocator`.
- A layout view type that derives from `ContentControl`. The host uses the control directly.

The host asks the dependency resolver for the type first. If the type is not registered, the host uses its public
parameterless constructor.

The layout view must be a `ContentControl`. The host assigns the routed view to the layout's `Content`, and the layout
draws its chrome around that content through its `ContentTemplate` or `Template`:

```xml
<!-- AuthLayout.axaml: a ReactiveUserControl<AuthLayoutViewModel> -->
<UserControl.ContentTemplate>
    <DataTemplate>
        <DockPanel>
            <TextBlock DockPanel.Dock="Top" Text="Welcome" />
            <ContentPresenter Content="{Binding}" />
        </DockPanel>
    </DataTemplate>
</UserControl.ContentTemplate>
```

How the host treats layouts during navigation:

- Views that name the same layout type one after another share one layout instance, so the chrome stays in place.
- A view that names a different layout type gets a new layout.
- A view with no `[ViewLayout]` is shown directly, and the host lets go of the previous layout.
- If the layout type does not lead to a `ContentControl`, the host logs a warning and shows the view directly.

## Thanks

We want to thank the following contributors and libraries that help make ReactiveUI.Avalonia possible:

### Core Libraries

  - **Avalonia UI**: [Avalonia](https://avaloniaui.net/) - The cross-platform UI framework.
  - **System.Reactive**: [Reactive Extensions for .NET](https://github.com/dotnet/reactive) - The foundation of ReactiveUI's asynchronous API.
  - **Splat**: [Splat](https://github.com/reactiveui/splat) - Cross-platform utilities and service location.
  - **ReactiveUI**: [ReactiveUI](https://github.com/reactiveui/reactiveui) - The core MVVM framework.

## Sponsors

[JetBrains](https://www.jetbrains.com/) gives ReactiveUI's maintainers licences for its tools through its
[open source support programme](https://www.jetbrains.com/community/opensource/).
[Anthropic](https://www.anthropic.com/) supports them with [Claude](https://claude.com/) through
[Claude for Open Source](https://claude.com/contact-sales/claude-for-oss).
[OpenAI](https://openai.com/) supports them with [Codex](https://openai.com/codex/) through
[Codex for Open Source](https://developers.openai.com/community/codex-for-oss).
[Snyk](https://snyk.io/) gives the maintainers access to security tools through its
[Secure Developer Program](https://snyk.io/open-source/).

[![JetBrains](https://raw.githubusercontent.com/reactiveui/website/main/docs/images/sponsors/jetbrains.svg)](https://www.jetbrains.com/)
[![Claude by Anthropic](https://raw.githubusercontent.com/reactiveui/website/main/docs/images/sponsors/claude.svg)](https://claude.com/)
[![OpenAI](https://raw.githubusercontent.com/reactiveui/website/main/docs/images/sponsors/openai.svg)](https://openai.com/codex/)
[![Sponsored by Snyk](https://raw.githubusercontent.com/reactiveui/website/e37a112f97ea2e9ea54b21bb7ed9e56df034d618/docs/images/sponsors/snyk.svg)](https://snyk.io/)

See [our sponsors](https://www.reactiveui.net/sponsors/) for more information.
JetBrains, Claude, Anthropic, OpenAI and Codex names and logos are trademarks of their respective owners.
Snyk and the Snyk logo are trademarks of Snyk Ltd.

## Contribute

ReactiveUI.Avalonia is part of [ReactiveUI](https://github.com/reactiveui) and is released under the [MIT license](https://github.com/reactiveui/ReactiveUI.Avalonia/blob/main/LICENSE). We welcome contributions of every size, from bug reports and documentation to features and tests.

- **Questions:** ask in [GitHub Discussions](https://github.com/reactiveui/ReactiveUI.Avalonia/discussions).
- **Bugs and feature requests:** open a [GitHub issue](https://github.com/reactiveui/ReactiveUI.Avalonia/issues/new/choose).
- **Larger changes:** open an issue or discussion first, so we can agree on the approach before you start.
- **Contributor guide:** read [reactiveui.net/contribute](https://www.reactiveui.net/contribute/) for [building and testing](https://www.reactiveui.net/contribute/building-and-testing/) and [pull requests](https://www.reactiveui.net/contribute/pull-requests/).

### Coding standards

Every pull request must meet these standards. The build checks most of them.

- Follow the [ReactiveUI C# style guide](https://www.reactiveui.net/contribute/software-style-guide/code-style/).
- The repository's `.editorconfig` and the StyleSharp, PerformanceSharp and SecuritySharp analyzers run on every build. Fix each finding in the code. Do not suppress it or relax the `.editorconfig`.
- Add tests for every bug fix and new feature.
- Document public APIs with XML documentation comments.
- Write commit messages in the [Conventional Commits](https://www.reactiveui.net/contribute/software-style-guide/commit-message-convention/) format.
- Follow the [Code of Conduct](https://github.com/reactiveui/.github/blob/main/CODE_OF_CONDUCT.md).

### Support the project

- Sponsor the maintainers on GitHub Sponsors: [reactivemarbles](https://github.com/sponsors/reactivemarbles), [glennawatson](https://github.com/sponsors/glennawatson) and [chrispulman](https://github.com/sponsors/chrispulman).
- Ask your employer to support open source, for example with the [balanced employee IP agreement](https://github.com/github/balanced-employee-ip-agreement).

## License

ReactiveUI.Avalonia is licensed under the [MIT License](https://github.com/reactiveui/ReactiveUI.Avalonia/blob/main/LICENSE).
