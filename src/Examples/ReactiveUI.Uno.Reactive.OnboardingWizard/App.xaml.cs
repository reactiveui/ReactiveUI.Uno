// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using ReactiveUI.Uno.Reactive.OnboardingWizard.Services;
using ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;
using ReactiveUI.Uno.Reactive.OnboardingWizard.Views;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard;

/// <summary>Provides the Uno application entry point for the onboarding wizard sample.</summary>
[System.Diagnostics.DebuggerDisplay("App: {_window}")]
public partial class App : Application
{
    /// <summary>Stores the application window.</summary>
    private Window? _window;

    /// <summary>Tracks whether application services were already initialized.</summary>
    private bool _isInitialized;

    /// <summary>Initializes a new instance of the <see cref="App"/> class.</summary>
    public App() => InitializeComponent();

    /// <summary>Configures ReactiveUI and opens the wizard when the app is launched.</summary>
    /// <param name="args">The launch activation arguments.</param>
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            _window ??= new Window();
            if (!_isInitialized)
            {
                InitializeApplication(_window);
                _isInitialized = true;
            }

            _window.Activate();
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            throw;
        }
    }

    /// <summary>Registers a step view under both view contracts.</summary>
    /// <typeparam name="TViewModel">The step view model.</typeparam>
    /// <typeparam name="TView">The step view.</typeparam>
    /// <param name="resolver">The resolver to register with.</param>
    /// <param name="create">Creates the view for the standard (<see langword="false"/>) or compact (<see langword="true"/>) layout.</param>
    private static void RegisterStepView<TViewModel, TView>(IMutableDependencyResolver resolver, Func<bool, TView> create)
        where TViewModel : class
        where TView : class, IViewFor<TViewModel>
    {
        resolver.Register<IViewFor<TViewModel>>(() => create(false), WizardViewModel.StandardContract);
        resolver.Register<IViewFor<TViewModel>>(() => create(true), WizardViewModel.CompactContract);
    }

    /// <summary>Configures ReactiveUI.Uno.Reactive services and hosts the wizard view.</summary>
    /// <param name="window">The startup window that hosts the wizard.</param>
    private static void InitializeApplication(Window window)
    {
        var screen = new AppBootstrapper();
        var timeProvider = TimeProvider.System;
        var service = new SimulatedOnboardingService(timeProvider);
        var store = new OnboardingProgressStore(new WinRTAppDataDriver());

        _ = RxAppBuilder.CreateReactiveUIBuilder()
            .WithUno(window)
            .WithRegistration(mutable =>
            {
                mutable.RegisterConstant<IScreen>(screen);
                RegisterStepView<AccountStepViewModel, AccountStepView>(mutable, static compact => new(compact));
                RegisterStepView<CompanyStepViewModel, CompanyStepView>(mutable, static compact => new(compact));
                RegisterStepView<TeamStepViewModel, TeamStepView>(mutable, static compact => new(compact));
                RegisterStepView<PlanStepViewModel, PlanStepView>(mutable, static compact => new(compact));
                RegisterStepView<ReviewStepViewModel, ReviewStepView>(mutable, static compact => new(compact));
            })
            .BuildApp();

        // The view model observes properties through services the builder registers, so it is created after the builder ran.
        var viewModel = new WizardViewModel(screen, store, service, timeProvider);

        window.Content = new WizardView { ViewModel = viewModel };
    }
}
