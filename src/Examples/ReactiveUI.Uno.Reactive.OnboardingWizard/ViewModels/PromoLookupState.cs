// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Describes how far a promotion code lookup has got.</summary>
public enum PromoLookupState
{
    /// <summary>No code was typed.</summary>
    None = 0,

    /// <summary>The service is checking the code.</summary>
    Checking = 1,

    /// <summary>The service accepted the code.</summary>
    Applied = 2,

    /// <summary>The service refused the code.</summary>
    Rejected = 3,
}
