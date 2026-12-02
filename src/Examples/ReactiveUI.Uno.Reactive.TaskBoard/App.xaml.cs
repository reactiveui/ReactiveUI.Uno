// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using ReactiveUI.Uno.Reactive.TaskBoard.Services;
using ReactiveUI.Uno.Reactive.TaskBoard.ViewModels;
using ReactiveUI.Uno.Reactive.TaskBoard.Views;

namespace ReactiveUI.Uno.Reactive.TaskBoard;

/// <summary>Provides the Uno application entry point for the task board sample.</summary>
[System.Diagnostics.DebuggerDisplay("App: {_window}")]
public partial class App : Application
{
    /// <summary>Stores the application window.</summary>
    private Window? _window;

    /// <summary>Tracks whether application services were already initialized.</summary>
    private bool _isInitialized;

    /// <summary>Initializes a new instance of the <see cref="App"/> class.</summary>
    public App() => InitializeComponent();

    /// <summary>Configures ReactiveUI and opens the board when the app is launched.</summary>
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

    /// <summary>Configures ReactiveUI.Uno.Reactive services and hosts the board view.</summary>
    /// <param name="window">The startup window that hosts the board.</param>
    private static void InitializeApplication(Window window)
    {
        var screen = new AppBootstrapper();
        var timeProvider = TimeProvider.System;
        var service = new SimulatedBoardService(timeProvider);

        _ = RxAppBuilder.CreateReactiveUIBuilder()
            .WithUno(window)
            .WithRegistration(mutable =>
            {
                mutable.RegisterConstant<IScreen>(screen);
                mutable.RegisterConstant(timeProvider);
                mutable.RegisterConstant<IBoardService>(service);
            })
            .BuildApp();

        var viewModel = new BoardViewModel(screen, service, timeProvider);

        window.Content = new BoardView { ViewModel = viewModel };
    }
}
