// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Describes what the wizard knows about the workspace address the person typed.</summary>
public enum AddressStatus
{
    /// <summary>The address is not well formed, so nothing was asked of the service.</summary>
    Idle = 0,

    /// <summary>The service is checking the address.</summary>
    Checking = 1,

    /// <summary>Nobody uses the address.</summary>
    Available = 2,

    /// <summary>Somebody already uses the address.</summary>
    Taken = 3,
}
