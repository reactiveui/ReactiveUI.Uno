// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Represents one person to invite. It validates its own email address and removes itself on request.</summary>
[System.Diagnostics.DebuggerDisplay("InviteViewModel: {Email}")]
public sealed class InviteViewModel : WizardValidationObject
{
    /// <summary>Initializes a new instance of the <see cref="InviteViewModel"/> class.</summary>
    /// <param name="email">The email address to start with.</param>
    /// <param name="remove">The action that removes this row from the list.</param>
    public InviteViewModel(string email, Action<InviteViewModel> remove)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(remove);

        Email = email;
        Remove = ReactiveCommand.Create(() => remove(this));
        Validate(nameof(Email), this.WhenAnyValue(static vm => vm.Email, InputRules.IsEmail), "Enter a valid email address.");
    }

    /// <summary>Gets the command that removes this row.</summary>
    public ReactiveCommand<Unit, Unit> Remove { get; }

    /// <summary>Gets or sets the email address.</summary>
    public string Email
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets what the person may do.</summary>
    public InviteRole Role
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
