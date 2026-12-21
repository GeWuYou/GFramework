// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine;
using GFramework.Core.Coroutine.Extensions;
using GFramework.Core.Coroutine.Instructions;
using GFramework.Godot.Coroutine;
using Godot;

namespace GodotIntegration;

public partial class DemoRoot
{
    /// <summary>Owns the native probe's nodes, task handles and observable cleanup state.</summary>
    private sealed class CoroutineSmokeProbe
    {
        /// <summary>The node whose scope owns the parent, descendants and physics tasks.</summary>
        public Node Owner { get; } = new() { Name = "CoroutineLifetimeProbe" };
        /// <summary>A separate lifetime used to cancel blocked wrappers.</summary>
        public Node SecondaryOwner { get; } = new() { Name = "CoroutineSecondaryProbe" };
        /// <summary>The external cancellation used while physics is paused.</summary>
        public CancellationTokenSource PausedCancellation { get; } = new();
        /// <summary>Every explicitly started task, retained for failure-path cleanup.</summary>
        public List<CoroutineHandle> Handles { get; } = [];
        /// <summary>The node-owned parent flow.</summary>
        public CoroutineHandle Parent
        {
            get; set;
        }
        /// <summary>The independently started node-bound wrapper.</summary>
        public CoroutineHandle Wrapper
        {
            get; set;
        }
        /// <summary>The node-bound wrapper produced inside a context factory.</summary>
        public CoroutineHandle FactoryWrapper
        {
            get; set;
        }
        /// <summary>The scene-pausable physics task.</summary>
        public CoroutineHandle GamePhysics
        {
            get; set;
        }
        /// <summary>The ignore-pause task after it switches into physics.</summary>
        public CoroutineHandle UiPhysics
        {
            get; set;
        }
        /// <summary>Whether the parent's actual iterator finally block ran.</summary>
        public bool ParentDisposed
        {
            get; set;
        }
        /// <summary>Whether the owned child's actual iterator finally block ran.</summary>
        public bool ChildDisposed
        {
            get; set;
        }
        /// <summary>Whether the direct wrapper released its underlying iterator.</summary>
        public bool WrapperDisposed
        {
            get; set;
        }
        /// <summary>Whether the factory-returned wrapper released its underlying iterator.</summary>
        public bool FactoryWrapperDisposed
        {
            get; set;
        }
        /// <summary>Game physics steps observed after the initial yield.</summary>
        public int GamePhysicsSteps
        {
            get; set;
        }
        /// <summary>Ignore-pause physics steps observed after the initial yield.</summary>
        public int UiPhysicsSteps
        {
            get; set;
        }
        /// <summary>Scope and child starts whose additional node lifetime must cancel their blocked waits.</summary>
        public List<CoroutineHandle> IntrinsicHandles { get; } = [];
        /// <summary>Actual iterator finally blocks executed by those intrinsic lifetime cancellations.</summary>
        public int IntrinsicDisposed
        {
            get; set;
        }
        /// <summary>Success continuations that must never run after their bound node exits.</summary>
        public int IntrinsicContinuations
        {
            get; set;
        }
    }

    /// <summary>Exposes a typed custom signal for exercising pooled signal ValueTask waits in native Godot.</summary>
    private sealed partial class SignalSmokeProbeNode : Node
    {
        /// <summary>Emitted with an integer status code and string payload label.</summary>
        /// <param name="code">Numeric payload value.</param>
        /// <param name="label">Text payload value.</param>
        [Signal]
        public delegate void PayloadEmittedEventHandler(int code, string label);
    }

    /// <summary>Checks native stage transitions, paused physics, nested ownership and iterator cleanup.</summary>
    private async Task VerifyCoroutineRuntimeAsync()
    {
        Timing.Prewarm();
        var probe = new CoroutineSmokeProbe();
        AddChild(probe.Owner);
        AddChild(probe.SecondaryOwner);
        var wasPaused = GetTree().Paused;
        try
        {
            await VerifyCoroutineStageSwitchesAsync(probe).ConfigureAwait(true);
            StartCoroutineOwnershipProbe(probe);
            StartCoroutineIntrinsicLifetimeProbe(probe);
            await VerifyPausedCoroutineCleanupAsync(probe).ConfigureAwait(true);
            await VerifyCoroutineOwnerExitAsync(probe).ConfigureAwait(true);
            await VerifyCoroutineAsyncAndSignalRuntimeAsync().ConfigureAwait(true);
            GD.Print("GFRAMEWORK_SMOKE_CHECKS coroutine-stages,pause,ownership,finally: PASS");
        }
        finally
        {
            GetTree().Paused = wasPaused;
            CleanupCoroutineProbe(probe);
        }
    }

