// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Views;

/// <summary>Displays the account step.</summary>
[System.Diagnostics.DebuggerDisplay("AccountStepView: {IsCompact}")]
public sealed partial class AccountStepView : WizardStepViewBase<AccountStepViewModel>
{
    /// <summary>Stores the font size of the strength text.</summary>
    private const double StrengthSize = 12;

    /// <summary>Initializes a new instance of the <see cref="AccountStepView"/> class.</summary>
    /// <param name="compact"><see langword="true"/> for the compact view contract.</param>
    public AccountStepView(bool compact)
        : base(compact)
    {
        AddHeading("Create your account", "You will use this email address and password to sign in.");
        AddField("Full name", FullNameBox, NameError);
        AddField("Work email", EmailBox, EmailError);
        AddField("Password", PasswordInput, PasswordError);
        Form.Children.Add(StrengthMeter);
        Form.Children.Add(StrengthText);
        AddField("Repeat the password", ConfirmInput, ConfirmError);

        _ = this.WhenActivated(disposables =>
        {
            BindInputs(disposables);
            BindMessages(disposables);
        });
    }

    /// <summary>Gets the full name box.</summary>
    internal TextBox FullNameBox { get; } = new();

    /// <summary>Gets the email box.</summary>
    internal TextBox EmailBox { get; } = new();

    /// <summary>Gets the password box.</summary>
    internal PasswordBox PasswordInput { get; } = new();

    /// <summary>Gets the repeated password box.</summary>
    internal PasswordBox ConfirmInput { get; } = new();

    /// <summary>Gets the password strength meter.</summary>
    internal ProgressBar StrengthMeter { get; } = new() { Minimum = 0, Maximum = 1 };

    /// <summary>Gets the password strength text.</summary>
    internal TextBlock StrengthText { get; } = Palette.CreateText(StrengthSize, false, Palette.Muted);

    /// <summary>Gets the line that shows the full name message.</summary>
    internal TextBlock NameError { get; } = Palette.CreateError();

    /// <summary>Gets the line that shows the email message.</summary>
    internal TextBlock EmailError { get; } = Palette.CreateError();

    /// <summary>Gets the line that shows the password message.</summary>
    internal TextBlock PasswordError { get; } = Palette.CreateError();

    /// <summary>Gets the line that shows the repeated password message.</summary>
    internal TextBlock ConfirmError { get; } = Palette.CreateError();

    /// <summary>Binds the inputs to the view model.</summary>
    /// <param name="disposables">The activation scope.</param>
    private void BindInputs(ContainerDisposable disposables)
    {
        _ = this.Bind(ViewModel, static vm => vm.FullName, static view => view.FullNameBox.Text).DisposeWith(disposables);
        _ = this.Bind(ViewModel, static vm => vm.Email, static view => view.EmailBox.Text).DisposeWith(disposables);
        _ = this.Bind(ViewModel, static vm => vm.Password, static view => view.PasswordInput.Password).DisposeWith(disposables);
        _ = this.Bind(ViewModel, static vm => vm.ConfirmPassword, static view => view.ConfirmInput.Password).DisposeWith(disposables);
    }

    /// <summary>Binds the strength meter and the validation messages.</summary>
    /// <param name="disposables">The activation scope.</param>
    private void BindMessages(ContainerDisposable disposables)
    {
        _ = this.OneWayBind(ViewModel, static vm => vm.StrengthFraction, static view => view.StrengthMeter.Value).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.StrengthText, static view => view.StrengthText.Text).DisposeWith(disposables);

        _ = ViewModel?.BindError(nameof(AccountStepViewModel.FullName), message => NameError.Text = message).DisposeWith(disposables);
        _ = ViewModel?.BindError(nameof(AccountStepViewModel.Email), message => EmailError.Text = message).DisposeWith(disposables);
        _ = ViewModel?.BindError(nameof(AccountStepViewModel.Password), message => PasswordError.Text = message).DisposeWith(disposables);
        _ = ViewModel?.BindError(nameof(AccountStepViewModel.ConfirmPassword), message => ConfirmError.Text = message).DisposeWith(disposables);
    }
}
