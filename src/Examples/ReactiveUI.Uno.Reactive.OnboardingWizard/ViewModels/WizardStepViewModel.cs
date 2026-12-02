// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.Models;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Serves as a base class for the steps of the wizard. Each step validates its own fields.</summary>
[System.Diagnostics.DebuggerDisplay("WizardStepViewModel: {Title}")]
public abstract class WizardStepViewModel : ReactiveValidationObject, IRoutableViewModel
{
    /// <summary>Initializes a new instance of the <see cref="WizardStepViewModel"/> class.</summary>
    /// <param name="hostScreen">The screen that hosts the route.</param>
    /// <param name="title">The step title.</param>
    /// <param name="urlPathSegment">The route segment of the step.</param>
    protected WizardStepViewModel(IScreen hostScreen, string title, string urlPathSegment)
    {
        ArgumentNullException.ThrowIfNull(hostScreen);
        ArgumentException.ThrowIfNullOrEmpty(title);
        ArgumentException.ThrowIfNullOrEmpty(urlPathSegment);

        HostScreen = hostScreen;
        Title = title;
        UrlPathSegment = urlPathSegment;
    }

    /// <summary>Gets the step title.</summary>
    public string Title { get; }

    /// <inheritdoc/>
    public string UrlPathSegment { get; }

    /// <inheritdoc/>
    public IScreen HostScreen { get; }

    /// <summary>Gets a sequence that tells whether the step waits for a lookup, so the person cannot move on yet.</summary>
    public virtual IObservable<bool> Busy => Observable.Return(false);

    /// <summary>Gets a sequence that signals every time the person changes something on the step.</summary>
    public virtual IObservable<Unit> Edited => Changed.Select(static _ => Unit.Default);

    /// <summary>Gets a sequence that tells whether the person can move on: the fields are valid and no lookup is running.</summary>
    public IObservable<bool> CanContinue => Busy.CombineLatest(ValidationContext.Valid, static (busy, valid) => valid && !busy);

    /// <summary>Copies the fields of the step into saved progress.</summary>
    /// <param name="progress">The progress to extend.</param>
    /// <returns>The progress with this step's fields.</returns>
    public abstract OnboardingProgress Capture(OnboardingProgress progress);

    /// <summary>Fills the fields of the step from saved progress.</summary>
    /// <param name="progress">The saved progress.</param>
    public abstract void Restore(OnboardingProgress progress);
}
