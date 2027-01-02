// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json;

namespace ReactiveUI.Uno.Reactive.TaskBoard.Services;

/// <summary>Reads the team and the work items the simulated board starts with from the embedded seed file.</summary>
internal static class SeedBoard
{
    /// <summary>Stores the logical name of the embedded seed file.</summary>
    private const string ResourceName = "seed-board.json";

    /// <summary>Gets the team and the items stored in the seed file.</summary>
    internal static SeedDocument Document { get; } = Load();

    /// <summary>Gets the identifier of the person using the board.</summary>
    internal static string CurrentUserId => Document.CurrentUserId;

    /// <summary>Reads the embedded seed file.</summary>
    /// <returns>The seed document.</returns>
    /// <exception cref="InvalidOperationException">The seed file is missing or empty.</exception>
    private static SeedDocument Load()
    {
        using var stream = typeof(SeedBoard).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException("The embedded seed file is missing.");
        return JsonSerializer.Deserialize(stream, SeedJsonContext.Default.SeedDocument)
            ?? throw new InvalidOperationException("The embedded seed file is empty.");
    }
}
