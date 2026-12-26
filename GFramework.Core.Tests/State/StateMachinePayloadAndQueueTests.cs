// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.State;
using GFramework.Core.State;
using NUnit.Framework;

namespace GFramework.Core.Tests.State;

/// <summary>
///     Verifies typed transition payloads, explicit self-transitions, re-entrant queued transitions, and cancellable <see cref="StateMachine.StopAsync" />.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class StateMachinePayloadAndQueueTests
{
    /// <summary>
    ///     Verifies synchronous <see cref="IPayloadState{TPayload}" /> and asynchronous <see cref="IAsyncPayloadState{TPayload}" /> states receive strongly typed payloads.
    /// </summary>
    [Test]
    public async Task ChangeToAsync_WithPayload_DeliversToSyncAndAsyncPayloadStates()
    {
        await using var machine = new StateMachine();
        var syncTarget = new SyncPayloadState();
        var asyncTarget = new AsyncPayloadState();
        machine.Register(syncTarget).Register(asyncTarget);

        Assert.That(await machine.ChangeToAsync<SyncPayloadState, TransitionPayload>(new TransitionPayload("intro", 1)), Is.True);
        Assert.That(syncTarget.ReceivedPayload?.Tag, Is.EqualTo("intro"));
        Assert.That(syncTarget.ReceivedPayload?.Value, Is.EqualTo(1));
        Assert.That(syncTarget.LastFrom, Is.Null);

        Assert.That(await machine.ChangeToAsync<AsyncPayloadState, TransitionPayload>(new TransitionPayload("stage", 2)), Is.True);
        Assert.That(asyncTarget.ReceivedPayload?.Tag, Is.EqualTo("stage"));
        Assert.That(asyncTarget.ReceivedPayload?.Value, Is.EqualTo(2));
        Assert.That(asyncTarget.LastFrom, Is.SameAs(syncTarget));
    }

    /// <summary>
    ///     Verifies contravariant payload matching delivers derived payloads to base-payload states without reflection.
    /// </summary>
    [Test]
    public async Task ChangeToAsync_WithDerivedPayload_DeliversToContravariantState()
    {
        await using var machine = new StateMachine();
        var target = new SyncPayloadState();
        machine.Register(target);

        var derived = new ExtendedPayload("boss", 99, "phase-2");
        Assert.That(await machine.ChangeToAsync<SyncPayloadState, ExtendedPayload>(derived), Is.True);
        Assert.That(target.ReceivedPayload, Is.SameAs(derived));
    }

    /// <summary>
    ///     Verifies async payload entry is selected in preference to sync payload entry when a state implements both.
    /// </summary>
    [Test]
    public async Task ChangeToAsync_WhenStateImplementsBothPayloadInterfaces_PrefersAsync()
    {
        await using var machine = new StateMachine();
        var dual = new DualPayloadState();
        machine.Register(dual);

        Assert.That(await machine.ChangeToAsync<DualPayloadState, TransitionPayload>(new TransitionPayload("dual", 7)), Is.True);
        Assert.That(dual.AsyncCalls, Is.EqualTo(1));
        Assert.That(dual.SyncCalls, Is.EqualTo(0));
    }

    /// <summary>
    ///     Verifies mismatched payload types fail before exiting the current state and do not fault the machine.
    /// </summary>
    [Test]
    public async Task ChangeToAsync_WithUnsupportedPayloadType_ThrowsWithoutExitingOrFaulting()
    {
        await using var machine = new StateMachine();
        var initial = new PlainState();
        var syncTarget = new SyncPayloadState();
        machine.Register(initial).Register(syncTarget);
        await machine.ChangeToAsync<PlainState>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => machine.ChangeToAsync<SyncPayloadState, int>(42));
        Assert.That(machine.Fault, Is.Null);
        Assert.That(machine.Current, Is.SameAs(initial));
        Assert.That(initial.ExitCount, Is.EqualTo(0));
    }

    /// <summary>
    ///     Verifies a hierarchical leaf state receives a typed payload while its newly entered ancestor runs standard entry.
    /// </summary>
    [Test]
    public async Task ChangeToAsync_HierarchicalTargetWithPayload_EntersParentNormallyAndLeafWithPayload()
    {
        var log = new List<string>();
        await using var machine = new StateMachine();
        var parent = new PayloadParentState(log);
        var child = new PayloadChildState(log);
        machine.Register(parent).Register(child);

        Assert.That(
            await machine.ChangeToAsync<PayloadChildState, TransitionPayload>(new TransitionPayload("quest", 5)),
            Is.True);
        Assert.That(log, Is.EqualTo(["enter:Parent", "enter-payload:Child:quest:5"]));
        Assert.That(machine.IsInState<PayloadParentState>(), Is.True);
        Assert.That(machine.IsInState<PayloadChildState>(), Is.True);
    }

    /// <summary>
    ///     Verifies transitioning with a payload from an active child to its already-active parent exits the child,
    ///     honors parent guards, delivers the payload to the parent, and leaves the active hierarchy as <c>[Parent]</c>.
    /// </summary>
    [Test]
    public async Task ChangeToAsync_ChildToActiveParentWithPayload_ExitsChildAndDeliversPayloadToParent()
    {
        var log = new List<string>();
        await using var machine = new StateMachine();
        var parent = new PayloadCapableParentState(log);
        var child = new ChildOfPayloadCapableParentState(log);
        machine.Register(parent).Register(child);

        Assert.That(await machine.ChangeToAsync<ChildOfPayloadCapableParentState>(), Is.True);
        log.Clear();

        parent.AllowTransition = false;
        Assert.That(
            await machine.ChangeToAsync<PayloadCapableParentState, TransitionPayload>(
                new TransitionPayload("blocked", 0)),
            Is.False);
        Assert.That(log, Is.Empty);
        Assert.That(machine.ActiveStateHierarchy, Is.EqualTo(new IState[] { parent, child }));

        parent.AllowTransition = true;
        var payload = new TransitionPayload("recover", 12);
        Assert.That(await machine.ChangeToAsync<PayloadCapableParentState, TransitionPayload>(payload), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(log, Is.EqualTo(["exit:Child", "exit:Parent", "enter-payload:Parent:recover:12"]));
            Assert.That(parent.ReceivedPayload, Is.SameAs(payload));
            Assert.That(parent.LastFrom, Is.SameAs(child));
            Assert.That(machine.Current, Is.SameAs(parent));
            Assert.That(machine.ActiveStateHierarchy, Is.EqualTo(new IState[] { parent }));
            Assert.That(machine.IsInState<PayloadCapableParentState>(), Is.True);
            Assert.That(machine.IsInState<ChildOfPayloadCapableParentState>(), Is.False);
            Assert.That(machine.GetPreviousState(), Is.SameAs(child));
        });
    }

    /// <summary>
    ///     Verifies a queued payload transition from an active child to its already-active parent delivers the payload
    ///     to the parent and leaves the active hierarchy as <c>[Parent]</c>.
    /// </summary>
    [Test]
    public async Task QueueTransition_ChildToActiveParentWithPayload_ExitsChildAndDeliversPayloadToParent()
    {
        var log = new List<string>();
        await using var machine = new StateMachine();
        var parent = new PayloadCapableParentState(log);
        var child = new ChildOfPayloadCapableParentState(log);
        machine.Register(parent).Register(child);

        await machine.ChangeToAsync<ChildOfPayloadCapableParentState>();
        log.Clear();

        var payload = new TransitionPayload("queued-parent", 34);
        machine.QueueTransition<PayloadCapableParentState, TransitionPayload>(payload);
        var executed = await machine.ProcessQueuedTransitionsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(executed, Is.EqualTo(1));
            Assert.That(log, Is.EqualTo(["exit:Child", "exit:Parent", "enter-payload:Parent:queued-parent:34"]));
            Assert.That(parent.ReceivedPayload, Is.SameAs(payload));
            Assert.That(parent.LastFrom, Is.SameAs(child));
            Assert.That(machine.Current, Is.SameAs(parent));
            Assert.That(machine.ActiveStateHierarchy, Is.EqualTo(new IState[] { parent }));
            Assert.That(machine.IsInState<PayloadCapableParentState>(), Is.True);
            Assert.That(machine.IsInState<ChildOfPayloadCapableParentState>(), Is.False);
            Assert.That(machine.QueuedTransitionCount, Is.EqualTo(0));
        });
    }

    /// <summary>
    ///     Verifies a payload transition from a grandchild to an active middle parent preserves the shared root
    ///     while exiting the leaf and middle parent and re-entering the middle parent with its payload.
    /// </summary>
    [Test]
    public async Task ChangeToAsync_GrandchildToActiveMiddleParentWithPayload_PreservesRootAndDeliversPayload()
    {
        var log = new List<string>();
        await using var machine = new StateMachine();
        var root = new PayloadGrandRootState(log);
        var middle = new PayloadMiddleParentState(log);
        var leaf = new PayloadGrandChildState(log);
        machine.Register(root).Register(middle).Register(leaf);

        await machine.ChangeToAsync<PayloadGrandChildState>();
        log.Clear();

        var payload = new TransitionPayload("mid-refresh", 56);
        Assert.That(await machine.ChangeToAsync<PayloadMiddleParentState, TransitionPayload>(payload), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(log, Is.EqualTo(["exit:GrandChild", "exit:MiddleParent", "enter-payload:MiddleParent:mid-refresh:56"]));
            Assert.That(middle.ReceivedPayload, Is.SameAs(payload));
            Assert.That(machine.Current, Is.SameAs(middle));
            Assert.That(machine.ActiveStateHierarchy, Is.EqualTo(new IState[] { root, middle }));
        });
    }

    /// <summary>
    ///     Verifies explicit opt-in self-transition checks guards, runs exit and entry, raises <see cref="StateMachine.StateChanged" />, and avoids duplicating history.
    /// </summary>
    [Test]
    public async Task ChangeToAsync_AllowSelfTransition_RunsFullLifecycleAndGuard()
    {
        await using var machine = new StateMachine();
        var first = new PlainState();
        var target = new SyncPayloadState();
        var events = new List<(IState? Old, IState? New)>();
        machine.StateChanged += (_, args) => events.Add((args.OldState, args.NewState));
        machine.Register(first).Register(target);

        await machine.ChangeToAsync<PlainState>();
        await machine.ChangeToAsync<SyncPayloadState, TransitionPayload>(new TransitionPayload("v1", 1));

        Assert.That(await machine.CanChangeToAsync<SyncPayloadState>(), Is.False);
        Assert.That(await machine.ChangeToAsync<SyncPayloadState>(), Is.False);

        target.AllowTransition = false;
        Assert.That(await machine.CanChangeToAsync<SyncPayloadState>(allowSelfTransition: true), Is.False);
        Assert.That(await machine.ChangeToAsync<SyncPayloadState>(allowSelfTransition: true), Is.False);
        Assert.That(target.ExitCount, Is.EqualTo(0));

        target.AllowTransition = true;
        Assert.That(await machine.CanChangeToAsync<SyncPayloadState>(allowSelfTransition: true), Is.True);
        Assert.That(
            await machine.ChangeToAsync<SyncPayloadState, TransitionPayload>(
                new TransitionPayload("v2", 2),
                allowSelfTransition: true),
            Is.True);

        Assert.That(target.ExitCount, Is.EqualTo(1));
        Assert.That(target.EnterCount, Is.EqualTo(2));
        Assert.That(target.ReceivedPayload?.Tag, Is.EqualTo("v2"));
        Assert.That(events[^1].Old, Is.SameAs(target));
        Assert.That(events[^1].New, Is.SameAs(target));
        Assert.That(machine.GetPreviousState(), Is.SameAs(first));
    }

    /// <summary>
    ///     Verifies a hierarchical self-transition exits and re-enters only the active leaf without cycling its parent.
    /// </summary>
    [Test]
    public async Task ChangeToAsync_HierarchicalSelfTransition_ReentersOnlyLeaf()
    {
        var log = new List<string>();
        await using var machine = new StateMachine();
        machine.Register(new PayloadParentState(log)).Register(new PayloadChildState(log));

        await machine.ChangeToAsync<PayloadChildState, TransitionPayload>(new TransitionPayload("a", 1));
        log.Clear();

        Assert.That(
            await machine.ChangeToAsync<PayloadChildState, TransitionPayload>(
                new TransitionPayload("b", 2),
                allowSelfTransition: true),
            Is.True);
        Assert.That(log, Is.EqualTo(["exit:Child", "enter-payload:Child:b:2"]));
    }

    /// <summary>
    ///     Verifies <see cref="StateMachine.QueueTransition{TState}(bool)" /> called inside callbacks drains sequentially in FIFO order.
    /// </summary>
    [Test]
    public async Task QueueTransition_InsideCallbacks_DrainsSequentiallyInFifoOrder()
    {
        var order = new List<string>();
        await using var machine = new StateMachine();
        var stepA = new QueuingStepState("A", order, () => machine.QueueTransition<QueuingStepB>());
        var stepB = new QueuingStepB(order, () =>
            machine.QueueTransition<SyncPayloadState, TransitionPayload>(new TransitionPayload("chained", 3)));
        var finalState = new SyncPayloadState();
        machine.Register(stepA).Register(stepB).Register(finalState);

        Assert.That(await machine.ChangeToAsync<QueuingStepState>(), Is.True);
        Assert.That(machine.Current, Is.SameAs(finalState));
        Assert.That(finalState.ReceivedPayload?.Tag, Is.EqualTo("chained"));
        Assert.That(machine.QueuedTransitionCount, Is.EqualTo(0));
        Assert.That(order, Is.EqualTo(["enter:A", "exit:A", "enter:B", "exit:B"]));
    }

    /// <summary>
    ///     Verifies <see cref="StateMachine.QueueTransition(Type, bool)" /> called inside <see cref="IState.OnExit" /> drains after the active transition completes.
    /// </summary>
    [Test]
    public async Task QueueTransition_InsideOnExit_DrainsAfterCurrentTransition()
    {
        var order = new List<string>();
        await using var machine = new StateMachine();
        var stepA = new QueuingOnExitState(order, () => machine.QueueTransition<PlainState>());
        var stepB = new QueuingStepB(order, onEnter: null);
        var plain = new PlainState();
        machine.Register(stepA).Register(stepB).Register(plain);

        await machine.ChangeToAsync<QueuingOnExitState>();
        order.Clear();

        Assert.That(await machine.ChangeToAsync<QueuingStepB>(), Is.True);
        Assert.That(order, Is.EqualTo(["exit:ExitQueuer", "enter:B", "exit:B"]));
        Assert.That(machine.Current, Is.SameAs(plain));
    }

    /// <summary>
    ///     Verifies queuing transitions while idle does not fire-and-forget and drains deterministically through <see cref="StateMachine.ProcessQueuedTransitionsAsync" />.
    /// </summary>
    [Test]
    public async Task QueueTransition_WhileIdle_DrainsViaProcessQueuedTransitionsAsync()
    {
        await using var machine = new StateMachine();
        var plain = new PlainState();
        var payloadTarget = new SyncPayloadState();
        machine.Register(plain).Register(payloadTarget);

        machine.QueueTransition<PlainState>();
        machine.QueueTransition<SyncPayloadState, TransitionPayload>(new TransitionPayload("idle", 11));
        Assert.That(machine.Current, Is.Null);
        Assert.That(machine.QueuedTransitionCount, Is.EqualTo(2));

        var executed = await machine.ProcessQueuedTransitionsAsync();
        Assert.That(executed, Is.EqualTo(2));
        Assert.That(machine.Current, Is.SameAs(payloadTarget));
        Assert.That(payloadTarget.ReceivedPayload?.Value, Is.EqualTo(11));
        Assert.That(machine.QueuedTransitionCount, Is.EqualTo(0));
    }

    /// <summary>
    ///     Verifies infinite queued transition loops hit the drain-depth guard, clear the runaway queue, and throw <see cref="InvalidOperationException" />.
    /// </summary>
    [Test]
    public async Task QueueTransition_InfiniteLoop_ThrowsInvalidOperationExceptionAtMaxDepth()
    {
        await using var machine = new StateMachine(maxQueuedTransitionDepth: 3);
        var ping = new PingState(machine);
        var pong = new PongState(machine);
        machine.Register(ping).Register(pong);

        await Assert.ThrowsAsync<InvalidOperationException>(() => machine.ChangeToAsync<PingState>());
        Assert.That(machine.QueuedTransitionCount, Is.EqualTo(0));
        Assert.That(ping.EnterCount + pong.EnterCount, Is.EqualTo(4));
    }

    /// <summary>
    ///     Verifies <see cref="StateMachine.QueueTransition(Type, bool)" /> rejects null, non-state, unregistered, and mismatched-payload targets.
    /// </summary>
    [Test]
    public void QueueTransition_InvalidArguments_ThrowsImmediately()
    {
        var machine = new StateMachine();
        machine.Register(new PlainState());

        Assert.Throws<ArgumentNullException>(() => machine.QueueTransition(null!));
        Assert.Throws<ArgumentException>(() => machine.QueueTransition(typeof(string)));
        Assert.Throws<InvalidOperationException>(() => machine.QueueTransition<SyncPayloadState>());
        Assert.Throws<InvalidOperationException>(() => machine.QueueTransition<PlainState, int>(1));
    }

    /// <summary>
    ///     Verifies <see cref="StateMachine.QueueTransition{TState}(bool)" /> called inside a <see cref="StateMachine.StateChanged" /> handler drains automatically.
    /// </summary>
    [Test]
    public async Task QueueTransition_InsideStateChangedObserver_DrainsAutomatically()
    {
        await using var machine = new StateMachine();
        var first = new PlainState();
        var second = new SyncPayloadState();
        machine.Register(first).Register(second);
        machine.StateChanged += (_, args) =>
        {
            if (ReferenceEquals(args.NewState, first))
            {
                machine.QueueTransition<SyncPayloadState, TransitionPayload>(new TransitionPayload("observer", 9));
            }
        };

        Assert.That(await machine.ChangeToAsync<PlainState>(), Is.True);
        Assert.That(machine.Current, Is.SameAs(second));
        Assert.That(second.ReceivedPayload?.Tag, Is.EqualTo("observer"));
        Assert.That(second.ReceivedPayload?.Value, Is.EqualTo(9));
    }

    /// <summary>
    ///     Verifies <see cref="StateMachine.StopAsync(CancellationToken)" /> honors a pre-canceled token without stopping the machine.
    /// </summary>
    [Test]
    public async Task StopAsync_WithPreCanceledToken_ThrowsWithoutStoppingMachine()
    {
        await using var machine = new StateMachine();
        var plain = new PlainState();
        machine.Register(plain);
        await machine.ChangeToAsync<PlainState>();

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.CatchAsync<OperationCanceledException>(
            async () => await machine.StopAsync(cts.Token).ConfigureAwait(false));
        Assert.That(machine.Current, Is.SameAs(plain));
        Assert.That(plain.ExitCount, Is.EqualTo(0));

        using var liveCts = new CancellationTokenSource();
        await machine.StopAsync(liveCts.Token);
        Assert.That(machine.Current, Is.Null);
        Assert.That(plain.ExitCount, Is.EqualTo(1));
    }

    /// <summary>
    ///     Verifies canceling <see cref="StateMachine.StopAsync(CancellationToken)" /> while waiting for an active transition cancels the caller while terminal cleanup still completes once the transition releases.
    /// </summary>
    [Test]
    public async Task StopAsync_CanceledWhileWaitingForActiveTransition_StillCompletesTerminalCleanup()
    {
        var machine = new StateMachine();
        var blocker = new BlockingAsyncState();
        machine.Register(blocker);

        var activeTransition = machine.ChangeToAsync<BlockingAsyncState>();
        await blocker.Entered.Task;

        using var cts = new CancellationTokenSource();
        var canceledStop = machine.StopAsync(cts.Token).AsTask();
        await cts.CancelAsync();

        await Assert.CatchAsync<OperationCanceledException>(
            async () => await canceledStop.ConfigureAwait(false));
        Assert.That(blocker.ExitCount, Is.EqualTo(0));

        blocker.Release.SetResult();
        await activeTransition;
        await machine.StopAsync(CancellationToken.None);

        Assert.That(blocker.ExitCount, Is.EqualTo(1));
        Assert.That(machine.Current, Is.Null);
    }

    /// <summary>
    ///     Sample payload carrying tag and numeric value.
    /// </summary>
    /// <param name="Tag">Payload tag.</param>
    /// <param name="Value">Payload value.</param>
    private record TransitionPayload(string Tag, int Value);

    /// <summary>
    ///     Derived payload used to test contravariant payload state entry.
    /// </summary>
    /// <param name="Tag">Payload tag.</param>
    /// <param name="Value">Payload value.</param>
    /// <param name="Detail">Additional detail string.</param>
    private sealed record ExtendedPayload(string Tag, int Value, string Detail) : TransitionPayload(Tag, Value);

    /// <summary>
    ///     Basic synchronous state tracking enter and exit counts.
    /// </summary>
    private sealed class PlainState : StateBase
    {
        /// <summary>
        ///     Gets the number of times this state was entered.
        /// </summary>
        public int EnterCount
        {
            get; private set;
        }

        /// <summary>
        ///     Gets the number of times this state was exited.
        /// </summary>
        public int ExitCount
        {
            get; private set;
        }

        /// <inheritdoc />
        public override void OnEnter(IState? from) => EnterCount++;

        /// <inheritdoc />
        public override void OnExit(IState? to) => ExitCount++;
    }

    /// <summary>
    ///     Synchronous payload state recording payload and lifecycle counts.
    /// </summary>
    private sealed class SyncPayloadState : StateBase, IPayloadState<TransitionPayload>
    {
        /// <summary>
        ///     Gets or sets a value indicating whether outgoing transitions are allowed.
        /// </summary>
        public bool AllowTransition { get; set; } = true;

        /// <summary>
        ///     Gets the last payload received on entry.
        /// </summary>
        public TransitionPayload? ReceivedPayload
        {
            get; private set;
        }

        /// <summary>
        ///     Gets the previous state passed to the latest entry callback.
        /// </summary>
        public IState? LastFrom
        {
            get; private set;
        }

        /// <summary>
        ///     Gets the total number of entries.
        /// </summary>
        public int EnterCount
        {
            get; private set;
        }

        /// <summary>
        ///     Gets the total number of exits.
        /// </summary>
        public int ExitCount
        {
            get; private set;
        }

        /// <inheritdoc />
        public override bool CanTransitionTo(IState target) => AllowTransition;

        /// <inheritdoc />
        public void OnEnter(IState? from, TransitionPayload payload)
        {
            EnterCount++;
            LastFrom = from;
            ReceivedPayload = payload;
        }

        /// <inheritdoc />
        public override void OnExit(IState? to) => ExitCount++;
    }

    /// <summary>
    ///     Asynchronous payload state recording payload and entry provenance.
    /// </summary>
    private sealed class AsyncPayloadState : AsyncStateBase, IAsyncPayloadState<TransitionPayload>
    {
        /// <summary>
        ///     Gets the last payload received on entry.
        /// </summary>
        public TransitionPayload? ReceivedPayload
        {
            get; private set;
        }

        /// <summary>
        ///     Gets the previous state passed to the latest entry callback.
        /// </summary>
        public IState? LastFrom
        {
            get; private set;
        }

        /// <inheritdoc />
        public async Task OnEnterAsync(
            IState? from,
            TransitionPayload payload,
            CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            LastFrom = from;
            ReceivedPayload = payload;
        }
    }

    /// <summary>
    ///     State implementing both async and sync payload contracts to verify async precedence.
    /// </summary>
    private sealed class DualPayloadState : StateBase, IPayloadState<TransitionPayload>, IAsyncPayloadState<TransitionPayload>
    {
        /// <summary>
        ///     Gets the count of asynchronous payload entries.
        /// </summary>
        public int AsyncCalls
        {
            get; private set;
        }

        /// <summary>
        ///     Gets the count of synchronous payload entries.
        /// </summary>
        public int SyncCalls
        {
            get; private set;
        }

        /// <inheritdoc />
        public void OnEnter(IState? from, TransitionPayload payload) => SyncCalls++;

        /// <inheritdoc />
        public Task OnEnterAsync(
            IState? from,
            TransitionPayload payload,
            CancellationToken cancellationToken = default)
        {
            AsyncCalls++;
            return Task.CompletedTask;
        }
    }

    /// <summary>
    ///     Parent state used to verify hierarchical payload transitions.
    /// </summary>
    private sealed class PayloadParentState(List<string> log) : StateBase
    {
        /// <inheritdoc />
        public override void OnEnter(IState? from) => log.Add("enter:Parent");

        /// <inheritdoc />
        public override void OnExit(IState? to) => log.Add("exit:Parent");
    }

    /// <summary>
    ///     Hierarchical child state accepting <see cref="TransitionPayload" />.
    /// </summary>
    private sealed class PayloadChildState(List<string> log) : StateBase, IHierarchicalState, IPayloadState<TransitionPayload>
    {
        /// <inheritdoc />
        public Type? ParentStateType => typeof(PayloadParentState);

        /// <inheritdoc />
        public void OnEnter(IState? from, TransitionPayload payload) =>
            log.Add(string.Format(
                CultureInfo.InvariantCulture,
                "enter-payload:Child:{0}:{1}",
                payload.Tag,
                payload.Value));

        /// <inheritdoc />
        public override void OnExit(IState? to) => log.Add("exit:Child");
    }

    /// <summary>
    ///     Parent state accepting <see cref="TransitionPayload" /> to verify child-to-parent payload delivery.
    /// </summary>
    private sealed class PayloadCapableParentState(List<string> log) : StateBase, IPayloadState<TransitionPayload>
    {
        /// <summary>
        ///     Gets or sets a value indicating whether outgoing transitions from this parent are allowed.
        /// </summary>
        public bool AllowTransition { get; set; } = true;

        /// <summary>
        ///     Gets the last payload received on entry.
        /// </summary>
        public TransitionPayload? ReceivedPayload
        {
            get; private set;
        }

        /// <summary>
        ///     Gets the previous state passed to the latest payload entry.
        /// </summary>
        public IState? LastFrom
        {
            get; private set;
        }

        /// <inheritdoc />
        public override bool CanTransitionTo(IState target) => AllowTransition;

        /// <inheritdoc />
        public override void OnEnter(IState? from) => log.Add("enter:Parent");

        /// <inheritdoc />
        public void OnEnter(IState? from, TransitionPayload payload)
        {
            LastFrom = from;
            ReceivedPayload = payload;
            log.Add(string.Format(
                CultureInfo.InvariantCulture,
                "enter-payload:Parent:{0}:{1}",
                payload.Tag,
                payload.Value));
        }

        /// <inheritdoc />
        public override void OnExit(IState? to) => log.Add("exit:Parent");
    }

    /// <summary>
    ///     Child state under <see cref="PayloadCapableParentState" />.
    /// </summary>
    private sealed class ChildOfPayloadCapableParentState(List<string> log) : StateBase, IHierarchicalState
    {
        /// <inheritdoc />
        public Type? ParentStateType => typeof(PayloadCapableParentState);

        /// <inheritdoc />
        public override void OnEnter(IState? from) => log.Add("enter:Child");

        /// <inheritdoc />
        public override void OnExit(IState? to) => log.Add("exit:Child");
    }

    /// <summary>
    ///     Top-level root state in a three-level payload ancestry test.
    /// </summary>
    private sealed class PayloadGrandRootState(List<string> log) : StateBase
    {
        /// <inheritdoc />
        public override void OnEnter(IState? from) => log.Add("enter:GrandRoot");

        /// <inheritdoc />
        public override void OnExit(IState? to) => log.Add("exit:GrandRoot");
    }

    /// <summary>
    ///     Middle parent state under <see cref="PayloadGrandRootState" /> that accepts <see cref="TransitionPayload" />.
    /// </summary>
    private sealed class PayloadMiddleParentState(List<string> log)
        : StateBase, IHierarchicalState, IPayloadState<TransitionPayload>
    {
        /// <inheritdoc />
        public Type? ParentStateType => typeof(PayloadGrandRootState);

        /// <summary>
        ///     Gets the last payload received on entry.
        /// </summary>
        public TransitionPayload? ReceivedPayload
        {
            get; private set;
        }

        /// <inheritdoc />
        public override void OnEnter(IState? from) => log.Add("enter:MiddleParent");

        /// <inheritdoc />
        public void OnEnter(IState? from, TransitionPayload payload)
        {
            ReceivedPayload = payload;
            log.Add(string.Format(
                CultureInfo.InvariantCulture,
                "enter-payload:MiddleParent:{0}:{1}",
                payload.Tag,
                payload.Value));
        }

        /// <inheritdoc />
        public override void OnExit(IState? to) => log.Add("exit:MiddleParent");
    }

    /// <summary>
    ///     Leaf state under <see cref="PayloadMiddleParentState" />.
    /// </summary>
    private sealed class PayloadGrandChildState(List<string> log) : StateBase, IHierarchicalState
    {
        /// <inheritdoc />
        public Type? ParentStateType => typeof(PayloadMiddleParentState);

        /// <inheritdoc />
        public override void OnEnter(IState? from) => log.Add("enter:GrandChild");

        /// <inheritdoc />
        public override void OnExit(IState? to) => log.Add("exit:GrandChild");
    }

    /// <summary>
    ///     State that executes a callback on entry to schedule a queued transition.
    /// </summary>
    private sealed class QueuingStepState(string name, List<string> order, Action? onEnter) : StateBase
    {
        /// <inheritdoc />
        public override void OnEnter(IState? from)
        {
            order.Add($"enter:{name}");
            onEnter?.Invoke();
        }

        /// <inheritdoc />
        public override void OnExit(IState? to) => order.Add($"exit:{name}");
    }

    /// <summary>
    ///     Distinct second queuing step state type.
    /// </summary>
    private sealed class QueuingStepB(List<string> order, Action? onEnter) : AsyncStateBase
    {
        /// <inheritdoc />
        public override async Task OnEnterAsync(IState? from, CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            order.Add("enter:B");
            onEnter?.Invoke();
        }

        /// <inheritdoc />
        public override Task OnExitAsync(IState? to, CancellationToken cancellationToken = default)
        {
            order.Add("exit:B");
            return Task.CompletedTask;
        }
    }

    /// <summary>
    ///     State that queues a follow-up transition during <see cref="OnExit" />.
    /// </summary>
    private sealed class QueuingOnExitState(List<string> order, Action onExit) : StateBase
    {
        /// <inheritdoc />
        public override void OnExit(IState? to)
        {
            order.Add("exit:ExitQueuer");
            onExit();
        }
    }

    /// <summary>
    ///     Infinite-loop test state that always queues <see cref="PongState" />.
    /// </summary>
    private sealed class PingState(StateMachine machine) : StateBase
    {
        /// <summary>
        ///     Gets the number of times this state was entered.
        /// </summary>
        public int EnterCount
        {
            get; private set;
        }

        /// <inheritdoc />
        public override void OnEnter(IState? from)
        {
            EnterCount++;
            machine.QueueTransition<PongState>();
        }
    }

    /// <summary>
    ///     Infinite-loop test state that always queues <see cref="PingState" />.
    /// </summary>
    private sealed class PongState(StateMachine machine) : StateBase
    {
        /// <summary>
        ///     Gets the number of times this state was entered.
        /// </summary>
        public int EnterCount
        {
            get; private set;
        }

        /// <inheritdoc />
        public override void OnEnter(IState? from)
        {
            EnterCount++;
            machine.QueueTransition<PingState>();
        }
    }

    /// <summary>
    ///     Async state with externally controlled entry gate for cancellable stop tests.
    /// </summary>
    private sealed class BlockingAsyncState : AsyncStateBase
    {
        /// <summary>
        ///     Signals that entry has begun.
        /// </summary>
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>
        ///     Releases the blocked entry callback.
        /// </summary>
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>
        ///     Gets the count of exit invocations.
        /// </summary>
        public int ExitCount
        {
            get; private set;
        }

        /// <inheritdoc />
        public override async Task OnEnterAsync(IState? from, CancellationToken cancellationToken = default)
        {
            Entered.TrySetResult();
            await Release.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public override Task OnExitAsync(IState? to, CancellationToken cancellationToken = default)
        {
            ExitCount++;
            return Task.CompletedTask;
        }
    }
}
