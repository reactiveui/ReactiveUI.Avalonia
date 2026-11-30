// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using Avalonia.Metadata;

[assembly: XmlnsDefinition("http://reactiveui.net", "ReactiveUI.Avalonia")]
[assembly: XmlnsDefinition("http://reactiveui.net", "ReactiveUI.Avalonia.Reactive")]

// Allow test projects to access internal types for unit testing
[assembly: InternalsVisibleTo("ReactiveUI.Avalonia.Tests")]
[assembly: InternalsVisibleTo("ReactiveUI.Avalonia.Microsoft.Tests")]
[assembly: InternalsVisibleTo("ReactiveUI.Avalonia.DryIoc.Tests")]
[assembly: InternalsVisibleTo("ReactiveUI.Avalonia.Reactive.Tests")]
[assembly: InternalsVisibleTo("ReactiveUI.Avalonia.Microsoft.Reactive.Tests")]
[assembly: InternalsVisibleTo("ReactiveUI.Avalonia.DryIoc.Reactive.Tests")]
