// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
#if !REACTIVE_SHIM
using ReactiveUI.Primitives.Concurrency;
#endif

namespace ReactiveUI.Uno.Tests.Schedulers;

/// <summary>Property tests for the per-call scheduler resolution of <see cref="DeferredScheduler"/>.</summary>
public partial class DeferredSchedulerTests
{
    /// <summary>The number of operations the generators can pick from.</summary>
    private const int OperationKinds = 4;

    /// <summary>The longest generated operation sequence.</summary>
    private const int MaxOperations = 30;

    /// <summary>The most inner schedulers the factory cycles through.</summary>
    private const int MaxSchedulers = 4;

    /// <summary>The operation that reads Now.</summary>
    private const int ReadNowOperation = 0;

    /// <summary>The operation that reads Timestamp, or schedules immediately with state on the Reactive build.</summary>
    private const int SecondOperation = 1;

    /// <summary>The operation that schedules with a work item, or with a relative due time on the Reactive build.</summary>
    private const int ThirdOperation = 2;

#if !REACTIVE_SHIM
    /// <summary>The timestamp step each recording scheduler multiplies its id by.</summary>
    private const long TimestampStep = 1000;
#endif

    /// <summary>The base time that each recording scheduler offsets by its id.</summary>
    private static readonly DateTimeOffset BaseNow = new(2026, 7, 4, 12, 0, 0, TimeSpan.Zero);

#if REACTIVE_SHIM
    /// <summary>The action passed through the deferred scheduler.</summary>
    private static readonly Func<IScheduler, object?, IDisposable> PassedAction = static (_, _) => Disposable.Empty;
#endif

    /// <summary>Generates absolute times including both extremes.</summary>
    private static readonly Gen<DateTimeOffset> DueGen = Gen.OneOf(
        Gen.Const(static () => DateTimeOffset.MinValue),
        Gen.Const(static () => DateTimeOffset.MaxValue),
        Gen.Long[0, DateTime.MaxValue.Ticks].Select(static ticks => new DateTimeOffset(ticks, TimeSpan.Zero)));

    /// <summary>Generates null and arbitrary state objects.</summary>
    private static readonly Gen<object?> StateGen = Gen.OneOf(
        Gen.Const(static () => (object?)null),
        Gen.Int.Select(static value => (object?)value),
        Gen.String.Select(static text => (object?)text));

    /// <summary>Generates operation kinds with their extreme-biased arguments.</summary>
    private static readonly Gen<(int Operation, long Number, object? State, DateTimeOffset Due)> OperationGen = Gen.Select(
        Gen.Int[0, OperationKinds - 1],
        Gen.OneOf(Gen.Const(static () => long.MinValue), Gen.Const(static () => long.MaxValue), Gen.Long),
        StateGen,
        DueGen);

    /// <summary>Sends every call to the scheduler the factory returned for that call, resolving the factory once per call.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task Operations_CyclingFactory_ReachTheSchedulerCurrentAtCallTime() =>
        await Assert.That(static () => Gen.Select(Gen.Int[1, MaxSchedulers], OperationGen.List[0, MaxOperations]).Sample(
            static pair => new CyclingHarness(pair.Item1).RunAll(pair.Item2))).ThrowsNothing();

    /// <summary>Collects the calls made to the inner schedulers.</summary>
    private sealed class SchedulerLog
    {
        /// <summary>Gets the calls in the order they were made.</summary>
        public List<(int Id, string Operation, object? Argument)> Entries { get; } = [];

        /// <summary>Gets or sets the disposable the last inner call returned.</summary>
        public IDisposable? LastReturned { get; set; }
    }

    /// <summary>Runs operations against a deferred scheduler whose factory cycles through recording schedulers.</summary>
    private sealed class CyclingHarness
    {
        /// <summary>The number of inner schedulers.</summary>
        private readonly int _count;

        /// <summary>The recorder shared by the inner schedulers.</summary>
        private readonly SchedulerLog _log = new();

        /// <summary>The inner schedulers.</summary>
        private readonly LoggingScheduler[] _inner;

        /// <summary>The calls the inner schedulers should see.</summary>
        private readonly List<(int Id, string Operation, object? Argument)> _expected = [];

        /// <summary>The deferred scheduler under test.</summary>
        private readonly DeferredScheduler _sut;

        /// <summary>The number of times the factory has been resolved.</summary>
        private int _factoryCalls;

        /// <summary>Initializes a new instance of the <see cref="CyclingHarness"/> class.</summary>
        /// <param name="count">The number of inner schedulers the factory cycles through.</param>
        public CyclingHarness(int count)
        {
            _count = count;
            _inner = new LoggingScheduler[count];
            for (var id = 0; id < count; id++)
            {
                _inner[id] = new(id, _log);
            }

            _sut = new(Resolve);
        }

