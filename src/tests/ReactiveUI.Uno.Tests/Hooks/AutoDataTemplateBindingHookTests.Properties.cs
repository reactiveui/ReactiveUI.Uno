// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Linq.Expressions;
using CsCheck;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace ReactiveUI.Uno.Tests;

/// <summary>Property tests for the binding hook on senders that are not items controls.</summary>
public partial class AutoDataTemplateBindingHookTests
{
    /// <summary>The longest generated list of observed changes.</summary>
    private const int MaxObservedChanges = 6;

    /// <summary>Generates senders that are never an items control.</summary>
    private static readonly Gen<object> SenderGen = Gen.OneOf(
        Gen.Int.Select(static value => (object)value),
        Gen.String.Select(static text => (object)text),
        Gen.Const(static () => new object()));

    /// <summary>Returns true without reading the view model properties for every list of non-items-control senders.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ExecuteHook_NonItemsControlSenders_ReturnsTrueWithoutReadingViewModelProperties() =>
        await Assert.That(static () => Gen.Select(
            SenderGen.Array[0, MaxObservedChanges],
            Gen.OneOf(Enum.GetValues<BindingDirection>())).Sample(static pair =>
        {
            var changes = new IObservedChange<object, object>[pair.Item1.Length];
            for (var i = 0; i < changes.Length; i++)
            {
                var sender = pair.Item1[i];
                Expression<Func<object?>> expression = () => sender;
                changes[i] = new ObservedChange<object, object>(sender, expression, new());
            }

            var viewModelReads = 0;
            AutoDataTemplateBindingHook hook = new();
            var result = hook.ExecuteHook(
                null,
                new(),
                () =>
                {
                    viewModelReads++;
                    return [];
                },
                () => changes,
                pair.Item2);

            return result && viewModelReads == 0;
        })).ThrowsNothing();
}
