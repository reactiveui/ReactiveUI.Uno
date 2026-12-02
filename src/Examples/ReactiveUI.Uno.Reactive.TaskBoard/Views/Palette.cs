// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.TaskBoard.Models;
using Windows.UI;

namespace ReactiveUI.Uno.Reactive.TaskBoard.Views;

/// <summary>Holds the colors and text sizes the board views share.</summary>
internal static class Palette
{
    /// <summary>Gets the standard spacing.</summary>
    internal const double Spacing = 10;

    /// <summary>Gets the body font size.</summary>
    internal const double BodySize = 13;

    /// <summary>Gets the page background.</summary>
    internal static readonly SolidColorBrush Page = new(Color.FromArgb(255, 2, 6, 23));

    /// <summary>Gets the column and panel background.</summary>
    internal static readonly SolidColorBrush Panel = new(Color.FromArgb(255, 15, 23, 42));

    /// <summary>Gets the card background.</summary>
    internal static readonly SolidColorBrush Card = new(Color.FromArgb(255, 17, 24, 39));

    /// <summary>Gets the border color.</summary>
    internal static readonly SolidColorBrush Border = new(Color.FromArgb(255, 31, 41, 55));

    /// <summary>Gets the primary text color.</summary>
    internal static readonly SolidColorBrush Text = new(Color.FromArgb(255, 248, 250, 252));

    /// <summary>Gets the secondary text color.</summary>
    internal static readonly SolidColorBrush Muted = new(Color.FromArgb(255, 148, 163, 184));

    /// <summary>Gets the warning text color.</summary>
    internal static readonly SolidColorBrush Warning = new(Color.FromArgb(255, 251, 146, 60));

    /// <summary>Gets the overdue text color.</summary>
    internal static readonly SolidColorBrush Overdue = new(Color.FromArgb(255, 248, 113, 113));

    /// <summary>Gets the stripe color of critical items.</summary>
    internal static readonly SolidColorBrush Critical = new(Color.FromArgb(255, 239, 68, 68));

    /// <summary>Gets the stripe color of high priority items.</summary>
    internal static readonly SolidColorBrush High = new(Color.FromArgb(255, 245, 158, 11));

    /// <summary>Gets the stripe color of medium priority items.</summary>
    internal static readonly SolidColorBrush Medium = new(Color.FromArgb(255, 59, 130, 246));

    /// <summary>Gets the stripe color of low priority items.</summary>
    internal static readonly SolidColorBrush Low = new(Color.FromArgb(255, 100, 116, 139));

    /// <summary>Maps a priority to its stripe brush.</summary>
    /// <param name="priority">The priority.</param>
    /// <returns>The brush.</returns>
    internal static SolidColorBrush ForPriority(WorkItemPriority priority) => priority switch
    {
        WorkItemPriority.Critical => Critical,
        WorkItemPriority.High => High,
        WorkItemPriority.Medium => Medium,
        _ => Low,
    };

    /// <summary>Creates a text block in the shared style.</summary>
    /// <param name="size">The font size.</param>
    /// <param name="bold">Whether the text is semi-bold.</param>
    /// <param name="brush">The text brush.</param>
    /// <returns>The text block.</returns>
    internal static TextBlock CreateText(double size, bool bold, SolidColorBrush brush) => new()
    {
        FontSize = size,
        FontWeight = bold ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal,
        Foreground = brush,
        TextWrapping = TextWrapping.Wrap,
    };
}
