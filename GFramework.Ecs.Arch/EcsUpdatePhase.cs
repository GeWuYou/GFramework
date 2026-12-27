// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Ecs.Arch;

/// <summary>
///     Defines the ordered execution phases for top-level systems driven by <see cref="ArchRuntime" />.
/// </summary>
public enum EcsUpdatePhase
{
    /// <summary>
    ///     Input sampling and command translation phase.
    /// </summary>
    Input = 0,

    /// <summary>
    ///     Pre-simulation preparation phase.
    /// </summary>
    PreSimulation = 1,

    /// <summary>
    ///     Core gameplay simulation phase (default for systems not implementing <see cref="IEcsPhaseSystem" />).
    /// </summary>
    Simulation = 2,

    /// <summary>
    ///     Post-simulation reconciliation and state synchronization phase.
    /// </summary>
    PostSimulation = 3,

    /// <summary>
    ///     Presentation, rendering bridge, camera, and UI synchronization phase.
    /// </summary>
    Presentation = 4,
}
