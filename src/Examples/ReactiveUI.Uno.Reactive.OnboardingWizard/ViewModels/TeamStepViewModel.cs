// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using ReactiveUI.Uno.Reactive.OnboardingWizard.Models;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Collects the people to invite. The list is optional, but every row that exists must be valid and unique.</summary>
[System.Diagnostics.DebuggerDisplay("TeamStepViewModel: {Invites}")]
public sealed class TeamStepViewModel : WizardStepViewModel
{
    /// <summary>Stores the most invitations one workspace can send at sign-up.</summary>
    private const int MaximumInvites = 20;

    /// <summary>Stores the invites by row.</summary>
    private readonly SourceList<InviteViewModel> _invites = new();

    /// <summary>Stores the invites the view shows.</summary>
    private readonly ReadOnlyObservableCollection<InviteViewModel> _inviteRows;

    /// <summary>Stores the pipeline subscriptions.</summary>
    private readonly CompositeDisposable _subscriptions = [];

    /// <summary>Initializes a new instance of the <see cref="TeamStepViewModel"/> class.</summary>
    /// <param name="hostScreen">The screen that hosts the route.</param>
    public TeamStepViewModel(IScreen hostScreen)
        : base(hostScreen, "Invite your team", "team")
    {
        _subscriptions.Add(_invites.Connect().ObserveOn(ReactiveUI.Reactive.RxSchedulers.MainThreadScheduler).Bind(out _inviteRows).Subscribe());

        // Every edit of an address re-runs the rule, so a half typed or repeated address blocks the step.
        var rowsAreValid = _invites.Connect()
            .AutoRefresh(static invite => invite.Email)
            .QueryWhenChanged(AllValidAndUnique)
            .StartWith(true);
        _ = this.ValidationRule(vm => vm.Invites, rowsAreValid, "Every invite needs a valid email address that is not repeated.");

        var canAdd = _invites.CountChanged.Select(static count => count < MaximumInvites);
        AddInvite = ReactiveCommand.Create(() => _invites.Add(CreateRow(string.Empty)), canAdd);
    }

    /// <summary>Gets the rows the person edits.</summary>
    public ReadOnlyObservableCollection<InviteViewModel> Invites => _inviteRows;

    /// <summary>Gets the roles an invited person can get.</summary>
    public IReadOnlyList<InviteRole> Roles { get; } = [.. Enum.GetValues<InviteRole>()];

    /// <summary>Gets the command that adds an empty row.</summary>
    public ReactiveCommand<Unit, Unit> AddInvite { get; }

    /// <inheritdoc/>
    public override IObservable<Unit> Edited =>
        _invites.Connect().AutoRefresh(static invite => invite.Email).Select(static _ => Unit.Default);

    /// <inheritdoc/>
    public override OnboardingProgress Capture(OnboardingProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        return progress with
        {
            InviteEmails = [.. _invites.Items.Select(static invite => invite.Email.Trim()).Where(static email => email.Length != 0)],
        };
    }

    /// <inheritdoc/>
    public override void Restore(OnboardingProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        _invites.Edit(list =>
        {
            list.Clear();
            list.AddRange(progress.InviteEmails.Select(CreateRow));
        });
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _subscriptions.Dispose();
            _invites.Dispose();
        }

        base.Dispose(disposing);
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
    private InviteViewModel CreateRow(string email) => new(email, row => _invites.Remove(row));
}
