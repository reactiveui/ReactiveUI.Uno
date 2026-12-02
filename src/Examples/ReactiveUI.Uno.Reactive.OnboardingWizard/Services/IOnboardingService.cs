// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.Models;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Services;

/// <summary>Answers the questions the sign-up wizard asks a backend.</summary>
public interface IOnboardingService
{
    /// <summary>Gets the plans a person can pick.</summary>
    IReadOnlyList<PlanOption> Plans { get; }

    /// <summary>Gets the data regions a workspace can live in.</summary>
    IReadOnlyList<string> Regions { get; }

    /// <summary>Checks whether a workspace address is still free.</summary>
    /// <param name="address">The workspace address to check.</param>
    /// <param name="cancellationToken">The token that cancels the check.</param>
    /// <returns><see langword="true"/> when nobody uses the address.</returns>
    Task<bool> IsWorkspaceAddressFreeAsync(string address, CancellationToken cancellationToken);

    /// <summary>Looks up a promotion code.</summary>
    /// <param name="code">The code the person typed.</param>
    /// <param name="cancellationToken">The token that cancels the lookup.</param>
    /// <returns>The offer, or <see langword="null"/> when the code is not valid.</returns>
    Task<PromoOffer?> FindPromoAsync(string code, CancellationToken cancellationToken);

    /// <summary>Creates the workspace.</summary>
    /// <param name="request">What the person entered.</param>
    /// <param name="progress">Receives a report when each stage starts.</param>
    /// <param name="cancellationToken">The token that cancels the creation.</param>
    /// <returns>A task that completes when the workspace exists.</returns>
    Task ProvisionAsync(ProvisionRequest request, IProgress<ProvisionStage> progress, CancellationToken cancellationToken);
}
