// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Views;

/// <summary>Displays the wizard: the progress, the routed step and the navigation buttons.</summary>
[System.Diagnostics.DebuggerDisplay("WizardView: {ProgressText}")]
public sealed partial class WizardView : WizardViewBase
{
    /// <summary>Stores the page padding.</summary>
    private const double PagePadding = 24;

    /// <summary>Stores the title font size.</summary>
    private const double TitleSize = 24;

    /// <summary>Stores the width of the content column.</summary>
    private const double ContentWidth = 560;

    /// <summary>Stores the index of the progress row.</summary>
    private const int ProgressRow = 1;

    /// <summary>Stores the index of the step row.</summary>
    private const int StepRow = 2;

    /// <summary>Stores the index of the footer row.</summary>
    private const int FooterRow = 3;

    /// <summary>Initializes a new instance of the <see cref="WizardView"/> class.</summary>
    public WizardView()
    {
        BuildLayout();

        _ = this.WhenActivated(disposables =>
        {
            BindDisplay(disposables);
            BindActions(disposables);
        });
    }

    /// <summary>Gets the host that shows the routed step view.</summary>
    internal RoutedViewHost StepHost { get; } = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch };

    /// <summary>Gets the text that tells the person where they are.</summary>
    internal TextBlock ProgressText { get; } = Palette.CreateText(Palette.BodySize, true, Palette.Text);

    /// <summary>Gets the progress bar over the steps.</summary>
    internal ProgressBar StepProgress { get; } = new() { Minimum = 0, Maximum = 1 };

    /// <summary>Gets the status text.</summary>
    internal TextBlock StatusText { get; } = Palette.CreateText(Palette.BodySize, false, Palette.Muted);

    /// <summary>Gets the back button.</summary>
    internal Button BackButton { get; } = new() { Content = "Back" };

    /// <summary>Gets the next button.</summary>
    internal Button NextButton { get; } = new() { Content = "Next" };

    /// <summary>Gets the start over button.</summary>
    internal Button StartOverButton { get; } = new() { Content = "Start over" };

    /// <summary>Gets the switch that selects the compact view contract.</summary>
    internal ToggleSwitch CompactSwitch { get; } = new() { OnContent = "Compact layout", OffContent = "Standard layout" };

    /// <summary>Places an element in a grid row.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="element">The element.</param>
    /// <param name="row">The row index.</param>
    private static void AddRow(Grid grid, FrameworkElement element, int row)
    {
        Grid.SetRow(element, row);
        grid.Children.Add(element);
    }

    /// <summary>Asks the person whether to resume saved progress.</summary>
    /// <param name="view">The view that owns the dialog.</param>
    /// <param name="context">The interaction context.</param>
    /// <returns>A task that completes when the person chose.</returns>
    private static async Task ShowResumeDialogAsync(WizardView view, IInteractionContext<ResumePrompt, bool> context)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(context);

        var prompt = context.Input;
        var dialog = new ContentDialog
        {
            XamlRoot = view.XamlRoot,
            Title = "Pick up where you left off?",
            Content = $"You got as far as step {prompt.StepNumber} for {prompt.CompanyName} ({prompt.Email}).",
            PrimaryButtonText = "Resume",
            SecondaryButtonText = "Start again",
            DefaultButton = ContentDialogButton.Primary,
        };

        var result = await dialog.ShowAsync();
        context.SetOutput(result == ContentDialogResult.Primary);
    }

    /// <summary>Builds the page layout.</summary>
    private void BuildLayout()
    {
        var title = Palette.CreateText(TitleSize, true, Palette.Text);
        title.Text = "Create your workspace";

        var footer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Palette.Spacing };
        footer.Children.Add(BackButton);
        footer.Children.Add(NextButton);
        footer.Children.Add(StartOverButton);
        footer.Children.Add(CompactSwitch);

        var column = new Grid { MaxWidth = ContentWidth, RowSpacing = Palette.Spacing };
        column.RowDefinitions.Add(new() { Height = GridLength.Auto });
        column.RowDefinitions.Add(new() { Height = GridLength.Auto });
        column.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) });
        column.RowDefinitions.Add(new() { Height = GridLength.Auto });
        column.Children.Add(title);
        AddRow(column, BuildProgress(), ProgressRow);
        AddRow(column, StepHost, StepRow);
        AddRow(column, BuildFooter(footer), FooterRow);

        Content = new Grid { Background = Palette.Page, Padding = new(PagePadding), Children = { column } };
    }

    /// <summary>Builds the progress area.</summary>
    /// <returns>The progress area.</returns>
    private StackPanel BuildProgress()
    {
        var stack = new StackPanel { Spacing = Palette.CompactSpacing };
        stack.Children.Add(ProgressText);
        stack.Children.Add(StepProgress);
        return stack;
    }

    /// <summary>Builds the footer area.</summary>
    /// <param name="buttons">The row of buttons.</param>
    /// <returns>The footer area.</returns>
    private StackPanel BuildFooter(StackPanel buttons)
    {
        var stack = new StackPanel { Spacing = Palette.CompactSpacing };
        stack.Children.Add(buttons);
        stack.Children.Add(StatusText);
        return stack;
    }

    /// <summary>Binds the routed host and the texts.</summary>
    /// <param name="disposables">The activation scope.</param>
    private void BindDisplay(ContainerDisposable disposables)
    {
        // The router decides which step is shown. The view contract decides which layout of that step is used.
        _ = this.OneWayBind(ViewModel, static vm => vm.Router, static view => view.StepHost.Router).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.ViewContract, static view => view.StepHost.ViewContract).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.ProgressText, static view => view.ProgressText.Text).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.ProgressFraction, static view => view.StepProgress.Value).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.StatusMessage, static view => view.StatusText.Text).DisposeWith(disposables);
    }

    /// <summary>Binds the buttons, the layout switch and the resume dialog.</summary>
    /// <param name="disposables">The activation scope.</param>
    private void BindActions(ContainerDisposable disposables)
    {
        _ = this.BindCommand(ViewModel, static vm => vm.Back, static view => view.BackButton).DisposeWith(disposables);
        _ = this.BindCommand(ViewModel, static vm => vm.Next, static view => view.NextButton).DisposeWith(disposables);
        _ = this.BindCommand(ViewModel, static vm => vm.StartOver, static view => view.StartOverButton).DisposeWith(disposables);
        _ = this.Bind(ViewModel, static vm => vm.UseCompactLayout, static view => view.CompactSwitch.IsOn).DisposeWith(disposables);
        _ = this.BindInteraction(ViewModel, static vm => vm.ConfirmResume, context => ShowResumeDialogAsync(this, context)).DisposeWith(disposables);
    }
}
