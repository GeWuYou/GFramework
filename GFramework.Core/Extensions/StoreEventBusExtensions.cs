// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Events;
using GFramework.Core.Abstractions.StateManagement;
using GFramework.Core.Events;
using GFramework.Core.StateManagement;

namespace GFramework.Core.Extensions;

/// <summary>
///     为 Store 提供到 EventBus 的兼容桥接扩展。
///     该扩展面向旧模块渐进迁移场景，使现有事件消费者可以继续观察 Store 的 action 分发和状态变化。
/// </summary>
public static class StoreEventBusExtensions
{
    /// <summary>
    ///     将 Store 的 dispatch 和状态变化同时桥接到 EventBus。
    ///     dispatch 事件会逐次发布；状态变化事件会复用 Store 自身的通知折叠语义，因此批处理中只发布最终状态。
    /// </summary>
    /// <typeparam name="TState">状态树的根状态类型。</typeparam>
    /// <param name="store">源 Store。</param>
    /// <param name="eventBus">目标事件总线。</param>
    /// <param name="publishDispatches">是否发布每次 action 分发事件。</param>
    /// <param name="publishStateChanges">是否发布状态变化事件。</param>
    /// <returns>用于拆除桥接的句柄。</returns>
    public static IDisposable BridgeToEventBus<TState>(
        this Store<TState> store,
        IEventBus eventBus,
        bool publishDispatches = true,
        bool publishStateChanges = true)
    {
        ArgumentNullException.ThrowIfNull(store);

        ArgumentNullException.ThrowIfNull(eventBus);

        IDisposable? dispatchBridge = null;
        IDisposable? stateBridge = null;

        if (publishDispatches)
        {
            dispatchBridge = store.BridgeDispatchesToEventBus(eventBus);
        }

        if (publishStateChanges)
        {
            stateBridge = store.BridgeStateChangesToEventBus(eventBus);
        }

        return new Subscription(() =>
        {
            dispatchBridge?.Dispose();
            stateBridge?.Dispose();
        });
    }

    /// <summary>
    ///     将 Store 的每次已提交 dispatch 结果桥接到 EventBus。
    ///     事件严格在 Store 状态与历史提交完成并释放内部锁之后发布，
    ///     因此订阅者读取到的始终是已提交状态且可安全触发后续分发；即使某次分发未改变状态也会发布对应事件，
    ///     而中间件或 reducer 抛出异常导致未提交的分发不会发布事件。
    /// </summary>
    /// <typeparam name="TState">状态树的根状态类型。</typeparam>
    /// <param name="store">源 Store。</param>
    /// <param name="eventBus">目标事件总线。</param>
    /// <returns>用于移除 dispatch 桥接的句柄。</returns>
    public static IDisposable BridgeDispatchesToEventBus<TState>(this Store<TState> store, IEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(store);

        ArgumentNullException.ThrowIfNull(eventBus);

        return store.RegisterPostCommitDispatchObserver(dispatchRecord =>
            eventBus.Publish(new StoreDispatchedEvent<TState>(dispatchRecord)));
    }

    /// <summary>
    ///     将 Store 的状态变化桥接到 EventBus。
    ///     该桥接复用 Store 的订阅通知语义，严格在状态提交并释放内部锁之后发布事件，且只会在状态真正变化时发布。
    /// </summary>
    /// <typeparam name="TState">状态树的根状态类型。</typeparam>
    /// <param name="store">源 Store。</param>
    /// <param name="eventBus">目标事件总线。</param>
    /// <returns>用于移除状态变化桥接的句柄。</returns>
    public static IDisposable BridgeStateChangesToEventBus<TState>(this IReadonlyStore<TState> store,
        IEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(store);

        ArgumentNullException.ThrowIfNull(eventBus);

        return store.Subscribe(state =>
            eventBus.Publish(new StoreStateChangedEvent<TState>(state, DateTimeOffset.UtcNow)));
    }
}
