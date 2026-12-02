// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.TaskBoard.Models;

namespace ReactiveUI.Uno.Reactive.TaskBoard.ViewModels;

/// <summary>Asks the view how to resolve a move that conflicts with a teammate's edit.</summary>
/// <param name="Title">The card title.</param>
/// <param name="AuthorName">The name of the teammate who changed the card.</param>
/// <param name="TheirStatus">The column the teammate left the card in.</param>
/// <param name="WantedStatus">The column the local move was heading to.</param>
[System.Diagnostics.DebuggerDisplay("ConflictRequest: {Title}")]
public sealed record ConflictRequest(string Title, string AuthorName, WorkItemStatus TheirStatus, WorkItemStatus WantedStatus);
