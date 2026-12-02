// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.TaskBoard.Models;

/// <summary>Signals that the board service refused a change because it breaks a team rule.</summary>
[System.Diagnostics.DebuggerDisplay("BoardRuleException: {Message}")]
public sealed class BoardRuleException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="BoardRuleException"/> class.</summary>
    public BoardRuleException()
        : base("The change breaks a team rule.")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BoardRuleException"/> class.</summary>
    /// <param name="message">The reason the change was refused.</param>
    public BoardRuleException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BoardRuleException"/> class.</summary>
    /// <param name="message">The reason the change was refused.</param>
    /// <param name="innerException">The exception that caused the refusal.</param>
    public BoardRuleException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
