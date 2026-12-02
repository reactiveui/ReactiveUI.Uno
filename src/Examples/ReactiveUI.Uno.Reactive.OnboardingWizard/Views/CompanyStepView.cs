// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Views;

/// <summary>Displays the company step.</summary>
[System.Diagnostics.DebuggerDisplay("CompanyStepView: {IsCompact}")]
public sealed partial class CompanyStepView : WizardStepViewBase<CompanyStepViewModel>
{
    /// <summary>Stores the largest team size the number box accepts.</summary>
    private const double MaximumTeamSize = 500;

    /// <summary>Initializes a new instance of the <see cref="CompanyStepView"/> class.</summary>
    /// <param name="compact"><see langword="true"/> for the compact view contract.</param>
    public CompanyStepView(bool compact)
        : base(compact)
    {
        AddHeading("Tell us about your company", "The workspace address is checked as you type.");
        AddField("Company name", CompanyBox, CompanyError);
        AddField("Workspace address", AddressBox, AddressError);
        Form.Children.Add(AddressStatusText);
        AddField("Data region", RegionBox, RegionError);
        AddField("Team size", TeamSizeBox, TeamSizeError);

        _ = this.WhenActivated(disposables =>
        {
            BindInputs(disposables);
            BindMessages(disposables);
        });
    }

    /// <summary>Gets the company name box.</summary>
    internal TextBox CompanyBox { get; } = new();

    /// <summary>Gets the workspace address box.</summary>
    internal TextBox AddressBox { get; } = new();

    /// <summary>Gets the line that tells whether the address is free.</summary>
    internal TextBlock AddressStatusText { get; } = Palette.CreateText(Palette.BodySize, false, Palette.Muted);

    /// <summary>Gets the data region selector.</summary>
    internal ComboBox RegionBox { get; } = new();

    /// <summary>Gets the team size box.</summary>
    internal NumberBox TeamSizeBox { get; } = new() { Minimum = 1, Maximum = MaximumTeamSize, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };

    /// <summary>Gets the line that shows the company name message.</summary>
    internal TextBlock CompanyError { get; } = Palette.CreateError();

    /// <summary>Gets the line that shows the address message.</summary>
    internal TextBlock AddressError { get; } = Palette.CreateError();

    /// <summary>Gets the line that shows the region message.</summary>
    internal TextBlock RegionError { get; } = Palette.CreateError();

    /// <summary>Gets the line that shows the team size message.</summary>
    internal TextBlock TeamSizeError { get; } = Palette.CreateError();

    /// <summary>Describes what is known about the address.</summary>
    /// <param name="status">The address status.</param>
    /// <returns>The text to show.</returns>
    private static string DescribeAddress(AddressStatus status) => status switch
    {
        AddressStatus.Checking => "Checking whether the address is free...",
        AddressStatus.Available => "The address is available.",
        _ => string.Empty,
    };

    /// <summary>Binds the inputs to the view model.</summary>
    /// <param name="disposables">The activation scope.</param>
    private void BindInputs(ContainerDisposable disposables)
    {
        _ = this.Bind(ViewModel, static vm => vm.CompanyName, static view => view.CompanyBox.Text).DisposeWith(disposables);
        _ = this.Bind(ViewModel, static vm => vm.WorkspaceSlug, static view => view.AddressBox.Text).DisposeWith(disposables);
        _ = this.Bind(ViewModel, static vm => vm.TeamSize, static view => view.TeamSizeBox.Value).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.Regions, static view => view.RegionBox.ItemsSource).DisposeWith(disposables);
        _ = this.Bind(
            ViewModel,
            static vm => vm.Region,
            static view => view.RegionBox.SelectedItem,
            static region => region,
            static item => (string)item!).DisposeWith(disposables);
    }

    /// <summary>Binds the address status and the validation messages.</summary>
    /// <param name="disposables">The activation scope.</param>
    private void BindMessages(ContainerDisposable disposables)
    {
        _ = this.OneWayBind(ViewModel, static vm => vm.AddressStatus, static view => view.AddressStatusText.Text, DescribeAddress).DisposeWith(disposables);

        _ = this.BindValidation(ViewModel, vm => vm.CompanyName, view => view.CompanyError.Text).DisposeWith(disposables);
        _ = this.BindValidation(ViewModel, vm => vm.WorkspaceSlug, view => view.AddressError.Text).DisposeWith(disposables);
        _ = this.BindValidation(ViewModel, vm => vm.Region, view => view.RegionError.Text).DisposeWith(disposables);
        _ = this.BindValidation(ViewModel, vm => vm.TeamSize, view => view.TeamSizeError.Text).DisposeWith(disposables);
    }
}
