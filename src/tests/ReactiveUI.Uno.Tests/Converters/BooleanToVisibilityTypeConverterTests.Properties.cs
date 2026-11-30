// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using Microsoft.UI.Xaml;
#if REACTIVE_SHIM
using ReactiveUI.Uno.Reactive;
#else
using ReactiveUI.Uno;
#endif
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace ReactiveUI.Uno.Tests.Converters;

/// <summary>Property tests for BooleanToVisibilityTypeConverter.</summary>
public partial class BooleanToVisibilityTypeConverterTests
{
    /// <summary>The highest hint value that includes every defined flag combination.</summary>
    private const int MaxHintBits = 7;

    /// <summary>The Inverse flag bit of <see cref="BooleanToVisibilityHint"/>.</summary>
    private const int InverseBit = 2;

    /// <summary>The affinity the converter reports.</summary>
    private const int ReportedAffinity = 2;

    /// <summary>Generates hints that are absent, valid flag combinations, or unrelated objects.</summary>
    private static readonly Gen<object?> HintGen = Gen.OneOf(
        Gen.Const(static () => (object?)null),
        Gen.Int[0, MaxHintBits].Select(static bits => (object?)(BooleanToVisibilityHint)bits),
        Gen.String.Select(static text => (object?)text),
        Gen.Int.Select(static number => (object?)number));

    /// <summary>Generates boxed values that look like the Inverse hint but are not hints.</summary>
    private static readonly Gen<object?> LookalikeHintGen = Gen.OneOf(
        Gen.Const(static () => (object?)Visibility.Visible),
        Gen.Const(static () => (object?)Visibility.Collapsed),
        Gen.Const(static () => (object?)DayOfWeek.Tuesday),
        Gen.Const(static () => (object?)InverseBit),
        Gen.Const(static () => (object?)"Inverse"),
        Gen.Const(static () => (object?)(long)InverseBit));

    /// <summary>Generates arbitrary objects that the untyped surface can receive.</summary>
    private static readonly Gen<object?> AnyObjectGen = Gen.OneOf(
        Gen.Const(static () => (object?)null),
        Gen.Bool.Select(static value => (object?)value),
        Gen.Int.Select(static value => (object?)value),
        Gen.String.Select(static text => (object?)text));

    /// <summary>Converts to Visible exactly when the value differs from the Inverse bit for any hint bits.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task TryConvert_AnyHintBits_MatchesInverseBitModel() =>
        await Assert.That(() => Gen.Select(Gen.Bool, Gen.Int).Sample(pair =>
        {
            var (value, bits) = pair;
            var expected = value != ((bits & InverseBit) != 0) ? Visibility.Visible : Visibility.Collapsed;

            return _sut.TryConvert(value, (BooleanToVisibilityHint)bits, out var result) && result == expected;
        })).ThrowsNothing();

    /// <summary>Treats boxed lookalikes of the Inverse hint as no hint.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task TryConvert_LookalikeHint_IsTreatedAsNone() =>
        await Assert.That(() => Gen.Select(Gen.Bool, LookalikeHintGen).Sample(pair =>
        {
            var (value, hint) = pair;
            var expected = value ? Visibility.Visible : Visibility.Collapsed;

            return _sut.TryConvert(value, hint, out var result) && result == expected;
        })).ThrowsNothing();

    /// <summary>Gives opposite visibilities when the same value is converted with a hint and with the hint's Inverse bit flipped.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task TryConvert_FlippedInverseBit_GivesOppositeVisibility() =>
        await Assert.That(() => Gen.Select(Gen.Bool, Gen.Int).Sample(pair =>
        {
            var (value, bits) = pair;
            var first = _sut.TryConvert(value, (BooleanToVisibilityHint)bits, out var original);
            var second = _sut.TryConvert(value, (BooleanToVisibilityHint)(bits ^ InverseBit), out var flipped);

            return first && second && original != flipped && Enum.IsDefined(original) && Enum.IsDefined(flipped);
        })).ThrowsNothing();

    /// <summary>Succeeds only for boolean inputs through the untyped surface and agrees with the typed overload.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task TryConvertTyped_AnyObject_SucceedsOnlyForBooleansAndAgreesWithTypedOverload() =>
        await Assert.That(() => Gen.Select(AnyObjectGen, HintGen).Sample(pair =>
        {
            var (input, hint) = pair;
            var converted = _sut.TryConvertTyped(input, hint, out var result);
            return input is bool value
                ? converted && _sut.TryConvert(value, hint, out var typed) && Equals(result, typed)
                : !converted;
        })).ThrowsNothing();

    /// <summary>Reports the same affinity for every call.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task GetAffinityForObjects_AnyCallCount_IsConstant() =>
        await Assert.That(() => Gen.Int[1, MaxHintBits].Sample(count =>
        {
            for (var i = 0; i < count; i++)
            {
                if (_sut.GetAffinityForObjects() != ReportedAffinity)
                {
                    return false;
                }
            }

            return true;
        })).ThrowsNothing();

    /// <summary>Converts any value and hint to the visibility given by the value and the Inverse flag.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task TryConvert_AnyValueAndHint_MatchesInverseFlagModel() =>
        await Assert.That(() => Gen.Select(Gen.Bool, HintGen).Sample(pair =>
        {
            var (value, hint) = pair;
            var inverse = hint is BooleanToVisibilityHint flags && (flags & BooleanToVisibilityHint.Inverse) != 0;
            var expected = value != inverse ? Visibility.Visible : Visibility.Collapsed;

            return _sut.TryConvert(value, hint, out var result) && result == expected;
        })).ThrowsNothing();

    /// <summary>Converts the opposite value with the Inverse flag to the same visibility as the plain conversion.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task TryConvert_InverseOfOppositeValue_EqualsPlainConversion() =>
        await Assert.That(() => Gen.Bool.Sample(value =>
        {
            var plainConverted = _sut.TryConvert(value, BooleanToVisibilityHint.None, out var plain);
            var invertedConverted = _sut.TryConvert(!value, BooleanToVisibilityHint.Inverse, out var inverted);

            return plainConverted && invertedConverted && plain == inverted;
        })).ThrowsNothing();
}
