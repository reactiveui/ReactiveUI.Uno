// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.TaskBoard.ViewModels;

namespace ReactiveUI.Uno.Reactive.TaskBoard.Views;

/// <summary>Serves as a base class for board views bound to <see cref="BoardViewModel"/>.</summary>
[ExcludeFromViewRegistration]
public class BoardViewBase : ReactiveUserControl<BoardViewModel>;
