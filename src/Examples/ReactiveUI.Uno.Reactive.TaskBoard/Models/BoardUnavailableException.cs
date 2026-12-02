// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.Models;

/// <summary>Signals that the board service cannot be reached.</summary>
[System.Diagnostics.DebuggerDisplay("BoardUnavailableException: {Message}")]
public sealed class BoardUnavailableException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="BoardUnavailableException"/> class.</summary>
    public BoardUnavailableException()
        : base("The board service cannot be reached. Check the connection and try again.")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BoardUnavailableException"/> class.</summary>
    /// <param name="message">The message that describes the failure.</param>
    public BoardUnavailableException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BoardUnavailableException"/> class.</summary>
    /// <param name="message">The message that describes the failure.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public BoardUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
