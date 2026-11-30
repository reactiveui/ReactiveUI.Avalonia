// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using TUnit.Core.Interfaces;

namespace ReactiveUI.Avalonia.Example.Tests;

/// <summary>Runs executor regression tests outside the headless dispatch queue to avoid nested dispatch.</summary>
public sealed class CallerTestExecutor : ITestExecutor
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ValueTask ExecuteTest(TestContext context, Func<ValueTask> action) => action();
}
