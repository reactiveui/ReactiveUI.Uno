// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.Models;
using ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Views;

/// <summary>Displays the plan and billing step.</summary>
[System.Diagnostics.DebuggerDisplay("PlanStepView: {IsCompact}")]
public sealed partial class PlanStepView : WizardStepViewBase<PlanStepViewModel>
{
    /// <summary>Stores the font size of the price line.</summary>
    private const double PriceSize = 18;

    /// <summary>Initializes a new instance of the <see cref="PlanStepView"/> class.</summary>
    /// <param name="compact"><see langword="true"/> for the compact view contract.</param>
    public PlanStepView(bool compact)
        : base(compact)
    {
        AddHeading("Choose a plan", "Paid plans ask for a card. Your card details are never saved on this device.");
        AddField("Plan", PlanBox, PlanError);
        AddField("Billing", CycleBox, CycleError);
        AddField("Promotion code (optional)", PromoBox, PromoError);
        Form.Children.Add(PromoStatusText);
        Form.Children.Add(PriceText);

        CardHeading.Text = "Card";
        CardPanel.Children.Add(CardHeading);
        Form.Children.Add(CardPanel);
        AddCardField("Card number", CardNumberBox, CardNumberError);
        AddCardField("Expiry (MM/YY)", ExpiryBox, ExpiryError);
        AddCardField("Security code", SecurityBox, SecurityError);

        _ = this.WhenActivated(disposables =>
        {
            BindInputs(disposables);
            BindMessages(disposables);
        });
    }

    /// <summary>Gets the plan selector.</summary>
    internal ComboBox PlanBox { get; } = new();

    /// <summary>Gets the billing cycle selector.</summary>
    internal ComboBox CycleBox { get; } = new();

    /// <summary>Gets the promotion code box.</summary>
    internal TextBox PromoBox { get; } = new();

    /// <summary>Gets the line that describes the promotion lookup.</summary>
    internal TextBlock PromoStatusText { get; } = Palette.CreateText(Palette.BodySize, false, Palette.Success);

    /// <summary>Gets the line that shows the price.</summary>
    internal TextBlock PriceText { get; } = Palette.CreateText(PriceSize, true, Palette.Text);

    /// <summary>Gets the card number box.</summary>
    internal TextBox CardNumberBox { get; } = new();

    /// <summary>Gets the card expiry box.</summary>
    internal TextBox ExpiryBox { get; } = new();

    /// <summary>Gets the card security code box.</summary>
    internal PasswordBox SecurityBox { get; } = new();

    /// <summary>Gets the line that shows the plan message.</summary>
    internal TextBlock PlanError { get; } = Palette.CreateError();

    /// <summary>Gets the line that shows the billing message.</summary>
    internal TextBlock CycleError { get; } = Palette.CreateError();

    /// <summary>Gets the line that shows the promotion code message.</summary>
    internal TextBlock PromoError { get; } = Palette.CreateError();

    /// <summary>Gets the line that shows the card number message.</summary>
    internal TextBlock CardNumberError { get; } = Palette.CreateError();

    /// <summary>Gets the line that shows the expiry message.</summary>
    internal TextBlock ExpiryError { get; } = Palette.CreateError();

    /// <summary>Gets the line that shows the security code message.</summary>
    internal TextBlock SecurityError { get; } = Palette.CreateError();

    /// <summary>Gets the panel with the card fields. It is hidden on the free plan.</summary>
    internal StackPanel CardPanel { get; } = new() { Spacing = Palette.Spacing };

    /// <summary>Gets the heading of the card fields.</summary>
    internal TextBlock CardHeading { get; } = Palette.CreateText(Palette.BodySize, true, Palette.Text);

    /// <summary>Describes the outcome of a promotion lookup.</summary>
    /// <param name="promo">The lookup outcome.</param>
    /// <returns>The text to show.</returns>
    private static string DescribePromo(PromoLookup promo) => promo.State switch
    {
        PromoLookupState.Checking => "Checking the code...",
        PromoLookupState.Applied => string.Create(CultureInfo.CurrentCulture, $"Applied: {promo.Offer?.Description} ({promo.Offer?.PercentOff}% off)"),
        _ => string.Empty,
    };

