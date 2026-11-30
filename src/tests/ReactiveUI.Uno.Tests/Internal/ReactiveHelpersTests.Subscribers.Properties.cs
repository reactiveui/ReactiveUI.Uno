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

/// <summary>Property tests for concurrent subscribers, handler cleanup and activation refcounts.</summary>
public partial class ReactiveHelpersTests
{
    /// <summary>The longest generated operation sequence.</summary>
    private const int MaxFuzzOperations = 40;

    /// <summary>The number of subscriber slots an operation can target.</summary>
    private const int FuzzSlots = 6;

    /// <summary>The operation that adds a subscriber, or sends an activation pulse.</summary>
    private const int FirstFuzzOperation = 0;

    /// <summary>The operation that disposes a subscriber, or sends a deactivation pulse.</summary>
    private const int SecondFuzzOperation = 1;

    /// <summary>The operation that raises a notification, or disposes the activation wiring.</summary>
    private const int ThirdFuzzOperation = 2;

    /// <summary>The number of operation kinds in the subscriber models.</summary>
    private const int SubscriberOperationKinds = 4;

    /// <summary>The most subscriptions created from one factory observable.</summary>
    private const int MaxFactorySubscriptions = 10;

    /// <summary>The number of times a subscription is disposed to check that disposal is idempotent.</summary>
    private const int RepeatedDisposals = 3;

    /// <summary>The value recorded for each pulse.</summary>
    private const int PulseMarker = 1;

    /// <summary>The property names that observed and raised names are drawn from, including near-miss variants.</summary>
    private static readonly string[] NamePool =
    [
        "A",
        "a",
        "A ",
        " A",
        "B",
        string.Empty,
        new string((char)0xE9, 1),
        new string(['e', (char)0x301]),
    ];

    /// <summary>Generates observed property names from the pool.</summary>
    private static readonly Gen<string> ObservedNameGen = Gen.OneOf(NamePool);

    /// <summary>Generates raised names that include the pool, null and arbitrary text.</summary>
    private static readonly Gen<string?> FuzzRaisedGen = Gen.OneOf(
        Gen.OneOf(NamePool).Select(static text => (string?)text),
        Gen.Const(static () => (string?)null),
        Gen.String.Select(static text => (string?)text));

    /// <summary>Generates subscriber operations with a slot and a raised name.</summary>
    private static readonly Gen<List<(int Operation, int Slot, string? Name)>> SubscriberOperationsGen = Gen.Select(
        Gen.Int[0, SubscriberOperationKinds - 1],
        Gen.Int[0, FuzzSlots - 1],
        FuzzRaisedGen).List[0, MaxFuzzOperations];

    /// <summary>Counts pulses for each live subscriber and leaves no handler behind once all are disposed.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task CreatePropertyChangedPulse_RandomSubscribers_MatchesPerSubscriberModelAndLeaksNoHandlers() =>
        await Assert.That(static () => Gen.Select(ObservedNameGen, SubscriberOperationsGen).Sample(
            static pair => new SubscriberHarness(pair.Item1, tracksValues: false).RunAll(pair.Item2))).ThrowsNothing();

    /// <summary>Emits the value at subscribe time and after each matching raise for every live subscriber.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task CreatePropertyValueObservable_RandomSubscribers_MatchesPerSubscriberModel() =>
        await Assert.That(static () => Gen.Select(ObservedNameGen, SubscriberOperationsGen).Sample(
            static pair => new SubscriberHarness(pair.Item1, tracksValues: true).RunAll(pair.Item2))).ThrowsNothing();

    /// <summary>Follows the activation refcount rule: activated on the first activation, deactivated on the last release.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task WireActivationIfSupported_RandomPulses_FollowsRefcountModelUntilDisposed() =>
        await Assert.That(static () => Gen.Int[0, ThirdFuzzOperation].List[0, MaxFuzzOperations].Sample(
            ActivationHarness.Run)).ThrowsNothing();

