// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.Views;

/// <summary>Displays how loaded one team member is.</summary>
[System.Diagnostics.DebuggerDisplay("WorkloadRowView: {NameText}")]
public sealed partial class WorkloadRowView : WorkloadRowViewBase
{
    /// <summary>Stores the detail font size.</summary>
    private const double DetailSize = 12;

    /// <summary>Stores the space between the lines of a row.</summary>
    private const double RowSpacing = 2;

    /// <summary>Initializes a new instance of the <see cref="WorkloadRowView"/> class.</summary>
    public WorkloadRowView()
    {
        var stack = new StackPanel { Spacing = RowSpacing, Margin = new(0, 0, 0, Palette.Spacing) };
        stack.Children.Add(NameText);
        stack.Children.Add(Meter);
        stack.Children.Add(SummaryText);
        Content = stack;

        _ = this.WhenActivated(disposables =>
        {
            _ = this.OneWayBind(ViewModel, static vm => vm.Name, static view => view.NameText.Text).DisposeWith(disposables);
            _ = this.OneWayBind(ViewModel, static vm => vm.Fraction, static view => view.Meter.Value).DisposeWith(disposables);
            _ = this.OneWayBind(ViewModel, static vm => vm.Summary, static view => view.SummaryText.Text).DisposeWith(disposables);
            _ = this.OneWayBind(ViewModel, static vm => vm.IsOverCapacity, static view => view.SummaryText.Foreground, static over => over ? Palette.Overdue : Palette.Muted).DisposeWith(disposables);
        });
    }

    /// <summary>Gets the member name.</summary>
    internal TextBlock NameText { get; } = Palette.CreateText(Palette.BodySize, false, Palette.Text);

    /// <summary>Gets the capacity meter.</summary>
    internal ProgressBar Meter { get; } = new() { Minimum = 0, Maximum = 1 };

    /// <summary>Gets the points summary.</summary>
    internal TextBlock SummaryText { get; } = Palette.CreateText(DetailSize, false, Palette.Muted);
}
