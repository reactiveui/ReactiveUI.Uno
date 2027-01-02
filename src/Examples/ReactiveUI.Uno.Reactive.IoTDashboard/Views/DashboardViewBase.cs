// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.IoTDashboard.ViewModels;

namespace ReactiveUI.Uno.Reactive.IoTDashboard.Views;

/// <summary>Serves as a base class for dashboard views bound to <see cref="DashboardViewModel"/>.</summary>
[ExcludeFromViewRegistration]
public class DashboardViewBase : ReactiveUserControl<DashboardViewModel>;
