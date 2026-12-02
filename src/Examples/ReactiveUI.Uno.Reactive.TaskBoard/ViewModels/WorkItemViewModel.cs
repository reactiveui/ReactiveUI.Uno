// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using ReactiveUI.Uno.Reactive.TaskBoard.Models;

namespace ReactiveUI.Uno.Reactive.TaskBoard.ViewModels;

/// <summary>Represents one card on the board and the commands that move it.</summary>
[System.Diagnostics.DebuggerDisplay("WorkItemViewModel: {Id} {Title}")]
public sealed class WorkItemViewModel : ReactiveObject
{
    /// <summary>Stores the names of the properties that derive from the stored item.</summary>
    private static readonly string[] ModelProperties =
    [
        nameof(Model),
        nameof(Title),
        nameof(Owner),
        nameof(AssigneeName),
        nameof(Initials),
        nameof(Priority),
        nameof(Status),
        nameof(Points),
        nameof(DueOn),
        nameof(DueText),
        nameof(IsBlocked),
        nameof(Revision),
        nameof(UpdatedAt),
        nameof(PriorityText),
        nameof(HeadlineText),
        nameof(MetaText),
        nameof(IsOverdue),
    ];

    /// <summary>Stores the team members by identifier.</summary>
    private readonly IReadOnlyDictionary<string, TeamMember> _team;

    /// <summary>Stores the clock used to decide whether the card is overdue.</summary>
    private readonly TimeProvider _timeProvider;

    /// <summary>Initializes a new instance of the <see cref="WorkItemViewModel"/> class.</summary>
    /// <param name="item">The item the card starts with.</param>
    /// <param name="team">The team members by identifier.</param>
    /// <param name="timeProvider">The clock used to decide whether the card is overdue.</param>
    /// <param name="move">The board command that moves a card.</param>
    public WorkItemViewModel(
        WorkItem item,
        IReadOnlyDictionary<string, TeamMember> team,
        TimeProvider timeProvider,
        ReactiveCommand<MoveRequest, Unit> move)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(team);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(move);

        _team = team;
        _timeProvider = timeProvider;
        Model = item;
        Id = item.Id;

        var canMoveForward = this.WhenAnyValue(static card => card.Status, static card => card.IsBusy, static (status, busy) => status != WorkItemStatus.Done && !busy);
        var canMoveBack = this.WhenAnyValue(static card => card.Status, static card => card.IsBusy, static (status, busy) => status != WorkItemStatus.Backlog && !busy);

        MoveForward = ReactiveCommand.CreateFromObservable(() => move.Execute(new(this, Status + 1)), canMoveForward);
        MoveBack = ReactiveCommand.CreateFromObservable(() => move.Execute(new(this, Status - 1)), canMoveBack);
    }

    /// <summary>Gets the item identifier.</summary>
    public int Id { get; }

    /// <summary>Gets the item as the service last reported it.</summary>
    public WorkItem Model { get; private set; }

    /// <summary>Gets the command that moves the card one column to the right.</summary>
    public ReactiveCommand<Unit, Unit> MoveForward { get; }

    /// <summary>Gets the command that moves the card one column to the left.</summary>
    public ReactiveCommand<Unit, Unit> MoveBack { get; }

    /// <summary>Gets the short title.</summary>
    public string Title => Model.Title;

    /// <summary>Gets the assignee identifier, or <see langword="null"/> when nobody is assigned.</summary>
    public string? Owner => Model.Owner;

    /// <summary>Gets the assignee name.</summary>
    public string AssigneeName => Owner is { } id && _team.TryGetValue(id, out var member) ? member.Name : "Unassigned";

    /// <summary>Gets the assignee initials.</summary>
    public string Initials => Owner is { } id && _team.TryGetValue(id, out var member) ? member.Initials : "--";

    /// <summary>Gets the priority.</summary>
    public WorkItemPriority Priority => Model.Priority;

    /// <summary>Gets the text shown for the priority.</summary>
    public string PriorityText => Model.Priority.ToString();

    /// <summary>Gets the column the card sits in.</summary>
    public WorkItemStatus Status => Model.Status;

    /// <summary>Gets the story point estimate.</summary>
    public int Points => Model.Points;

    /// <summary>Gets the due date.</summary>
    public DateOnly? DueOn => Model.DueOn;

    /// <summary>Gets a value indicating whether the card waits on something outside the team.</summary>
    public bool IsBlocked => Model.IsBlocked;

    /// <summary>Gets the revision used to detect conflicting edits.</summary>
    public int Revision => Model.Revision;

    /// <summary>Gets the time of the last edit.</summary>
    public DateTimeOffset UpdatedAt => Model.UpdatedAt;

    /// <summary>Gets the headline with the item number and title.</summary>
    public string HeadlineText => string.Create(CultureInfo.CurrentCulture, $"#{Model.Id} {Model.Title}");

    /// <summary>Gets the line with the assignee, points and priority.</summary>
    public string MetaText => string.Create(CultureInfo.CurrentCulture, $"{AssigneeName}  |  {Model.Points} pts  |  {PriorityText}");

    /// <summary>Gets the text that describes the due date.</summary>
    public string DueText
    {
        get
        {
            if (Model.DueOn is not { } due)
            {
                return "No due date";
            }

            var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
            var days = due.DayNumber - today.DayNumber;
            return days switch
            {
                < 0 => string.Create(CultureInfo.CurrentCulture, $"Overdue by {-days}d"),
                0 => "Due today",
                1 => "Due tomorrow",
                _ => string.Create(CultureInfo.CurrentCulture, $"Due in {days}d"),
            };
        }
    }

    /// <summary>Gets a value indicating whether the card is open and past its due date.</summary>
    public bool IsOverdue =>
        Model.DueOn is { } due
        && Model.Status != WorkItemStatus.Done
        && due < DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    /// <summary>Gets a value indicating whether a save for this card is in flight.</summary>
    public bool IsBusy
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Replaces the stored item and notifies everything that derives from it.</summary>
    /// <param name="item">The new item.</param>
    public void Apply(WorkItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        Model = item;
        foreach (var name in ModelProperties)
        {
            RaiseDependentPropertyChanged(name);
        }
    }

    /// <summary>Marks the card as having a save in flight or not.</summary>
    /// <param name="isBusy">Whether a save is in flight.</param>
    public void SetBusy(bool isBusy) => IsBusy = isBusy;

    /// <summary>Raises a dependent property change notification.</summary>
    /// <param name="propertyName">The property name to notify.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void RaiseDependentPropertyChanged(string propertyName) =>
        ((IReactiveObject)this).RaisePropertyChanged(new(propertyName));
}
