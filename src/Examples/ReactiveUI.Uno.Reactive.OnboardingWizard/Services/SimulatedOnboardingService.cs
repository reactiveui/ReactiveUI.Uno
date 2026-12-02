// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.Models;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Services;

/// <summary>Stands in for the sign-up backend: it answers after a delay, knows which addresses are taken and can decline a card.</summary>
[System.Diagnostics.DebuggerDisplay("SimulatedOnboardingService: {Plans}")]
public sealed class SimulatedOnboardingService : IOnboardingService
{
    /// <summary>Stores the simulated delay of a lookup.</summary>
    private const int LookupMilliseconds = 650;

    /// <summary>Stores the simulated duration of one provisioning stage.</summary>
    private const int StageMilliseconds = 900;

    /// <summary>Stores the monthly price per seat of the team plan.</summary>
    private const decimal TeamSeatPrice = 12;

    /// <summary>Stores the monthly price per seat of the business plan.</summary>
    private const decimal BusinessSeatPrice = 29;

    /// <summary>Stores the ending of the test card number the service declines.</summary>
    private const string DeclinedCardEnding = "0002";

    /// <summary>Stores the workspace addresses that are already taken.</summary>
    private static readonly HashSet<string> TakenAddresses = new(["contoso", "acme", "northwind", "fabrikam", "globex"], StringComparer.OrdinalIgnoreCase);

    /// <summary>Stores the promotion codes the service knows.</summary>
    private static readonly Dictionary<string, PromoOffer> Promos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["LAUNCH20"] = new("LAUNCH20", 20, "Launch month discount"),
        ["NONPROFIT"] = new("NONPROFIT", 50, "Registered non-profit discount"),
        ["TEAMUP"] = new("TEAMUP", 10, "Referral discount"),
    };

    /// <summary>Stores the stage messages shown while the workspace is created.</summary>
    private static readonly string[] Stages =
    [
        "Creating the workspace",
        "Preparing the data region",
        "Sending the invitations",
        "Starting the subscription",
    ];

    /// <summary>Stores the clock used for the simulated delays.</summary>
    private readonly TimeProvider _timeProvider;

    /// <summary>Initializes a new instance of the <see cref="SimulatedOnboardingService"/> class.</summary>
    /// <param name="timeProvider">The clock used for the simulated delays.</param>
    public SimulatedOnboardingService(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        _timeProvider = timeProvider;
    }

    /// <inheritdoc/>
    public IReadOnlyList<PlanOption> Plans { get; } =
    [
        new("starter", "Starter", 0, "Up to 5 seats, 1 project"),
        new("team", "Team", TeamSeatPrice, "Unlimited projects, audit log"),
        new("business", "Business", BusinessSeatPrice, "Single sign-on, priority support"),
    ];

    /// <inheritdoc/>
    public IReadOnlyList<string> Regions { get; } = ["US East", "EU West", "Asia Pacific"];

    /// <inheritdoc/>
    public async Task<bool> IsWorkspaceAddressFreeAsync(string address, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(address);

        await DelayAsync(LookupMilliseconds, cancellationToken).ConfigureAwait(false);
        return !TakenAddresses.Contains(address);
    }

    /// <inheritdoc/>
    public async Task<PromoOffer?> FindPromoAsync(string code, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(code);

        await DelayAsync(LookupMilliseconds, cancellationToken).ConfigureAwait(false);
        return Promos.GetValueOrDefault(code.Trim());
    }

    /// <inheritdoc/>
    public async Task ProvisionAsync(ProvisionRequest request, IProgress<ProvisionStage> progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(progress);

        for (var index = 0; index < Stages.Length; index++)
        {
            progress.Report(new(index + 1, Stages.Length, Stages[index]));
            await DelayAsync(StageMilliseconds, cancellationToken).ConfigureAwait(false);
        }

        if (request.CardNumber.EndsWith(DeclinedCardEnding, StringComparison.Ordinal))
        {
            throw new ProvisioningException("Your bank declined the card. Use another card and try again.");
        }
    }

    /// <summary>Waits for a simulated delay.</summary>
    /// <param name="milliseconds">The length of the delay.</param>
    /// <param name="cancellationToken">The token that cancels the wait.</param>
    /// <returns>A task that completes after the delay.</returns>
    private Task DelayAsync(int milliseconds, CancellationToken cancellationToken) =>
        Task.Delay(TimeSpan.FromMilliseconds(milliseconds), _timeProvider, cancellationToken);
}
