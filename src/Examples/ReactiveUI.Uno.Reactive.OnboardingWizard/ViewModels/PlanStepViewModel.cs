// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.Models;
using ReactiveUI.Uno.Reactive.OnboardingWizard.Services;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Collects the plan, the billing cycle, an optional promotion code and the card.</summary>
[System.Diagnostics.DebuggerDisplay("PlanStepViewModel: {SelectedPlan}")]
public sealed class PlanStepViewModel : WizardStepViewModel
{
    /// <summary>Stores the share of the price a person pays on the annual cycle.</summary>
    private const decimal AnnualFactor = 0.8M;

    /// <summary>Stores the number the percentages are taken of.</summary>
    private const decimal PercentScale = 100;

    /// <summary>Stores how long the code must stay unchanged before it is checked.</summary>
    private static readonly TimeSpan PromoDebounce = TimeSpan.FromMilliseconds(500);

    /// <summary>Stores the available plans.</summary>
    private readonly IReadOnlyList<PlanOption> _plans;

    /// <summary>Stores the clock used to check the card expiry.</summary>
    private readonly TimeProvider _timeProvider;

    /// <summary>Stores the helper behind <see cref="Promo"/>.</summary>
    private readonly ObservableAsPropertyHelper<PromoLookup> _promo;

    /// <summary>Stores the helper behind <see cref="MonthlyTotal"/>.</summary>
    private readonly ObservableAsPropertyHelper<decimal> _monthlyTotal;

    /// <summary>Initializes a new instance of the <see cref="PlanStepViewModel"/> class.</summary>
    /// <param name="hostScreen">The screen that hosts the route.</param>
    /// <param name="service">The sign-up service.</param>
    /// <param name="company">The company step, which holds the team size.</param>
    /// <param name="timeProvider">The clock used to check the card expiry.</param>
    public PlanStepViewModel(IScreen hostScreen, IOnboardingService service, CompanyStepViewModel company, TimeProvider timeProvider)
        : base(hostScreen, "Plan and billing", "plan")
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(company);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _plans = service.Plans;
        _timeProvider = timeProvider;
        SelectedPlan = _plans[1];

        // Switch drops the answer for a code that was replaced, and cancels its request.
        _promo = Observable
            .Switch(this.WhenAnyValue(static vm => vm.PromoCode).Select(code => LookupPromo(service, code)))
            .ObserveOn(ReactiveUI.Reactive.RxSchedulers.MainThreadScheduler)
            .ToProperty(this, static vm => vm.Promo, PromoLookup.None);

        _monthlyTotal = this.WhenAnyValue(static vm => vm.SelectedPlan, static vm => vm.BillingCycle, static vm => vm.Promo, static (plan, cycle, lookup) => (plan, cycle, lookup))
            .CombineLatest(company.WhenAnyValue(static c => c.TeamSize), static (pricing, seats) => CalculateTotal(pricing.plan, pricing.cycle, pricing.lookup, seats))
            .ToProperty(this, static vm => vm.MonthlyTotal);

