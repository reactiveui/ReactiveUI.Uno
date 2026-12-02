// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.TaskBoard.Models;

namespace ReactiveUI.Uno.Reactive.TaskBoard.ViewModels;

/// <summary>Asks the board to move a card to another column.</summary>
/// <param name="Card">The card to move.</param>
/// <param name="Target">The column to move the card to.</param>
[System.Diagnostics.DebuggerDisplay("MoveRequest: {Target}")]
public sealed record MoveRequest(WorkItemViewModel Card, WorkItemStatus Target);
