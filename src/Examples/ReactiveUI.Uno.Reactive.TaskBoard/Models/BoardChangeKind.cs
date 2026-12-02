// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.Models;

/// <summary>Describes what a teammate did to a work item.</summary>
public enum BoardChangeKind
{
    /// <summary>The teammate created the item.</summary>
    Created = 0,

    /// <summary>The teammate edited the item.</summary>
    Edited = 1,

    /// <summary>The teammate moved the item to another column.</summary>
    Moved = 2,
}
