// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using ReactiveUI.Uno.Reactive.TaskBoard.Models;

namespace ReactiveUI.Uno.Reactive.TaskBoard.ViewModels;

/// <summary>Shows the filtered and sorted cards of one board column.</summary>
[System.Diagnostics.DebuggerDisplay("BoardColumnViewModel: {Title}")]
public sealed class BoardColumnViewModel : ReactiveObject
{
    /// <summary>Stores the cards the column shows.</summary>
    private readonly ObservableCollection<WorkItemViewModel> _cards = [];

    /// <summary>Initializes a new instance of the <see cref="BoardColumnViewModel"/> class.</summary>
    /// <param name="status">The status of the cards this column shows.</param>
    /// <param name="title">The column title.</param>
    public BoardColumnViewModel(WorkItemStatus status, string title)
    {
        ArgumentNullException.ThrowIfNull(title);

        Status = status;
        Title = title;
        Cards = new(_cards);
    }

    /// <summary>Gets the status of the cards this column shows.</summary>
    public WorkItemStatus Status { get; }

    /// <summary>Gets the column title.</summary>
    public string Title { get; }

    /// <summary>Gets the cards the column shows, in sorted order.</summary>
    public ReadOnlyObservableCollection<WorkItemViewModel> Cards { get; }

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

    /// <summary>Applies the visible cards in order without resetting the items binding.</summary>
    /// <param name="visible">The sorted cards that pass the board filter.</param>
    internal void UpdateCards(WorkItemViewModel[] visible)
    {
        var index = 0;
        var points = 0;
        foreach (var card in visible)
        {
            if (card.Status != Status)
            {
                continue;
            }

            PlaceCard(card, index);
            index++;
            points += card.Points;
        }

        while (_cards.Count > index)
        {
            _cards.RemoveAt(_cards.Count - 1);
        }

        CardCount = index;
        TotalPoints = points;
    }

    /// <summary>Places a card without replacing cards already in order.</summary>
    /// <param name="card">The card to place.</param>
    /// <param name="index">The position it should occupy.</param>
    private void PlaceCard(WorkItemViewModel card, int index)
    {
        if (index < _cards.Count && ReferenceEquals(_cards[index], card))
        {
            return;
        }

        var oldIndex = _cards.IndexOf(card);
        if (oldIndex >= 0)
        {
            _cards.Move(oldIndex, index);
        }
        else
        {
            _cards.Insert(index, card);
        }
    }

    /// <summary>Raises a dependent property change notification.</summary>
    /// <param name="propertyName">The property name to notify.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void RaiseDependentPropertyChanged(string propertyName) =>
        ((IReactiveObject)this).RaisePropertyChanged(new(propertyName));
}