    /// <summary>Never subscribes to the signals and disposes safely any number of times for a view model that cannot activate.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task WireActivationIfSupported_NonActivatableObject_NeverSubscribes() =>
        await Assert.That(static () => Gen.OneOf(
            Gen.Const(static () => (object?)null),
            Gen.Int.Select(static value => (object?)value),
            Gen.String.Select(static text => (object?)text)).Sample(static viewModel =>
        {
            var activated = new CountingSignal();
            var deactivated = new CountingSignal();
            var wiring = ReactiveHelpers.WireActivationIfSupported(viewModel, activated, deactivated);
            for (var i = 0; i < RepeatedDisposals; i++)
            {
                wiring.Dispose();
            }

            return activated.SubscribeCount == 0 && deactivated.SubscribeCount == 0;
        })).ThrowsNothing();

    /// <summary>Invokes the subscribe callback once per subscription with the same state and hands back its disposable.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task CreateWithState_RandomSubscriptions_InvokesCallbackOncePerSubscription() =>
        await Assert.That(static () => Gen.Select(Gen.Int, Gen.Int[0, MaxFactorySubscriptions]).Sample(
            static pair => RunFactoryModel(pair.Item1, pair.Item2))).ThrowsNothing();

#if REACTIVE_SHIM
    /// <summary>Rejects a null observer without calling the subscribe callback.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task CreateWithState_NullObserver_ThrowsWithoutInvokingCallback()
    {
        var state = new StateBox(0);
        var observable = ObservableFactory.CreateWithState<int, StateBox>(
            state,
            static (box, _) =>
            {
                box.Calls++;
                return Disposable.Empty;
            });

        await Assert.That(() => observable.Subscribe(null!)).Throws<ArgumentNullException>();
        await Assert.That(state.Calls).IsEqualTo(0);
    }
#endif

    /// <summary>Determines whether a notification reaches a listener of the observed name.</summary>
    /// <param name="observed">The observed property name.</param>
    /// <param name="raised">The raised property name.</param>
    /// <returns>True when the raised name is blank or equals the observed name ordinally.</returns>
    private static bool Matches(string observed, string? raised) =>
        string.IsNullOrEmpty(raised) || string.Equals(raised, observed, StringComparison.Ordinal);

    /// <summary>Runs the factory model for one state value and subscription count.</summary>
    /// <param name="value">The state value.</param>
    /// <param name="subscriptions">The number of subscriptions to make.</param>
    /// <returns>True when the callback ran once per subscription with the same state and its disposables were handed back.</returns>
    private static bool RunFactoryModel(int value, int subscriptions)
    {
        var state = new StateBox(value);
        var observable = ObservableFactory.CreateWithState<int, StateBox>(
            state,
            static (box, observer) =>
            {
                box.Calls++;
                box.Pushed.Add(box.Value);
                observer.OnNext(box.Value);
                return Disposable.Create(box, static self => self.Disposed++);
            });

        var received = new List<int>();
        var handles = new List<IDisposable>();
        for (var i = 0; i < subscriptions; i++)
        {
            handles.Add(observable.Subscribe(received.Add));
        }

        var invokedOncePerSubscription = state.Calls == subscriptions && state.Disposed == 0;
        foreach (var handle in handles)
        {
            handle.Dispose();
        }

        return invokedOncePerSubscription
            && state.Disposed == subscriptions
            && received.Count == subscriptions
            && received.TrueForAll(item => item == value)
            && state.Pushed.TrueForAll(item => item == value);
    }

    /// <summary>Runs operations against several subscribers of one observable and compares them to a model.</summary>
    /// <param name="observed">The observed property name.</param>
    /// <param name="tracksValues">True to test the value observable, false to test the pulse observable.</param>
    private sealed class SubscriberHarness(string observed, bool tracksValues)
    {
        /// <summary>The notifier the subscribers listen to.</summary>
        private readonly HandlerCountingSource _source = new();

        /// <summary>The subscription handles in creation order.</summary>
        private readonly List<IDisposable> _handles = [];

