// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Events;

namespace GFramework.Core.Tests.StateManagement;

/// <summary>
///     Store 到 EventBus 桥接扩展的单元测试。
///     这些测试验证旧模块兼容桥接能够正确转发 dispatch 和状态变化事件，并支持运行时拆除。
/// </summary>
[TestFixture]
[Category("Unit")]
public class StoreEventBusExtensionsTests
{
    /// <summary>
    ///     测试桥接会发布每次 dispatch 事件，并对批处理后的状态变化只发送一次最终状态事件。
    /// </summary>
    [Test]
    public void BridgeToEventBus_Should_Publish_Dispatches_And_Collapsed_State_Changes()
    {
        var eventBus = new EventBus();
        var store = CreateStore();
        var dispatchedEvents = new List<StoreDispatchedEvent<CounterState>>();
        var stateChangedEvents = new List<StoreStateChangedEvent<CounterState>>();

        eventBus.Subscribe<StoreDispatchedEvent<CounterState>>(dispatchedEvents.Add);
        eventBus.Subscribe<StoreStateChangedEvent<CounterState>>(stateChangedEvents.Add);

        store.BridgeToEventBus(eventBus);

        store.Dispatch(new IncrementAction(1));
        store.RunInBatch(() =>
        {
            store.Dispatch(new IncrementAction(1));
            store.Dispatch(new IncrementAction(1));
        });

        Assert.That(dispatchedEvents.Count, Is.EqualTo(3));
        Assert.That(dispatchedEvents[0].DispatchRecord.NextState.Count, Is.EqualTo(1));
        Assert.That(dispatchedEvents[2].DispatchRecord.NextState.Count, Is.EqualTo(3));

        Assert.That(stateChangedEvents.Count, Is.EqualTo(2));
        Assert.That(stateChangedEvents[0].State.Count, Is.EqualTo(1));
        Assert.That(stateChangedEvents[1].State.Count, Is.EqualTo(3));
    }

    /// <summary>
    ///     测试桥接句柄注销后不会再继续向 EventBus 发送事件。
    /// </summary>
    [Test]
    public void BridgeToEventBus_UnRegister_Should_Stop_Future_Publications()
    {
        var eventBus = new EventBus();
        var store = CreateStore();
        var dispatchedEvents = new List<StoreDispatchedEvent<CounterState>>();
        var stateChangedEvents = new List<StoreStateChangedEvent<CounterState>>();

        eventBus.Subscribe<StoreDispatchedEvent<CounterState>>(dispatchedEvents.Add);
        eventBus.Subscribe<StoreStateChangedEvent<CounterState>>(stateChangedEvents.Add);

        var bridge = store.BridgeToEventBus(eventBus);

        store.Dispatch(new IncrementAction(1));
        bridge.Dispose();
        store.Dispatch(new IncrementAction(1));

        Assert.That(dispatchedEvents.Count, Is.EqualTo(1));
        Assert.That(stateChangedEvents.Count, Is.EqualTo(1));
        Assert.That(stateChangedEvents[0].State.Count, Is.EqualTo(1));
    }

    /// <summary>
    ///     测试 dispatch 桥接事件严格在 Store 状态提交并释放内部锁之后发布，
    ///     使订阅者能够观察到已提交的最新状态并安全触发后续分发。
    /// </summary>
    [Test]
    public void BridgeDispatchesToEventBus_Should_PublishAfterCommitAndAllowFollowUpDispatch()
    {
        var eventBus = new EventBus();
        var store = CreateStore();
        var observedStoreCounts = new List<int>();
        var observedRecordCounts = new List<int>();
        var triggeredFollowUp = false;

        eventBus.Subscribe<StoreDispatchedEvent<CounterState>>(evt =>
        {
            observedStoreCounts.Add(store.State.Count);
            observedRecordCounts.Add(store.LastDispatchRecord!.NextState.Count);

            if (!triggeredFollowUp && evt.DispatchRecord.NextState.Count == 1)
            {
                triggeredFollowUp = true;
                store.Dispatch(new IncrementAction(2));
            }
        });

        using var bridge = store.BridgeDispatchesToEventBus(eventBus);
        store.Dispatch(new IncrementAction(1));

        Assert.Multiple(() =>
        {
            Assert.That(store.State.Count, Is.EqualTo(3));
            Assert.That(observedStoreCounts, Is.EqualTo((int[])[1, 3]));
            Assert.That(observedRecordCounts, Is.EqualTo((int[])[1, 3]));
        });
    }

