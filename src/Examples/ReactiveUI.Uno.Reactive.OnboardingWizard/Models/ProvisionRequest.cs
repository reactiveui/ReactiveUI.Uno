// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Models;

/// <summary>Carries everything the service needs to create the workspace.</summary>
/// <param name="Progress">What the person entered.</param>
/// <param name="CardNumber">The card number, or an empty string on a free plan.</param>
/// <param name="MonthlyTotal">The amount charged every billing cycle.</param>
[System.Diagnostics.DebuggerDisplay("ProvisionRequest: {Progress}")]
public sealed record ProvisionRequest(OnboardingProgress Progress, string CardNumber, decimal MonthlyTotal);
