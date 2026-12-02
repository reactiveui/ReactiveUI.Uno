// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using ReactiveUI.Uno.Reactive.TaskBoard.Models;

namespace ReactiveUI.Uno.Reactive.TaskBoard.Services;

/// <summary>Stands in for a team board backend: it stores the items in memory and behaves like a remote service.</summary>
/// <remarks>
/// It answers after a delay, refuses moves that break the blocked-item rule, rejects stale revisions and publishes the
/// edits of simulated teammates, so the view model code runs against the same failures a real service produces.
/// </remarks>
[System.Diagnostics.DebuggerDisplay("SimulatedBoardService: {Team}")]
public sealed class SimulatedBoardService : IBoardService, IDisposable
{
    /// <summary>Stores the simulated network delay.</summary>
    private const int LatencyMilliseconds = 450;

    /// <summary>Stores the interval between simulated teammate edits.</summary>
    private const int TeammateIntervalMilliseconds = 5500;

    /// <summary>Stores how long a lagging edit stays unpublished.</summary>
    private const int ReplicationLagMilliseconds = 6000;

    /// <summary>Stores the number the percentage rolls are drawn from.</summary>
    private const int PercentScale = 100;

    /// <summary>Stores the percentage of teammate edits that move a card instead of raising its priority.</summary>
    private const int MovePercentage = 70;

    /// <summary>Stores the clock used for timestamps and due dates.</summary>
    private readonly TimeProvider _timeProvider;

    /// <summary>Guards the stored items.</summary>
    private readonly Lock _gate = new();

    /// <summary>Stores the work items by identifier.</summary>
    private readonly Dictionary<int, WorkItem> _items = [];

    /// <summary>Stores who made the last edit of each item.</summary>
    private readonly Dictionary<int, string> _lastEditors = [];

    /// <summary>Publishes teammate changes.</summary>
    private readonly Subject<BoardChange> _changes = new();

    /// <summary>Stores the teammate simulation subscription.</summary>
    private readonly IDisposable _teammates;

    /// <summary>Initializes a new instance of the <see cref="SimulatedBoardService"/> class.</summary>
    /// <param name="timeProvider">The clock used for timestamps and due dates.</param>
    public SimulatedBoardService(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        _timeProvider = timeProvider;
        Team = SeedBoard.Document.Team;

        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var now = _timeProvider.GetUtcNow();
        foreach (var seed in SeedBoard.Document.Items)
        {
            var due = seed.DueInDays is { } days ? today.AddDays(days) : (DateOnly?)null;
            _items[seed.Id] = new(seed.Id, seed.Title, seed.Owner, seed.Priority, seed.Status, seed.Points, due, seed.Blocked, 1, now.AddHours(-seed.Id));
            _lastEditors[seed.Id] = seed.Owner ?? SeedBoard.CurrentUserId;
        }

        _teammates = Observable
            .Interval(TimeSpan.FromMilliseconds(TeammateIntervalMilliseconds), ReactiveUI.Reactive.RxSchedulers.TaskpoolScheduler)
            .Subscribe(_ => SimulateTeammateEdit());
    }

    /// <inheritdoc/>
    public IReadOnlyList<TeamMember> Team { get; }

    /// <inheritdoc/>
    public IObservable<BoardChange> Changes => _changes;

    /// <inheritdoc/>
    public bool IsOffline { get; set; }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<WorkItem>> LoadAsync(CancellationToken cancellationToken)
    {
        await DelayAsync(cancellationToken).ConfigureAwait(false);

        lock (_gate)
        {
            return [.. _items.Values.OrderBy(static item => item.Id)];
        }
    }

    /// <inheritdoc/>
    public async Task<WorkItem> MoveAsync(int id, WorkItemStatus status, int expectedRevision, CancellationToken cancellationToken)
    {
        await DelayAsync(cancellationToken).ConfigureAwait(false);

        lock (_gate)
        {
            var current = _items[id];
            if (current.Revision != expectedRevision)
            {
                throw new BoardConflictException(current, _lastEditors[id]);
            }

            if (current.IsBlocked && status is WorkItemStatus.InReview or WorkItemStatus.Done)
            {
                throw new BoardRuleException($"\"{current.Title}\" is blocked by an outside dependency, so it cannot move to {status}.");
            }

            var moved = current with
            {
                Status = status,
                Revision = current.Revision + 1,
                UpdatedAt = _timeProvider.GetUtcNow(),
            };
            _items[id] = moved;
            _lastEditors[id] = SeedBoard.CurrentUserId;
            return moved;
        }
    }

