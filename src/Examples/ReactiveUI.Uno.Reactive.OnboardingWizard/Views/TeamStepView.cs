// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Views;

/// <summary>Displays the team step.</summary>
[System.Diagnostics.DebuggerDisplay("TeamStepView: {IsCompact}")]
public sealed partial class TeamStepView : WizardStepViewBase<TeamStepViewModel>
{
    /// <summary>Stores the resource key of the invite row template.</summary>
    private const string RowTemplateKey = "InviteRowTemplate";

    /// <summary>Initializes a new instance of the <see cref="TeamStepView"/> class.</summary>
    /// <param name="compact"><see langword="true"/> for the compact view contract.</param>
    public TeamStepView(bool compact)
        : base(compact)
    {
        AddHeading("Invite your team", "Invitations are optional. You can also invite people later from the workspace.");
        Form.Children.Add(InviteList);
        Form.Children.Add(InvitesError);
        Form.Children.Add(AddButton);

        _ = this.WhenActivated(disposables =>
        {
            _ = this.OneWayBind(ViewModel, static vm => vm.Invites, static view => view.InviteList.ItemsSource).DisposeWith(disposables);
            _ = this.BindCommand(ViewModel, static vm => vm.AddInvite, static view => view.AddButton).DisposeWith(disposables);
            _ = ViewModel?.BindError(nameof(TeamStepViewModel.Invites), message => InvitesError.Text = message).DisposeWith(disposables);
        });
    }

    /// <summary>Gets the list of invite rows.</summary>
    internal ItemsControl InviteList { get; } = new() { ItemTemplate = (DataTemplate)Application.Current.Resources[RowTemplateKey] };

    /// <summary>Gets the line that shows the message about the whole list.</summary>
    internal TextBlock InvitesError { get; } = Palette.CreateError();

    /// <summary>Gets the button that adds a row.</summary>
    internal Button AddButton { get; } = new() { Content = "Add a person" };
}
