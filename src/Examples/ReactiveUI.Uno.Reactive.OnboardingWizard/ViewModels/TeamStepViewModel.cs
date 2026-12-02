// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using ReactiveUI.Primitives.Signals;
using ReactiveUI.Uno.Reactive.OnboardingWizard.Models;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Collects the people to invite. The list is optional, but every row that exists must be valid and unique.</summary>
[System.Diagnostics.DebuggerDisplay("TeamStepViewModel: {Invites}")]
public sealed class TeamStepViewModel : WizardStepViewModel
{
    /// <summary>Stores the most invitations one workspace can send at sign-up.</summary>
    private const int MaximumInvites = 20;

    /// <summary>Stores the invites by row.</summary>
    private readonly ObservableCollection<InviteViewModel> _invites = [];

    /// <summary>Signals when invite rows are added, removed or restored.</summary>
    private readonly BehaviorSignal<Unit> _inviteMembershipChanged = new(Unit.Default);

    /// <summary>Initializes a new instance of the <see cref="TeamStepViewModel"/> class.</summary>
    /// <param name="hostScreen">The screen that hosts the route.</param>
    public TeamStepViewModel(IScreen hostScreen)
        : base(hostScreen, "Invite your team", "team")
    {
        Invites = new(_invites);

        // Observe only the current rows so edits to removed invites cannot change step validation.
        Edited = Observable.Switch(_inviteMembershipChanged.Select(_ => Observable.Merge(_invites.Select(static invite =>
            invite.WhenAnyValue(static row => row.Email).Skip(1).Select(static _ => Unit.Default))).StartWith(Unit.Default)));
        var rowsAreValid = Edited.Select(_ => AllValidAndUnique(_invites));
        Validate(nameof(Invites), rowsAreValid, "Every invite needs a valid email address that is not repeated.");

        var canAdd = _inviteMembershipChanged.Select(_ => _invites.Count < MaximumInvites);
        AddInvite = ReactiveCommand.Create(AddRow, canAdd);
    }

    /// <summary>Gets the rows the person edits.</summary>
    public ReadOnlyObservableCollection<InviteViewModel> Invites { get; }

    /// <summary>Gets the roles an invited person can get.</summary>
    public IReadOnlyList<InviteRole> Roles { get; } = [.. Enum.GetValues<InviteRole>()];

    /// <summary>Gets the command that adds an empty row.</summary>
    public ReactiveCommand<Unit, Unit> AddInvite { get; }

    /// <inheritdoc/>
    public override IObservable<Unit> Edited { get; }

    /// <inheritdoc/>
    public override OnboardingProgress Capture(OnboardingProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        return progress with
        {
            InviteEmails = [.. _invites.Select(static invite => invite.Email.Trim()).Where(static email => email.Length != 0)],
        };
    }

    /// <inheritdoc/>
    public override void Restore(OnboardingProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        var previous = _invites.ToArray();
        _invites.Clear();
        foreach (var email in progress.InviteEmails)
        {
            _invites.Add(CreateRow(email));
        }

        _inviteMembershipChanged.OnNext(Unit.Default);
        foreach (var invite in previous)
        {
            invite.Dispose();
        }
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
        {
            return;
        }

        _inviteMembershipChanged.Dispose();
        foreach (var invite in _invites)
        {
            invite.Dispose();
        }
    }

    /// <summary>Checks that every address is valid and that none is used twice.</summary>
    /// <param name="invites">The rows to check.</param>
    /// <returns><see langword="true"/> when the rows are acceptable.</returns>
    private static bool AllValidAndUnique(IEnumerable<InviteViewModel> invites)
    {
        var emails = invites.Select(static invite => invite.Email.Trim()).ToList();
        return emails.All(InputRules.IsEmail) && emails.Distinct(StringComparer.OrdinalIgnoreCase).Count() == emails.Count;
    }

    /// <summary>Creates a row that removes itself from the list.</summary>
    /// <param name="email">The email address to start with.</param>
    /// <returns>The row.</returns>
    private InviteViewModel CreateRow(string email) => new(email, RemoveRow);

    /// <summary>Adds an empty invite and refreshes the validation and command streams.</summary>
    private void AddRow()
    {
        _invites.Add(CreateRow(string.Empty));
        _inviteMembershipChanged.OnNext(Unit.Default);
    }

    /// <summary>Removes an invite if it still belongs to the step.</summary>
    /// <param name="row">The row to remove.</param>
    private void RemoveRow(InviteViewModel row)
    {
        if (!_invites.Remove(row))
        {
            return;
        }

        _inviteMembershipChanged.OnNext(Unit.Default);
        row.Dispose();
    }
}
