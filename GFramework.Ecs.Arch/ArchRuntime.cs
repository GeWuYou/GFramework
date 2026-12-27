// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using Arch.Core;
using GFramework.Core.Abstractions.Bases;
using GFramework.Core.Abstractions.Lifecycle;
using ArchSystem = Arch.System.ISystem<float>;

namespace GFramework.Ecs.Arch;

/// <summary>Host-driven native Arch execution, independent of Architecture and DI.</summary>
/// <remarks>
/// This object borrows its World and systems. It never disposes them. DI owns factory/type registrations;
/// direct callers stop this runtime before disposing systems and then the World. A Group is one root owner
/// of its children and must not share owning registrations for those children.
/// Systems are ordered stably by (<see cref="EcsUpdatePhase" />, <see cref="IPrioritized.Priority" />, registration order).
/// Any commands queued into <see cref="CommandBuffer" /> are automatically played back at each
/// <see cref="EcsUpdatePhase" /> boundary.
/// </remarks>
public sealed class ArchRuntime : IArchRuntime
{
    private const int PhaseCount = (int)EcsUpdatePhase.Presentation + 1;

    private readonly World _world;
    private readonly ArchSystem[] _systems;
    private readonly IEcsPhaseSystem?[] _phaseSystems;
    private readonly PhaseSlice[] _phaseSlices;
    private readonly bool[] _phaseRunWhilePaused = new bool[PhaseCount];
    private readonly ArchCommandBuffer _commandBuffer;
    private readonly Measurement[]? _measurements;
    private readonly List<ArchSystem> _attempted = [];
    private RuntimeState _state;
    private bool _executing;
    private bool _isPaused;
    private int _ownerThread;
    private int _entityCount;
    private long _completedFrames;
    private long _failedFrames;
    private TimeSpan _lastFrameDuration;
    private AggregateException? _stopError;

    /// <summary>Captures ordered native systems and the statistics policy without starting business work.</summary>
    /// <param name="world">The caller-owned World used by the systems.</param>
    /// <param name="systems">Borrowed roots; ordered stably by phase, priority, and enumeration order.</param>
    /// <param name="options">Statistics settings copied at construction; other fields configure the DI adapter.</param>
    /// <param name="commandBuffer">
    ///     Optional command buffer automatically played back at each <see cref="EcsUpdatePhase" /> boundary; when
    ///     <see langword="null" />, a new <see cref="ArchCommandBuffer" /> is created.
    /// </param>
    public ArchRuntime(
        World world,
        IEnumerable<ArchSystem> systems,
        ArchOptions? options = null,
        ArchCommandBuffer? commandBuffer = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(systems);

        _world = world;
        _systems = BuildOrderedSystems(systems);
        _phaseSystems = new IEcsPhaseSystem?[_systems.Length];
        _phaseSlices = BuildPhaseSlices(_systems, _phaseSystems);
        _commandBuffer = commandBuffer ?? new ArchCommandBuffer();
        _measurements = options?.EnableStatistics == true ? new Measurement[_systems.Length] : null;
    }

    /// <summary>
    ///     Gets the deferred command buffer automatically played back after each <see cref="EcsUpdatePhase" />.
    /// </summary>
    public ArchCommandBuffer CommandBuffer => _commandBuffer;

    /// <summary>
    ///     Gets a value indicating whether the runtime is currently paused.
    /// </summary>
    public bool IsPaused => _isPaused;

    /// <summary>
    ///     Pauses execution of systems whose phase and <see cref="IEcsPhaseSystem.RunWhilePaused" /> policy do not opt into
    ///     running while paused.
    /// </summary>
    /// <exception cref="InvalidOperationException">Called from a non-owning thread after initialization.</exception>
    public void Pause() => SetPaused(paused: true);

    /// <summary>
    ///     Resumes normal execution of all scheduled phases and systems.
    /// </summary>
    /// <exception cref="InvalidOperationException">Called from a non-owning thread after initialization.</exception>
    public void Resume() => SetPaused(paused: false);

