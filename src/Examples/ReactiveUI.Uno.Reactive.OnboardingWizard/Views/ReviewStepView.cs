// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Views;

/// <summary>Displays the review step and the result of creating the workspace.</summary>
[System.Diagnostics.DebuggerDisplay("ReviewStepView: {IsCompact}")]
public sealed partial class ReviewStepView : WizardStepViewBase<ReviewStepViewModel>
{
    /// <summary>Initializes a new instance of the <see cref="ReviewStepView"/> class.</summary>
    /// <param name="compact"><see langword="true"/> for the compact view contract.</param>
    public ReviewStepView(bool compact)
        : base(compact)
    {
        AddHeading("Review and create", "Check your answers. Creating the workspace takes a few seconds.");
        Form.Children.Add(SummaryList);
        AddField("Terms", TermsBox, TermsError);
        Form.Children.Add(CreateButton);
        Form.Children.Add(Progress);
        Form.Children.Add(StageText);
        Form.Children.Add(FailureText);
        Form.Children.Add(CompletionText);

        _ = this.WhenActivated(disposables =>
        {
            BindDisplay(disposables);
            BindActions(disposables);
        });
    }

    /// <summary>Gets the list of summary lines.</summary>
    internal ItemsControl SummaryList { get; } = new();

    /// <summary>Gets the terms check box.</summary>
    internal CheckBox TermsBox { get; } = new() { Content = "I accept the terms of service and the privacy policy" };

    /// <summary>Gets the line that shows the terms message.</summary>
    internal TextBlock TermsError { get; } = Palette.CreateError();

    /// <summary>Gets the create button.</summary>
    internal Button CreateButton { get; } = new() { Content = "Create my workspace" };

    /// <summary>Gets the progress bar of the creation.</summary>
    internal ProgressBar Progress { get; } = new() { Minimum = 0, Maximum = 1 };

    /// <summary>Gets the line that says what the service is doing.</summary>
    internal TextBlock StageText { get; } = Palette.CreateText(Palette.BodySize, false, Palette.Muted);

    /// <summary>Gets the line that shows why the creation failed.</summary>
    internal TextBlock FailureText { get; } = Palette.CreateError();

    /// <summary>Gets the line that confirms the workspace exists.</summary>
    internal TextBlock CompletionText { get; } = Palette.CreateText(Palette.BodySize, true, Palette.Success);

    /// <summary>Binds the summary, the progress and the messages.</summary>
    /// <param name="disposables">The activation scope.</param>
    private void BindDisplay(ContainerDisposable disposables)
    {
        _ = this.OneWayBind(ViewModel, static vm => vm.Summary, static view => view.SummaryList.ItemsSource).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.ProgressFraction, static view => view.Progress.Value).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.StageText, static view => view.StageText.Text).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.ErrorMessage, static view => view.FailureText.Text).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.CompletionText, static view => view.CompletionText.Text).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.IsComplete, static view => view.CreateButton.IsEnabled, static complete => !complete).DisposeWith(disposables);
    }

    /// <summary>Binds the terms check box, the create button and the terms message.</summary>
    /// <param name="disposables">The activation scope.</param>
    private void BindActions(ContainerDisposable disposables)
    {
        _ = this.Bind(ViewModel, static vm => vm.AcceptTerms, static view => view.TermsBox.IsChecked, static accepted => accepted, static isChecked => isChecked == true).DisposeWith(disposables);
        _ = this.BindCommand(ViewModel, static vm => vm.Provision, static view => view.CreateButton).DisposeWith(disposables);
        _ = ViewModel?.BindError(nameof(ReviewStepViewModel.AcceptTerms), message => TermsError.Text = message).DisposeWith(disposables);
    }
}
