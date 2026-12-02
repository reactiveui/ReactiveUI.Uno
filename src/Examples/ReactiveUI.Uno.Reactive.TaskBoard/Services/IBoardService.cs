// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.TaskBoard.Models;

namespace ReactiveUI.Uno.Reactive.TaskBoard.Services;

/// <summary>Reads and changes the work items of a team board.</summary>
public interface IBoardService
{
    /// <summary>Gets the people on the team.</summary>
    IReadOnlyList<TeamMember> Team { get; }

    /// <summary>Gets the changes teammates make while the board is open.</summary>
    IObservable<BoardChange> Changes { get; }

    /// <summary>Gets or sets a value indicating whether the service behaves as if the network is down.</summary>
    bool IsOffline { get; set; }

    /// <summary>Loads every work item on the board.</summary>
    /// <param name="cancellationToken">The token that cancels the load.</param>
    /// <returns>The work items.</returns>
    Task<IReadOnlyList<WorkItem>> LoadAsync(CancellationToken cancellationToken);

    /// <summary>Moves a work item to another column.</summary>
    /// <param name="id">The item identifier.</param>
    /// <param name="status">The column to move the item to.</param>
    /// <param name="expectedRevision">The revision the caller last saw.</param>
    /// <param name="cancellationToken">The token that cancels the move.</param>
    /// <returns>The item after the move.</returns>
    Task<WorkItem> MoveAsync(int id, WorkItemStatus status, int expectedRevision, CancellationToken cancellationToken);

    /// <summary>Creates a work item in the backlog.</summary>
    /// <param name="draft">The fields of the new item.</param>
    /// <param name="cancellationToken">The token that cancels the creation.</param>
    /// <returns>The created item.</returns>
    Task<WorkItem> CreateAsync(NewWorkItem draft, CancellationToken cancellationToken);

    /// <summary>Makes a teammate edit an item now, but delays the notification, to show a replication conflict.</summary>
    /// <param name="id">The item identifier.</param>
    /// <returns>A task that completes when the edit is stored.</returns>
    Task SimulateReplicationLagAsync(int id);
}