    /// <summary>
    ///     Sets whether the runtime is paused.
    /// </summary>
    /// <param name="paused"><see langword="true" /> to pause normal simulation systems; <see langword="false" /> to resume.</param>
    /// <exception cref="InvalidOperationException">Called from a non-owning thread after initialization.</exception>
    public void SetPaused(bool paused)
    {
        CheckOwnerThread();
        _isPaused = paused;
    }

    /// <summary>
    ///     Configures whether all systems in <paramref name="phase" /> continue executing while <see cref="IsPaused" /> is
    ///     <see langword="true" />.
    /// </summary>
    /// <param name="phase">The execution phase to configure.</param>
    /// <param name="runWhilePaused">
    ///     <see langword="true" /> to keep running the entire phase while paused; <see langword="false" /> to require
    ///     per-system <see cref="IEcsPhaseSystem.RunWhilePaused" /> opt-in.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="phase" /> is not a defined <see cref="EcsUpdatePhase" />.</exception>
    /// <exception cref="InvalidOperationException">Called from a non-owning thread after initialization.</exception>
    public void SetPhaseRunWhilePaused(EcsUpdatePhase phase, bool runWhilePaused)
    {
        ValidatePhase(phase);
        CheckOwnerThread();
        _phaseRunWhilePaused[(int)phase] = runWhilePaused;
    }

    /// <summary>
    ///     Gets whether <paramref name="phase" /> is configured to run while <see cref="IsPaused" /> is <see langword="true" />.
    /// </summary>
    /// <param name="phase">The execution phase to query.</param>
    /// <returns><see langword="true" /> if the phase runs while paused; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="phase" /> is not a defined <see cref="EcsUpdatePhase" />.</exception>
    /// <exception cref="InvalidOperationException">Called from a non-owning thread after initialization.</exception>
    public bool GetPhaseRunWhilePaused(EcsUpdatePhase phase)
    {
        ValidatePhase(phase);
        CheckOwnerThread();
        return _phaseRunWhilePaused[(int)phase];
    }

    /// <summary>
    ///     Manually plays back any pending commands queued in <see cref="CommandBuffer" /> against the borrowed world.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    ///     The runtime is accessed from a non-owning thread, reentered during execution, or has previously failed.
    /// </exception>
    public void FlushCommandBuffer()
    {
        CheckThreadAndReentrancy();
        if (_state == RuntimeState.Failed)
        {
            throw new InvalidOperationException("The Arch runtime failed; only Stop is permitted.");
        }

        if (_state != RuntimeState.Ready || _commandBuffer.IsEmpty)
        {
            return;
        }

        _executing = true;
        try
        {
            _commandBuffer.Playback(_world);
        }
        catch
        {
            _state = RuntimeState.Failed;
            throw;
        }
        finally
        {
            _executing = false;
        }
    }

    /// <inheritdoc />
    public void Initialize()
    {
        CheckThreadAndReentrancy();
        if (_state == RuntimeState.Ready)
        {
            return;
        }

        if (_state != RuntimeState.Created)
        {
            throw new InvalidOperationException("A stopped or failed Arch runtime cannot restart.");
        }

        _ownerThread = Environment.CurrentManagedThreadId;
        _executing = true;
        _state = RuntimeState.Failed;
        try
        {
            foreach (var system in _systems)
            {
                // Even a partially initialized system owes its optional business-stop callback.
                _attempted.Add(system);
                system.Initialize();
            }

            _entityCount = _world.Size;
            _state = RuntimeState.Ready;
        }
        finally
        {
            _executing = false;
        }
    }

