// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.Models;

/// <summary>Signals that somebody else changed a work item after the caller last read it.</summary>
[System.Diagnostics.DebuggerDisplay("BoardConflictException: {Current}")]
public sealed class BoardConflictException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="BoardConflictException"/> class.</summary>
    public BoardConflictException()
        : base("The card was changed by somebody else.")
    {
        AuthorId = string.Empty;
    }

    /// <summary>Initializes a new instance of the <see cref="BoardConflictException"/> class.</summary>
    /// <param name="message">The message that describes the conflict.</param>
    public BoardConflictException(string message)
        : base(message)
    {
        AuthorId = string.Empty;
    }

    /// <summary>Initializes a new instance of the <see cref="BoardConflictException"/> class.</summary>
    /// <param name="message">The message that describes the conflict.</param>
    /// <param name="innerException">The exception that caused the conflict.</param>
    public BoardConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
        AuthorId = string.Empty;
    }

    /// <summary>Initializes a new instance of the <see cref="BoardConflictException"/> class.</summary>
    /// <param name="current">The item as the service now stores it.</param>
    /// <param name="authorId">The identifier of the teammate who made the conflicting change.</param>
    public BoardConflictException(WorkItem current, string authorId)
        : base("The card was changed by somebody else.")
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentException.ThrowIfNullOrEmpty(authorId);

        Current = current;
        AuthorId = authorId;
    }

    /// <summary>Gets the item as the service now stores it.</summary>
    public WorkItem? Current { get; }

    /// <summary>Gets the identifier of the teammate who made the conflicting change.</summary>
    public string AuthorId { get; }
}