        /// <summary>What each subscriber received.</summary>
        private readonly List<List<int>> _actual = [];

        /// <summary>What each subscriber should have received.</summary>
        private readonly List<List<int>> _expected = [];

        /// <summary>Whether each subscriber is still subscribed.</summary>
        private readonly List<bool> _live = [];

        /// <summary>The value the getter returns.</summary>
        private int _current;

        /// <summary>Runs every operation and checks the subscribers and the handler cleanup.</summary>
        /// <param name="operations">The operations to run.</param>
        /// <returns>True when every subscriber matches the model and no handler leaks.</returns>
        public bool RunAll(List<(int Operation, int Slot, string? Name)> operations)
        {
            foreach (var (operation, slot, name) in operations)
            {
                Apply(operation, slot, name);
            }

            return Verify();
        }

        /// <summary>Applies one operation.</summary>
        /// <param name="operation">The operation kind.</param>
        /// <param name="slot">The subscriber slot, or the new getter value.</param>
        /// <param name="name">The raised property name.</param>
        private void Apply(int operation, int slot, string? name)
        {
            if (operation == FirstFuzzOperation)
            {
                Subscribe();
            }
            else if (operation == SecondFuzzOperation)
            {
                Release(slot);
            }
            else if (operation == ThirdFuzzOperation)
            {
                Raise(name);
            }
            else
            {
                _current = slot;
            }
        }

        /// <summary>Adds a subscriber.</summary>
        private void Subscribe()
        {
            var emitted = new List<int>();
            _actual.Add(emitted);
            _live.Add(true);
            if (tracksValues)
            {
                _expected.Add([_current]);
                _handles.Add(ReactiveHelpers.CreatePropertyValueObservable(_source, observed, () => _current).Subscribe(emitted.Add));
                return;
            }

            _expected.Add([]);
            _handles.Add(ReactiveHelpers.CreatePropertyChangedPulse(_source, observed).Subscribe(_ => emitted.Add(PulseMarker)));
        }

        /// <summary>Disposes one subscriber, which may already be disposed.</summary>
        /// <param name="slot">The subscriber slot.</param>
        private void Release(int slot)
        {
            if (_handles.Count == 0)
            {
                return;
            }

            var target = slot % _handles.Count;
            _handles[target].Dispose();
            _live[target] = false;
        }

        /// <summary>Raises a notification and updates the expectation of every live subscriber.</summary>
        /// <param name="name">The raised property name.</param>
        private void Raise(string? name)
        {
            _source.Raise(name);
            if (!Matches(observed, name))
            {
                return;
            }

            for (var i = 0; i < _live.Count; i++)
            {
                if (_live[i])
                {
                    _expected[i].Add(tracksValues ? _current : PulseMarker);
                }
            }
        }

        /// <summary>Compares the subscribers to the model, then disposes everything twice and checks for leaked handlers.</summary>
        /// <returns>True when everything matches.</returns>
        private bool Verify()
        {
            for (var i = 0; i < _actual.Count; i++)
            {
                if (!_actual[i].SequenceEqual(_expected[i]))
                {
                    return false;
                }
            }

            foreach (var handle in _handles)
            {
                handle.Dispose();
                handle.Dispose();
            }

            return _source.HandlerCount == 0;
        }
    }

    /// <summary>Runs activation and deactivation pulses against a refcount model.</summary>
    private sealed class ActivationHarness
    {
        /// <summary>The view model whose activator is observed.</summary>
        private readonly ActivatableViewModel _viewModel = new();

        /// <summary>The activation signal.</summary>
        private readonly TestSignal<Unit> _activatedSignal = new();

        /// <summary>The deactivation signal.</summary>
        private readonly TestSignal<Unit> _deactivatedSignal = new();

        /// <summary>The activator emission counts.</summary>
        private readonly int[] _emitted = new int[2];

        /// <summary>The activator emission counts the model expects.</summary>
        private readonly int[] _expected = new int[2];