    /// <summary>Exercises pooled ValueTask frame/delay waits, deferred idle sampling, pooled signals, cancellations, tree exit, and group time scale in live Godot.</summary>
    private async Task VerifyCoroutineAsyncAndSignalRuntimeAsync()
    {
        var button = new Button { Name = "SignalSmokeButton" };
        var signalProbe = new SignalSmokeProbeNode { Name = "SignalSmokeProbe" };
        AddChild(button);
        AddChild(signalProbe);
        var wasPaused = GetTree().Paused;
        try
        {
            // VerifyCoroutineOwnerExitAsync runs while paused; start this probe in unpaused gameplay state.
            GetTree().Paused = false;
            await VerifyAsyncFrameAndDelayWaitersAsync().ConfigureAwait(true);
            await VerifyPooledSignalsAndCancellationsAsync(button, signalProbe).ConfigureAwait(true);
            await VerifyGroupTimeScaleInGodotAsync(button).ConfigureAwait(true);
            await VerifySignalTreeExitCancellationAsync(signalProbe).ConfigureAwait(true);
            GD.Print("GFRAMEWORK_SMOKE_CHECKS coroutine-async-signal-valuetask: PASS");
        }
        finally
        {
            GetTree().Paused = wasPaused;
            if (GodotObject.IsInstanceValid(button) && !button.IsQueuedForDeletion())
                button.QueueFree();
            if (GodotObject.IsInstanceValid(signalProbe) && !signalProbe.IsQueuedForDeletion())
                signalProbe.QueueFree();
        }
    }

    /// <summary>Checks pooled ValueTask frame/delay waits, pause isolation, and idle Deferred realtime sampling.</summary>
    private async Task VerifyAsyncFrameAndDelayWaitersAsync()
    {
        var none = global::System.Threading.CancellationToken.None;
        await Timing.WaitNextFrameAsync(Segment.Process, none).ConfigureAwait(true);
        await Timing.WaitFramesAsync(2, Segment.Process, none).ConfigureAwait(true);
        await Timing.DelayAsync(0.05, Segment.Process, realtime: false, none).ConfigureAwait(true);

        GetTree().Paused = true;
        var pausedProcessFrame = Timing.WaitNextFrameAsync(Segment.Process, none);
        await Timing.DelayAsync(0.04, Segment.ProcessIgnorePause, realtime: true, none).ConfigureAwait(true);
        Require(!pausedProcessFrame.IsCompleted, "game Process WaitNextFrameAsync completed while scene-paused");
        GetTree().Paused = false;
        await pausedProcessFrame.ConfigureAwait(true);

        await WaitSecondsAsync(0.12).ConfigureAwait(true);
        var deferredStart = Stopwatch.GetTimestamp();
        await Timing.DelayAsync(0.08, Segment.DeferredProcess, realtime: true, none).ConfigureAwait(true);
        var deferredElapsed = Stopwatch.GetElapsedTime(deferredStart).TotalSeconds;
        Require(deferredElapsed >= 0.06,
            string.Create(CultureInfo.InvariantCulture, $"deferred realtime delay finished too early after idle gap ({deferredElapsed:F4}s)"));
    }

