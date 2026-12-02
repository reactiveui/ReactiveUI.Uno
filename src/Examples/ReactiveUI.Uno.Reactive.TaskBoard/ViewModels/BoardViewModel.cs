// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using ReactiveUI.Uno.Reactive.TaskBoard.Models;
using ReactiveUI.Uno.Reactive.TaskBoard.Services;

namespace ReactiveUI.Uno.Reactive.TaskBoard.ViewModels;

/// <summary>Coordinates the team board: the card cache, the filters, the columns and the moves.</summary>
[System.Diagnostics.DebuggerDisplay("BoardViewModel: {UrlPathSegment}")]
public sealed class BoardViewModel : ReactiveObject, IRoutableViewModel, IActivatableViewModel, IDisposable
{
    /// <summary>Stores the identifier used by the assignee filter for unassigned cards.</summary>
    private const string UnassignedId = "-";

    /// <summary>Stores the estimate given to a new card.</summary>
    private const int DefaultPoints = 3;

    /// <summary>Stores the maximum number of activity lines kept.</summary>
    private const int MaximumActivityCount = 8;

    /// <summary>Stores the board service.</summary>
    private readonly IBoardService _service;

    /// <summary>Stores the clock handed to cards.</summary>
    private readonly TimeProvider _timeProvider;

    /// <summary>Stores the team members by identifier.</summary>
    private readonly Dictionary<string, TeamMember> _team;

    /// <summary>Stores every card by identifier.</summary>
    private readonly SourceCache<WorkItemViewModel, int> _cards = new(static card => card.Id);

    /// <summary>Stores the pipeline subscriptions.</summary>
    private readonly CompositeDisposable _subscriptions = [];

    /// <summary>Stores the helper behind <see cref="SummaryText"/>.</summary>
    private readonly ObservableAsPropertyHelper<string> _summaryText;

    /// <summary>Stores the helper behind <see cref="IsLoading"/>.</summary>
    private readonly ObservableAsPropertyHelper<bool> _isLoading;

    /// <summary>Initializes a new instance of the <see cref="BoardViewModel"/> class.</summary>
    /// <param name="hostScreen">The screen that hosts this route.</param>
    /// <param name="service">The board service.</param>
    /// <param name="timeProvider">The clock handed to cards.</param>
    public BoardViewModel(IScreen hostScreen, IBoardService service, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(hostScreen);
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(timeProvider);

        HostScreen = hostScreen;
        UrlPathSegment = "board";
        _service = service;
        _timeProvider = timeProvider;
        _team = service.Team.ToDictionary(static member => member.Id);

        AssigneeChoices =
        [
            new(null, "Everyone"),
            .. service.Team.Select(static member => new AssigneeFilter(member.Id, member.Name)),
            new(UnassignedId, "Unassigned"),
        ];
        SelectedAssignee = AssigneeChoices[0];

        foreach (var member in service.Team)
        {
            Workloads.Add(new(member));
        }

        Move = ReactiveCommand.CreateFromTask<MoveRequest>(MoveAsync);
        Load = ReactiveCommand.CreateFromTask(LoadAsync);
        AddCard = ReactiveCommand.CreateFromTask(
            AddCardAsync,
            this.WhenAnyValue(static board => board.NewCardTitle, static title => !string.IsNullOrWhiteSpace(title)));
        SimulateLag = ReactiveCommand.CreateFromTask(SimulateLagAsync);
        ClearFilters = ReactiveCommand.Create(ResetFilters);

        var filter = this.WhenAnyValue(
            static board => board.SearchText,
            static board => board.SelectedAssignee,
            static board => board.ShowBlockedOnly,
            BuildFilter);
        var comparer = this.WhenAnyValue(static board => board.SortMode).Select(BuildComparer);

        // AutoRefresh re-runs the filters and sorts whenever a card replaces its stored item, so a move or a
        // teammate's edit repositions the card without removing and adding it.
        var visibleCards = _cards.Connect()
            .AutoRefresh(static card => card.Model)
            .Filter(filter);

        Columns =
        [
            new(WorkItemStatus.Backlog, "Backlog", visibleCards, comparer),
            new(WorkItemStatus.InProgress, "In progress", visibleCards, comparer),
            new(WorkItemStatus.InReview, "In review", visibleCards, comparer),
            new(WorkItemStatus.Done, "Done", visibleCards, comparer),
        ];

        _summaryText = _cards.Connect()
            .AutoRefresh(static card => card.Model)
            .Select(static _ => Unit.Default)
            .CombineLatest(
                visibleCards.QueryWhenChanged(static query => query.Count),
                static (_, visible) => visible)
            .Select(BuildSummary)
            .ObserveOn(ReactiveUI.Reactive.RxSchedulers.MainThreadScheduler)
            .ToProperty(this, static board => board.SummaryText, string.Empty);

        _isLoading = Load.IsExecuting
            .ToProperty(this, static board => board.IsLoading);

        ConnectSubscriptions();
    }

