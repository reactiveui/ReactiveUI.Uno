// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.Models;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Services;

/// <summary>Saves and loads the wizard progress through the application data folder.</summary>
[System.Diagnostics.DebuggerDisplay("OnboardingProgressStore: {_driver}")]
public sealed class OnboardingProgressStore
{
    /// <summary>Stores the driver that reads and writes the application data folder.</summary>
    private readonly WinRTAppDataDriver _driver;

    /// <summary>Initializes a new instance of the <see cref="OnboardingProgressStore"/> class.</summary>
    /// <param name="driver">The driver that reads and writes the application data folder.</param>
    public OnboardingProgressStore(WinRTAppDataDriver driver)
    {
        ArgumentNullException.ThrowIfNull(driver);

        _driver = driver;
    }

    /// <summary>Loads the saved progress.</summary>
    /// <returns>The saved progress, or <see langword="null"/> when nothing was saved or the file cannot be read.</returns>
    public IObservable<OnboardingProgress?> Load() =>
        _driver.LoadState(OnboardingJsonContext.Default.OnboardingProgress)
            .Catch<OnboardingProgress?, Exception>(static _ => Observable.Return<OnboardingProgress?>(null));

    /// <summary>Saves the progress.</summary>
    /// <param name="progress">The progress to save.</param>
    /// <returns>A sequence that completes when the progress is written.</returns>
    public IObservable<Unit> Save(OnboardingProgress progress) =>
        _driver.SaveState(progress, OnboardingJsonContext.Default.OnboardingProgress);

    /// <summary>Deletes the saved progress.</summary>
    /// <returns>A sequence that completes when the progress is deleted.</returns>
    public IObservable<Unit> Clear() => _driver.InvalidateState();
}
