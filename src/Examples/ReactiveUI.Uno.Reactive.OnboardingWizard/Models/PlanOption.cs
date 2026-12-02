// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Models;

/// <summary>Describes a plan the person can pick.</summary>
/// <param name="Code">The plan code.</param>
/// <param name="Name">The display name.</param>
/// <param name="SeatPrice">The monthly price per seat.</param>
/// <param name="Summary">A one-line description of what the plan includes.</param>
[System.Diagnostics.DebuggerDisplay("PlanOption: {Name}")]
public sealed record PlanOption(string Code, string Name, decimal SeatPrice, string Summary)
{
    /// <summary>Gets a value indicating whether the plan costs nothing.</summary>
    public bool IsFree => SeatPrice == 0;

    /// <inheritdoc/>
    public override string ToString() => string.Create(CultureInfo.CurrentCulture, $"{Name}  |  {Summary}");
}
