// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.Models;

/// <summary>Describes one work item as the board service stores it.</summary>
/// <param name="Id">The stable item identifier.</param>
/// <param name="Title">The short title.</param>
/// <param name="Owner">The identifier of the assigned member, or <see langword="null"/> when unassigned.</param>
/// <param name="Priority">The item priority.</param>
/// <param name="Status">The column the item sits in.</param>
/// <param name="Points">The story point estimate.</param>
/// <param name="DueOn">The due date, or <see langword="null"/> when there is none.</param>
/// <param name="IsBlocked">Whether the item waits on something outside the team.</param>
/// <param name="Revision">The revision that changes on every edit, used to detect conflicting edits.</param>
/// <param name="UpdatedAt">The time of the last edit.</param>
[System.Diagnostics.DebuggerDisplay("WorkItem: {Id} {Title} ({Status}, r{Revision})")]
public sealed partial record WorkItem(
    int Id,
    string Title,
    string? Owner,
    WorkItemPriority Priority,
    WorkItemStatus Status,
    int Points,
    DateOnly? DueOn,
    bool IsBlocked,
    int Revision,
    DateTimeOffset UpdatedAt);
