// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Runtime.CompilerServices;
using CsCheck;
#if REACTIVE_SHIM
using ReactiveUI.Uno.Reactive.Internal;
#else
using ReactiveUI.Uno.Internal;
#endif
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace ReactiveUI.Uno.Tests.Internal;

/// <summary>Property tests for the property-change observables in ReactiveHelpers.</summary>
public partial class ReactiveHelpersTests
{
    /// <summary>The property name the observables under test listen to.</summary>
    private const string ObservedProperty = "A";

    /// <summary>The longest sequence of raised notifications.</summary>
    private const int MaxRaisedNotifications = 30;

    /// <summary>Generates raised property names, biased so that matches, mismatches, null and empty all occur.</summary>
    private static readonly Gen<string?> RaisedNameGen = Gen.OneOf(
        Gen.OneOf(ObservedProperty, "B", string.Empty, "a").Select(static text => (string?)text),
        Gen.Const(static () => (string?)null),
        Gen.String.Select(static text => (string?)text));

    /// <summary>Emits exactly once for each notification that names the property, or names no property.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task CreatePropertyChangedPulse_RaisedNames_PulsesOnlyForMatchingOrBlankNames() =>
        await Assert.That(() => RaisedNameGen.Array[0, MaxRaisedNotifications].Sample(names =>
        {
            var source = new PropertyChangeSource();
            var pulses = 0;
            using var subscription = ReactiveHelpers.CreatePropertyChangedPulse(source, ObservedProperty)
                .Subscribe(_ => pulses++);

            foreach (var name in names)
            {
                source.Raise(name);
            }

            return pulses == names.Count(IsObservedOrBlank);
        })).ThrowsNothing();

    /// <summary>Emits the current value on subscribe and again for each matching notification, in order.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task CreatePropertyValueObservable_RaisedNames_EmitsCurrentValueForEachMatch() =>
        await Assert.That(() => Gen.Select(RaisedNameGen.Array[0, MaxRaisedNotifications], Gen.Int.Array[0, MaxRaisedNotifications])
            .Sample(pair =>
            {
                var (names, values) = pair;
                var source = new PropertyChangeSource();
                var current = 0;
                var emitted = new List<int>();
                using var subscription = ReactiveHelpers.CreatePropertyValueObservable(source, ObservedProperty, () => current)
                    .Subscribe(emitted.Add);

                var expected = new List<int> { 0 };
                for (var i = 0; i < names.Length; i++)
                {
                    current = i < values.Length ? values[i] : i;
                    source.Raise(names[i]);
                    if (IsObservedOrBlank(names[i]))
                    {
                        expected.Add(current);
                    }
                }

                return emitted.SequenceEqual(expected);
            })).ThrowsNothing();

    /// <summary>Stops emitting for any notification once the subscription is disposed.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task CreatePropertyChangedPulse_AfterDispose_NeverPulses() =>
        await Assert.That(() => RaisedNameGen.Array[0, MaxRaisedNotifications].Sample(names =>
        {
            var source = new PropertyChangeSource();
            var pulses = 0;
            var subscription = ReactiveHelpers.CreatePropertyChangedPulse(source, ObservedProperty)
                .Subscribe(_ => pulses++);
            subscription.Dispose();

            foreach (var name in names)
            {
                source.Raise(name);
            }

            return pulses == 0;
        })).ThrowsNothing();

    /// <summary>Determines whether a notification reaches a listener of <see cref="ObservedProperty"/>.</summary>
    /// <param name="name">The raised property name.</param>
    /// <returns>True when the name is blank or equals the observed property ordinally.</returns>
    private static bool IsObservedOrBlank(string? name) =>
        string.IsNullOrEmpty(name) || string.Equals(name, ObservedProperty, StringComparison.Ordinal);

    /// <summary>A notifier whose notifications the tests raise directly.</summary>
    private sealed class PropertyChangeSource : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Raises <see cref="PropertyChanged"/> with the given name.</summary>
        /// <param name="name">The property name to raise.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Raise(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
