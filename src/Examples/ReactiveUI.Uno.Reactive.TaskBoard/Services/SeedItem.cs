// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.TaskBoard.Models;

namespace ReactiveUI.Uno.Reactive.TaskBoard.Services;

/// <summary>Describes one work item the simulated board starts with.</summary>
/// <param name="Id">The item identifier.</param>
/// <param name="Title">The short title.</param>
/// <param name="Owner">The assigned member, or <see langword="null"/> when unassigned.</param>
/// <param name="Priority">The item priority.</param>
/// <param name="Status">The column the item starts in.</param>
/// <param name="Points">The story point estimate.</param>
/// <param name="DueInDays">The number of days from today until the item is due, or <see langword="null"/> when it has no due date.</param>
/// <param name="Blocked">Whether the item waits on something outside the team.</param>
[System.Diagnostics.DebuggerDisplay("SeedItem: {Id} {Title}")]
public sealed partial record SeedItem(
    int Id,
    string Title,
    string? Owner,
    WorkItemPriority Priority,
    WorkItemStatus Status,
    int Points,
    int? DueInDays,
    bool Blocked);