    /// <summary>Checks 0-arg native and 2-arg custom signal pooling, main-thread cancellation, and background-thread cancellation.</summary>
    /// <param name="button">Native button emitting 0-arg <see cref="BaseButton.SignalName.Pressed" />.</param>
    /// <param name="signalProbe">Probe node emitting custom 2-arg <see cref="SignalSmokeProbeNode.SignalName.PayloadEmitted" />.</param>
    private static async Task VerifyPooledSignalsAndCancellationsAsync(Button button, SignalSmokeProbeNode signalProbe)
    {
        var none = global::System.Threading.CancellationToken.None;
        for (var round = 0; round < 3; round++)
        {
            var pressedTask = button.WaitForSignalAsync(BaseButton.SignalName.Pressed, none);
            button.EmitSignal(BaseButton.SignalName.Pressed);
            var pressedArgs = await pressedTask.ConfigureAwait(true);
            Require(pressedArgs.Length == 0, "0-arg native Button.Pressed signal returned unexpected arguments");

            var payloadTask = signalProbe.WaitForSignalAsync(SignalSmokeProbeNode.SignalName.PayloadEmitted, none);
            signalProbe.EmitSignal(SignalSmokeProbeNode.SignalName.PayloadEmitted, 42 + round, "ok");
            var payloadArgs = await payloadTask.ConfigureAwait(true);
            Require(payloadArgs.Length == 2
                    && payloadArgs[0].AsInt32() == 42 + round
                    && string.Equals(payloadArgs[1].AsString(), "ok", StringComparison.Ordinal),
                "custom PayloadEmitted signal returned unexpected payload");
        }

        using (var mainCts = new CancellationTokenSource())
        {
            var canceledWait = signalProbe.WaitForSignalAsync(SignalSmokeProbeNode.SignalName.PayloadEmitted, mainCts.Token);
            await mainCts.CancelAsync().ConfigureAwait(true);
            await ExpectCanceledAsync(canceledWait, "main-thread signal wait was not cancelled").ConfigureAwait(true);
            signalProbe.EmitSignal(SignalSmokeProbeNode.SignalName.PayloadEmitted, 99, "after-main-cancel");

            var recovered = signalProbe.WaitForSignalAsync(SignalSmokeProbeNode.SignalName.PayloadEmitted, none);
            signalProbe.EmitSignal(SignalSmokeProbeNode.SignalName.PayloadEmitted, 7, "recovered");
            var recoveredArgs = await recovered.ConfigureAwait(true);
            Require(recoveredArgs.Length == 2 && recoveredArgs[0].AsInt32() == 7,
                "pooled signal wait failed to recover after main-thread cancellation");
        }

        using var bgCts = new CancellationTokenSource();
        var bgWait = signalProbe.WaitForSignalAsync(SignalSmokeProbeNode.SignalName.PayloadEmitted, bgCts.Token);
        await Task.Run(() => bgCts.CancelAsync(), none).ConfigureAwait(true);
        await ExpectCanceledAsync(bgWait, "background-thread signal wait was not cancelled").ConfigureAwait(true);
        signalProbe.EmitSignal(SignalSmokeProbeNode.SignalName.PayloadEmitted, 100, "after-bg-cancel");

        var afterBg = signalProbe.WaitForSignalAsync(SignalSmokeProbeNode.SignalName.PayloadEmitted, none);
        signalProbe.EmitSignal(SignalSmokeProbeNode.SignalName.PayloadEmitted, 8, "clean");
        var afterBgArgs = await afterBg.ConfigureAwait(true);
        Require(afterBgArgs.Length == 2 && afterBgArgs[0].AsInt32() == 8,
            "signal wait failed after background-thread cancellation");
    }

    /// <summary>Checks live group time-scale freezing (<c>0.0</c>) and restoration (<c>1.0</c>).</summary>
    /// <param name="scopeOwner">Live node owning the scoped grouped coroutine.</param>
    private async Task VerifyGroupTimeScaleInGodotAsync(Node scopeOwner)
    {
        const string smokeGroup = "smoke-group-timescale";
        var groupDone = false;
        using var groupScope = scopeOwner.CreateCoroutineScope();
        Timing.SetGroupTimeScale(smokeGroup, 0.0);
        try
        {
            var groupedHandle = groupScope.Run(
                DelayedFlag(0.05, () => groupDone = true),
                group: smokeGroup,
                cancellationToken: global::System.Threading.CancellationToken.None);
            await WaitSecondsAsync(0.1).ConfigureAwait(true);
            Require(!groupDone && Timing.TryGetCoroutineSnapshot(groupedHandle, out _),
                "group timeScale 0.0 did not freeze delayed coroutine");
            Timing.ResetGroupTimeScale(smokeGroup);
            await WaitSecondsAsync(0.12).ConfigureAwait(true);
            Require(groupDone && !Timing.TryGetCoroutineSnapshot(groupedHandle, out _),
                "resetting group timeScale to 1.0 did not resume delayed coroutine");
        }
        finally
        {
            Timing.ResetGroupTimeScale(smokeGroup);
        }
    }

