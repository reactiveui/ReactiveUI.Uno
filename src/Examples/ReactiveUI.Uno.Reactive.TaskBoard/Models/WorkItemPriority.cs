// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.Models;

/// <summary>Ranks how urgent a work item is. A higher value is more urgent.</summary>
public enum WorkItemPriority
{
    /// <summary>Nice to have.</summary>
    Low = 0,

    /// <summary>Planned work.</summary>
    Medium = 1,

    /// <summary>Needed for the current sprint goal.</summary>
    High = 2,

    /// <summary>Blocks a customer or a release.</summary>
    Critical = 3,
}
