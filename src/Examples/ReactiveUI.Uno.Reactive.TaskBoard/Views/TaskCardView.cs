// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.Views;

/// <summary>Displays one card of the board.</summary>
[System.Diagnostics.DebuggerDisplay("TaskCardView: {TitleText}")]
public sealed partial class TaskCardView : TaskCardViewBase
{
    /// <summary>Stores the width of the priority stripe.</summary>
    private const double StripeWidth = 4;

    /// <summary>Stores the card corner radius.</summary>
    private const double CornerRadiusValue = 6;

    /// <summary>Stores the space below a card.</summary>
    private const double CardMargin = 8;

    /// <summary>Stores the detail font size.</summary>
    private const double DetailSize = 12;

    /// <summary>Stores the space between the lines of a card.</summary>
    private const double LineSpacing = 5;

    /// <summary>Stores the title font size.</summary>
    private const double TitleSize = 14;

    /// <summary>Initializes a new instance of the <see cref="TaskCardView"/> class.</summary>
    public TaskCardView()
    {
        BuildLayout();

        _ = this.WhenActivated(disposables =>
        {
            _ = this.OneWayBind(ViewModel, static vm => vm.HeadlineText, static view => view.TitleText.Text).DisposeWith(disposables);
            _ = this.OneWayBind(ViewModel, static vm => vm.MetaText, static view => view.MetaText.Text).DisposeWith(disposables);
            _ = this.OneWayBind(ViewModel, static vm => vm.DueText, static view => view.DueText.Text).DisposeWith(disposables);
            _ = this.OneWayBind(ViewModel, static vm => vm.IsOverdue, static view => view.DueText.Foreground, static overdue => overdue ? Palette.Overdue : Palette.Muted).DisposeWith(disposables);
            _ = this.OneWayBind(ViewModel, static vm => vm.IsBlocked, static view => view.BlockedText.Visibility).DisposeWith(disposables);
            _ = this.OneWayBind(ViewModel, static vm => vm.Priority, static view => view.PriorityStripe.Background, Palette.ForPriority).DisposeWith(disposables);

            _ = this.BindCommand(ViewModel, static vm => vm.MoveBack, static view => view.BackButton).DisposeWith(disposables);
            _ = this.BindCommand(ViewModel, static vm => vm.MoveForward, static view => view.NextButton).DisposeWith(disposables);
        });
    }

    /// <summary>Gets the title text.</summary>
    internal TextBlock TitleText { get; } = Palette.CreateText(TitleSize, true, Palette.Text);

    /// <summary>Gets the assignee, points and priority line.</summary>
    internal TextBlock MetaText { get; } = Palette.CreateText(DetailSize, false, Palette.Muted);

    /// <summary>Gets the due date text.</summary>
    internal TextBlock DueText { get; } = Palette.CreateText(DetailSize, false, Palette.Muted);

    /// <summary>Gets the blocked badge.</summary>
    internal TextBlock BlockedText { get; } = new() { Text = "Blocked by an outside dependency", FontSize = DetailSize, Foreground = Palette.Warning, TextWrapping = TextWrapping.Wrap };

    /// <summary>Gets the button that moves the card to the previous column.</summary>
    internal Button BackButton { get; } = new() { Content = "Back", FontSize = DetailSize };

    /// <summary>Gets the button that moves the card to the next column.</summary>
    internal Button NextButton { get; } = new() { Content = "Next", FontSize = DetailSize };

    /// <summary>Gets the stripe that shows the priority.</summary>
    internal Border PriorityStripe { get; } = new() { Width = StripeWidth, CornerRadius = new(CornerRadiusValue, 0, 0, CornerRadiusValue) };

    /// <summary>Builds the card layout.</summary>
    private void BuildLayout()
    {
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Palette.Spacing };
        buttons.Children.Add(BackButton);
        buttons.Children.Add(NextButton);

        var stack = new StackPanel { Spacing = LineSpacing, Padding = new(Palette.Spacing) };
        stack.Children.Add(TitleText);
        stack.Children.Add(MetaText);
        stack.Children.Add(DueText);
        stack.Children.Add(BlockedText);
        stack.Children.Add(buttons);

        var row = new Grid();
        row.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        Grid.SetColumn(stack, 1);
        row.Children.Add(PriorityStripe);
        row.Children.Add(stack);

        Content = new Border
        {
            Background = Palette.Card,
            BorderBrush = Palette.Border,
            BorderThickness = new(1),
            CornerRadius = new(CornerRadiusValue),
            Margin = new(0, 0, 0, CardMargin),
            Child = row,
        };
    }
}
