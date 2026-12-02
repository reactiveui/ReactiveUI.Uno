// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.Models;
using ReactiveUI.Uno.Reactive.OnboardingWizard.Services;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Collects the company name, the workspace address, the data region and the team size.</summary>
[System.Diagnostics.DebuggerDisplay("CompanyStepViewModel: {WorkspaceSlug}")]
public sealed class CompanyStepViewModel : WizardStepViewModel
{
    /// <summary>Stores how long the address must stay unchanged before it is checked.</summary>
    private static readonly TimeSpan AddressDebounce = TimeSpan.FromMilliseconds(400);

    /// <summary>Stores the helper behind <see cref="AddressStatus"/>.</summary>
    private readonly ObservableAsPropertyHelper<AddressStatus> _addressStatus;

    /// <summary>Stores the address that was suggested from the company name.</summary>
    private string _suggestedAddress = string.Empty;

    /// <summary>Initializes a new instance of the <see cref="CompanyStepViewModel"/> class.</summary>
    /// <param name="hostScreen">The screen that hosts the route.</param>
    /// <param name="service">The sign-up service.</param>
    public CompanyStepViewModel(IScreen hostScreen, IOnboardingService service)
        : base(hostScreen, "Your company", "company")
    {
        ArgumentNullException.ThrowIfNull(service);

        Regions = service.Regions;
        Region = Regions[0];

        // Switch drops the answer of a check that a newer address already replaced, and cancels its request.
        _addressStatus = Observable
            .Switch(this.WhenAnyValue(static vm => vm.WorkspaceSlug).Select(address => CheckAddress(service, address)))
            .ObserveOn(ReactiveUI.Reactive.RxSchedulers.MainThreadScheduler)
            .ToProperty(this, static vm => vm.AddressStatus);

        Validate(nameof(CompanyName), this.WhenAnyValue(static vm => vm.CompanyName, InputRules.IsName), "Enter your company name.");
        Validate(
            nameof(WorkspaceSlug),
            this.WhenAnyValue(static vm => vm.WorkspaceSlug, static vm => vm.AddressStatus, static (slug, status) =>
            {
                if (!InputRules.IsSlug(slug))
                {
                    return "Use 3 to 30 lower case letters, digits or hyphens. Start and end with a letter or digit.";
                }

                return status == AddressStatus.Taken ? "That workspace address is taken. Try another one." : string.Empty;
            }));
        Validate(
            nameof(TeamSize),
            this.WhenAnyValue(static vm => vm.TeamSize, static size => size >= 1 && size <= InputRules.MaximumTeamSize && double.IsInteger(size)),
            "Enter a team size from 1 to 500.");

        // The address follows the company name until the person types their own.
        _ = this.WhenAnyValue(static vm => vm.CompanyName).Subscribe(SuggestAddress);
    }

    /// <summary>Gets the data regions to choose from.</summary>
    public IReadOnlyList<string> Regions { get; }

    /// <summary>Gets or sets the company name.</summary>
    public string CompanyName
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the workspace address.</summary>
    public string WorkspaceSlug
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the data region.</summary>
    public string Region
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets the expected number of seats.</summary>
    public double TeamSize
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = 1;

    /// <summary>Gets what the service said about the workspace address.</summary>
    public AddressStatus AddressStatus => _addressStatus.Value;

    /// <inheritdoc/>
    public override IObservable<bool> Busy => this.WhenAnyValue(static vm => vm.AddressStatus, static status => status == AddressStatus.Checking);

    /// <inheritdoc/>
    public override OnboardingProgress Capture(OnboardingProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        return progress with
        {
            CompanyName = CompanyName.Trim(),
            WorkspaceSlug = WorkspaceSlug,
            Region = Region,
            TeamSize = double.IsNaN(TeamSize) ? 0 : (int)TeamSize,
        };
    }

    /// <inheritdoc/>
    public override void Restore(OnboardingProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        CompanyName = progress.CompanyName;
        WorkspaceSlug = progress.WorkspaceSlug;
        Region = string.IsNullOrEmpty(progress.Region) ? Regions[0] : progress.Region;
        TeamSize = progress.TeamSize < 1 ? 1 : progress.TeamSize;
        _suggestedAddress = InputRules.Slugify(CompanyName);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _addressStatus.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>Asks the service about an address after a short pause, and cancels the question when the address changes again.</summary>
    /// <param name="service">The sign-up service.</param>
    /// <param name="address">The address to check.</param>
    /// <returns>A sequence of what is known about the address.</returns>
    private static IObservable<AddressStatus> CheckAddress(IOnboardingService service, string address)
    {
        if (!InputRules.IsSlug(address))
        {
            return Observable.Return(AddressStatus.Idle);
        }

        var lookup = Observable
            .Timer(AddressDebounce, ReactiveUI.Reactive.RxSchedulers.TaskpoolScheduler)
            .SelectMany(_ => Observable.FromAsync(token => service.IsWorkspaceAddressFreeAsync(address, token)))
            .Select(static free => free ? AddressStatus.Available : AddressStatus.Taken);

        return Observable.Return(AddressStatus.Checking).Concat(lookup);
    }

    /// <summary>Updates the suggested address when the person has not typed their own.</summary>
    /// <param name="companyName">The company name.</param>
    private void SuggestAddress(string companyName)
    {
        if (WorkspaceSlug.Length != 0 && !string.Equals(WorkspaceSlug, _suggestedAddress, StringComparison.Ordinal))
        {
            return;
        }

        _suggestedAddress = InputRules.Slugify(companyName);
        WorkspaceSlug = _suggestedAddress;
    }
}