    /// <summary>Describes the monthly price.</summary>
    /// <param name="total">The amount charged each month.</param>
    /// <returns>The text to show.</returns>
    private static string DescribePrice(decimal total) => string.Create(CultureInfo.CurrentCulture, $"{total:C} per month");

    /// <summary>Decides whether the card fields are shown. The free plan needs no card.</summary>
    /// <param name="plan">The chosen plan.</param>
    /// <returns>The visibility of the card fields.</returns>
    private static Visibility CardVisibility(PlanOption plan) => plan.IsFree ? Visibility.Collapsed : Visibility.Visible;

    /// <summary>Adds a card field to the card panel.</summary>
    /// <param name="label">The label.</param>
    /// <param name="input">The input control.</param>
    /// <param name="error">The message line.</param>
    private void AddCardField(string label, Control input, TextBlock error)
    {
        var heading = Palette.CreateText(Palette.BodySize, false, Palette.Muted);
        heading.Text = label;
        if (!IsCompact)
        {
            CardPanel.Children.Add(heading);
        }

        CardPanel.Children.Add(input);
        CardPanel.Children.Add(error);
    }

    /// <summary>Binds the inputs and the price.</summary>
    /// <param name="disposables">The activation scope.</param>
    private void BindInputs(ContainerDisposable disposables)
    {
        _ = this.OneWayBind(ViewModel, static vm => vm.Plans, static view => view.PlanBox.ItemsSource).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.Cycles, static view => view.CycleBox.ItemsSource).DisposeWith(disposables);
        _ = this.Bind(
            ViewModel,
            static vm => vm.SelectedPlan,
            static view => view.PlanBox.SelectedItem,
            static plan => plan,
            static item => (PlanOption)item!).DisposeWith(disposables);
        _ = this.Bind(
            ViewModel,
            static vm => vm.BillingCycle,
            static view => view.CycleBox.SelectedItem,
            static cycle => cycle,
            static item => (BillingCycle)item!).DisposeWith(disposables);
        _ = this.Bind(ViewModel, static vm => vm.PromoCode, static view => view.PromoBox.Text).DisposeWith(disposables);
        _ = this.Bind(ViewModel, static vm => vm.CardNumber, static view => view.CardNumberBox.Text).DisposeWith(disposables);
        _ = this.Bind(ViewModel, static vm => vm.CardExpiry, static view => view.ExpiryBox.Text).DisposeWith(disposables);
        _ = this.Bind(ViewModel, static vm => vm.SecurityCode, static view => view.SecurityBox.Password).DisposeWith(disposables);
    }

    /// <summary>Binds the price, the promotion text, the card panel and the validation messages.</summary>
    /// <param name="disposables">The activation scope.</param>
    private void BindMessages(ContainerDisposable disposables)
    {
        _ = this.OneWayBind(ViewModel, static vm => vm.MonthlyTotal, static view => view.PriceText.Text, DescribePrice).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.Promo, static view => view.PromoStatusText.Text, DescribePromo).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.SelectedPlan, static view => view.CardPanel.Visibility, CardVisibility).DisposeWith(disposables);

        _ = ViewModel?.BindError(nameof(PlanStepViewModel.SelectedPlan), message => PlanError.Text = message).DisposeWith(disposables);
        _ = ViewModel?.BindError(nameof(PlanStepViewModel.PromoCode), message => PromoError.Text = message).DisposeWith(disposables);
        _ = ViewModel?.BindError(nameof(PlanStepViewModel.CardNumber), message => CardNumberError.Text = message).DisposeWith(disposables);
        _ = ViewModel?.BindError(nameof(PlanStepViewModel.CardExpiry), message => ExpiryError.Text = message).DisposeWith(disposables);
        _ = ViewModel?.BindError(nameof(PlanStepViewModel.SecurityCode), message => SecurityError.Text = message).DisposeWith(disposables);
    }
}
