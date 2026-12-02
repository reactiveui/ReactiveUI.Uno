// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.Models;

/// <summary>Describes a change a teammate made, as published by the board service.</summary>
/// <param name="Item">The work item after the change.</param>
/// <param name="AuthorId">The identifier of the teammate who made the change.</param>
/// <param name="Kind">What the teammate did.</param>
[System.Diagnostics.DebuggerDisplay("BoardChange: {Kind} {Item}")]
public sealed record BoardChange(WorkItem Item, string AuthorId, BoardChangeKind Kind);