    /// <summary>
    ///     测试当 reducer 或外部中间件抛出异常导致分发未提交时，不会向 EventBus 发布幽灵 dispatch 事件。
    /// </summary>
    [Test]
    public void BridgeDispatchesToEventBus_Should_NotPublishWhenDispatchFailsBeforeCommit()
    {
        var eventBus = new EventBus();
        var store = CreateStore();
        store.RegisterReducer<FailingAction>((_, _) => throw new InvalidOperationException("reducer failure"));
        var dispatchedEvents = new List<StoreDispatchedEvent<CounterState>>();

        eventBus.Subscribe<StoreDispatchedEvent<CounterState>>(dispatchedEvents.Add);
        using var bridge = store.BridgeDispatchesToEventBus(eventBus);

        Assert.Throws<InvalidOperationException>(() => store.Dispatch(new FailingAction()));
        Assert.Multiple(() =>
        {
            Assert.That(dispatchedEvents, Is.Empty);
            Assert.That(store.State.Count, Is.Zero);
        });
    }

    /// <summary>
    ///     测试批处理中前一个 action 已提交而后续 action 抛出异常时，外层释放锁后仍会排空已提交的状态通知与 EventBus 事件，
    ///     同时保留原始异常向外传播。
    /// </summary>
    [Test]
    public void RunInBatch_WhenLaterActionThrows_ShouldDrainEarlierCommittedNotificationsAndEvents()
    {
        var eventBus = new EventBus();
        var store = CreateStore();
        store.RegisterReducer<FailingAction>((_, _) => throw new InvalidOperationException("second action failed"));
        var observedStates = new List<int>();
        var dispatchedEvents = new List<StoreDispatchedEvent<CounterState>>();

        using var sub = store.Subscribe(state => observedStates.Add(state.Count));
        eventBus.Subscribe<StoreDispatchedEvent<CounterState>>(dispatchedEvents.Add);
        using var bridge = store.BridgeDispatchesToEventBus(eventBus);

        var ex = Assert.Throws<InvalidOperationException>(() => store.RunInBatch(() =>
        {
            store.Dispatch(new IncrementAction(5));
            store.Dispatch(new FailingAction());
        }));

        Assert.Multiple(() =>
        {
            Assert.That(ex!.Message, Is.EqualTo("second action failed"));
            Assert.That(store.State.Count, Is.EqualTo(5));
            Assert.That(observedStates, Is.EqualTo((int[])[5]));
            Assert.That(dispatchedEvents, Has.Count.EqualTo(1));
            Assert.That(dispatchedEvents[0].DispatchRecord.NextState.Count, Is.EqualTo(5));
        });
    }

    /// <summary>
    ///     创建一个带基础 reducer 的测试 Store。
    /// </summary>
    /// <returns>测试用 Store 实例。</returns>
    private static Store<CounterState> CreateStore()
    {
        var store = new Store<CounterState>(new CounterState(0, "Player"));
        store.RegisterReducer<IncrementAction>((state, action) => state with { Count = state.Count + action.Amount });
        return store;
    }

    /// <summary>
    ///     用于桥接测试的状态类型。
    /// </summary>
    /// <param name="Count">当前计数值。</param>
    /// <param name="Name">当前名称。</param>
    private sealed record CounterState(int Count, string Name);

    /// <summary>
    ///     用于桥接测试的计数 action。
    /// </summary>
    /// <param name="Amount">要增加的数量。</param>
    private sealed record IncrementAction(int Amount);

    /// <summary>
    ///     用于验证失败分发不发布桥接事件的测试 action。
    /// </summary>
    private sealed record FailingAction;
}
