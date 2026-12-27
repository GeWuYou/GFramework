// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Ecs.Arch;

/// <summary>
///     Opt-in metadata interface that assigns a top-level Arch system to an <see cref="EcsUpdatePhase" />
///     and declares whether it continues executing while <see cref="ArchRuntime.IsPaused" /> is <see langword="true" />.
/// </summary>
public interface IEcsPhaseSystem
{
    /// <summary>
    ///     Gets the execution phase in which this system runs.
    /// </summary>
    EcsUpdatePhase Phase
    {
        get;
    }

    /// <summary>
    ///     Gets a value indicating whether this system continues executing while <see cref="ArchRuntime.IsPaused" /> is
    ///     <see langword="true" />.
    /// </summary>
    bool RunWhilePaused => false;
}
