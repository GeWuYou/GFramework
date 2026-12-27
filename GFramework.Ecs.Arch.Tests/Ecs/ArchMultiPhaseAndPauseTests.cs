// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;
using Arch.Core;
using Arch.System;
using GFramework.Core.Abstractions.Bases;
using GFramework.Ecs.Arch.Abstractions;

namespace GFramework.Ecs.Arch.Tests.Ecs;

/// <summary>
///     Verifies multi-phase scheduling, phase-boundary command playback, and pause gating in <see cref="ArchRuntime" />.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ArchMultiPhaseAndPauseTests
{
    /// <summary>
    ///     Verifies that all five <see cref="EcsUpdatePhase" /> groups run in ascending order, with each phase completing
    ///     BeforeUpdate, Update, and AfterUpdate before the next phase begins, and default systems landing in Simulation.
    /// </summary>
    [Test]
    public void Update_ExecutesAllPhasesInOrderWithPriorityAndRegistrationStability()
    {
        using var world = World.Create();
        var log = new List<string>();
        using var presentation = new PhasedProbe(world, log, "pres", EcsUpdatePhase.Presentation, priority: 0);
        using var defaultSimSecond = new UnphasedProbe(world, log, "sim-default-b", priority: 0);
        using var simHighPriority = new PhasedProbe(world, log, "sim-early", EcsUpdatePhase.Simulation, priority: -5);
        using var defaultSimFirst = new UnphasedProbe(world, log, "sim-default-a", priority: 0);
        using var postSim = new PhasedProbe(world, log, "post", EcsUpdatePhase.PostSimulation, priority: 0);
        using var input = new PhasedProbe(world, log, "input", EcsUpdatePhase.Input, priority: 0);
        using var preSim = new PhasedProbe(world, log, "pre", EcsUpdatePhase.PreSimulation, priority: 0);

        var runtime = new ArchRuntime(
            world,
            [presentation, defaultSimSecond, simHighPriority, defaultSimFirst, postSim, input, preSim]);
        runtime.Initialize();
        log.Clear();

        runtime.Update(0.016f);
        runtime.Stop();

        var expected = new[]
        {
            "input:before", "input:update", "input:after",
            "pre:before", "pre:update", "pre:after",
            "sim-early:before", "sim-default-b:before", "sim-default-a:before",
            "sim-early:update", "sim-default-b:update", "sim-default-a:update",
            "sim-early:after", "sim-default-b:after", "sim-default-a:after",
            "post:before", "post:update", "post:after",
            "pres:before", "pres:update", "pres:after",
        };
        Assert.That(log, Is.EqualTo(expected));
    }

    /// <summary>
    ///     Verifies that commands recorded into <see cref="ArchRuntime.CommandBuffer" /> during an earlier phase are played
    ///     back at the phase boundary and immediately visible to later phases in the same frame.
    /// </summary>
    [Test]
    public void Update_FlushesCommandBufferAtPhaseBoundaries()
    {
        using var world = World.Create();
        var buffer = new ArchCommandBuffer();
        var observedInSimulation = 0;

        using var spawner = new ActionPhasedSystem(
            world,
            EcsUpdatePhase.Input,
            runWhilePaused: false,
            onUpdate: () => buffer.Create(new TagValue(7)));
        using var consumer = new ActionPhasedSystem(
            world,
            EcsUpdatePhase.Simulation,
            runWhilePaused: false,
            onUpdate: () =>
            {
                var query = new QueryDescription().WithAll<TagValue>();
                world.Query(in query, (ref TagValue tag) => observedInSimulation += tag.Value);
            });

        var runtime = new ArchRuntime(world, [consumer, spawner], commandBuffer: buffer);
        runtime.Initialize();
        runtime.Update(0.016f);
        runtime.Stop();

        Assert.Multiple(() =>
        {
            Assert.That(observedInSimulation, Is.EqualTo(7));
            Assert.That(world.Size, Is.EqualTo(1));
            Assert.That(runtime.CommandBuffer.IsEmpty, Is.True);
        });
    }

    /// <summary>
    ///     Verifies manual <see cref="ArchRuntime.FlushCommandBuffer" /> execution and thread/failure guards.
    /// </summary>
    [Test]
    public void FlushCommandBuffer_AppliesPendingCommandsAndEnforcesOwningThread()
    {
        using var world = World.Create();
        var runtime = new ArchRuntime(world, []);
        runtime.Initialize();

        runtime.CommandBuffer.Create(new TagValue(42));
        runtime.FlushCommandBuffer();

        Assert.Multiple(() =>
        {
            Assert.That(world.Size, Is.EqualTo(1));
            Assert.That(runtime.CommandBuffer.IsEmpty, Is.True);
        });

        Task.Run(() => Assert.Throws<InvalidOperationException>(() => runtime.FlushCommandBuffer()))
            .GetAwaiter()
            .GetResult();
        runtime.Stop();
    }

    /// <summary>
    ///     Verifies pause gating skips non-exempt systems while running both per-system and phase-level
    ///     <c>RunWhilePaused</c> opt-ins, and resumes all systems after <see cref="ArchRuntime.Resume" />.
    /// </summary>
    [Test]
    public void PauseGating_SkipsSimulationWhileRunningOptedInSystemsAndPhases()
    {
        using var world = World.Create();
        var log = new List<string>();
        using var input = new PhasedProbe(world, log, "input", EcsUpdatePhase.Input, priority: 0, runWhilePaused: true);
        using var sim = new PhasedProbe(world, log, "sim", EcsUpdatePhase.Simulation, priority: 0, runWhilePaused: false);
        using var pres = new PhasedProbe(world, log, "pres", EcsUpdatePhase.Presentation, priority: 0, runWhilePaused: false);

        var runtime = new ArchRuntime(world, [input, sim, pres], new ArchOptions { EnableStatistics = true });
        runtime.SetPhaseRunWhilePaused(EcsUpdatePhase.Presentation, runWhilePaused: true);
        Assert.That(runtime.GetPhaseRunWhilePaused(EcsUpdatePhase.Presentation), Is.True);
        Assert.That(runtime.GetPhaseRunWhilePaused(EcsUpdatePhase.Simulation), Is.False);

        runtime.Initialize();
        runtime.Pause();
        Assert.That(runtime.IsPaused, Is.True);

        runtime.Update(0.016f);
        var pausedStats = runtime.GetStatistics()!;

        Assert.Multiple(() =>
        {
            Assert.That(log, Is.EqualTo(
            [
                "input:before", "input:update", "input:after",
                "pres:before", "pres:update", "pres:after",
            ]));
            Assert.That(pausedStats.Systems[0].Completed, Is.True);
            Assert.That(pausedStats.Systems[1].UpdateDuration, Is.Null);
            Assert.That(pausedStats.Systems[2].Completed, Is.True);
        });

        log.Clear();
        runtime.Resume();
        Assert.That(runtime.IsPaused, Is.False);
        runtime.Update(0.016f);
        runtime.Stop();

        Assert.That(log, Does.Contain("sim:update"));
    }

    /// <summary>
    ///     Verifies an Input-phase system can pause the runtime during its own update so Simulation skips in the same frame.
    /// </summary>
    [Test]
    public void PauseTriggeredDuringInputPhase_SkipsSimulationInSameFrame()
    {
        using var world = World.Create();
        var simTicks = 0;
        ArchRuntime? runtime = null;

        using var pauseInput = new ActionPhasedSystem(
            world,
            EcsUpdatePhase.Input,
            runWhilePaused: true,
            onUpdate: () => runtime!.Pause());
        using var sim = new ActionPhasedSystem(
            world,
            EcsUpdatePhase.Simulation,
            runWhilePaused: false,
            onUpdate: () => simTicks++);

        runtime = new ArchRuntime(world, [pauseInput, sim]);
        runtime.Initialize();
        runtime.Update(0.016f);
        runtime.Stop();

        Assert.Multiple(() =>
        {
            Assert.That(runtime.IsPaused, Is.True);
            Assert.That(simTicks, Is.Zero);
        });
    }

    /// <summary>
    ///     Verifies undefined <see cref="EcsUpdatePhase" /> values and cross-thread pause mutations are rejected.
    /// </summary>
    [Test]
    public void InvalidPhaseAndCrossThreadPauseAccess_AreRejected()
    {
        using var world = World.Create();
        var invalidPhase = (EcsUpdatePhase)99;

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new ActionPhasedSystem(world, invalidPhase, runWhilePaused: false, static () => { }));

        using var badSystem = new InvalidPhaseProbe(world, invalidPhase);
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = new ArchRuntime(world, [badSystem]));

        var runtime = new ArchRuntime(world, []);
        Assert.Throws<ArgumentOutOfRangeException>(() => runtime.SetPhaseRunWhilePaused(invalidPhase, runWhilePaused: true));
        Assert.Throws<ArgumentOutOfRangeException>(() => runtime.GetPhaseRunWhilePaused(invalidPhase));

        runtime.Initialize();
        Task.Run(() =>
        {
            Assert.Throws<InvalidOperationException>(() => runtime.Pause());
            Assert.Throws<InvalidOperationException>(() => runtime.SetPhaseRunWhilePaused(EcsUpdatePhase.Input, runWhilePaused: true));
        }).GetAwaiter().GetResult();
        runtime.Stop();
    }

    /// <summary>Simple value component used for command buffer visibility checks.</summary>
    /// <param name="value">Stored integer value.</param>
    [StructLayout(LayoutKind.Auto)]
    private struct TagValue(int value)
    {
        /// <summary>Gets or sets the stored integer value.</summary>
        public int Value
        {
            get; set;
        } = value;
    }

    /// <summary>Phased system probe recording callback order.</summary>
    /// <param name="world">Owned world.</param>
    /// <param name="log">Shared invocation log.</param>
    /// <param name="name">Probe label.</param>
    /// <param name="phase">Scheduled phase.</param>
    /// <param name="priority">Execution priority within the phase.</param>
    /// <param name="runWhilePaused">Whether the probe runs while paused.</param>
    private sealed class PhasedProbe(
        World world,
        List<string> log,
        string name,
        EcsUpdatePhase phase,
        int priority,
        bool runWhilePaused = false)
        : PhasedArchSystemAdapter<float>(world, phase, runWhilePaused), IPrioritized
    {
        /// <inheritdoc />
        public int Priority => priority;

        /// <inheritdoc />
        protected override void OnBeforeUpdate(in float t) => log.Add(name + ":before");

        /// <inheritdoc />
        protected override void OnUpdate(in float t) => log.Add(name + ":update");

        /// <inheritdoc />
        protected override void OnAfterUpdate(in float t) => log.Add(name + ":after");
    }

    /// <summary>Unphased native system probe used to verify default Simulation scheduling.</summary>
    /// <param name="world">Owned world.</param>
    /// <param name="log">Shared invocation log.</param>
    /// <param name="name">Probe label.</param>
    /// <param name="priority">Execution priority.</param>
    private sealed class UnphasedProbe(World world, List<string> log, string name, int priority)
        : BaseSystem<World, float>(world), IPrioritized
    {
        /// <inheritdoc />
        public int Priority => priority;

        /// <inheritdoc />
        public override void BeforeUpdate(in float t) => log.Add(name + ":before");

        /// <inheritdoc />
        public override void Update(in float t) => log.Add(name + ":update");

        /// <inheritdoc />
        public override void AfterUpdate(in float t) => log.Add(name + ":after");
    }

    /// <summary>Phased system running a caller-supplied delegate during Update.</summary>
    /// <param name="world">Owned world.</param>
    /// <param name="phase">Execution phase.</param>
    /// <param name="runWhilePaused">Pause opt-in flag.</param>
    /// <param name="onUpdate">Delegate invoked on Update.</param>
    private sealed class ActionPhasedSystem(
        World world,
        EcsUpdatePhase phase,
        bool runWhilePaused,
        Action onUpdate)
        : PhasedArchSystemAdapter<float>(world, phase, runWhilePaused)
    {
        /// <inheritdoc />
        protected override void OnUpdate(in float t) => onUpdate();
    }

    /// <summary>Native system reporting an invalid <see cref="EcsUpdatePhase" /> to verify validation.</summary>
    /// <param name="world">Owned world.</param>
    /// <param name="phase">Invalid phase value to report.</param>
    private sealed class InvalidPhaseProbe(World world, EcsUpdatePhase phase)
        : BaseSystem<World, float>(world), IEcsPhaseSystem
    {
        /// <inheritdoc />
        public EcsUpdatePhase Phase => phase;
    }
}
