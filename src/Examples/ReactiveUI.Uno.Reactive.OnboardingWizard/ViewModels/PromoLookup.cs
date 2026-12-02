// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.Models;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Describes the outcome of looking up a promotion code.</summary>
/// <param name="State">How far the lookup has got.</param>
/// <param name="Offer">The offer, when the code was accepted.</param>
[System.Diagnostics.DebuggerDisplay("PromoLookup: {State}")]
public sealed record PromoLookup(PromoLookupState State, PromoOffer? Offer)
{
    /// <summary>Gets the result for an empty code.</summary>
    public static PromoLookup None { get; } = new(PromoLookupState.None, null);

    /// <summary>Gets the result while the service is checking.</summary>
    public static PromoLookup Checking { get; } = new(PromoLookupState.Checking, null);

    /// <summary>Gets the result for a code the service refused.</summary>
    public static PromoLookup Rejected { get; } = new(PromoLookupState.Rejected, null);
}
