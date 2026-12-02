// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Models;

/// <summary>Reports how far workspace creation has got.</summary>
/// <param name="Number">The one-based number of the stage that just started.</param>
/// <param name="Total">The number of stages.</param>
/// <param name="Message">What the service is doing.</param>
[System.Diagnostics.DebuggerDisplay("ProvisionStage: {Number}/{Total} {Message}")]
public sealed record ProvisionStage(int Number, int Total, string Message);