    /// <inheritdoc/>
    public async Task<WorkItem> CreateAsync(NewWorkItem draft, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(draft);

        await DelayAsync(cancellationToken).ConfigureAwait(false);

        lock (_gate)
        {
            var id = _items.Keys.Max() + 1;
            var created = new WorkItem(
                id,
                draft.Title.Trim(),
                draft.Owner,
                draft.Priority,
                WorkItemStatus.Backlog,
                draft.Points,
                null,
                false,
                1,
                _timeProvider.GetUtcNow());
            _items[id] = created;
            _lastEditors[id] = SeedBoard.CurrentUserId;
            return created;
        }
    }

    /// <inheritdoc/>
    public Task SimulateReplicationLagAsync(int id)
    {
        BoardChange? change = null;
        lock (_gate)
        {
            if (_items.TryGetValue(id, out var current) && current.Status != WorkItemStatus.Done)
            {
                var author = PickTeammate(current.Owner);
                var next = current with
                {
                    Status = current.Status + 1,
                    Revision = current.Revision + 1,
                    UpdatedAt = _timeProvider.GetUtcNow(),
                };
                _items[id] = next;
                _lastEditors[id] = author.Id;
                change = new(next, author.Id, BoardChangeKind.Moved);
            }
        }

        if (change is not null)
        {
            _ = PublishAfterLagAsync(change);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _teammates.Dispose();
        _changes.Dispose();
    }

    /// <summary>Waits for the simulated network delay and fails when the service is offline.</summary>
    /// <param name="cancellationToken">The token that cancels the wait.</param>
    /// <returns>A task that completes after the delay.</returns>
    /// <exception cref="BoardUnavailableException">The service is offline.</exception>
    private async Task DelayAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(LatencyMilliseconds), _timeProvider, cancellationToken).ConfigureAwait(false);

        if (IsOffline)
        {
            throw new BoardUnavailableException();
        }
    }

    /// <summary>Picks a teammate other than the current user, preferring someone different from the excluded member.</summary>
    /// <param name="excludedId">The identifier of a member to avoid.</param>
    /// <returns>The chosen teammate.</returns>
    private TeamMember PickTeammate(string? excludedId)
    {
        var candidates = Team.Where(member => member.Id != SeedBoard.CurrentUserId && member.Id != excludedId).ToList();
        return candidates[RandomNumberGenerator.GetInt32(candidates.Count)];
    }

    /// <summary>Makes a simulated teammate move or re-prioritize one card and publishes the change.</summary>
    private void SimulateTeammateEdit()
    {
        BoardChange change;
        lock (_gate)
        {
            var candidates = _items.Values
                .Where(static item => item.Owner != SeedBoard.CurrentUserId && item.Status != WorkItemStatus.Done)
                .ToList();
            if (candidates.Count == 0)
            {
                return;
            }

            var target = candidates[RandomNumberGenerator.GetInt32(candidates.Count)];
            var author = Team.FirstOrDefault(member => member.Id == target.Owner) ?? PickTeammate(null);
            var canMove = !target.IsBlocked || target.Status == WorkItemStatus.Backlog;
            var moves = canMove && RandomNumberGenerator.GetInt32(PercentScale) < MovePercentage;

            var edited = moves
                ? target with { Status = target.Status + 1, Revision = target.Revision + 1, UpdatedAt = _timeProvider.GetUtcNow() }
                : target with
                {
                    Priority = target.Priority == WorkItemPriority.Critical ? WorkItemPriority.High : target.Priority + 1,
                    Revision = target.Revision + 1,
                    UpdatedAt = _timeProvider.GetUtcNow(),
                };

            _items[edited.Id] = edited;
            _lastEditors[edited.Id] = author.Id;
            change = new(edited, author.Id, moves ? BoardChangeKind.Moved : BoardChangeKind.Edited);
        }

        if (!IsOffline)
        {
            _changes.OnNext(change);
        }
    }

    /// <summary>Publishes a change after the replication lag has passed.</summary>
    /// <param name="change">The change to publish.</param>
    /// <returns>A task that completes when the change was published or skipped.</returns>
    private async Task PublishAfterLagAsync(BoardChange change)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(ReplicationLagMilliseconds), _timeProvider).ConfigureAwait(false);

        if (!IsOffline)
        {
            _changes.OnNext(change);
        }
    }
}
