// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.Models;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Collects the person's name, email address and password.</summary>
[System.Diagnostics.DebuggerDisplay("AccountStepViewModel: {Email}")]
public sealed class AccountStepViewModel : WizardStepViewModel
{
    /// <summary>Stores the helper behind <see cref="StrengthText"/>.</summary>
    private readonly ObservableAsPropertyHelper<string> _strengthText;

    /// <summary>Stores the helper behind <see cref="StrengthFraction"/>.</summary>
    private readonly ObservableAsPropertyHelper<double> _strengthFraction;

    /// <summary>Initializes a new instance of the <see cref="AccountStepViewModel"/> class.</summary>
    /// <param name="hostScreen">The screen that hosts the route.</param>
    public AccountStepViewModel(IScreen hostScreen)
        : base(hostScreen, "Your account", "account")
    {
        Validate(nameof(FullName), this.WhenAnyValue(static vm => vm.FullName, InputRules.IsName), "Enter your full name.");
        Validate(nameof(Email), this.WhenAnyValue(static vm => vm.Email, InputRules.IsEmail), "Enter a valid email address.");
        Validate(
            nameof(Password),
            this.WhenAnyValue(static vm => vm.Password, static password => InputRules.PasswordScore(password) == InputRules.StrongPasswordScore),
            "Use at least 12 characters with upper case, lower case and a number.");
        Validate(
            nameof(ConfirmPassword),
            this.WhenAnyValue(static vm => vm.Password, static vm => vm.ConfirmPassword, InputRules.SameSecret),
            "The passwords do not match.");

        var score = this.WhenAnyValue(static vm => vm.Password).Select(InputRules.PasswordScore);
        _strengthText = score.Select(StrengthLabel).ToProperty(this, static vm => vm.StrengthText, string.Empty);
        _strengthFraction = score.Select(static value => (double)value / InputRules.StrongPasswordScore).ToProperty(this, static vm => vm.StrengthFraction);
    }

    /// <summary>Gets or sets the person's full name.</summary>
    public string FullName
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the sign-in email address.</summary>
    public string Email
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the password. It is never saved.</summary>
    public string Password
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the repeated password. It is never saved.</summary>
    public string ConfirmPassword
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets the words that describe the password strength.</summary>
    public string StrengthText => _strengthText.Value;

    /// <summary>Gets how strong the password is, from zero to one.</summary>
    public double StrengthFraction => _strengthFraction.Value;

    /// <inheritdoc/>
    public override OnboardingProgress Capture(OnboardingProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        return progress with { FullName = FullName.Trim(), Email = Email.Trim() };
    }

    /// <inheritdoc/>
    public override void Restore(OnboardingProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        FullName = progress.FullName;
        Email = progress.Email;
        Password = string.Empty;
        ConfirmPassword = string.Empty;
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _strengthText.Dispose();
            _strengthFraction.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>Describes a password score in words.</summary>
    /// <param name="score">The password score.</param>
    /// <returns>The description.</returns>
    private static string StrengthLabel(int score) => score switch
    {
        0 => "Enter a password",
        InputRules.StrongPasswordScore => "Strong",
        _ => "Keep going",
    };
}
