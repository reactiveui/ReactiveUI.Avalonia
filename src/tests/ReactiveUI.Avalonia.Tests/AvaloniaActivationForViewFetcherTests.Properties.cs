// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using CsCheck;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Property tests for activation affinity and the distinct activation stream.</summary>
public partial class AvaloniaActivationForViewFetcherTests
{
    /// <summary>The affinity the fetcher reports for Avalonia visuals.</summary>
    private const int VisualAffinity = 10;

    /// <summary>The longest random event sequence.</summary>
    private const int MaxEvents = 20;

    /// <summary>The number of generated cases for tests that create a window each time.</summary>
    private const int WindowIterations = 40;

    /// <summary>The types the affinity property draws from, covering Avalonia, ReactiveUI, test and framework types.</summary>
    private static readonly Type[] _types =
    [
        .. LoadTypes(typeof(Visual).Assembly),
        .. LoadTypes(typeof(Control).Assembly),
        .. LoadTypes(typeof(ReactiveObject).Assembly),
        .. LoadTypes(typeof(AvaloniaActivationForViewFetcherTests).Assembly),
        .. LoadTypes(typeof(object).Assembly).Take(MaxEvents * MaxEvents),
    ];

    /// <summary>Generates a random sequence of active or inactive events.</summary>
    private static readonly Gen<List<bool>> _eventsGen = Gen.Bool.List[0, MaxEvents];

    /// <summary>Verifies that the affinity is the visual affinity for visual types and zero otherwise, without throwing.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetAffinityForView_MatchesVisualAssignability_ForAnyType(CancellationToken cancellationToken) =>
        await Assert.That(() => Gen.Int[0, _types.Length - 1].Sample(
            index =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var type = _types[index];
                var expected = typeof(Visual).IsAssignableFrom(type) ? VisualAffinity : 0;
                return new AvaloniaActivationForViewFetcher().GetAffinityForView(type) == expected;
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that a non-visual activatable view emits exactly false and completes.</summary>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetActivationForView_NonVisual_EmitsFalseAndCompletes()
    {
        var emitted = new List<bool>();
        var completed = false;

        using var subscription = new AvaloniaActivationForViewFetcher()
            .GetActivationForView(new ActivatableOnly())
            .SubscribeSafe(emitted.Add, static error => throw error, () => completed = true);

        await Assert.That(emitted).IsEquivalentTo([false]);
        await Assert.That(completed).IsTrue();
    }

    /// <summary>Verifies that control activation emits the distinct loaded states and stops after disposal.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetActivationForView_Control_EmitsDistinctStates_UntilDisposed(CancellationToken cancellationToken) =>
        await Assert.That(() => _eventsGen.Select(Gen.Int[0, MaxEvents]).Sample(
            sample =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (events, disposeAt) = sample;
                var button = new ActivatableButton();
                var emitted = new List<bool>();
                var subscription = new AvaloniaActivationForViewFetcher().GetActivationForView(button).SubscribeSafe(emitted.Add, static error => throw error);

                for (var i = 0; i < events.Count; i++)
                {
                    if (i == disposeAt)
                    {
                        subscription.Dispose();
                    }

                    button.RaiseEvent(new(events[i] ? Button.LoadedEvent : Button.UnloadedEvent));
                }

                subscription.Dispose();
                return emitted.SequenceEqual(DistinctUntilChanged(events.Take(disposeAt)));
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Verifies that visual activation emits the distinct attached states and stops after disposal.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task GetActivationForView_Visual_EmitsDistinctStates_UntilDisposed(CancellationToken cancellationToken) =>
        await Assert.That(() => _eventsGen.Select(Gen.Int[0, MaxEvents]).Sample(
            sample =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (desired, disposeAt) = sample;
                return VisualEmitsDistinctStates(desired, disposeAt);
            },
            iter: WindowIterations,
            threads: 1)).ThrowsNothing();

    /// <summary>Drives a visual in and out of a shown window and compares the emissions with the model.</summary>
    /// <param name="desired">The attached states to move the visual to.</param>
    /// <param name="disposeAt">The step before which the subscription is disposed.</param>
    /// <returns><see langword="true"/> when the emissions matched the model.</returns>
    private static bool VisualEmitsDistinctStates(List<bool> desired, int disposeAt)
    {
        var host = new VisualHost();
        var visual = new ActivatableVisual();
        var window = new Window { Content = host };
        var emitted = new List<bool>();
        var subscription = new AvaloniaActivationForViewFetcher().GetActivationForView(visual).SubscribeSafe(emitted.Add, static error => throw error);
        var attached = false;

        try
        {
            window.Show();
            for (var i = 0; i < desired.Count; i++)
            {
                if (i == disposeAt)
                {
                    subscription.Dispose();
                }

                attached = MoveVisual(host, visual, attached, desired[i]);
            }

            subscription.Dispose();
            return emitted.SequenceEqual(DistinctUntilChanged(desired.Take(disposeAt)).SkipWhile(static state => !state));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Moves a visual into or out of the host when the wanted state differs from the current one.</summary>
    /// <param name="host">The host.</param>
    /// <param name="visual">The visual.</param>
    /// <param name="attached">Whether the visual is currently attached.</param>
    /// <param name="wanted">The wanted state.</param>
    /// <returns>The new attached state.</returns>
    private static bool MoveVisual(VisualHost host, Visual visual, bool attached, bool wanted)
    {
        if (wanted == attached)
        {
            return attached;
        }

        if (wanted)
        {
            host.AddChild(visual);
        }
        else
        {
            host.RemoveChild(visual);
        }

        return wanted;
    }

    /// <summary>Removes consecutive duplicates from a sequence.</summary>
    /// <param name="values">The values.</param>
    /// <returns>The values without consecutive duplicates.</returns>
    private static List<bool> DistinctUntilChanged(IEnumerable<bool> values)
    {
        var result = new List<bool>();
        foreach (var value in values)
        {
            if (result.Count == 0 || result[^1] != value)
            {
                result.Add(value);
            }
        }

        return result;
    }

    /// <summary>Loads the types of an assembly, keeping the ones that load.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <returns>The loadable types.</returns>
    private static IEnumerable<Type> LoadTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.OfType<Type>();
        }
    }
}
