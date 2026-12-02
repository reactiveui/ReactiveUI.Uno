// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.Models;

/// <summary>Carries the fields a person fills in to create a work item.</summary>
/// <param name="Title">The short title.</param>
/// <param name="Owner">The identifier of the assigned member, or <see langword="null"/> when unassigned.</param>
/// <param name="Priority">The item priority.</param>
/// <param name="Points">The story point estimate.</param>
[System.Diagnostics.DebuggerDisplay("NewWorkItem: {Title}")]
public sealed record NewWorkItem(string Title, string? Owner, WorkItemPriority Priority, int Points);
