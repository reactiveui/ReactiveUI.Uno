// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.Models;

/// <summary>Describes one person on the team.</summary>
/// <param name="Id">The stable member identifier.</param>
/// <param name="Name">The display name.</param>
/// <param name="Initials">The initials shown on cards.</param>
/// <param name="Capacity">The story points the member can take on in one sprint.</param>
[System.Diagnostics.DebuggerDisplay("TeamMember: {Name}")]
public sealed partial record TeamMember(string Id, string Name, string Initials, int Capacity);
