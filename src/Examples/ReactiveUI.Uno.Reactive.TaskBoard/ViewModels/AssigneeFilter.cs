// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.ViewModels;

/// <summary>Describes one choice in the assignee filter.</summary>
/// <param name="MemberId">The member to show, or <see langword="null"/> to show everybody.</param>
/// <param name="Label">The text shown in the list.</param>
[System.Diagnostics.DebuggerDisplay("AssigneeFilter: {Label}")]
public sealed record AssigneeFilter(string? MemberId, string Label)
{
    /// <inheritdoc/>
    public override string ToString() => Label;
}