    /// <inheritdoc/>
    public string UrlPathSegment { get; }

    /// <inheritdoc/>
    public IScreen HostScreen { get; }

    /// <inheritdoc/>
    public ViewModelActivator Activator { get; } = new();

    /// <summary>Gets the board columns.</summary>
    public IReadOnlyList<BoardColumnViewModel> Columns { get; }

    /// <summary>Gets the choices in the assignee filter.</summary>
    public IReadOnlyList<AssigneeFilter> AssigneeChoices { get; }

    /// <summary>Gets the available sort modes.</summary>
    public IReadOnlyList<BoardSortMode> SortModes { get; } = [.. Enum.GetValues<BoardSortMode>()];

    /// <summary>Gets the workload of each team member.</summary>
    public ObservableCollection<WorkloadViewModel> Workloads { get; } = [];

    /// <summary>Gets the recent activity lines, newest first.</summary>
    public ObservableCollection<string> Activity { get; } = [];

    /// <summary>Gets the interaction raised when a move conflicts with a teammate's edit.</summary>
    public Interaction<ConflictRequest, ConflictChoice> ConfirmConflict { get; } = new();

    /// <summary>Gets the command that moves a card.</summary>
    public ReactiveCommand<MoveRequest, Unit> Move { get; }

    /// <summary>Gets the command that loads the board.</summary>
    public ReactiveCommand<Unit, Unit> Load { get; }

    /// <summary>Gets the command that creates a card from <see cref="NewCardTitle"/>.</summary>
    public ReactiveCommand<Unit, Unit> AddCard { get; }

    /// <summary>Gets the command that makes a teammate edit a card that is shown as in progress.</summary>
    public ReactiveCommand<Unit, Unit> SimulateLag { get; }

    /// <summary>Gets the command that clears every filter.</summary>
    public ReactiveCommand<Unit, Unit> ClearFilters { get; }

    /// <summary>Gets a value indicating whether the board is loading.</summary>
    public bool IsLoading => _isLoading.Value;

    /// <summary>Gets the text that summarizes the visible cards.</summary>
    public string SummaryText => _summaryText.Value;

    /// <summary>Gets or sets the search text.</summary>
    public string SearchText
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the assignee filter.</summary>
    public AssigneeFilter SelectedAssignee
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets a value indicating whether only blocked cards are shown.</summary>
    public bool ShowBlockedOnly
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets the order of the cards inside a column.</summary>
    public BoardSortMode SortMode
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets the title of the card to create.</summary>
    public string NewCardTitle
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the board service behaves as if the network is down.</summary>
    public bool IsOffline
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets the latest status message.</summary>
    public string StatusMessage
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "Loading the board.";

    /// <inheritdoc/>
    public void Dispose()
    {
        _summaryText.Dispose();
        _isLoading.Dispose();
        _subscriptions.Dispose();
        foreach (var column in Columns)
        {
            column.Dispose();
        }

        _cards.Dispose();
    }

