// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Describes how often the person pays.</summary>
public enum BillingCycle
{
    /// <summary>The person pays every month.</summary>
    Monthly = 0,

    /// <summary>The person pays once a year and gets a discount.</summary>
    Annual = 1,
}
