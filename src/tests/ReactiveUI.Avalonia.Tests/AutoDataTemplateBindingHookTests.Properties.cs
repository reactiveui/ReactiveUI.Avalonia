// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Linq.Expressions;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using CsCheck;

namespace ReactiveUI.Avalonia.Tests;

/// <summary>Property tests for the binding hook, checked against a truth-table model.</summary>
public partial class AutoDataTemplateBindingHookTests
{
    /// <summary>The name kind that is the exact Items property.</summary>
    private const int ItemsName = 0;

    /// <summary>The name kind that is the exact ItemsSource property.</summary>
    private const int ItemsSourceName = 1;

    /// <summary>The name kind that is a case variant of Items.</summary>
    private const int LowerItemsName = 2;

    /// <summary>The name kind that is a case variant of ItemsSource.</summary>
    private const int UpperItemsSourceName = 3;

    /// <summary>The name kind that is the empty name.</summary>
    private const int EmptyName = 4;

    /// <summary>The name kind that is generated random text.</summary>
    private const int RandomName = 5;

    /// <summary>The sender kind that is a list box.</summary>
    private const int ListBoxSender = 0;

    /// <summary>The sender kind that is a combo box.</summary>
    private const int ComboBoxSender = 1;

    /// <summary>The sender kind that is a plain items control.</summary>
    private const int ItemsControlSender = 2;

    /// <summary>The sender kind that is a button.</summary>
    private const int ButtonSender = 3;

    /// <summary>The sender kind that is null.</summary>
    private const int NullSender = 4;

    /// <summary>The sender kind that is a plain object.</summary>
    private const int ObjectSender = 5;

    /// <summary>The largest number of observed changes in a chain.</summary>
    private const int MaxChain = 5;

    /// <summary>The largest number of data templates on a control.</summary>
    private const int MaxDataTemplates = 3;

    /// <summary>The binding directions the hook is run with.</summary>
    private static readonly BindingDirection[] _directions = Enum.GetValues<BindingDirection>();

    /// <summary>Generates a random chain of observed change descriptions.</summary>
    private static readonly Gen<List<ChangeSpec>> _chainGen =
        Gen.Int[ListBoxSender, ObjectSender]
            .Select(Gen.Int[ItemsName, RandomName], Gen.Bool, Gen.Int[0, MaxDataTemplates], Gen.String[0, 3])
            .Select(static t => new ChangeSpec(t.Item1, t.Item2, t.Item3, t.Item4, t.Item5))
            .List[0, MaxChain];