    /// <summary>
    ///     Executes all scheduled <see cref="EcsUpdatePhase" /> groups in ascending order (running BeforeUpdate, Update, and
    ///     AfterUpdate per phase and flushing <see cref="CommandBuffer" /> at each phase boundary).
    /// </summary>
    /// <param name="deltaTime">The host frame step (must be finite and non-negative).</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="deltaTime" /> is negative or non-finite (<see cref="float.NaN" />,
    ///     <see cref="float.PositiveInfinity" />, or <see cref="float.NegativeInfinity" />).
    ///     Validation runs before changing runtime state, so the runtime stays usable and callers can retry with a valid value.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     The runtime is accessed from a non-owning thread, reentered during execution, or has previously failed.
    /// </exception>
    /// <remarks>
    ///     Execution failures inside system callbacks or command playback transition the runtime to a failed state where only
    ///     <see cref="Stop" /> is permitted. Invalid <paramref name="deltaTime" /> rejection does not fail the runtime and may
    ///     be retried with a valid value. Calls before <see cref="Initialize" /> or after <see cref="Stop" /> do no work.
    /// </remarks>
    public void Update(float deltaTime)
    {
        ValidateDeltaTime(deltaTime);
        CheckThreadAndReentrancy();
        if (_state == RuntimeState.Failed)
        {
            throw new InvalidOperationException("The Arch runtime failed; only Stop is permitted.");
        }

        if (_state != RuntimeState.Ready)
        {
            return;
        }

        _executing = true;
        // Disabled statistics take the direct native path: no timer calls or measurement allocations.
        var started = _measurements is null ? 0 : Stopwatch.GetTimestamp();
        if (_measurements is not null)
        {
            Array.Clear(_measurements);
        }

        try
        {
            ExecuteAllPhases(deltaTime);
            if (_measurements is not null)
            {
                _completedFrames++;
            }
        }
        catch
        {
            _state = RuntimeState.Failed;
            if (_measurements is not null)
            {
                _failedFrames++;
            }

            throw;
        }
        finally
        {
            CompleteFrameMeasurement(started);
            _executing = false;
        }
    }

    /// <inheritdoc />
    public void Stop()
    {
        CheckThreadAndReentrancy();
        if (_state == RuntimeState.Stopped)
        {
            if (_stopError is not null)
            {
                throw _stopError;
            }

            return;
        }

        _executing = true;
        _state = RuntimeState.Stopped;
        var errors = new List<Exception>();
        try
        {
            // Native systems need no business-stop contract. Optional IDestroyable participants
            // stop here; final IDisposable remains with the single external/provider owner.
            for (var index = _attempted.Count - 1; index >= 0; index--)
            {
                try
                {
                    if (_attempted[index] is IDestroyable participant)
                    {
                        participant.Destroy();
                    }
                }
                catch (Exception error)
                {
                    errors.Add(error);
                }
            }

            _attempted.Clear();
            _entityCount = _world.Size;
        }
        finally
        {
            _executing = false;
        }

        if (errors.Count > 0)
        {
            _stopError = new AggregateException("Arch system business stop failed.", errors);
            throw _stopError;
        }
    }

    /// <inheritdoc />
    public ArchStatisticsSnapshot? GetStatistics()
    {
        CheckThreadAndReentrancy();
        if (_measurements is null)
        {
            return null;
        }

        if (_state == RuntimeState.Ready)
        {
            _entityCount = _world.Size;
        }

        var systems = new ArchSystemStatistics[_systems.Length];
        for (var index = 0; index < _systems.Length; index++)
        {
            var measurement = _measurements[index];
            var type = _systems[index].GetType();
            systems[index] = new ArchSystemStatistics(
                index,
                type.FullName ?? type.Name,
                measurement.Before,
                measurement.Update,
                measurement.After,
                measurement.FailedPhase);
        }

        return new ArchStatisticsSnapshot(_entityCount, _completedFrames, _failedFrames, _lastFrameDuration, systems);
    }

