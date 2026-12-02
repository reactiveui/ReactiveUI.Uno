// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.Models;
using ReactiveUI.Uno.Reactive.OnboardingWizard.Services;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Drives the sign-up wizard: it routes between the steps, saves the progress and resumes it.</summary>
[System.Diagnostics.DebuggerDisplay("WizardViewModel: {ProgressText}")]
public sealed class WizardViewModel : ReactiveObject, IActivatableViewModel, IDisposable
{
    /// <summary>Stores how long the wizard waits after the last change before it saves.</summary>
    private static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(600);

    /// <summary>Stores the screen that owns the router the steps are pushed on.</summary>
    private readonly IScreen _screen;

    /// <summary>Stores the store that saves the progress.</summary>
    private readonly OnboardingProgressStore _store;

    /// <summary>Stores the ordered steps for routing and progress.</summary>
    private readonly List<WizardStepViewModel> _steps;

    /// <summary>Stores the pipeline subscriptions.</summary>
    private readonly CompositeDisposable _subscriptions = [];

    /// <summary>Stores the helper behind <see cref="CurrentStep"/>.</summary>
    private readonly ObservableAsPropertyHelper<WizardStepViewModel?> _currentStep;

    /// <summary>Stores the helper behind <see cref="ViewContract"/>.</summary>
    private readonly ObservableAsPropertyHelper<string> _viewContract;

    /// <summary>Stores the helper behind <see cref="ProgressText"/>.</summary>
    private readonly ObservableAsPropertyHelper<string> _progressText;

    /// <summary>Stores the helper behind <see cref="ProgressFraction"/>.</summary>
    private readonly ObservableAsPropertyHelper<double> _progressFraction;

    /// <summary>Tells whether saved progress is being restored, so the restore does not overwrite what was saved.</summary>
    private bool _isRestoring = true;

    /// <summary>Initializes a new instance of the <see cref="WizardViewModel"/> class.</summary>
    /// <param name="screen">The screen that owns the router the steps are pushed on.</param>
    /// <param name="store">The store that saves the progress.</param>
    /// <param name="service">The sign-up service.</param>
    /// <param name="timeProvider">The clock used to check the card expiry.</param>
    public WizardViewModel(IScreen screen, OnboardingProgressStore store, IOnboardingService service, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _screen = screen;
        _store = store;

        AccountStepViewModel account = new(screen);
        CompanyStepViewModel company = new(screen, service);
        TeamStepViewModel team = new(screen);
        PlanStepViewModel plan = new(screen, service, company, timeProvider);
        Review = new(screen, service, [account, company, team, plan], plan);
        _steps = [account, company, team, plan, Review];
        Steps = _steps.AsReadOnly();

        _currentStep = Router.CurrentViewModel.Select(static page => page as WizardStepViewModel).ToProperty(this, static vm => vm.CurrentStep);
        _viewContract = this.WhenAnyValue(static vm => vm.UseCompactLayout)
            .Select(static compact => compact ? CompactContract : StandardContract)
            .ToProperty(this, static vm => vm.ViewContract, StandardContract);

        var position = this.WhenAnyValue(static vm => vm.CurrentStep).Select(step => step is null ? 0 : _steps.IndexOf(step) + 1);
        _progressText = position.Select(DescribePosition).ToProperty(this, static vm => vm.ProgressText, string.Empty);
        _progressFraction = position.Select(number => (double)number / Steps.Count).ToProperty(this, static vm => vm.ProgressFraction);

        var canContinue = Observable.Switch(this.WhenAnyValue(static vm => vm.CurrentStep).Select(CanContinueFrom));
        Next = ReactiveCommand.CreateFromObservable(GoToNextStep, canContinue);
        StartOver = ReactiveCommand.CreateFromTask(StartOverAsync);
        Start = ReactiveCommand.CreateFromTask(StartAsync);

        ConnectPipelines();
    }

    /// <summary>Gets the view contract of the standard layout.</summary>
    public static string StandardContract { get; } = "Standard";

    /// <summary>Gets the view contract of the compact layout.</summary>
    public static string CompactContract { get; } = "Compact";

    /// <summary>Gets the router the steps are pushed on.</summary>
    public RoutingState Router => _screen.Router;

