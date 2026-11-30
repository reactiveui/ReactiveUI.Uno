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

    /// <summary>Generates hints that are absent, valid flag combinations, or unrelated objects.</summary>
    private static readonly Gen<object?> HintGen = Gen.OneOf(
        Gen.Const(static () => (object?)null),
        Gen.Int[0, MaxHintBits].Select(static bits => (object?)(BooleanToVisibilityHint)bits),
        Gen.String.Select(static text => (object?)text),
        Gen.Int.Select(static number => (object?)number));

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
