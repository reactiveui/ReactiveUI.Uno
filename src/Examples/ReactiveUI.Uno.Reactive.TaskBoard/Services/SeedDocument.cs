// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.TaskBoard.Models;

namespace ReactiveUI.Uno.Reactive.TaskBoard.Services;

/// <summary>Holds the team and the work items stored in the embedded seed file.</summary>
/// <param name="Team">The people on the team.</param>
/// <param name="Items">The work items the board starts with.</param>
[System.Diagnostics.DebuggerDisplay("SeedDocument: {Items}")]
public sealed record SeedDocument(TeamMember[] Team, SeedItem[] Items);
