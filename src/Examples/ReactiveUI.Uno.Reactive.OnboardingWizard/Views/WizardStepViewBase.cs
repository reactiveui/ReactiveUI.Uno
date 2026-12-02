// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Views;

/// <summary>Serves as a base class for step views. It lays out labeled fields in the standard or the compact view contract.</summary>
/// <typeparam name="TViewModel">The step view model.</typeparam>
[System.Diagnostics.DebuggerDisplay("WizardStepViewBase: {IsCompact}")]
public class WizardStepViewBase<TViewModel> : ReactiveUserControl<TViewModel>
    where TViewModel : class
{
    /// <summary>Stores the heading font size.</summary>
    private const double HeadingSize = 20;

    /// <summary>Stores the page padding.</summary>
    private const double PagePadding = 4;

    /// <summary>Stores the space between a label, its input and its message.</summary>
    private const double FieldSpacing = 2;

    /// <summary>Initializes a new instance of the <see cref="WizardStepViewBase{TViewModel}"/> class.</summary>
    /// <param name="compact"><see langword="true"/> for the compact view contract, which drops the labels and tightens the spacing.</param>
    protected WizardStepViewBase(bool compact)
    {
        IsCompact = compact;
        Form = new() { Spacing = compact ? Palette.CompactSpacing : Palette.Spacing, Padding = new(PagePadding) };
        Content = new ScrollViewer { Content = Form };
    }

    /// <summary>Gets a value indicating whether the compact view contract is in use.</summary>
    protected bool IsCompact { get; }

    /// <summary>Gets the panel the step content is added to.</summary>
    protected StackPanel Form { get; }

    /// <summary>Adds the heading of the step.</summary>
    /// <param name="title">The heading.</param>
    /// <param name="hint">A sentence that explains the step. It is left out in the compact layout.</param>
    protected void AddHeading(string title, string hint)
    {
        var heading = Palette.CreateText(HeadingSize, true, Palette.Text);
        heading.Text = title;
        Form.Children.Add(heading);

        if (IsCompact)
        {
            return;
        }

        var hintText = Palette.CreateText(Palette.BodySize, false, Palette.Muted);
        hintText.Text = hint;
        Form.Children.Add(hintText);
    }

    /// <summary>Adds a field with an optional label and a line for its validation message.</summary>
    /// <param name="label">The label, or the placeholder in the compact layout.</param>
    /// <param name="input">The input control.</param>
    /// <param name="error">The text block that shows the validation message.</param>
    protected void AddField(string label, Control input, TextBlock error)
    {
        var field = new StackPanel { Spacing = FieldSpacing };
        if (IsCompact)
        {
            SetPlaceholder(input, label);
        }
        else
        {
            var labelText = Palette.CreateText(Palette.BodySize, false, Palette.Muted);
            labelText.Text = label;
            field.Children.Add(labelText);
        }

        field.Children.Add(input);
        field.Children.Add(error);
        Form.Children.Add(field);
    }

    /// <summary>Puts the label into the control as a placeholder.</summary>
    /// <param name="input">The input control.</param>
    /// <param name="label">The label.</param>
    private static void SetPlaceholder(Control input, string label)
    {
        switch (input)
        {
            case TextBox box:
            {
                box.PlaceholderText = label;
                break;
            }

            case PasswordBox password:
            {
                password.PlaceholderText = label;
                break;
            }

            case ComboBox combo:
            {
                combo.PlaceholderText = label;
                break;
            }

            case NumberBox number:
            {
                number.PlaceholderText = label;
                break;
            }
        }
    }
}
