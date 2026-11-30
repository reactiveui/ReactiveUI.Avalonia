// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace ReactiveUI.Avalonia.Example.ViewModels;

/// <summary>An immutable feature description resolved through an automatic item template.</summary>
/// <param name="Name">The feature description.</param>
[System.Diagnostics.DebuggerDisplay("FeatureViewModel: {ToString(),nq}")]
public sealed record FeatureViewModel(string Name);