    /// <summary>Validates, deduplicates, and stably orders systems by phase, priority, and registration order.</summary>
    private static ArchSystem[] BuildOrderedSystems(IEnumerable<ArchSystem> systems)
    {
        var validated = new List<ArchSystem>();
        foreach (var system in systems)
        {
            if (system is null)
            {
                throw new ArgumentException("Null system.", nameof(systems));
            }

            if (system is IEcsPhaseSystem phased)
            {
                ValidatePhase(phased.Phase);
            }

            validated.Add(system);
        }

        var ordered = validated
            .OrderBy(static system => GetSystemPhase(system))
            .ThenBy(static system => system is IPrioritized priority ? priority.Priority : 0)
            .ToArray();

        if (ordered.Distinct(ReferenceEqualityComparer.Instance).Take(ordered.Length + 1).Count() != ordered.Length)
        {
            throw new ArgumentException("Each top-level system instance must be registered once.", nameof(systems));
        }

        return ordered;
    }

    /// <summary>Builds contiguous phase slices over the already phase-sorted system array.</summary>
    private static PhaseSlice[] BuildPhaseSlices(ArchSystem[] orderedSystems, IEcsPhaseSystem?[] phaseSystems)
    {
        var slices = new PhaseSlice[PhaseCount];
        var cursor = 0;

        for (var phaseIndex = 0; phaseIndex < PhaseCount; phaseIndex++)
        {
            var start = cursor;
            while (cursor < orderedSystems.Length && (int)GetSystemPhase(orderedSystems[cursor]) == phaseIndex)
            {
                phaseSystems[cursor] = orderedSystems[cursor] as IEcsPhaseSystem;
                cursor++;
            }

            slices[phaseIndex] = new PhaseSlice(start, cursor - start);
        }

        return slices;
    }

    /// <summary>Resolves the effective execution phase for a system, defaulting to Simulation.</summary>
    private static EcsUpdatePhase GetSystemPhase(ArchSystem system) =>
        system is IEcsPhaseSystem phased ? phased.Phase : EcsUpdatePhase.Simulation;

    /// <summary>Validates that a phase enum value is within the defined <see cref="EcsUpdatePhase" /> range.</summary>
    private static void ValidatePhase(EcsUpdatePhase phase)
    {
        if (phase is < EcsUpdatePhase.Input or > EcsUpdatePhase.Presentation)
        {
            throw new ArgumentOutOfRangeException(nameof(phase), phase, "Unknown ECS update phase.");
        }
    }