    /// <summary>Builds the card filter from the filter controls.</summary>
    /// <param name="text">The search text.</param>
    /// <param name="assignee">The assignee filter.</param>
    /// <param name="blockedOnly">Whether only blocked cards pass.</param>
    /// <returns>The predicate that decides whether a card is shown.</returns>
    private static Func<WorkItemViewModel, bool> BuildFilter(string text, AssigneeFilter assignee, bool blockedOnly)
    {
        var term = text.Trim();
        return card =>
            MatchesAssignee(card, assignee)
            && (!blockedOnly || card.IsBlocked)
            && (term.Length == 0
                || card.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                || card.AssigneeName.Contains(term, StringComparison.OrdinalIgnoreCase)
                || card.Id.ToString(CultureInfo.InvariantCulture).Contains(term, StringComparison.Ordinal));
    }

    /// <summary>Decides whether a card matches the assignee filter.</summary>
    /// <param name="card">The card to test.</param>
    /// <param name="assignee">The assignee filter.</param>
    /// <returns><see langword="true"/> when the card passes.</returns>
    private static bool MatchesAssignee(WorkItemViewModel card, AssigneeFilter assignee) =>
        assignee.MemberId switch
        {
            null => true,
            UnassignedId => card.Owner is null,
            var id => string.Equals(card.Owner, id, StringComparison.Ordinal),
        };

    /// <summary>Builds the card order for a sort mode.</summary>
    /// <param name="mode">The sort mode.</param>
    /// <returns>The comparer that orders cards inside a column.</returns>
    private static IComparer<WorkItemViewModel> BuildComparer(BoardSortMode mode) => mode switch
    {
        BoardSortMode.DueDate => SortExpressionComparer<WorkItemViewModel>
            .Ascending(static card => card.DueOn ?? DateOnly.MaxValue)
            .ThenByDescending(static card => card.Priority)
            .ThenByAscending(static card => card.Id),
        BoardSortMode.Points => SortExpressionComparer<WorkItemViewModel>
            .Descending(static card => card.Points)
            .ThenByDescending(static card => card.Priority)
            .ThenByAscending(static card => card.Id),
        BoardSortMode.Recent => SortExpressionComparer<WorkItemViewModel>
            .Descending(static card => card.UpdatedAt)
            .ThenByAscending(static card => card.Id),
        _ => SortExpressionComparer<WorkItemViewModel>
            .Descending(static card => card.Priority)
            .ThenByAscending(static card => card.DueOn ?? DateOnly.MaxValue)
            .ThenByAscending(static card => card.Id),
    };

    /// <summary>Connects the workload, offline, teammate-change and error pipelines.</summary>
    private void ConnectSubscriptions()
    {
        _subscriptions.Add(_cards.Connect()
            .AutoRefresh(static card => card.Model)
            .QueryWhenChanged()
            .ObserveOn(ReactiveUI.Reactive.RxSchedulers.MainThreadScheduler)
            .Subscribe(UpdateWorkloads));

        _subscriptions.Add(this.WhenAnyValue(static board => board.IsOffline)
            .Subscribe(offline => _service.IsOffline = offline));

        _subscriptions.Add(_service.Changes
            .ObserveOn(ReactiveUI.Reactive.RxSchedulers.MainThreadScheduler)
            .Subscribe(ApplyRemoteChange));

        // The board loads when its view becomes active. The reload button runs the same command again.
        this.WhenActivated(disposables => disposables.Add(Load.Execute().Subscribe(static _ => { }, static _ => { })));

        // A command with no subscriber on ThrownExceptions rethrows on the main thread, so every command reports here.
        _subscriptions.Add(Observable
            .Merge(Move.ThrownExceptions, Load.ThrownExceptions, AddCard.ThrownExceptions, SimulateLag.ThrownExceptions)
            .Subscribe(exception => StatusMessage = exception.Message));
    }

