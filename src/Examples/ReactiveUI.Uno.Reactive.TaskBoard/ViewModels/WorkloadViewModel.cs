// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using ReactiveUI.Uno.Reactive.TaskBoard.Models;

namespace ReactiveUI.Uno.Reactive.TaskBoard.ViewModels;

/// <summary>Shows how much open work one team member carries compared with their capacity.</summary>
[System.Diagnostics.DebuggerDisplay("WorkloadViewModel: {Name}")]
public sealed class WorkloadViewModel : ReactiveObject
{
    /// <summary>Initializes a new instance of the <see cref="WorkloadViewModel"/> class.</summary>
    /// <param name="member">The team member this row describes.</param>
    public WorkloadViewModel(TeamMember member)
    {
        ArgumentNullException.ThrowIfNull(member);

        MemberId = member.Id;
        Name = member.Name;
        Capacity = member.Capacity;
    }

    /// <summary>Gets the member identifier.</summary>
    public string MemberId { get; }

    /// <summary>Gets the member name.</summary>
    public string Name { get; }

    /// <summary>Gets the points the member can take on in a sprint.</summary>
    public int Capacity { get; }

    /// <summary>Gets the points of the member's unfinished items.</summary>
    public int OpenPoints
    {
        get;
        private set
        {
            if (field == value)
            {
                return;
            }

            _ = this.RaiseAndSetIfChanged(ref field, value);
            RaiseDependentPropertyChanged(nameof(Summary));
            RaiseDependentPropertyChanged(nameof(Fraction));
            RaiseDependentPropertyChanged(nameof(IsOverCapacity));
        }
    }

    /// <summary>Gets the text that compares open points with capacity.</summary>
    public string Summary => string.Create(CultureInfo.CurrentCulture, $"{OpenPoints} of {Capacity} points");

    /// <summary>Gets the share of the capacity in use, from zero to one.</summary>
    public double Fraction => Capacity == 0 ? 0 : Math.Min(1.0, (double)OpenPoints / Capacity);

    /// <summary>Gets a value indicating whether the member has more open work than capacity.</summary>
    public bool IsOverCapacity => OpenPoints > Capacity;

    /// <summary>Updates the open points.</summary>
    /// <param name="openPoints">The points of the member's unfinished items.</param>
    public void Update(int openPoints) => OpenPoints = openPoints;

    /// <summary>Raises a dependent property change notification.</summary>
    /// <param name="propertyName">The property name to notify.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void RaiseDependentPropertyChanged(string propertyName) =>
        ((IReactiveObject)this).RaisePropertyChanged(new(propertyName));
}
