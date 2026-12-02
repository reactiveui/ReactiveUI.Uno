// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using ReactiveUI.Uno.Reactive.OnboardingWizard.Models;
using ReactiveUI.Uno.Reactive.OnboardingWizard.Services;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Shows what the person entered, asks for the terms and creates the workspace.</summary>
[System.Diagnostics.DebuggerDisplay("ReviewStepViewModel: {IsComplete}")]
public sealed class ReviewStepViewModel : WizardStepViewModel, IActivatableViewModel
{
    /// <summary>Stores the number of months in a year.</summary>
    private const int MonthsInYear = 12;

    /// <summary>Stores the sign-up service.</summary>
    private readonly IOnboardingService _service;

    /// <summary>Stores the steps whose fields are summarized.</summary>
    private readonly IReadOnlyList<WizardStepViewModel> _earlierSteps;

    /// <summary>Stores the plan step, which holds the price and the card.</summary>
    private readonly PlanStepViewModel _plan;

    /// <summary>Stores the stage reports of the running creation.</summary>
    private readonly Subject<ProvisionStage> _stages = new();

    /// <summary>Stores the pipeline subscriptions.</summary>
    private readonly CompositeDisposable _subscriptions = [];

    /// <summary>Stores the helper behind <see cref="IsProvisioning"/>.</summary>
    private readonly ObservableAsPropertyHelper<bool> _isProvisioning;

    /// <summary>Initializes a new instance of the <see cref="ReviewStepViewModel"/> class.</summary>
    /// <param name="hostScreen">The screen that hosts the route.</param>
    /// <param name="service">The sign-up service.</param>
    /// <param name="earlierSteps">The steps whose fields are summarized.</param>
    /// <param name="plan">The plan step, which holds the price and the card.</param>
    public ReviewStepViewModel(IScreen hostScreen, IOnboardingService service, IReadOnlyList<WizardStepViewModel> earlierSteps, PlanStepViewModel plan)
        : base(hostScreen, "Review and create", "review")
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(earlierSteps);
        ArgumentNullException.ThrowIfNull(plan);

        _service = service;
        _earlierSteps = earlierSteps;
        _plan = plan;

        _ = this.ValidationRule(vm => vm.AcceptTerms, static accepted => accepted, "Accept the terms to create the workspace.");

        var canCreate = ValidationContext.Valid.CombineLatest(this.WhenAnyValue(static vm => vm.IsComplete), static (valid, complete) => valid && !complete);
        Provision = ReactiveCommand.CreateFromTask(ProvisionAsync, canCreate);
        _isProvisioning = Provision.IsExecuting.ToProperty(this, static vm => vm.IsProvisioning);

        _subscriptions.Add(_stages.ObserveOn(ReactiveUI.Reactive.RxSchedulers.MainThreadScheduler).Subscribe(ShowStage));
        _subscriptions.Add(Provision.ThrownExceptions.Subscribe(exception => ErrorMessage = exception.Message));

        // The summary is rebuilt every time the review page appears, so it never shows stale answers.
        this.WhenActivated((ContainerDisposable _) => RefreshSummary());
    }

    /// <inheritdoc/>
    public ViewModelActivator Activator { get; } = new();

    /// <summary>Gets the lines that summarize the answers.</summary>
    public ObservableCollection<string> Summary { get; } = [];

    /// <summary>Gets the command that creates the workspace.</summary>
    public ReactiveCommand<Unit, Unit> Provision { get; }

    /// <summary>Gets a value indicating whether the workspace is being created.</summary>
    public bool IsProvisioning => _isProvisioning.Value;

    /// <summary>Gets or sets a value indicating whether the person accepted the terms.</summary>
    public bool AcceptTerms
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets what the service is doing now.</summary>
    public string StageText
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets how far the creation has got, from zero to one.</summary>
    public double ProgressFraction
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets the reason the last attempt failed.</summary>
    public string ErrorMessage
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether the workspace exists.</summary>
    public bool IsComplete
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets the message shown when the workspace exists.</summary>
    public string CompletionText
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <inheritdoc/>
    public override OnboardingProgress Capture(OnboardingProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        return progress;
    }

    /// <inheritdoc/>
    public override void Restore(OnboardingProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        AcceptTerms = false;
        IsComplete = false;
        ErrorMessage = string.Empty;
        StageText = string.Empty;
        ProgressFraction = 0;
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _isProvisioning.Dispose();
            _subscriptions.Dispose();
            _stages.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>Collects the answers of the earlier steps.</summary>
    /// <returns>The answers.</returns>
    private OnboardingProgress CollectAnswers() =>
        _earlierSteps.Aggregate(OnboardingProgress.Empty, static (progress, step) => step.Capture(progress));

    /// <summary>Rebuilds the summary lines.</summary>
    private void RefreshSummary()
    {
        var answers = CollectAnswers();
        var plan = _plan.SelectedPlan;
        var yearly = _plan.MonthlyTotal * MonthsInYear;

        Summary.Clear();
        Summary.Add(string.Create(CultureInfo.CurrentCulture, $"Account: {answers.FullName} ({answers.Email})"));
        Summary.Add(string.Create(CultureInfo.CurrentCulture, $"Company: {answers.CompanyName}, {answers.TeamSize} seats in {answers.Region}"));
        Summary.Add(string.Create(CultureInfo.CurrentCulture, $"Workspace address: {answers.WorkspaceSlug}"));
        Summary.Add(answers.InviteEmails.Length == 0 ? "Invitations: none yet" : string.Create(CultureInfo.CurrentCulture, $"Invitations: {answers.InviteEmails.Length} people"));
        Summary.Add(string.Create(CultureInfo.CurrentCulture, $"Plan: {plan.Name}, billed {_plan.BillingCycle.ToString().ToLowerInvariant()}"));
        Summary.Add(_plan.BillingCycle == BillingCycle.Annual
            ? string.Create(CultureInfo.CurrentCulture, $"Price: {_plan.MonthlyTotal:C} per month, {yearly:C} charged once a year")
            : string.Create(CultureInfo.CurrentCulture, $"Price: {_plan.MonthlyTotal:C} per month"));
    }

    /// <summary>Shows the stage the service reported.</summary>
    /// <param name="stage">The reported stage.</param>
    private void ShowStage(ProvisionStage stage)
    {
        StageText = string.Create(CultureInfo.CurrentCulture, $"{stage.Message} ({stage.Number} of {stage.Total})");
        ProgressFraction = (double)(stage.Number - 1) / stage.Total;
    }

    /// <summary>Creates the workspace and reports the stages.</summary>
    /// <param name="cancellationToken">The token that cancels the creation.</param>
    /// <returns>A task that completes when the workspace exists or the service refused.</returns>
    private async Task ProvisionAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = string.Empty;
        ProgressFraction = 0;

        var answers = CollectAnswers();
        ProvisionRequest request = new(answers, _plan.CardNumber, _plan.MonthlyTotal);

        try
        {
            await _service.ProvisionAsync(request, new Progress<ProvisionStage>(_stages.OnNext), cancellationToken).ConfigureAwait(true);
            ProgressFraction = 1;
            StageText = string.Empty;
            CompletionText = string.Create(CultureInfo.CurrentCulture, $"{answers.CompanyName} is ready at {answers.WorkspaceSlug}. We sent a confirmation to {answers.Email}.");
            IsComplete = true;
        }
        catch (ProvisioningException exception)
        {
            ErrorMessage = exception.Message;
            StageText = string.Empty;
            ProgressFraction = 0;
        }
    }
}