    /// <summary>Builds the summary line.</summary>
    /// <param name="visible">The number of visible cards.</param>
    /// <returns>The summary text.</returns>
    private string BuildSummary(int visible)
    {
        var total = _cards.Count;
        var overdue = _cards.Items.Count(static card => card.IsOverdue);
        var blocked = _cards.Items.Count(static card => card.IsBlocked && card.Status != WorkItemStatus.Done);
        return string.Create(CultureInfo.CurrentCulture, $"Showing {visible} of {total} cards. {overdue} overdue, {blocked} blocked.");
    }

    /// <summary>Recalculates the open points of every team member.</summary>
    /// <param name="query">A snapshot of the cache.</param>
    private void UpdateWorkloads(IQuery<WorkItemViewModel, int> query)
    {
        foreach (var workload in Workloads)
        {
            workload.Update(query.Items
                .Where(card => card.Status != WorkItemStatus.Done && string.Equals(card.Owner, workload.MemberId, StringComparison.Ordinal))
                .Sum(static card => card.Points));
        }
    }

    /// <summary>Loads the board and replaces the cached cards.</summary>
    /// <param name="cancellationToken">The token that cancels the load.</param>
    /// <returns>A task that completes when the board is loaded.</returns>
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        StatusMessage = "Loading the board.";
        try
        {
            var items = await _service.LoadAsync(cancellationToken).ConfigureAwait(true);
            _cards.Edit(updater => updater.AddOrUpdate(items.Select(CreateCard)));
            StatusMessage = string.Create(CultureInfo.CurrentCulture, $"Loaded {items.Count} cards.");
        }
        catch (BoardUnavailableException exception)
        {
            StatusMessage = exception.Message;
        }
    }

    /// <summary>Moves a card with an optimistic update and resolves conflicts with the person.</summary>
    /// <param name="request">The move to make.</param>
    /// <param name="cancellationToken">The token that cancels the move.</param>
    /// <returns>A task that completes when the move succeeded, was refused or was dropped.</returns>
    private async Task MoveAsync(MoveRequest request, CancellationToken cancellationToken)
    {
        var card = request.Card;
        var before = card.Model;
        card.SetBusy(true);
        card.Apply(before with { Status = request.Target });

        try
        {
            var saved = await _service.MoveAsync(card.Id, request.Target, before.Revision, cancellationToken).ConfigureAwait(true);
            card.Apply(saved);
            Post($"You moved \"{saved.Title}\" to {saved.Status}.");
            StatusMessage = "Saved.";
        }
        catch (BoardConflictException conflict)
        {
            await ResolveConflictAsync(card, request.Target, conflict, cancellationToken).ConfigureAwait(true);
        }
        catch (BoardRuleException rule)
        {
            card.Apply(before);
            StatusMessage = rule.Message;
        }
        catch (BoardUnavailableException unavailable)
        {
            card.Apply(before);
            StatusMessage = unavailable.Message;
        }
        finally
        {
            card.SetBusy(false);
        }
    }

    /// <summary>Shows the teammate's version and asks the person whether to keep it or apply the local move.</summary>
    /// <param name="card">The card that conflicted.</param>
    /// <param name="wanted">The column the local move was heading to.</param>
    /// <param name="conflict">The conflict the service reported.</param>
    /// <param name="cancellationToken">The token that cancels the resolution.</param>
    /// <returns>A task that completes when the conflict was resolved.</returns>
    private async Task ResolveConflictAsync(WorkItemViewModel card, WorkItemStatus wanted, BoardConflictException conflict, CancellationToken cancellationToken)
    {
        var theirs = conflict.Current ?? card.Model;
        card.Apply(theirs);
        var author = _team.TryGetValue(conflict.AuthorId, out var member) ? member.Name : conflict.AuthorId;
        Post($"{author} changed \"{theirs.Title}\" while you were moving it.");

        var choice = await ConfirmConflict
            .Handle(new(theirs.Title, author, theirs.Status, wanted))
            .ToTask(cancellationToken)
            .ConfigureAwait(true);

        if (choice == ConflictChoice.KeepTheirs || theirs.Status == wanted)
        {
            StatusMessage = "Kept the teammate's version.";
            return;
        }

        try
        {
            card.Apply(theirs with { Status = wanted });
            var saved = await _service.MoveAsync(card.Id, wanted, theirs.Revision, cancellationToken).ConfigureAwait(true);
            card.Apply(saved);
            Post($"You moved \"{saved.Title}\" to {saved.Status}.");
            StatusMessage = "Saved on top of the teammate's change.";
        }
        catch (Exception exception) when (exception is BoardConflictException or BoardRuleException or BoardUnavailableException)
        {
            card.Apply(theirs);
            StatusMessage = exception.Message;
        }
    }

    /// <summary>Creates a card in the backlog from the title the person typed.</summary>
    /// <param name="cancellationToken">The token that cancels the creation.</param>
    /// <returns>A task that completes when the card exists.</returns>
    private async Task AddCardAsync(CancellationToken cancellationToken)
    {
        NewWorkItem draft = new(NewCardTitle, _service.Team[0].Id, WorkItemPriority.Medium, DefaultPoints);
        try
        {
            var created = await _service.CreateAsync(draft, cancellationToken).ConfigureAwait(true);
            _cards.AddOrUpdate(CreateCard(created));
            NewCardTitle = string.Empty;
            Post($"You added \"{created.Title}\" to the backlog.");
            StatusMessage = "Card created.";
        }
        catch (BoardUnavailableException exception)
        {
            StatusMessage = exception.Message;
        }
    }

    /// <summary>Makes a teammate edit a card that is in progress, without the board hearing about it yet.</summary>
    /// <param name="cancellationToken">The token that cancels the request.</param>
    /// <returns>A task that completes when the edit is stored.</returns>
    private async Task SimulateLagAsync(CancellationToken cancellationToken)
    {
        var target = _cards.Items
            .Where(static card => card.Status == WorkItemStatus.InProgress && !card.IsBlocked)
            .MinBy(static card => card.Id);
        if (target is null)
        {
            StatusMessage = "No in-progress card to edit.";
            return;
        }

        await _service.SimulateReplicationLagAsync(target.Id).ConfigureAwait(true);
        StatusMessage = $"A teammate just edited \"{target.Title}\". Try moving it before the board catches up.";
        cancellationToken.ThrowIfCancellationRequested();
    }

    /// <summary>Applies a change a teammate made.</summary>
    /// <param name="change">The change the service published.</param>
    private void ApplyRemoteChange(BoardChange change)
    {
        var existing = _cards.Lookup(change.Item.Id);
        if (existing.HasValue)
        {
            if (change.Item.Revision <= existing.Value.Revision)
            {
                return;
            }

            existing.Value.Apply(change.Item);
        }
        else
        {
            _cards.AddOrUpdate(CreateCard(change.Item));
        }

        var author = _team.TryGetValue(change.AuthorId, out var member) ? member.Name : change.AuthorId;
        var verb = change.Kind == BoardChangeKind.Moved ? $"moved to {change.Item.Status}" : "was updated";
        Post($"{author}: \"{change.Item.Title}\" {verb}.");
    }

    /// <summary>Clears every filter.</summary>
    private void ResetFilters()
    {
        SearchText = string.Empty;
        SelectedAssignee = AssigneeChoices[0];
        ShowBlockedOnly = false;
    }

    /// <summary>Creates a card view model for an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The card.</returns>
    private WorkItemViewModel CreateCard(WorkItem item) => new(item, _team, _timeProvider, Move);

    /// <summary>Adds a line to the activity feed.</summary>
    /// <param name="line">The line to add.</param>
    private void Post(string line)
    {
        Activity.Insert(0, line);
        while (Activity.Count > MaximumActivityCount)
        {
            Activity.RemoveAt(Activity.Count - 1);
        }
    }
}
