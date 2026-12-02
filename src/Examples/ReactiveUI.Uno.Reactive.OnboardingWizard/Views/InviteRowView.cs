// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Views;

/// <summary>Displays one person to invite.</summary>
[System.Diagnostics.DebuggerDisplay("InviteRowView: {EmailBox}")]
public sealed partial class InviteRowView : InviteRowViewBase
{
    /// <summary>Stores the width of the email box.</summary>
    private const double EmailWidth = 280;

    /// <summary>Stores the width of the role box.</summary>
    private const double RoleWidth = 120;

    /// <summary>Stores the font size of the message line.</summary>
    private const double ErrorSize = 12;

    /// <summary>Initializes a new instance of the <see cref="InviteRowView"/> class.</summary>
    public InviteRowView()
    {
        var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Palette.CompactSpacing };
        line.Children.Add(EmailBox);
        line.Children.Add(RoleBox);
        line.Children.Add(RemoveButton);

        var stack = new StackPanel { Margin = new(0, 0, 0, Palette.CompactSpacing) };
        stack.Children.Add(line);
        stack.Children.Add(EmailError);
        Content = stack;

        RoleBox.ItemsSource = Enum.GetValues<InviteRole>();

        _ = this.WhenActivated(disposables =>
        {
            _ = this.Bind(ViewModel, static vm => vm.Email, static view => view.EmailBox.Text).DisposeWith(disposables);
            _ = this.Bind(ViewModel, static vm => vm.Role, static view => view.RoleBox.SelectedItem, static role => role, static item => (InviteRole)item!).DisposeWith(disposables);
            _ = this.BindCommand(ViewModel, static vm => vm.Remove, static view => view.RemoveButton).DisposeWith(disposables);
            _ = ViewModel?.BindError(nameof(InviteViewModel.Email), message => EmailError.Text = message).DisposeWith(disposables);
        });
    }

    /// <summary>Gets the email box.</summary>
    internal TextBox EmailBox { get; } = new() { PlaceholderText = "teammate@company.com", Width = EmailWidth };

    /// <summary>Gets the role selector.</summary>
    internal ComboBox RoleBox { get; } = new() { Width = RoleWidth };

    /// <summary>Gets the remove button.</summary>
    internal Button RemoveButton { get; } = new() { Content = "Remove" };

    /// <summary>Gets the line that shows the email message.</summary>
    internal TextBlock EmailError { get; } = Palette.CreateText(ErrorSize, false, Palette.Error);
}