    /// <summary>Validates that the frame delta time is finite and non-negative.</summary>
    private static void ValidateDeltaTime(float deltaTime)
    {
        if (!float.IsFinite(deltaTime) || deltaTime < 0f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deltaTime),
                deltaTime,
                "Delta time must be finite and non-negative.");
        }
    }

    /// <summary>Records end-of-frame elapsed duration and entity count when statistics are enabled.</summary>
    private void CompleteFrameMeasurement(long started)
    {
        if (_measurements is not null)
        {
            _lastFrameDuration = Stopwatch.GetElapsedTime(started);
            _entityCount = _world.Size;
        }
    }

    /// <summary>Runs all five phases in ascending order, flushing pending commands at each phase boundary.</summary>
    private void ExecuteAllPhases(float deltaTime)
    {
        for (var phaseIndex = 0; phaseIndex < PhaseCount; phaseIndex++)
        {
            var slice = _phaseSlices[phaseIndex];
            if (slice.Length > 0)
            {
                var filterPaused = _isPaused && !_phaseRunWhilePaused[phaseIndex];
                RunPhase(slice, ArchUpdatePhase.BeforeUpdate, deltaTime, filterPaused);
                RunPhase(slice, ArchUpdatePhase.Update, deltaTime, filterPaused);
                RunPhase(slice, ArchUpdatePhase.AfterUpdate, deltaTime, filterPaused);
            }

            if (!_commandBuffer.IsEmpty)
            {
                _commandBuffer.Playback(_world);
            }
        }
    }

    /// <summary>Runs one native callback stage over every active system within a phase slice.</summary>
    private void RunPhase(PhaseSlice slice, ArchUpdatePhase phase, float deltaTime, bool filterPaused)
    {
        var end = slice.Start + slice.Length;
        for (var index = slice.Start; index < end; index++)
        {
            if (filterPaused && _phaseSystems[index]?.RunWhilePaused != true)
            {
                continue;
            }

            InvokeSystemPhase(index, phase, deltaTime);
        }
    }

    /// <summary>Invokes one native callback on a single system, recording timing when statistics are enabled.</summary>
    private void InvokeSystemPhase(int index, ArchUpdatePhase phase, float deltaTime)
    {
        var started = _measurements is null ? 0 : Stopwatch.GetTimestamp();
        try
        {
            switch (phase)
            {
                case ArchUpdatePhase.BeforeUpdate:
                    _systems[index].BeforeUpdate(in deltaTime);
                    break;
                case ArchUpdatePhase.Update:
                    _systems[index].Update(in deltaTime);
                    break;
                case ArchUpdatePhase.AfterUpdate:
                    _systems[index].AfterUpdate(in deltaTime);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(phase));
            }
        }
        catch
        {
            if (_measurements is { } measurements)
            {
                measurements[index].FailedPhase = phase;
            }

            throw;
        }
        finally
        {
            if (_measurements is not null)
            {
                RecordMeasurement(index, phase, Stopwatch.GetElapsedTime(started));
            }
        }
    }

    /// <summary>Stores elapsed duration for a single native callback stage.</summary>
    private void RecordMeasurement(int index, ArchUpdatePhase phase, TimeSpan elapsed)
    {
        switch (phase)
        {
            case ArchUpdatePhase.BeforeUpdate:
                _measurements![index].Before = elapsed;
                break;
            case ArchUpdatePhase.Update:
                _measurements![index].Update = elapsed;
                break;
            case ArchUpdatePhase.AfterUpdate:
                _measurements![index].After = elapsed;
                break;
        }
    }

    /// <summary>Rejects cross-thread access after initialization has captured the owning host thread.</summary>
    private void CheckOwnerThread()
    {
        if (_ownerThread != 0 && _ownerThread != Environment.CurrentManagedThreadId)
        {
            throw new InvalidOperationException("Arch runtime access requires its owning host thread.");
        }
    }

    /// <summary>Rejects cross-thread or callback reentry that would invalidate the native lifecycle and snapshot.</summary>
    private void CheckThreadAndReentrancy()
    {
        if (_executing || (_ownerThread != 0 && _ownerThread != Environment.CurrentManagedThreadId))
        {
            throw new InvalidOperationException("Arch runtime access requires its idle owning host thread.");
        }
    }

    /// <summary>The one-way business lifetime; final resource ownership is external.</summary>
    private enum RuntimeState
    {
        Created,
        Ready,
        Failed,
        Stopped,
    }

    /// <summary>Contiguous slice of phase-sorted systems inside the flat runtime array.</summary>
    /// <param name="Start">Start index in the runtime system array.</param>
    /// <param name="Length">Number of systems assigned to the phase.</param>
    [StructLayout(LayoutKind.Auto)]
    private readonly record struct PhaseSlice(int Start, int Length);

    /// <summary>Reusable mutable storage; immutable public objects are allocated only when a snapshot is requested.</summary>
    [StructLayout(LayoutKind.Auto)]
    private struct Measurement
    {
        /// <summary>Pre-update elapsed time; <see langword="null" /> means not invoked.</summary>
        public TimeSpan? Before;

        /// <summary>Update elapsed time; <see langword="null" /> means not invoked.</summary>
        public TimeSpan? Update;

        /// <summary>Post-update elapsed time; <see langword="null" /> means not invoked.</summary>
        public TimeSpan? After;

        /// <summary>The failed phase, if any.</summary>
        public ArchUpdatePhase? FailedPhase;
    }
}
