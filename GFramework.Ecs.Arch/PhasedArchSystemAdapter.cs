// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Arch.Core;

namespace GFramework.Ecs.Arch;

/// <summary>
///     Arch system adapter that participates in <see cref="EcsUpdatePhase" /> scheduling and pause gating.
/// </summary>
/// <typeparam name="T">The system update payload type (typically <see cref="float" /> for delta time).</typeparam>
/// <param name="world">The composition-root owned world.</param>
/// <param name="phase">The execution phase in which this system runs.</param>
/// <param name="runWhilePaused">
///     <see langword="true" /> to keep executing this system while <see cref="ArchRuntime.IsPaused" /> is
///     <see langword="true" />; otherwise <see langword="false" />.
/// </param>
public abstract class PhasedArchSystemAdapter<T>(
    World world,
    EcsUpdatePhase phase = EcsUpdatePhase.Simulation,
    bool runWhilePaused = false) : ArchSystemAdapter<T>(world), IEcsPhaseSystem
{
    /// <inheritdoc />
    public virtual EcsUpdatePhase Phase
    {
        get;
    } = ValidatePhase(phase);

    /// <inheritdoc />
    public virtual bool RunWhilePaused
    {
        get;
    } = runWhilePaused;

    /// <summary>
    ///     Validates that the supplied phase is a defined <see cref="EcsUpdatePhase" /> member.
    /// </summary>
    /// <param name="phase">The phase value to validate.</param>
    /// <returns>The validated phase value.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="phase" /> is not a defined phase.</exception>
    private static EcsUpdatePhase ValidatePhase(EcsUpdatePhase phase)
    {
        if (phase is < EcsUpdatePhase.Input or > EcsUpdatePhase.Presentation)
        {
            throw new ArgumentOutOfRangeException(nameof(phase), phase, "Unknown ECS update phase.");
        }

        return phase;
    }
}
