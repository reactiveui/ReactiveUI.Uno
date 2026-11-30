// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Linq.Expressions;
using System.Reflection;
using CsCheck;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace ReactiveUI.Uno.Tests.Observable;

/// <summary>Property tests for the dependency property affinity lookup.</summary>
public partial class DependencyObjectObservableForPropertyTests
{
    /// <summary>The affinity when no dependency property is found.</summary>
    private const int NoAffinity = 0;

    /// <summary>The prefix that keeps a generated property name from matching a real dependency property.</summary>
    private const string UnknownNamePrefix = "Zz";

    /// <summary>The types the lookup is tried against, including ones that are not dependency objects.</summary>
    private static readonly Type[] CandidateTypes =
    [
        typeof(object),
        typeof(string),
        typeof(int),
        typeof(int[]),
        typeof(List<>),
        typeof(IDisposable),
        typeof(int?),
        typeof(DependencyObject),
        typeof(UIElement),
        typeof(FrameworkElement),
        typeof(Control),
        typeof(ContentControl),
        typeof(ItemsControl),
        typeof(Button),
        typeof(TextBlock),
        typeof(Grid),
        typeof(Page),
    ];

    /// <summary>The candidate types whose static dependency properties can be read in this environment.</summary>
    private static readonly Type[] TypePool = [.. CandidateTypes.Where(static type => IsLookupSupported(type, nameof(FrameworkElement.Width)))];

    /// <summary>The non-dependency-object types in the pool.</summary>
    private static readonly Type[] NonDependencyObjectPool = [.. TypePool.Where(static type => !typeof(DependencyObject).IsAssignableFrom(type))];

    /// <summary>Generates property names that are real, empty, blank, suffixed or arbitrary.</summary>
    private static readonly Gen<string> NameGen = Gen.OneOf(
        Gen.OneOf("Width", "Tag", "Content", "Height", "WidthProperty", string.Empty, " "),
        Gen.String,
        Gen.String.Select(static text => $"{text}Property"),
        Gen.Char.Array[0, 300].Select(static chars => new string(chars)));

    /// <summary>Known dependency properties with whether the type exposes them.</summary>
    private static readonly (Type Type, string Name, bool Exists)[] OracleTable =
    [
        .. new (Type Type, string Name, bool Exists)[]
        {
            (typeof(FrameworkElement), "Width", true),
            (typeof(FrameworkElement), "Tag", true),
            (typeof(FrameworkElement), "IsHitTestVisible", true),
            (typeof(Button), "Width", true),
            (typeof(Button), "Content", true),
            (typeof(ContentControl), "Content", true),
            (typeof(TextBlock), "Text", true),
            (typeof(FrameworkElement), "Content", false),
            (typeof(TextBlock), "Content", false),
            (typeof(DependencyObject), "Width", false),
        }.Where(static entry => IsLookupSupported(entry.Type, entry.Name)),
    ];

    /// <summary>Returns only zero or the dependency property affinity and never throws for any type and name.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task GetAffinityForObject_AnyTypeAndName_ReturnsZeroOrSixWithoutThrowing() =>
        await Assert.That(() => Gen.Select(Gen.OneOf(TypePool), NameGen, Gen.Bool).Sample(triple =>
        {
            var affinity = _sut.GetAffinityForObject(triple.Item1, triple.Item2, triple.Item3);
            return affinity is NoAffinity or ExpectedDependencyObjectAffinity;
        })).ThrowsNothing();

    /// <summary>Returns zero for every type that is not a dependency object.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task GetAffinityForObject_NonDependencyObjectType_ReturnsZero() =>
        await Assert.That(() => Gen.Select(Gen.OneOf(NonDependencyObjectPool), NameGen, Gen.Bool).Sample(triple =>
            _sut.GetAffinityForObject(triple.Item1, triple.Item2, triple.Item3) == NoAffinity)).ThrowsNothing();

    /// <summary>Matches known dependency properties, rejects unknown names, ignores beforeChanged and is stable across calls.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task GetAffinityForObject_DependencyObjectType_MatchesOracleAndIgnoresBeforeChanged() =>
        await Assert.That(() => Gen.Select(Gen.Int[0, OracleTable.Length - 1], NameGen, Gen.Bool).Sample(triple =>
        {
            var (type, name, exists) = OracleTable[triple.Item1];
            var expected = exists ? ExpectedDependencyObjectAffinity : NoAffinity;
            var unknown = $"{UnknownNamePrefix}{triple.Item2}";

            return _sut.GetAffinityForObject(type, name, triple.Item3) == expected
                && _sut.GetAffinityForObject(type, name, !triple.Item3) == expected
                && _sut.GetAffinityForObject(type, unknown, triple.Item3) == NoAffinity
                && _sut.GetAffinityForObject(type, unknown, triple.Item3) == NoAffinity;
        })).ThrowsNothing();

    /// <summary>Rejects any sender that is not a dependency object with an argument exception for the sender.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task GetNotificationForProperty_NonDependencyObjectSender_ThrowsArgumentExceptionForSender() =>
        await Assert.That(() => Gen.Select(
            Gen.OneOf(
                Gen.Int.Select(static value => (object)value),
                Gen.String.Select(static text => (object)text),
                Gen.Const(static () => new object())),
            NameGen).Sample(pair =>
        {
            Expression<Func<object>> expression = () => pair.Item1;
            try
            {
                _ = _sut.GetNotificationForProperty(pair.Item1, expression, pair.Item2);
                return false;
            }
            catch (ArgumentException ex)
            {
                return ex.ParamName == "sender" && ex is not ArgumentNullException;
            }
        })).ThrowsNothing();

    /// <summary>Determines whether the type's static dependency properties can be read, which needs a UI runtime for some Uno types.</summary>
    /// <param name="type">The type to inspect.</param>
    /// <param name="name">The property name to look up.</param>
    /// <returns>True when the lookup completes; false when a type initializer fails in this environment.</returns>
    private static bool IsLookupSupported(Type type, string name)
    {
        try
        {
            _ = new DependencyObjectObservableForProperty().GetAffinityForObject(type, name, beforeChanged: false);
            return true;
        }
        catch (TargetInvocationException ex) when (ex.InnerException is TypeInitializationException)
        {
            return false;
        }
    }
}
