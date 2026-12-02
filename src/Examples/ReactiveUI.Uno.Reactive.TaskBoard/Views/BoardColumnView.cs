// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.Views;

/// <summary>Displays one column of cards.</summary>
[System.Diagnostics.DebuggerDisplay("BoardColumnView: {HeaderText}")]
public sealed partial class BoardColumnView : BoardColumnViewBase
{
    /// <summary>Stores the header font size.</summary>
    private const double HeaderSize = 14;

    /// <summary>Stores the corner radius.</summary>
    private const double CornerRadiusValue = 8;

    /// <summary>Initializes a new instance of the <see cref="BoardColumnView"/> class.</summary>
    public BoardColumnView()
    {
        CardList.ItemTemplate = (DataTemplate)Application.Current.Resources["TaskCardTemplate"];

        var panel = new Grid { RowSpacing = Palette.Spacing };
        panel.RowDefinitions.Add(new() { Height = GridLength.Auto });
        panel.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) });
        panel.Children.Add(HeaderText);
        var scroll = new ScrollViewer { Content = CardList };
        Grid.SetRow(scroll, 1);
        panel.Children.Add(scroll);

        Content = new Border { Background = Palette.Panel, CornerRadius = new(CornerRadiusValue), Padding = new(Palette.Spacing), Child = panel };

        _ = this.WhenActivated(disposables =>
        {
            _ = this.OneWayBind(ViewModel, static vm => vm.Header, static view => view.HeaderText.Text).DisposeWith(disposables);
            _ = this.OneWayBind(ViewModel, static vm => vm.Cards, static view => view.CardList.ItemsSource).DisposeWith(disposables);
        });
    }

    /// <summary>Gets the column header.</summary>
    internal TextBlock HeaderText { get; } = Palette.CreateText(HeaderSize, true, Palette.Text);

    /// <summary>Gets the list of cards.</summary>
    internal ItemsControl CardList { get; } = new();
}
