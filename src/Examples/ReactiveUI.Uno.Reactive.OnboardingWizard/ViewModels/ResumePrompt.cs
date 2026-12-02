// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Asks the person whether to carry on with saved progress.</summary>
/// <param name="StepNumber">The one-based number of the step the person was on.</param>
/// <param name="Email">The email address the person entered.</param>
/// <param name="CompanyName">The company name the person entered.</param>
[System.Diagnostics.DebuggerDisplay("ResumePrompt: step {StepNumber}")]
public sealed record ResumePrompt(int StepNumber, string Email, string CompanyName);
