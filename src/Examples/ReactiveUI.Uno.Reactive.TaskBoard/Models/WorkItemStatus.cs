// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.Models;

/// <summary>Identifies the board column a work item sits in.</summary>
public enum WorkItemStatus
{
    /// <summary>The item is waiting to be picked up.</summary>
    Backlog = 0,

    /// <summary>Somebody is working on the item.</summary>
    InProgress = 1,

    /// <summary>The work is done and waits for a reviewer.</summary>
    InReview = 2,

    /// <summary>The item is finished.</summary>
    Done = 3,
}
