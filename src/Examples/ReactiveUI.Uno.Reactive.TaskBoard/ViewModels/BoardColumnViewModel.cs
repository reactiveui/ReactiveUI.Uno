// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using ReactiveUI.Uno.Reactive.TaskBoard.Models;

namespace ReactiveUI.Uno.Reactive.TaskBoard.ViewModels;

/// <summary>Shows the filtered and sorted cards of one board column.</summary>
[System.Diagnostics.DebuggerDisplay("BoardColumnViewModel: {Title}")]
public sealed class BoardColumnViewModel : ReactiveObject, IDisposable
{
    /// <summary>Stores the pipeline subscriptions.</summary>
    private readonly CompositeDisposable _subscriptions = [];

    /// <summary>Stores the cards the column shows.</summary>
    private readonly ReadOnlyObservableCollection<WorkItemViewModel> _cards;

    /// <summary>Initializes a new instance of the <see cref="BoardColumnViewModel"/> class.</summary>
    /// <param name="status">The status of the cards this column shows.</param>
    /// <param name="title">The column title.</param>
    /// <param name="visibleCards">The cards that pass the board filter. Each card change must be refreshed.</param>
    /// <param name="comparer">The observable that supplies the card order.</param>
    public BoardColumnViewModel(
        WorkItemStatus status,
        string title,
        IObservable<IChangeSet<WorkItemViewModel, int>> visibleCards,
        IObservable<IComparer<WorkItemViewModel>> comparer)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(visibleCards);
        ArgumentNullException.ThrowIfNull(comparer);

        Status = status;
        Title = title;

        var inColumn = visibleCards.Filter(card => card.Status == status);

        _subscriptions.Add(inColumn
            .ObserveOn(ReactiveUI.Reactive.RxSchedulers.MainThreadScheduler)
            .SortAndBind(out _cards, comparer)
            .Subscribe());

        _subscriptions.Add(inColumn
            .QueryWhenChanged(static query => (query.Count, Points: query.Items.Sum(static card => card.Points)))
            .ObserveOn(ReactiveUI.Reactive.RxSchedulers.MainThreadScheduler)
            .Subscribe(totals =>
            {
                CardCount = totals.Count;
                TotalPoints = totals.Points;
            }));
    }

    /// <summary>Gets the status of the cards this column shows.</summary>
    public WorkItemStatus Status { get; }

    /// <summary>Gets the column title.</summary>
    public string Title { get; }

    /// <summary>Gets the cards the column shows, in sorted order.</summary>
    public ReadOnlyObservableCollection<WorkItemViewModel> Cards => _cards;

    /// <summary>Gets the number of cards the column shows.</summary>
    public int CardCount
    {
        get;
        private set
        {
            if (field == value)
            {
                return;
            }

            _ = this.RaiseAndSetIfChanged(ref field, value);
            RaiseDependentPropertyChanged(nameof(Header));
        }
    }

    /// <summary>Gets the story points of the cards the column shows.</summary>
    public int TotalPoints
    {
        get;
        private set
        {
            if (field == value)
            {
                return;
            }

            _ = this.RaiseAndSetIfChanged(ref field, value);
            RaiseDependentPropertyChanged(nameof(Header));
        }
    }

    /// <summary>Gets the header text with the card count and points.</summary>
    public string Header => string.Create(CultureInfo.CurrentCulture, $"{Title}  {CardCount} cards, {TotalPoints} pts");

    /// <inheritdoc/>
    public void Dispose() => _subscriptions.Dispose();

    /// <summary>Raises a dependent property change notification.</summary>
    /// <param name="propertyName">The property name to notify.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void RaiseDependentPropertyChanged(string propertyName) =>
        ((IReactiveObject)this).RaisePropertyChanged(new(propertyName));
}