    /// <inheritdoc/>
    public ViewModelActivator Activator { get; } = new();

    /// <summary>Gets the steps in order.</summary>
    public IReadOnlyList<WizardStepViewModel> Steps { get; }

    /// <summary>Gets the last step, which creates the workspace.</summary>
    public ReviewStepViewModel Review { get; }

    /// <summary>Gets the interaction raised when saved progress exists. The answer is <see langword="true"/> to resume it.</summary>
    public Interaction<ResumePrompt, bool> ConfirmResume { get; } = new();

    /// <summary>Gets the command that moves to the next step.</summary>
    public ReactiveCommand<Unit, Unit> Next { get; }

    /// <summary>Gets the command that moves to the previous step.</summary>
    public ReactiveCommand<Unit, IRoutableViewModel> Back => Router.NavigateBack;

    /// <summary>Gets the command that discards the saved progress and starts again.</summary>
    public ReactiveCommand<Unit, Unit> StartOver { get; }

    /// <summary>Gets the command that loads saved progress and shows the first page.</summary>
    public ReactiveCommand<Unit, Unit> Start { get; }

    /// <summary>Gets the step that is on screen.</summary>
    public WizardStepViewModel? CurrentStep => _currentStep.Value;

    /// <summary>Gets the view contract that selects the layout of the step views.</summary>
    public string ViewContract => _viewContract.Value;

    /// <summary>Gets the text that tells the person where they are.</summary>
    public string ProgressText => _progressText.Value;

    /// <summary>Gets how far through the steps the person is, from zero to one.</summary>
    public double ProgressFraction => _progressFraction.Value;

    /// <summary>Gets or sets a value indicating whether the compact layout is used.</summary>
    public bool UseCompactLayout
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets the latest message for the person.</summary>
    public string StatusMessage
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <inheritdoc/>
    public void Dispose()
    {
        _currentStep.Dispose();
        _viewContract.Dispose();
        _progressText.Dispose();
        _progressFraction.Dispose();
        _subscriptions.Dispose();
        foreach (var step in Steps)
        {
            step.Dispose();
        }
    }

    /// <summary>Connects saving, clearing and error reporting.</summary>
    private void ConnectPipelines()
    {
        // Saving waits for a pause in typing and for the page to settle. Capturing happens on the main thread.
        var edits = Observable.Merge(Steps.Select(static step => step.Edited));
        var pageChanges = Router.CurrentViewModel.Select(static _ => Unit.Default);
        _subscriptions.Add(edits.Merge(pageChanges)
            .Throttle(SaveDelay, ReactiveUI.Reactive.RxSchedulers.MainThreadScheduler)
            .Where(_ => !_isRestoring && !Review.IsComplete)
            .Select(_ => CollectProgress())
            .SelectMany(progress => _store.Save(progress).Catch<Unit, Exception>(static _ => Observable.Return(Unit.Default)))
            .Subscribe());

        // A finished sign-up leaves nothing to resume.
        _subscriptions.Add(Review.WhenAnyValue(static review => review.IsComplete)
            .Where(static complete => complete)
            .SelectMany(_ => _store.Clear())
            .Subscribe());

        _subscriptions.Add(Observable
            .Merge(Next.ThrownExceptions, StartOver.ThrownExceptions, Start.ThrownExceptions)
            .Subscribe(exception => StatusMessage = exception.Message));

        this.WhenActivated(disposables => disposables.Add(Start.Execute().Subscribe(static _ => { }, static _ => { })));
    }

    /// <summary>Tells whether the person can leave a step. The last step has its own button instead.</summary>
    /// <param name="step">The step that is on screen.</param>
    /// <returns>A sequence of answers.</returns>
    private IObservable<bool> CanContinueFrom(WizardStepViewModel? step) =>
        step is null || ReferenceEquals(step, Review) ? Observable.Return(false) : step.CanContinue;

    /// <summary>Describes the step the person is on.</summary>
    /// <param name="number">The one-based number of the step, or zero when there is none.</param>
    /// <returns>The description.</returns>
    private string DescribePosition(int number) =>
        number == 0 ? string.Empty : string.Create(CultureInfo.CurrentCulture, $"Step {number} of {Steps.Count}: {Steps[number - 1].Title}");