    /// <summary>Verifies that the hook assigns the default template exactly when the model says so and never replaces a template.</summary>
    /// <param name="cancellationToken">The cancellation token for the test.</param>
    /// <returns>A task representing the asynchronous test operation.</returns>
    [Test]
    public async Task ExecuteHook_AssignsTemplateOnlyWhenModelAllows_AndIsIdempotent(CancellationToken cancellationToken) =>
        await Assert.That(() => _chainGen.Select(Gen.Int[0, _directions.Length - 1], Gen.Bool, Gen.Bool).Sample(
            sample =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (chain, directionIndex, hasSource, hasViewModelDelegate) = sample;
                return HookFollowsModel(chain, _directions[directionIndex], hasSource, hasViewModelDelegate);
            },
            threads: 1)).ThrowsNothing();

    /// <summary>Runs the hook twice over a chain and compares the result with the model.</summary>
    /// <param name="chain">The chain of changes the view properties delegate returns.</param>
    /// <param name="direction">The binding direction.</param>
    /// <param name="hasSource">Whether a source object is supplied.</param>
    /// <param name="hasViewModelDelegate">Whether the view model properties delegate is supplied.</param>
    /// <returns><see langword="true"/> when every invariant held.</returns>
    private static bool HookFollowsModel(List<ChangeSpec> chain, BindingDirection direction, bool hasSource, bool hasViewModelDelegate)
    {
        var hook = new AutoDataTemplateBindingHook();
        var changes = chain.ConvertAll(static spec => spec.Build());
        var observed = changes.ConvertAll(static change => (IObservedChange<object, object>)change.Change).ToArray();
        Func<IObservedChange<object, object>[]> viewProperties = () => observed;
        Func<IObservedChange<object, object>[]>? viewModelProperties = hasViewModelDelegate ? static () => [] : null;

        var source = hasSource ? new object() : null;
        var first = hook.ExecuteHook(source, new(), viewModelProperties!, viewProperties, direction);
        var afterFirst = changes.ConvertAll(static change => change.Control?.ItemTemplate);
        var second = hook.ExecuteHook(source, new(), viewModelProperties!, viewProperties, direction);
        var afterSecond = changes.ConvertAll(static change => change.Control?.ItemTemplate);

        return first && second && afterFirst.SequenceEqual(afterSecond) && TemplatesMatchModel(changes, afterFirst);
    }

    /// <summary>Checks the templates after one hook run against the truth table.</summary>
    /// <param name="changes">The built changes.</param>
    /// <param name="templates">The item templates of each change's control after the run.</param>
    /// <returns><see langword="true"/> when only the last change could have received the default template.</returns>
    private static bool TemplatesMatchModel(List<BuiltChange> changes, List<IDataTemplate?> templates)
    {
        for (var i = 0; i < changes.Count; i++)
        {
            var change = changes[i];
            var assigned = i == changes.Count - 1 && change.WouldAssign;
            var expected = assigned ? null : change.InitialTemplate;
            if (change.Control is null)
            {
                continue;
            }

            var ok = assigned
                ? templates[i] is not null && !ReferenceEquals(templates[i], expected)
                : ReferenceEquals(templates[i], expected);
            if (!ok)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Describes one observed change to build.</summary>
    /// <param name="SenderKind">The kind of sender.</param>
    /// <param name="NameKind">The kind of property name.</param>
    /// <param name="HasTemplate">Whether the control already has an item template.</param>
    /// <param name="DataTemplateCount">The number of data templates on the control.</param>
    /// <param name="Text">The generated text used by the random name kind.</param>
    private sealed record ChangeSpec(int SenderKind, int NameKind, bool HasTemplate, int DataTemplateCount, string Text)
    {
        /// <summary>Builds the observed change and the state needed to check it.</summary>
        /// <returns>The built change.</returns>
        public BuiltChange Build()
        {
            var sender = CreateSender();
            var control = sender as ItemsControl;
            IDataTemplate? initial = null;
            if (control is not null)
            {
                initial = ConfigureControl(control);
            }

            var wouldAssign = control is not null && NameKind is ItemsName or ItemsSourceName && !HasTemplate && DataTemplateCount == 0;
            var change = new ObservedChange<object, object>(sender!, CreateExpression(), null!);
            return new(change, control, initial, wouldAssign);
        }

        /// <summary>Applies the existing template and data templates to a control.</summary>
        /// <param name="control">The control to configure.</param>
        /// <returns>The item template the control starts with.</returns>
        private IDataTemplate? ConfigureControl(ItemsControl control)
        {
            if (HasTemplate)
            {
                control.ItemTemplate = new FuncDataTemplate<object>(static (_, _) => new TextBlock(), true);
            }

            for (var i = 0; i < DataTemplateCount; i++)
            {
                control.DataTemplates.Add(new FuncDataTemplate<object>(static (_, _) => new TextBlock(), true));
            }

            return control.ItemTemplate;
        }

        /// <summary>Creates the sender for the sender kind.</summary>
        /// <returns>The sender, or null for the null kind.</returns>
        private object? CreateSender() => SenderKind switch
        {
            ListBoxSender => new ListBox(),
            ComboBoxSender => new ComboBox(),
            ItemsControlSender => new ItemsControl(),
            ButtonSender => new Button(),
            NullSender => null,
            _ => new object(),
        };

        /// <summary>Creates the expression that names the changed property.</summary>
        /// <returns>The expression.</returns>
        private Expression CreateExpression()
        {
            var parameter = Expression.Parameter(typeof(ItemsControl), "x");
            return NameKind switch
            {
                ItemsName => Expression.Property(parameter, nameof(ItemsControl.Items)),
                ItemsSourceName => Expression.Property(parameter, nameof(ItemsControl.ItemsSource)),
                LowerItemsName => Expression.Parameter(typeof(object), "items"),
                UpperItemsSourceName => Expression.Parameter(typeof(object), "ITEMSSOURCE"),
                EmptyName => Expression.Parameter(typeof(object), string.Empty),
                _ => Expression.Parameter(typeof(object), Text),
            };
        }
    }

    /// <summary>An observed change with the state of its control before the hook ran.</summary>
    /// <param name="Change">The observed change.</param>
    /// <param name="Control">The sender as an items control, or null when it is not one.</param>
    /// <param name="InitialTemplate">The item template the control started with.</param>
    /// <param name="WouldAssign">Whether the model says the hook assigns the default template when this is the last change.</param>
    private sealed record BuiltChange(ObservedChange<object, object> Change, ItemsControl? Control, IDataTemplate? InitialTemplate, bool WouldAssign);
}
