// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.Models;

/// <summary>Signals that the service could not create the workspace.</summary>
[System.Diagnostics.DebuggerDisplay("ProvisioningException: {Message}")]
public sealed class ProvisioningException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="ProvisioningException"/> class.</summary>
    public ProvisioningException()
        : base("The workspace could not be created.")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ProvisioningException"/> class.</summary>
    /// <param name="message">The reason the workspace could not be created.</param>
    public ProvisioningException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ProvisioningException"/> class.</summary>
    /// <param name="message">The reason the workspace could not be created.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public ProvisioningException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