    /// <summary>Collects the fields of every step into progress that can be saved.</summary>
    /// <returns>The progress.</returns>
    private OnboardingProgress CollectProgress()
    {
        var index = CurrentStep is { } step ? _steps.IndexOf(step) : 0;
        return Steps.Aggregate(OnboardingProgress.Empty with { StepIndex = index }, static (progress, step) => step.Capture(progress));
    }

    /// <summary>Navigates to the step after the current one.</summary>
    /// <returns>A sequence that completes when the navigation is done.</returns>
    private IObservable<Unit> GoToNextStep()
    {
        var index = CurrentStep is { } step ? _steps.IndexOf(step) : 0;
        return Router.Navigate.Execute(Steps[index + 1]).Select(static _ => Unit.Default);
    }

    /// <summary>Loads saved progress and shows the right page.</summary>
    /// <param name="cancellationToken">The token that cancels the start.</param>
    /// <returns>A task that completes when the first page is shown.</returns>
    private async Task StartAsync(CancellationToken cancellationToken)
    {
        _isRestoring = true;
        try
        {
            var saved = await _store.Load().ToTask(cancellationToken).ConfigureAwait(true);
            if (saved is not null && saved.StepIndex > 0 && await AskToResumeAsync(saved, cancellationToken).ConfigureAwait(true))
            {
                await ResumeAsync(saved, cancellationToken).ConfigureAwait(true);
                return;
            }

            await ShowFirstStepAsync(cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            _isRestoring = false;
        }
    }

    /// <summary>Asks the person whether to resume, and discards the saved progress when they decline.</summary>
    /// <param name="saved">The saved progress.</param>
    /// <param name="cancellationToken">The token that cancels the question.</param>
    /// <returns><see langword="true"/> when the person wants to resume.</returns>
    private async Task<bool> AskToResumeAsync(OnboardingProgress saved, CancellationToken cancellationToken)
    {
        var resume = await ConfirmResume.Handle(new(saved.StepIndex + 1, saved.Email, saved.CompanyName)).ToTask(cancellationToken).ConfigureAwait(true);
        if (!resume)
        {
            _ = await _store.Clear().ToTask(cancellationToken).ConfigureAwait(true);
        }

        return resume;
    }

    /// <summary>Fills the steps from saved progress and shows the furthest step the person can reach.</summary>
    /// <param name="saved">The saved progress.</param>
    /// <param name="cancellationToken">The token that cancels the restore.</param>
    /// <returns>A task that completes when the page is shown.</returns>
    private async Task ResumeAsync(OnboardingProgress saved, CancellationToken cancellationToken)
    {
        foreach (var step in Steps)
        {
            step.Restore(saved);
        }

        _ = await Router.NavigateAndReset.Execute(Steps[0]).ToTask(cancellationToken).ConfigureAwait(true);

        // Passwords and card details are not saved, so the person stops at the first step that is not valid again.
        for (var index = 1; index <= saved.StepIndex && Steps[index - 1].IsValid; index++)
        {
            _ = await Router.Navigate.Execute(Steps[index]).ToTask(cancellationToken).ConfigureAwait(true);
        }

        StatusMessage = "Welcome back. Passwords and card details are never saved, so enter them again where asked.";
    }

    /// <summary>Shows the first step with empty fields.</summary>
    /// <param name="cancellationToken">The token that cancels the navigation.</param>
    /// <returns>A task that completes when the page is shown.</returns>
    private async Task ShowFirstStepAsync(CancellationToken cancellationToken)
    {
        foreach (var step in Steps)
        {
            step.Restore(OnboardingProgress.Empty);
        }

        _ = await Router.NavigateAndReset.Execute(Steps[0]).ToTask(cancellationToken).ConfigureAwait(true);
        StatusMessage = "Your progress is saved as you go.";
    }

    /// <summary>Deletes the saved progress and shows the first step.</summary>
    /// <param name="cancellationToken">The token that cancels the restart.</param>
    /// <returns>A task that completes when the first page is shown.</returns>
    private async Task StartOverAsync(CancellationToken cancellationToken)
    {
        _isRestoring = true;
        try
        {
            _ = await _store.Clear().ToTask(cancellationToken).ConfigureAwait(true);
            await ShowFirstStepAsync(cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            _isRestoring = false;
        }
    }
}
