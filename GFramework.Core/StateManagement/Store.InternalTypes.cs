// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Abstractions.StateManagement;
using GFramework.Core.Events;
using Microsoft.Extensions.Logging;

namespace GFramework.Core.StateManagement;

/// <summary>
///     承载 Store 内部使用的 Reducer 适配器、中间件与订阅包装类型。
/// </summary>
public sealed partial class Store<TState>
{
    /// <summary>
    ///     适配不同 action 类型 reducer 的内部统一接口。
    ///     Store 通过该接口在运行时按 action 具体类型执行 reducer，而不暴露内部装配细节。
    /// </summary>
    private interface IStoreReducerAdapter
    {
        /// <summary>
        ///     使用当前 action 对状态进行一次归约。
        /// </summary>
        /// <param name="currentState">当前状态。</param>
        /// <param name="action">分发中的 action。</param>
        /// <returns>归约后的下一状态。</returns>
        TState Reduce(TState currentState, object action);
    }

    /// <summary>
    ///     基于强类型 reducer 的适配器实现。
    ///     该适配器仅负责安全地完成 object 到 action 类型的转换，然后委托给真实 reducer。
    /// </summary>
    /// <typeparam name="TAction">当前适配器负责处理的 action 类型。</typeparam>
    private sealed class ReducerAdapter<TAction>(IReducer<TState, TAction> reducer) : IStoreReducerAdapter
    {
        /// <summary>
        ///     包装后的强类型 reducer 实例。
        /// </summary>
        private readonly IReducer<TState, TAction> _reducer =
            reducer ?? throw new ArgumentNullException(nameof(reducer));

        /// <summary>
        ///     将运行时 action 转换为强类型 action 后执行归约。
        /// </summary>
        /// <param name="currentState">当前状态。</param>
        /// <param name="action">运行时 action。</param>
        /// <returns>归约后的下一状态。</returns>
        public TState Reduce(TState currentState, object action)
        {
            return _reducer.Reduce(currentState, (TAction)action);
        }
    }

    /// <summary>
    ///     表示一条 reducer 注册记录。
    ///     该包装对象为运行时注销提供稳定身份，并携带全局序号以支撑多态匹配时的稳定排序。
    /// </summary>
    private sealed class ReducerRegistration(IStoreReducerAdapter adapter, long sequence)
    {
        /// <summary>
        ///     获取真正执行归约的内部适配器。
        /// </summary>
        public IStoreReducerAdapter Adapter { get; } = adapter;

        /// <summary>
        ///     获取该 reducer 的全局注册序号。
        /// </summary>
        public long Sequence { get; } = sequence;
    }

    /// <summary>
    ///     表示一次多态 reducer 匹配结果。
    ///     该结构在创建快照时缓存排序所需元数据，避免排序阶段重复计算类型关系。
    /// </summary>
    private sealed class ReducerMatch(
        IStoreReducerAdapter adapter,
        long sequence,
        int matchCategory,
        int inheritanceDistance)
    {
        /// <summary>
        ///     获取匹配到的 reducer 适配器。
        /// </summary>
        public IStoreReducerAdapter Adapter { get; } = adapter;

        /// <summary>
        ///     获取 reducer 的全局注册序号。
        /// </summary>
        public long Sequence { get; } = sequence;

        /// <summary>
        ///     获取匹配分类：0 为精确类型，1 为基类，2 为接口。
        /// </summary>
        public int MatchCategory { get; } = matchCategory;

        /// <summary>
        ///     获取继承距离。
        ///     该值越小表示注册类型越接近当前 action 类型。
        /// </summary>
        public int InheritanceDistance { get; } = inheritanceDistance;
    }

    /// <summary>
    ///     基于委托的 reducer 适配器实现，便于快速在测试和应用代码中声明 reducer。
    /// </summary>
    /// <typeparam name="TAction">当前适配器负责处理的 action 类型。</typeparam>
    private sealed class DelegateReducer<TAction>(Func<TState, TAction, TState> reducer) : IReducer<TState, TAction>
    {
        /// <summary>
        ///     真正执行归约的委托。
        /// </summary>
        private readonly Func<TState, TAction, TState> _reducer =
            reducer ?? throw new ArgumentNullException(nameof(reducer));

        /// <summary>
        ///     执行一次委托归约。
        /// </summary>
        /// <param name="currentState">当前状态。</param>
        /// <param name="action">当前 action。</param>
        /// <returns>归约后的下一状态。</returns>
        public TState Reduce(TState currentState, TAction action)
        {
            return _reducer(currentState, action);
        }
    }

    /// <summary>
    ///     表示一条中间件注册记录。
    ///     通过显式注册对象而不是直接存储中间件实例，可在重复注册同一实例时保持精确注销。
    /// </summary>
    private sealed class MiddlewareRegistration(IStoreMiddleware<TState> middleware)
    {
        /// <summary>
        ///     获取注册的中间件实例。
        /// </summary>
        public IStoreMiddleware<TState> Middleware { get; } = middleware;
    }

    /// <summary>
    ///     表示一条提交后分发观察者注册记录，确保重复注册同一委托时仍可按句柄精确注销。
    /// </summary>
    private sealed class DispatchObserverRegistration(Action<StoreDispatchRecord<TState>> observer)
    {
        /// <summary>
        ///     获取提交后调用的分发观察者回调。
        /// </summary>
        public Action<StoreDispatchRecord<TState>> Observer { get; } = observer;
    }

    /// <summary>
    ///     表示一条待在锁外按提交顺序派发的通知项（状态变化监听器或提交后分发观察者）。
    /// </summary>
    private readonly struct PendingNotification
    {
        /// <summary>
        ///     获取状态变化监听器快照；分发通知项为 <see langword="null" />。
        /// </summary>
        public Action<TState>[]? StateListeners
        {
            get; init;
        }

        /// <summary>
        ///     获取状态变化通知对应的已提交状态快照。
        /// </summary>
        public TState State
        {
            get; init;
        }

        /// <summary>
        ///     获取分发观察者快照；状态变化通知项为 <see langword="null" />。
        /// </summary>
        public Action<StoreDispatchRecord<TState>>[]? DispatchObservers
        {
            get; init;
        }

        /// <summary>
        ///     获取分发通知对应的已提交分发记录。
        /// </summary>
        public StoreDispatchRecord<TState>? DispatchRecord
        {
            get; init;
        }
    }

    /// <summary>
    ///     表示一个 Store 状态监听订阅。
    ///     该对象用于支持初始化回放与正式订阅之间的原子衔接，避免 SubscribeWithInitValue 漏掉状态变化。
    /// </summary>
    private sealed class ListenerSubscription(Action<TState> listener)
    {
        /// <summary>
        ///     获取订阅回调。
        /// </summary>
        public Action<TState> Listener { get; } = listener;

        /// <summary>
        ///     获取或设置订阅是否已激活。
        ///     非激活状态表示正在执行初始化回放，此时新的状态变化会被暂存为待补发值。
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        ///     获取或设置订阅是否仍然有效。
        /// </summary>
        public bool IsSubscribed { get; set; } = true;

        /// <summary>
        ///     获取或设置是否存在待补发的最新状态。
        /// </summary>
        public bool HasPendingState
        {
            get; set;
        }

        /// <summary>
        ///     获取或设置初始化阶段积累的最新状态。
        /// </summary>
        public TState PendingState { get; set; } = default!;
    }
}