    /// <summary>Checks that freeing a node cancels both its tree-exit token and any pending signal wait.</summary>
    /// <param name="signalProbe">Probe node freed to trigger tree exit.</param>
    private async Task VerifySignalTreeExitCancellationAsync(SignalSmokeProbeNode signalProbe)
    {
        var exitToken = signalProbe.GetTreeExitCancellationToken();
        var exitWait = signalProbe.WaitForSignalAsync(
            SignalSmokeProbeNode.SignalName.PayloadEmitted,
            global::System.Threading.CancellationToken.None);
        signalProbe.QueueFree();
        await WaitFramesAsync(3).ConfigureAwait(true);
        Require(exitToken.IsCancellationRequested, "GetTreeExitCancellationToken was not cancelled on QueueFree");
        await ExpectCanceledAsync(exitWait, "WaitForSignalAsync was not cancelled on QueueFree").ConfigureAwait(true);
    }

    /// <summary>Asserts that awaiting a signal wait raises <see cref="OperationCanceledException" />.</summary>
    /// <param name="wait">The pending signal wait expected to cancel.</param>
    /// <param name="message">Failure message if the wait completes without cancelling.</param>
    private static async Task ExpectCanceledAsync(ValueTask<Variant[]> wait, string message)
    {
        try
        {
            _ = await wait.ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Delays for the specified scaled duration and invokes a completion flag callback.</summary>
    /// <param name="seconds">Scaled delay duration in seconds.</param>
    /// <param name="onDone">Callback executed when the delay expires.</param>
    /// <returns>The delayed coroutine enumerator.</returns>
    private static IEnumerator<IYieldInstruction> DelayedFlag(double seconds, Action onDone)
    {
        yield return new Delay(seconds);
        onDone();
    }

    /// <summary>Uses actual engine callbacks to cross physics, idle dispatch and process in sequence.</summary>
    /// <param name="probe">The isolated native owner and failure-path handle collection.</param>
    private async Task VerifyCoroutineStageSwitchesAsync(CoroutineSmokeProbe probe)
    {
        var order = new List<string>();
        probe.Handles.Add(probe.Owner.RunCoroutine(CoroutineStageFlow(order), tag: "smoke-stage-flow", cancellationToken: global::System.Threading.CancellationToken.None));
        await WaitSecondsAsync(0.15).ConfigureAwait(true);
        Require(order.SequenceEqual(["physics", "deferred", "update"], StringComparer.Ordinal),
            "coroutine did not resume across native physics, deferred and process stages");
    }

    /// <summary>Creates owned descendants, independent node wrappers and physics tasks with different pause policies.</summary>
    /// <param name="probe">The isolated native probe.</param>
    private static void StartCoroutineOwnershipProbe(CoroutineSmokeProbe probe)
    {
        probe.Parent = probe.Owner.RunCoroutine(context => CoroutineParentFlow(context, probe), tag: "smoke-owned-parent", cancellationToken: global::System.Threading.CancellationToken.None);
        probe.Handles.Add(probe.Parent);
        Require(Timing.GetOwnedCoroutineCount(probe.Owner) == 2,
            "node-owned scope did not include the structured descendant");
        probe.Wrapper = Timing.Instance.RunCoroutineOnInstance(
            CoroutineBlockedWait(() => probe.WrapperDisposed = true).CancelWith(probe.SecondaryOwner),
            tag: "smoke-bound-wait", cancellationToken: global::System.Threading.CancellationToken.None);
        probe.Handles.Add(probe.Wrapper);
        probe.FactoryWrapper = probe.Owner.RunCoroutine(_ =>
            CoroutineBlockedWait(() => probe.FactoryWrapperDisposed = true).CancelWith(probe.SecondaryOwner),
            tag: "smoke-factory-bound-wait", cancellationToken: global::System.Threading.CancellationToken.None);
        probe.Handles.Add(probe.FactoryWrapper);
        probe.GamePhysics = probe.Owner.RunCoroutine(
            CoroutinePhysicsCounter(() => probe.GamePhysicsSteps++, switchFromUpdate: false),
            Segment.PhysicsProcess, cancellationToken: probe.PausedCancellation.Token);
        probe.Handles.Add(probe.GamePhysics);
        probe.UiPhysics = probe.Owner.RunCoroutine(
            CoroutinePhysicsCounter(() => probe.UiPhysicsSteps++, switchFromUpdate: true), Segment.ProcessIgnorePause, cancellationToken: global::System.Threading.CancellationToken.None);
        probe.Handles.Add(probe.UiPhysics);
    }

    /// <summary>Starts node-bound waits through raw scopes and child contexts, without Timing's run facades.</summary>
    /// <param name="probe">The native owners and observable disposal state.</param>
    private static void StartCoroutineIntrinsicLifetimeProbe(CoroutineSmokeProbe probe)
    {
        var scope = probe.Owner.CreateCoroutineScope();
        probe.IntrinsicHandles.Add(scope.Run(
            CoroutineBlockedWait(() => probe.IntrinsicDisposed++).CancelWith(probe.SecondaryOwner),
            stage: CoroutineExecutionStage.FixedUpdate, cancellationToken: global::System.Threading.CancellationToken.None));
        probe.IntrinsicHandles.Add(scope.Run(_ =>
            CoroutineBlockedWait(() => probe.IntrinsicDisposed++).CancelWith(probe.SecondaryOwner).CancelWith(probe.Owner),
            stage: CoroutineExecutionStage.FixedUpdate, cancellationToken: global::System.Threading.CancellationToken.None));
        probe.IntrinsicHandles.Add(scope.Run(
            CoroutineBlockedWait(() => probe.IntrinsicDisposed++).CancelWith(probe.SecondaryOwner)
                .Then(() => probe.IntrinsicContinuations++),
            stage: CoroutineExecutionStage.FixedUpdate, cancellationToken: global::System.Threading.CancellationToken.None));
        probe.Handles.Add(probe.Owner.RunCoroutine(context => CoroutineIntrinsicChildFlow(context, probe),
            Segment.PhysicsProcess, cancellationToken: global::System.Threading.CancellationToken.None));
        probe.Handles.AddRange(probe.IntrinsicHandles);
    }

    /// <summary>Separates scene pause, external token cancellation and native node-exit cancellation during long waits.</summary>
    /// <param name="probe">The native probe and its observable counters.</param>
    private async Task VerifyPausedCoroutineCleanupAsync(CoroutineSmokeProbe probe)
    {
        await WaitSecondsAsync(0.1).ConfigureAwait(true);
        GetTree().Paused = true;
        var frozenGameSteps = probe.GamePhysicsSteps;
        var priorUiSteps = probe.UiPhysicsSteps;
        await WaitSecondsAsync(0.12).ConfigureAwait(true);
        Require(probe.GamePhysicsSteps == frozenGameSteps, "game physics coroutine advanced while scene-paused");
        Require(probe.UiPhysicsSteps > priorUiSteps, "ignore-pause coroutine lost its policy after switching to physics");
        await probe.PausedCancellation.CancelAsync().ConfigureAwait(false);
        probe.SecondaryOwner.QueueFree();
        await WaitFramesAsync(3).ConfigureAwait(true);
        Require(!Timing.TryGetCoroutineSnapshot(probe.GamePhysics, out _),
            "external cancellation was not drained while physics was paused");
        Require(probe.WrapperDisposed && !Timing.TryGetCoroutineSnapshot(probe.Wrapper, out _),
            "CancelWith did not cancel a long wait and dispose its underlying iterator");
        Require(probe.FactoryWrapperDisposed && !Timing.TryGetCoroutineSnapshot(probe.FactoryWrapper, out _),
            "a factory-returned CancelWith iterator did not cancel during its long wait");
        Require(probe.IntrinsicDisposed == 6 && probe.IntrinsicContinuations == 0 &&
            probe.IntrinsicHandles.TrueForAll(handle => !Timing.TryGetCoroutineSnapshot(handle, out _)),
            "scope or child starts did not honor CancelWith during a paused long wait");
        GD.Print("GFRAMEWORK_SMOKE_CHECKS coroutine-intrinsic-scope-child-lifetimes: PASS");
    }

    /// <summary>Releases an owner while paused and verifies actual descendant finally execution across stages.</summary>
    /// <param name="probe">The owner and descendant observations.</param>
    private async Task VerifyCoroutineOwnerExitAsync(CoroutineSmokeProbe probe)
    {
        probe.Owner.QueueFree();
        await WaitFramesAsync(3).ConfigureAwait(true);
        Require(probe.ParentDisposed && probe.ChildDisposed,
            "node exit did not dispose the parent and nested child iterators");
        Require(!Timing.TryGetCoroutineSnapshot(probe.Parent, out _) && !Timing.TryGetCoroutineSnapshot(probe.UiPhysics, out _),
            "node exit left an owned task alive in another stage");
    }

    /// <summary>Restores failure-path resources without touching ordinary gameplay nodes or user data.</summary>
    /// <param name="probe">The isolated resources to release.</param>
    private static void CleanupCoroutineProbe(CoroutineSmokeProbe probe)
    {
        foreach (var handle in probe.Handles)
            Timing.KillCoroutine(handle);
        probe.PausedCancellation.Dispose();
        if (GodotObject.IsInstanceValid(probe.Owner) && !probe.Owner.IsQueuedForDeletion())
            probe.Owner.QueueFree();
        if (GodotObject.IsInstanceValid(probe.SecondaryOwner) && !probe.SecondaryOwner.IsQueuedForDeletion())
            probe.SecondaryOwner.QueueFree();
    }

    /// <summary>Resumes only after each requested engine stage has been reached.</summary>
    /// <param name="order">The observed stage order.</param>
    /// <returns>The stage-switching flow.</returns>
    private static IEnumerator<IYieldInstruction> CoroutineStageFlow(List<string> order)
    {
        yield return new SwitchTo(CoroutineExecutionStage.FixedUpdate);
        order.Add("physics");
        yield return new SwitchTo(CoroutineExecutionStage.Deferred);
        order.Add("deferred");
        yield return new SwitchTo(CoroutineExecutionStage.Update);
        order.Add("update");
    }

    /// <summary>Owns a child in a different current stage until its native node exits.</summary>
    /// <param name="context">The parent's explicit child lifetime boundary.</param>
    /// <param name="probe">The disposal observations.</param>
    /// <returns>The parent flow.</returns>
    private static IEnumerator<IYieldInstruction> CoroutineParentFlow(CoroutineContext context, CoroutineSmokeProbe probe)
    {
        try
        {
            context.RunChild(CoroutineBlockedWait(() => probe.ChildDisposed = true), cancellationToken: global::System.Threading.CancellationToken.None);
            yield return new SwitchTo(CoroutineExecutionStage.FixedUpdate);
            yield return new Delay(100);
        }
        finally
        {
            probe.ParentDisposed = true;
        }
    }

    /// <summary>Starts child iterators and factories with node lifetimes while leaving their parent independent.</summary>
    /// <param name="context">The explicit parent-child ownership boundary.</param>
    /// <param name="probe">The native owners and child observations.</param>
    /// <returns>The parent blocked until its ordinary owner exits.</returns>
    private static IEnumerator<IYieldInstruction> CoroutineIntrinsicChildFlow(CoroutineContext context, CoroutineSmokeProbe probe)
    {
        probe.IntrinsicHandles.Add(context.RunChild(
            CoroutineBlockedWait(() => probe.IntrinsicDisposed++).CancelWith(probe.SecondaryOwner), cancellationToken: global::System.Threading.CancellationToken.None));
        probe.IntrinsicHandles.Add(context.RunChild(_ =>
            CoroutineBlockedWait(() => probe.IntrinsicDisposed++).CancelWith(probe.SecondaryOwner).CancelWith(probe.Owner), cancellationToken: global::System.Threading.CancellationToken.None));
        probe.IntrinsicHandles.Add(context.RunChild(
            CoroutineBlockedWait(() => probe.IntrinsicDisposed++).CancelWith(probe.SecondaryOwner)
                .Then(() => probe.IntrinsicContinuations++), cancellationToken: global::System.Threading.CancellationToken.None));
        yield return new Delay(100);
    }

    /// <summary>Exposes whether cancellation actually disposes the user iterator during a long wait.</summary>
    /// <param name="onDisposed">The observable finally callback.</param>
    /// <returns>The blocked iterator.</returns>
    private static IEnumerator<IYieldInstruction> CoroutineBlockedWait(Action onDisposed)
    {
        try
        {
            yield return new Delay(100);
        }
        finally
        {
            onDisposed();
        }
    }

    /// <summary>Counts actual physics resumptions after optionally switching from an ignore-pause Update task.</summary>
    /// <param name="onStep">Records one resumed physics step.</param>
    /// <param name="switchFromUpdate">Whether this task starts in Update.</param>
    /// <returns>The physics counter iterator.</returns>
    private static IEnumerator<IYieldInstruction> CoroutinePhysicsCounter(Action onStep, bool switchFromUpdate)
    {
        if (switchFromUpdate)
            yield return new SwitchTo(CoroutineExecutionStage.FixedUpdate);
        while (true)
        {
            yield return new WaitOneFrame();
            onStep();
        }
    }
}
