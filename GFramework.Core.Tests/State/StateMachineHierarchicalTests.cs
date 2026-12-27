// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Abstractions.State;
using GFramework.Core.State;
using NUnit.Framework;

namespace GFramework.Core.Tests.State;

/// <summary>
///     Verifies hierarchical state machine (HFSM) LCA ordering, hierarchy queries, validation, and shutdown cleanup.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class StateMachineHierarchicalTests
{
    /// <summary>
    ///     Verifies transitioning between sibling child states exits and enters only the differing leaves without re-entering their shared parent.
    /// </summary>
    [Test]
    public async Task SiblingTransition_PreservesSharedParentWithoutReentry()
    {
        var log = new List<string>();
        await using var machine = new StateMachine();
        var parent = new CombatRootState(log);
        var childA = new CombatIdleState(log);
        var childB = new CombatAttackState(log);
        machine.Register(parent).Register(childA).Register(childB);

        Assert.That(await machine.ChangeToAsync<CombatIdleState>(), Is.True);
        Assert.That(log, Is.EqualTo(["enter:CombatRoot", "enter:CombatIdle"]));
        Assert.That(machine.Current, Is.SameAs(childA));
        Assert.That(machine.ActiveStateHierarchy, Is.EqualTo(new IState[] { parent, childA }));
        Assert.That(machine.IsInState<CombatRootState>(), Is.True);
        Assert.That(machine.IsInState<CombatIdleState>(), Is.True);
        Assert.That(machine.IsInState<CombatAttackState>(), Is.False);

        log.Clear();
        Assert.That(await machine.ChangeToAsync<CombatAttackState>(), Is.True);
        Assert.That(log, Is.EqualTo(["exit:CombatIdle", "enter:CombatAttack"]));
        Assert.That(machine.Current, Is.SameAs(childB));
        Assert.That(machine.ActiveStateHierarchy, Is.EqualTo(new IState[] { parent, childB }));
        Assert.That(machine.IsInState<CombatRootState>(), Is.True);
        Assert.That(machine.IsInState<CombatAttackState>(), Is.True);
        Assert.That(machine.IsInState<CombatIdleState>(), Is.False);
    }

    /// <summary>
    ///     Verifies transitioning across distinct parent branches exits leaf-to-root on the old branch and enters root-to-leaf on the new branch.
    /// </summary>
    [Test]
    public async Task CrossBranchTransition_ExitsLeafToRootThenEntersRootToLeaf()
    {
        var log = new List<string>();
        await using var machine = new StateMachine();
        var combatRoot = new CombatRootState(log);
        var combatIdle = new CombatIdleState(log);
        var menuRoot = new MenuRootState(log);
        var menuSettings = new MenuSettingsState(log);
        machine.Register(combatIdle).Register(combatRoot).Register(menuSettings).Register(menuRoot);

        await machine.ChangeToAsync<CombatIdleState>();
        log.Clear();

        Assert.That(await machine.ChangeToAsync<MenuSettingsState>(), Is.True);
        Assert.That(
            log,
            Is.EqualTo(
            [
                "exit:CombatIdle",
                "exit:CombatRoot",
                "enter:MenuRoot",
                "enter:MenuSettings",
            ]));
        Assert.That(machine.ActiveStateHierarchy, Is.EqualTo(new IState[] { menuRoot, menuSettings }));
        Assert.That(machine.IsInState<CombatRootState>(), Is.False);
        Assert.That(machine.IsInState<MenuRootState>(), Is.True);
        Assert.That(machine.IsInState<MenuSettingsState>(), Is.True);
    }

    /// <summary>
    ///     Verifies deep multi-level hierarchies keep the lowest common ancestor active across branch switches.
    /// </summary>
    [Test]
    public async Task DeepHierarchyTransition_KeepsLowestCommonAncestorActive()
    {
        var log = new List<string>();
        await using var machine = new StateMachine();
        var root = new DeepRootState(log);
        var midA = new DeepMidAState(log);
        var leafA = new DeepLeafAState(log);
        var midB = new DeepMidBState(log);
        var leafB = new DeepLeafBState(log);
        machine.Register(root).Register(midA).Register(leafA).Register(midB).Register(leafB);

        await machine.ChangeToAsync<DeepLeafAState>();
        Assert.That(machine.ActiveStateHierarchy, Is.EqualTo(new IState[] { root, midA, leafA }));

        log.Clear();
        Assert.That(await machine.ChangeToAsync<DeepLeafBState>(), Is.True);
        Assert.That(
            log,
            Is.EqualTo(
            [
                "exit:DeepLeafA",
                "exit:DeepMidA",
                "enter:DeepMidB",
                "enter:DeepLeafB",
            ]));
        Assert.That(machine.ActiveStateHierarchy, Is.EqualTo(new IState[] { root, midB, leafB }));
        Assert.That(machine.IsInState<DeepRootState>(), Is.True);
        Assert.That(machine.IsInState<DeepMidBState>(), Is.True);
        Assert.That(machine.IsInState<DeepMidAState>(), Is.False);
    }

    /// <summary>
    ///     Verifies ancestor-to-descendant and descendant-to-ancestor transitions only enter or exit the child segment and still honor guards.
    /// </summary>
    [Test]
    public async Task AncestorDescendantTransitions_PreserveParentAndHonorGuards()
    {
        var log = new List<string>();
        await using var machine = new StateMachine();
        var parent = new CombatRootState(log);
        var child = new CombatIdleState(log);
        machine.Register(parent).Register(child);

        await machine.ChangeToAsync<CombatRootState>();
        log.Clear();

        parent.AllowTransition = false;
        Assert.That(await machine.CanChangeToAsync<CombatIdleState>(), Is.False);
        Assert.That(await machine.ChangeToAsync<CombatIdleState>(), Is.False);
        Assert.That(log, Is.Empty);

        parent.AllowTransition = true;
        Assert.That(await machine.ChangeToAsync<CombatIdleState>(), Is.True);
        Assert.That(log, Is.EqualTo(["enter:CombatIdle"]));
        Assert.That(machine.ActiveStateHierarchy, Is.EqualTo(new IState[] { parent, child }));

        log.Clear();
        Assert.That(await machine.ChangeToAsync<CombatRootState>(), Is.True);
        Assert.That(log, Is.EqualTo(["exit:CombatIdle"]));
        Assert.That(machine.ActiveStateHierarchy, Is.EqualTo(new IState[] { parent }));
        Assert.That(machine.Current, Is.SameAs(parent));
    }

    /// <summary>
    ///     Verifies an exiting ancestor guard can veto a cross-branch transition without exiting the active leaf.
    /// </summary>
    [Test]
    public async Task CrossBranchTransition_WhenAncestorGuardDenies_DoesNotExitLeaf()
    {
        var log = new List<string>();
        await using var machine = new StateMachine();
        var combatRoot = new CombatRootState(log) { AllowTransition = false };
        var combatIdle = new CombatIdleState(log);
        var menuRoot = new MenuRootState(log);
        machine.Register(combatRoot).Register(combatIdle).Register(menuRoot);

        await machine.ChangeToAsync<CombatIdleState>();
        log.Clear();

        Assert.That(await machine.CanChangeToAsync<MenuRootState>(), Is.False);
        Assert.That(await machine.ChangeToAsync<MenuRootState>(), Is.False);
        Assert.That(log, Is.Empty);
        Assert.That(machine.ActiveStateHierarchy, Is.EqualTo(new IState[] { combatRoot, combatIdle }));
    }

    /// <summary>
    ///     Verifies <see cref="StateMachine.IsInState{TState}" /> matches exact active concrete states rather than unrelated C# base classes.
    /// </summary>
    [Test]
    public async Task IsInState_DoesNotConfuseCSharpInheritanceWithHierarchy()
    {
        await using var machine = new StateMachine();
        machine.Register(new FlatBaseState()).Register(new FlatDerivedState());

        await machine.ChangeToAsync<FlatDerivedState>();
        Assert.That(machine.IsInState<FlatDerivedState>(), Is.True);
        Assert.That(machine.IsInState<FlatBaseState>(), Is.False);
    }

    /// <summary>
    ///     Verifies direct self-parenting and non-<see cref="IState" /> parents are rejected immediately on registration.
    /// </summary>
    [Test]
    public void Register_InvalidParentDeclarations_ThrowsInvalidOperationException()
    {
        var machine = new StateMachine();
        Assert.Throws<InvalidOperationException>(() => machine.Register(new SelfParentState()));
        Assert.Throws<InvalidOperationException>(() => machine.Register(new NonStateParentChild()));
    }

    /// <summary>
    ///     Verifies multi-state hierarchy cycles are detected and rejected without faulting or freezing the machine.
    /// </summary>
    [Test]
    public async Task Transition_WithHierarchyCycle_ThrowsWithoutFaulting()
    {
        await using var machine = new StateMachine();
        machine.Register(new CycleStateA()).Register(new CycleStateB());

        await Assert.ThrowsAsync<InvalidOperationException>(() => machine.ChangeToAsync<CycleStateA>());
        Assert.That(machine.Fault, Is.Null);
        Assert.That(machine.Current, Is.Null);
        Assert.That(machine.Unregister<CycleStateB>(), Is.True);
    }

    /// <summary>
    ///     Verifies a hierarchical child whose parent is not registered fails validation without freezing registration.
    /// </summary>
    [Test]
    public async Task Transition_WithMissingParent_ThrowsWithoutFreezingRegistration()
    {
        var log = new List<string>();
        await using var machine = new StateMachine();
        machine.Register(new CombatIdleState(log));

        await Assert.ThrowsAsync<InvalidOperationException>(() => machine.ChangeToAsync<CombatIdleState>());
        Assert.That(machine.Fault, Is.Null);

        machine.Register(new CombatRootState(log));
        Assert.That(await machine.ChangeToAsync<CombatIdleState>(), Is.True);
        Assert.That(machine.IsInState<CombatRootState>(), Is.True);
    }

    /// <summary>
    ///     Verifies <see cref="StateMachine.StopAsync" /> exits active states from innermost leaf to outermost root and destroys started states in reverse order.
    /// </summary>
    [Test]
    public async Task StopAsync_ExitsLeafToRootAndDestroysInReverseOrder()
    {
        var log = new List<string>();
        var machine = new StateMachine();
        var root = new DeepRootState(log);
        var mid = new DeepMidAState(log);
        var leaf = new DeepLeafAState(log);
        machine.Register(root).Register(mid).Register(leaf);

        await machine.ChangeToAsync<DeepLeafAState>();
        log.Clear();

        await machine.StopAsync();
        Assert.That(
            log,
            Is.EqualTo(
            [
                "exit:DeepLeafA:null",
                "exit:DeepMidA:null",
                "exit:DeepRoot:null",
                "destroy:DeepLeafA",
                "destroy:DeepMidA",
                "destroy:DeepRoot",
            ]));
        Assert.That(machine.ActiveStateHierarchy, Is.Empty);
        Assert.That(machine.Current, Is.Null);
    }

    /// <summary>
    ///     Verifies a failure while entering a child state faults the machine while still exiting and destroying both the child and its already-entered parent on stop.
    /// </summary>
    [Test]
    public async Task FailedChildEntry_StopAsyncCleansChildAndEnteredParent()
    {
        var log = new List<string>();
        var machine = new StateMachine();
        var parent = new CombatRootState(log);
        var failingChild = new FailingChildState(log);
        machine.Register(parent).Register(failingChild);

        await Assert.ThrowsAsync<InvalidOperationException>(() => machine.ChangeToAsync<FailingChildState>());
        Assert.That(machine.Fault, Is.Not.Null);
        Assert.That(machine.ActiveStateHierarchy, Is.EqualTo(new IState[] { parent, failingChild }));

        log.Clear();
        await machine.StopAsync();
        Assert.That(
            log,
            Is.EqualTo(
            [
                "exit:FailingChild:null",
                "exit:CombatRoot:null",
                "destroy:FailingChild",
                "destroy:CombatRoot",
            ]));
    }

    /// <summary>
    ///     Verifies async hierarchical states interoperate cleanly with synchronous ancestors and <see cref="StateMachine.GoBackAsync" />.
    /// </summary>
    [Test]
    public async Task AsyncHierarchicalChild_AndGoBack_PreserveSharedParent()
    {
        var log = new List<string>();
        await using var machine = new StateMachine();
        var parent = new CombatRootState(log);
        var syncChild = new CombatIdleState(log);
        var asyncChild = new AsyncCombatCastState(log);
        machine.Register(parent).Register(syncChild).Register(asyncChild);

        await machine.ChangeToAsync<CombatIdleState>();
        log.Clear();

        Assert.That(await machine.ChangeToAsync<AsyncCombatCastState>(), Is.True);
        Assert.That(log, Is.EqualTo(["exit:CombatIdle", "enter-async:AsyncCombatCast"]));

        log.Clear();
        Assert.That(await machine.GoBackAsync(), Is.True);
        Assert.That(log, Is.EqualTo(["exit-async:AsyncCombatCast", "enter:CombatIdle"]));
        Assert.That(machine.ActiveStateHierarchy, Is.EqualTo(new IState[] { parent, syncChild }));
    }

    /// <summary>
    ///     Base recording state for hierarchical lifecycle assertions.
    /// </summary>
    /// <remarks>
    ///     Initializes a recording state with a shared log list and display label.
    /// </remarks>
    /// <param name="log">Shared lifecycle trace list.</param>
    /// <param name="name">Short state name recorded in trace entries.</param>
    private abstract class LoggedHierarchicalState(List<string> log, string name) : StateBase, IHierarchicalState, IDestroyable
    {
        private readonly List<string> _log = log;
        private readonly string _name = name;

        /// <summary>
        ///     Gets or sets a value indicating whether outgoing transitions are permitted.
        /// </summary>
        public bool AllowTransition { get; set; } = true;

        /// <inheritdoc />
        public virtual Type? ParentStateType => null;

        /// <inheritdoc />
        public override bool CanTransitionTo(IState target) => AllowTransition;

        /// <inheritdoc />
        public override void OnEnter(IState? from) => _log.Add($"enter:{_name}");

        /// <inheritdoc />
        public override void OnExit(IState? to) => _log.Add(to is null ? $"exit:{_name}:null" : $"exit:{_name}");

        /// <inheritdoc />
        public void Destroy() => _log.Add($"destroy:{_name}");
    }

    /// <summary>
    ///     Root state representing a combat super-state.
    /// </summary>
    private sealed class CombatRootState(List<string> log) : LoggedHierarchicalState(log, "CombatRoot");

    /// <summary>
    ///     Child state under <see cref="CombatRootState" /> representing idle stance.
    /// </summary>
    private sealed class CombatIdleState(List<string> log) : LoggedHierarchicalState(log, "CombatIdle")
    {
        /// <inheritdoc />
        public override Type? ParentStateType => typeof(CombatRootState);
    }

    /// <summary>
    ///     Child state under <see cref="CombatRootState" /> representing attack stance.
    /// </summary>
    private sealed class CombatAttackState(List<string> log) : LoggedHierarchicalState(log, "CombatAttack")
    {
        /// <inheritdoc />
        public override Type? ParentStateType => typeof(CombatRootState);
    }

    /// <summary>
    ///     Async child state under <see cref="CombatRootState" />.
    /// </summary>
    private sealed class AsyncCombatCastState(List<string> log) : AsyncStateBase, IHierarchicalState
    {
        /// <inheritdoc />
        public Type? ParentStateType => typeof(CombatRootState);

        /// <inheritdoc />
        public override async Task OnEnterAsync(IState? from, CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            log.Add("enter-async:AsyncCombatCast");
        }

        /// <inheritdoc />
        public override async Task OnExitAsync(IState? to, CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            log.Add(to is null ? "exit-async:AsyncCombatCast:null" : "exit-async:AsyncCombatCast");
        }
    }

    /// <summary>
    ///     Root state representing a menu super-state.
    /// </summary>
    private sealed class MenuRootState(List<string> log) : LoggedHierarchicalState(log, "MenuRoot");

    /// <summary>
    ///     Child state under <see cref="MenuRootState" />.
    /// </summary>
    private sealed class MenuSettingsState(List<string> log) : LoggedHierarchicalState(log, "MenuSettings")
    {
        /// <inheritdoc />
        public override Type? ParentStateType => typeof(MenuRootState);
    }

    /// <summary>
    ///     Top-level state in a 3-level hierarchy test.
    /// </summary>
    private sealed class DeepRootState(List<string> log) : LoggedHierarchicalState(log, "DeepRoot");

    /// <summary>
    ///     Middle state A under <see cref="DeepRootState" />.
    /// </summary>
    private sealed class DeepMidAState(List<string> log) : LoggedHierarchicalState(log, "DeepMidA")
    {
        /// <inheritdoc />
        public override Type? ParentStateType => typeof(DeepRootState);
    }

    /// <summary>
    ///     Leaf state A under <see cref="DeepMidAState" />.
    /// </summary>
    private sealed class DeepLeafAState(List<string> log) : LoggedHierarchicalState(log, "DeepLeafA")
    {
        /// <inheritdoc />
        public override Type? ParentStateType => typeof(DeepMidAState);
    }

    /// <summary>
    ///     Middle state B under <see cref="DeepRootState" />.
    /// </summary>
    private sealed class DeepMidBState(List<string> log) : LoggedHierarchicalState(log, "DeepMidB")
    {
        /// <inheritdoc />
        public override Type? ParentStateType => typeof(DeepRootState);
    }

    /// <summary>
    ///     Leaf state B under <see cref="DeepMidBState" />.
    /// </summary>
    private sealed class DeepLeafBState(List<string> log) : LoggedHierarchicalState(log, "DeepLeafB")
    {
        /// <inheritdoc />
        public override Type? ParentStateType => typeof(DeepMidBState);
    }

    /// <summary>
    ///     Child state that throws during entry to verify partial hierarchy cleanup.
    /// </summary>
    private sealed class FailingChildState(List<string> log) : LoggedHierarchicalState(log, "FailingChild")
    {
        /// <inheritdoc />
        public override Type? ParentStateType => typeof(CombatRootState);

        /// <inheritdoc />
        public override void OnEnter(IState? from) => throw new InvalidOperationException("Child entry failed.");
    }

    /// <summary>
    ///     Flat base state for verifying C# inheritance does not imply HFSM ancestry.
    /// </summary>
    private class FlatBaseState : StateBase;

    /// <summary>
    ///     Flat derived state inheriting <see cref="FlatBaseState" /> without implementing <see cref="IHierarchicalState" />.
    /// </summary>
    private sealed class FlatDerivedState : FlatBaseState;

    /// <summary>
    ///     Invalid hierarchical state declaring itself as its own parent.
    /// </summary>
    private sealed class SelfParentState : StateBase, IHierarchicalState
    {
        /// <inheritdoc />
        public Type? ParentStateType => typeof(SelfParentState);
    }

    /// <summary>
    ///     Invalid hierarchical state declaring a non-state parent type.
    /// </summary>
    private sealed class NonStateParentChild : StateBase, IHierarchicalState
    {
        /// <inheritdoc />
        public Type? ParentStateType => typeof(string);
    }

    /// <summary>
    ///     Cycle node A pointing to <see cref="CycleStateB" />.
    /// </summary>
    private sealed class CycleStateA : StateBase, IHierarchicalState
    {
        /// <inheritdoc />
        public Type? ParentStateType => typeof(CycleStateB);
    }

    /// <summary>
    ///     Cycle node B pointing back to <see cref="CycleStateA" />.
    /// </summary>
    private sealed class CycleStateB : StateBase, IHierarchicalState
    {
        /// <inheritdoc />
        public Type? ParentStateType => typeof(CycleStateA);
    }
}
