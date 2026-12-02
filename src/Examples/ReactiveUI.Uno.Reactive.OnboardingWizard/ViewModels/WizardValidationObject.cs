// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Primitives.Signals;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Tracks field errors and whether a wizard step or invite is valid.</summary>
[System.Diagnostics.DebuggerDisplay("WizardValidationObject: IsValid = {IsValid}")]
public class WizardValidationObject : ReactiveObject, IDisposable
{
    /// <summary>Stores the current error for each field.</summary>
    private readonly Dictionary<string, BehaviorSignal<string>> _errors = [];

    /// <summary>Stores whether all fields currently pass validation.</summary>
    private readonly BehaviorSignal<bool> _valid = new(true);

    /// <summary>Stores the subscriptions to the field rules.</summary>
    private readonly CompositeDisposable _rules = [];

    /// <summary>Initializes a new instance of the <see cref="WizardValidationObject"/> class.</summary>
    protected WizardValidationObject()
    {
    }

    /// <summary>Gets whether all fields currently pass validation.</summary>
    internal bool IsValid => _valid.Value;

    /// <summary>Gets a sequence that reports whether all fields pass validation.</summary>
    internal IObservable<bool> Valid => _valid.DistinctUntilChanged();

    /// <inheritdoc/>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Shows the current field error and updates it when the rule changes.</summary>
    /// <param name="fieldName">The field to show an error for.</param>
    /// <param name="showError">The callback that updates the view.</param>
    /// <returns>The subscription to dispose when the view deactivates.</returns>
    internal IDisposable BindError(string fieldName, Action<string> showError) =>
        _errors[fieldName].ObserveOn(ReactiveUI.Reactive.RxSchedulers.MainThreadScheduler).Subscribe(showError);

    /// <summary>Releases the field rules and signals.</summary>
    /// <param name="disposing">Whether to release managed resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        _rules.Dispose();
        foreach (var error in _errors.Values)
        {
            error.Dispose();
        }

        _valid.Dispose();
    }

    /// <summary>Registers a rule with one error message.</summary>
    /// <param name="fieldName">The field the rule applies to.</param>
    /// <param name="valid">The sequence reporting whether the field is valid.</param>
    /// <param name="message">The error to show when the field is invalid.</param>
    protected void Validate(string fieldName, IObservable<bool> valid, string message) =>
        Validate(fieldName, valid.Select(isValid => isValid ? string.Empty : message));

    /// <summary>Registers a rule that reports an empty error when the field is valid.</summary>
    /// <param name="fieldName">The field the rule applies to.</param>
    /// <param name="errors">The sequence of errors. It must report the current error on subscription.</param>
    protected void Validate(string fieldName, IObservable<string> errors)
    {
        BehaviorSignal<string> error = new(string.Empty);
        _errors.Add(fieldName, error);
        _rules.Add(errors.DistinctUntilChanged().Subscribe(message =>
        {
            error.OnNext(message);
            _valid.OnNext(_errors.Values.All(static current => current.Value.Length == 0));
        }));
    }
}
