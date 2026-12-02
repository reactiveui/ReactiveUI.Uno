// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Models;

/// <summary>Holds what a person has entered so far, as it is saved between sessions.</summary>
/// <param name="StepIndex">The index of the step the person was on.</param>
/// <param name="FullName">The person's full name.</param>
/// <param name="Email">The sign-in email address.</param>
/// <param name="CompanyName">The company name.</param>
/// <param name="WorkspaceSlug">The workspace address.</param>
/// <param name="Region">The data region.</param>
/// <param name="TeamSize">The expected number of seats.</param>
/// <param name="InviteEmails">The email addresses of the people to invite.</param>
/// <param name="PlanCode">The code of the chosen plan.</param>
/// <param name="BillingCycle">The chosen billing cycle.</param>
/// <remarks>The password and the card details are never part of the saved progress. The person types them again.</remarks>
[System.Diagnostics.DebuggerDisplay("OnboardingProgress: step {StepIndex} {Email}")]
public sealed record OnboardingProgress(
    int StepIndex,
    string FullName,
    string Email,
    string CompanyName,
    string WorkspaceSlug,
    string Region,
    int TeamSize,
    string[] InviteEmails,
    string PlanCode,
    string BillingCycle)
{
    /// <summary>Gets progress with nothing entered.</summary>
    public static OnboardingProgress Empty { get; } = new(0, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, 0, [], string.Empty, string.Empty);
}