        /// <summary>The model of the activation reference count.</summary>
        private int _refCount;

        /// <summary>Whether the wiring is still active.</summary>
        private bool _wired = true;

        /// <summary>Runs every operation on a fresh harness and compares the activator emissions to the model.</summary>
        /// <param name="operations">The operations: activate, deactivate or dispose the wiring.</param>
        /// <returns>True when the emissions match the model.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Run(List<int> operations) => new ActivationHarness().RunAll(operations);

        /// <summary>Runs every operation and compares the activator emissions to the model.</summary>
        /// <param name="operations">The operations: activate, deactivate or dispose the wiring.</param>
        /// <returns>True when the emissions match the model.</returns>
        private bool RunAll(List<int> operations)
        {
            using var activatedSubscription = _viewModel.Activator.Activated.Subscribe(_ => _emitted[0]++);
            using var deactivatedSubscription = _viewModel.Activator.Deactivated.Subscribe(_ => _emitted[1]++);
            var wiring = ReactiveHelpers.WireActivationIfSupported(_viewModel, _activatedSignal, _deactivatedSignal);

            foreach (var operation in operations)
            {
                Apply(operation, wiring);
            }

            _viewModel.Dispose();
            _activatedSignal.Dispose();
            _deactivatedSignal.Dispose();
            return _emitted[0] == _expected[0] && _emitted[1] == _expected[1];
        }

        /// <summary>Applies one operation.</summary>
        /// <param name="operation">The operation kind.</param>
        /// <param name="wiring">The wiring under test.</param>
        private void Apply(int operation, IDisposable wiring)
        {
            if (operation == FirstFuzzOperation)
            {
                Activate();
            }
            else if (operation == SecondFuzzOperation)
            {
                Deactivate();
            }
            else
            {
                wiring.Dispose();
                _wired = false;
            }
        }

        /// <summary>Sends an activation pulse and updates the model.</summary>
        private void Activate()
        {
            _activatedSignal.OnNext(Unit.Default);
            if (!_wired)
            {
                return;
            }

            _refCount++;
            _expected[0] += _refCount == 1 ? 1 : 0;
        }

        /// <summary>Sends a deactivation pulse when it is valid and updates the model.</summary>
        private void Deactivate()
        {
            if (_wired && _refCount == 0)
            {
                return;
            }

            _deactivatedSignal.OnNext(Unit.Default);
            if (!_wired)
            {
                return;
            }

            _refCount--;
            _expected[1] += _refCount == 0 ? 1 : 0;
        }
    }

    /// <summary>State handed to the factory callback.</summary>
    /// <param name="value">The value the callback pushes.</param>
    private sealed class StateBox(int value)
    {
        /// <summary>Gets the value the callback pushes.</summary>
        public int Value { get; } = value;

        /// <summary>Gets or sets the number of callback invocations.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets the number of disposed subscriptions.</summary>
        public int Disposed { get; set; }

        /// <summary>Gets the values pushed by the callback.</summary>
        public List<int> Pushed { get; } = [];
    }

    /// <summary>A signal that counts how often it is subscribed to.</summary>
    private sealed class CountingSignal : IObservable<Unit>
    {
        /// <summary>Gets the number of subscriptions made.</summary>
        public int SubscribeCount { get; private set; }

        /// <inheritdoc/>
        public IDisposable Subscribe(IObserver<Unit> observer)
        {
            SubscribeCount++;
            return Disposable.Empty;
        }
    }

    /// <summary>A notifier that exposes how many handlers are attached.</summary>
    private sealed class HandlerCountingSource : INotifyPropertyChanged
    {
        /// <summary>The attached handlers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => _handlers += value;
            remove => _handlers -= value;
        }

        /// <summary>Gets the number of attached handlers.</summary>
        public int HandlerCount => _handlers?.GetInvocationList().Length ?? 0;

        /// <summary>Raises <see cref="PropertyChanged"/> with the given name.</summary>
        /// <param name="name">The property name to raise.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Raise(string? name) => _handlers?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
