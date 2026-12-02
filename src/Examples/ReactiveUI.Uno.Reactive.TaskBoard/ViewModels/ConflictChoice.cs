// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.ViewModels;

/// <summary>Describes how a person resolves a conflicting edit.</summary>
public enum ConflictChoice
{
    /// <summary>Keep the teammate's version and drop the local move.</summary>
    KeepTheirs = 0,

    /// <summary>Apply the local move on top of the teammate's version.</summary>
    ApplyMine = 1,
}