        /// <summary>Runs every operation and compares the inner calls to the expected ones.</summary>
        /// <param name="operations">The operations to run.</param>
        /// <returns><see langword="true"/> when every call reached the expected scheduler unchanged.</returns>
        public bool RunAll(List<(int Operation, long Number, object? State, DateTimeOffset Due)> operations)
        {
            for (var index = 0; index < operations.Count; index++)
            {
                if (!Run(index % _count, operations[index]) || _factoryCalls != index + 1)
                {
                    return false;
                }
            }

            return _log.Entries.SequenceEqual(_expected);
        }

        /// <summary>Runs one operation and records the call the inner scheduler should see.</summary>
        /// <param name="id">The id of the inner scheduler that is current for this call.</param>
        /// <param name="call">The operation and its arguments.</param>
        /// <returns><see langword="true"/> when the call returned what the inner scheduler returned.</returns>
        private bool Run(int id, (int Operation, long Number, object? State, DateTimeOffset Due) call)
        {
            if (call.Operation == ReadNowOperation)
            {
                _expected.Add((id, "Now", null));
                return _sut.Now == BaseNow.AddDays(id);
            }

#if REACTIVE_SHIM
            if (call.Operation == SecondOperation)
            {
                _expected.Add((id, "Schedule", (call.State, PassedAction)));
                return ReferenceEquals(_sut.Schedule(call.State, PassedAction), _log.LastReturned);
            }

            if (call.Operation == ThirdOperation)
            {
                var relative = TimeSpan.FromTicks(call.Number);
                _expected.Add((id, "ScheduleRelative", (call.State, relative, PassedAction)));
                return ReferenceEquals(_sut.Schedule(call.State, relative, PassedAction), _log.LastReturned);
            }

            _expected.Add((id, "ScheduleAbsolute", (call.State, call.Due, PassedAction)));
            return ReferenceEquals(_sut.Schedule(call.State, call.Due, PassedAction), _log.LastReturned);
#else
            if (call.Operation == SecondOperation)
            {
                _expected.Add((id, "Timestamp", null));
                return _sut.Timestamp == id * TimestampStep;
            }

            IWorkItem item = new RecordingWorkItem();
            if (call.Operation == ThirdOperation)
            {
                _expected.Add((id, "Schedule", item));
                _sut.Schedule(item);
                return true;
            }

            _expected.Add((id, "ScheduleAt", (item, call.Number)));
            _sut.Schedule(item, call.Number);
            return true;
#endif
        }

        /// <summary>Resolves the next inner scheduler, cycling through all of them.</summary>
        /// <returns>The scheduler for the current call.</returns>
        private LoggingScheduler Resolve()
        {
            var next = _inner[_factoryCalls % _count];
            _factoryCalls++;
            return next;
        }
    }

#if REACTIVE_SHIM
    /// <summary>An inner scheduler that logs every call with its id.</summary>
    /// <param name="id">The id of the scheduler.</param>
    /// <param name="log">The shared log.</param>
    private sealed class LoggingScheduler(int id, SchedulerLog log) : ISequencer
    {
        /// <inheritdoc/>
        public DateTimeOffset Now
        {
            get
            {
                log.Entries.Add((id, "Now", null));
                return BaseNow.AddDays(id);
            }
        }

        /// <inheritdoc/>
        public IDisposable Schedule<TState>(TState state, Func<IScheduler, TState, IDisposable> action)
        {
            log.Entries.Add((id, "Schedule", (state, action)));
            return log.LastReturned = Disposable.Create(static () => { });
        }

        /// <inheritdoc/>
        public IDisposable Schedule<TState>(TState state, TimeSpan dueTime, Func<IScheduler, TState, IDisposable> action)
        {
            log.Entries.Add((id, "ScheduleRelative", (state, dueTime, action)));
            return log.LastReturned = Disposable.Create(static () => { });
        }

        /// <inheritdoc/>
        public IDisposable Schedule<TState>(TState state, DateTimeOffset dueTime, Func<IScheduler, TState, IDisposable> action)
        {
            log.Entries.Add((id, "ScheduleAbsolute", (state, dueTime, action)));
            return log.LastReturned = Disposable.Create(static () => { });
        }
    }
#else
    /// <summary>An inner scheduler that logs every call with its id.</summary>
    /// <param name="id">The id of the scheduler.</param>
    /// <param name="log">The shared log.</param>
    private sealed class LoggingScheduler(int id, SchedulerLog log) : ISequencer
    {
        /// <inheritdoc/>
        public DateTimeOffset Now
        {
            get
            {
                log.Entries.Add((id, "Now", null));
                return BaseNow.AddDays(id);
            }
        }

        /// <inheritdoc/>
        public long Timestamp
        {
            get
            {
                log.Entries.Add((id, "Timestamp", null));
                return id * TimestampStep;
            }
        }

        /// <inheritdoc/>
        public void Schedule(IWorkItem item) => log.Entries.Add((id, "Schedule", item));

        /// <inheritdoc/>
        public void Schedule(IWorkItem item, long dueTimestamp) => log.Entries.Add((id, "ScheduleAt", (item, dueTimestamp)));
    }
#endif
}
