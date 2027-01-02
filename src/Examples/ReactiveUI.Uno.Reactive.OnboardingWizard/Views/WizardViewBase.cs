// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Views;

/// <summary>Serves as a base class for wizard views bound to <see cref="WizardViewModel"/>.</summary>
[ExcludeFromViewRegistration]
public class WizardViewBase : ReactiveUserControl<WizardViewModel>;
