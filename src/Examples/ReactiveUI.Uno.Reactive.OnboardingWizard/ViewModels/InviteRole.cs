// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Describes what an invited person may do.</summary>
public enum InviteRole
{
    /// <summary>The person can work in the workspace.</summary>
    Member = 0,

    /// <summary>The person can also manage the workspace.</summary>
    Admin = 1,
}
