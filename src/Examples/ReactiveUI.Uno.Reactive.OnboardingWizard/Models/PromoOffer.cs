// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Models;

/// <summary>Describes a promotion code the service accepted.</summary>
/// <param name="Code">The promotion code.</param>
/// <param name="PercentOff">The discount in percent.</param>
/// <param name="Description">What the promotion is for.</param>
[System.Diagnostics.DebuggerDisplay("PromoOffer: {Code}")]
public sealed record PromoOffer(string Code, int PercentOff, string Description);
