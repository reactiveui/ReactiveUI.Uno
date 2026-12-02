// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.ViewModels;

/// <summary>Chooses how cards are ordered inside a column.</summary>
public enum BoardSortMode
{
    /// <summary>Most urgent first.</summary>
    Priority = 0,

    /// <summary>Earliest due date first, items without a date last.</summary>
    DueDate = 1,

    /// <summary>Largest estimate first.</summary>
    Points = 2,

    /// <summary>Most recently edited first.</summary>
    Recent = 3,
}
