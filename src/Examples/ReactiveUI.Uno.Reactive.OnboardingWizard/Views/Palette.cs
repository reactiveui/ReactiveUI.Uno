// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Windows.UI;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Views;

/// <summary>Holds the colors and sizes the wizard views share.</summary>
internal static class Palette
{
    /// <summary>Gets the standard spacing.</summary>
    internal const double Spacing = 12;

    /// <summary>Gets the spacing of the compact layout.</summary>
    internal const double CompactSpacing = 6;

    /// <summary>Gets the body font size.</summary>
    internal const double BodySize = 14;

    /// <summary>Gets the font size of validation messages.</summary>
    internal const double ErrorSize = 12;

    /// <summary>Gets the page background.</summary>
    internal static readonly SolidColorBrush Page = new(Color.FromArgb(255, 15, 23, 42));

    /// <summary>Gets the card background.</summary>
    internal static readonly SolidColorBrush Card = new(Color.FromArgb(255, 30, 41, 59));

    /// <summary>Gets the primary text color.</summary>
    internal static readonly SolidColorBrush Text = new(Color.FromArgb(255, 241, 245, 249));

    /// <summary>Gets the secondary text color.</summary>
    internal static readonly SolidColorBrush Muted = new(Color.FromArgb(255, 148, 163, 184));

    /// <summary>Gets the error text color.</summary>
    internal static readonly SolidColorBrush Error = new(Color.FromArgb(255, 248, 113, 113));

    /// <summary>Gets the success text color.</summary>
    internal static readonly SolidColorBrush Success = new(Color.FromArgb(255, 74, 222, 128));

    /// <summary>Creates the text block that shows a validation message.</summary>
    /// <returns>The text block.</returns>
    internal static TextBlock CreateError() => CreateText(ErrorSize, false, Error);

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