        AddPlanRules(company);
        AddCardRules();
    }

    /// <summary>Gets the plans to choose from.</summary>
    public IReadOnlyList<PlanOption> Plans => _plans;

    /// <summary>Gets the billing cycles to choose from.</summary>
    public IReadOnlyList<BillingCycle> Cycles { get; } = [.. Enum.GetValues<BillingCycle>()];

    /// <summary>Gets or sets the chosen plan.</summary>
    public PlanOption SelectedPlan
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets the billing cycle.</summary>
    public BillingCycle BillingCycle
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets the promotion code.</summary>
    public string PromoCode
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the card number. It is never saved.</summary>
    public string CardNumber
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the card expiry as MM/YY. It is never saved.</summary>
    public string CardExpiry
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the card security code. It is never saved.</summary>
    public string SecurityCode
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets the outcome of the promotion code lookup.</summary>
    public PromoLookup Promo => _promo.Value;

    /// <summary>Gets the amount charged each month on the chosen cycle.</summary>
    public decimal MonthlyTotal => _monthlyTotal.Value;

    /// <inheritdoc/>
    public override IObservable<bool> Busy => this.WhenAnyValue(static vm => vm.Promo, static promo => promo.State == PromoLookupState.Checking);

    /// <inheritdoc/>
    public override OnboardingProgress Capture(OnboardingProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        return progress with { PlanCode = SelectedPlan.Code, BillingCycle = BillingCycle.ToString() };
    }

    /// <inheritdoc/>
    public override void Restore(OnboardingProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        SelectedPlan = _plans.FirstOrDefault(plan => string.Equals(plan.Code, progress.PlanCode, StringComparison.Ordinal)) ?? _plans[1];
        BillingCycle = Enum.TryParse<BillingCycle>(progress.BillingCycle, out var cycle) ? cycle : BillingCycle.Monthly;
        CardNumber = string.Empty;
        CardExpiry = string.Empty;
        SecurityCode = string.Empty;
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _promo.Dispose();
            _monthlyTotal.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>Asks the service about a promotion code after a short pause, and cancels the question when the code changes again.</summary>
    /// <param name="service">The sign-up service.</param>
    /// <param name="code">The code to check.</param>
    /// <returns>A sequence of lookup outcomes.</returns>
    private static IObservable<PromoLookup> LookupPromo(IOnboardingService service, string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Observable.Return(PromoLookup.None);
        }

        var lookup = Observable
            .Timer(PromoDebounce, ReactiveUI.Reactive.RxSchedulers.TaskpoolScheduler)
            .SelectMany(_ => Observable.FromAsync(token => service.FindPromoAsync(code, token)))
            .Select(static offer => offer is null ? PromoLookup.Rejected : new PromoLookup(PromoLookupState.Applied, offer));

        return Observable.Return(PromoLookup.Checking).Concat(lookup);
    }

    /// <summary>Works out the amount charged each month.</summary>
    /// <param name="plan">The chosen plan.</param>
    /// <param name="cycle">The billing cycle.</param>
    /// <param name="promo">The promotion lookup.</param>
    /// <param name="seats">The team size.</param>
    /// <returns>The monthly amount.</returns>
    private static decimal CalculateTotal(PlanOption plan, BillingCycle cycle, PromoLookup promo, double seats)
    {
        if (double.IsNaN(seats))
        {
            return 0;
        }

        var total = plan.SeatPrice * (decimal)seats;
        total *= cycle == BillingCycle.Annual ? AnnualFactor : 1;
        return promo.Offer is { } offer ? total * (PercentScale - offer.PercentOff) / PercentScale : total;
    }

    /// <summary>Adds the rules for the plan and the promotion code.</summary>
    /// <param name="company">The company step, which holds the team size.</param>
    private void AddPlanRules(CompanyStepViewModel company)
    {
        var planFits = this.WhenAnyValue(static vm => vm.SelectedPlan)
            .CombineLatest(company.WhenAnyValue(static c => c.TeamSize), static (plan, size) => !plan.IsFree || size <= InputRules.FreePlanSeatLimit);
        _ = this.ValidationRule(vm => vm.SelectedPlan, planFits, "The free plan has up to 5 seats. Pick Team or Business for a larger team.");
        var codeAccepted = this.WhenAnyValue(static vm => vm.Promo, static promo => promo.State != PromoLookupState.Rejected);
        _ = this.ValidationRule(vm => vm.PromoCode, codeAccepted, "That promotion code is not valid.");
    }

    /// <summary>Adds the card rules. They only apply to a paid plan.</summary>
    private void AddCardRules()
    {
        var paid = this.WhenAnyValue(static vm => vm.SelectedPlan, static plan => !plan.IsFree);

        var numberOk = paid.CombineLatest(this.WhenAnyValue(static vm => vm.CardNumber), static (isPaid, card) => !isPaid || InputRules.IsCardNumber(card));
        _ = this.ValidationRule(vm => vm.CardNumber, numberOk, "Enter a valid card number.");

        var expiryOk = paid.CombineLatest(this.WhenAnyValue(static vm => vm.CardExpiry), (isPaid, expiry) => !isPaid || InputRules.IsExpiry(expiry, _timeProvider.GetUtcNow()));
        _ = this.ValidationRule(vm => vm.CardExpiry, expiryOk, "Enter a card expiry that is not in the past, as MM/YY.");

        var codeOk = paid.CombineLatest(this.WhenAnyValue(static vm => vm.SecurityCode), static (isPaid, code) => !isPaid || InputRules.IsSecurityCode(code));
        _ = this.ValidationRule(vm => vm.SecurityCode, codeOk, "Enter the 3 or 4 digit security code.");
    }
}
