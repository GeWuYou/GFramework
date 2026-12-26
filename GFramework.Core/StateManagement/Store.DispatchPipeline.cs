// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Abstractions.StateManagement;
using GFramework.Core.Events;
using Microsoft.Extensions.Logging;

namespace GFramework.Core.StateManagement;

/// <summary>
///     承载 Store 的内部派发管线、Reducer 匹配、历史记录与通知快照逻辑。
/// </summary>
public sealed partial class Store<TState>
{
    /// <summary>
    ///     执行一次完整分发管线。
    /// </summary>
    /// <param name="context">当前分发上下文。</param>
    /// <param name="middlewares">本次分发使用的中间件快照。</param>
    /// <param name="reducers">本次分发使用的 reducer 快照。</param>
    /// <param name="stateComparer">本次分发使用的状态比较器快照。</param>
    private static void ExecuteDispatchPipeline(
        StoreDispatchContext<TState> context,
        IStoreMiddleware<TState>[] middlewares,
        IReadOnlyList<IStoreReducerAdapter> reducers,
        IEqualityComparer<TState> stateComparer)
    {
        Action pipeline = () => ApplyReducers(context, reducers, stateComparer);

        for (var i = middlewares.Length - 1; i >= 0; i--)
        {
            var middleware = middlewares[i];
            var next = pipeline;
            pipeline = () => middleware.Invoke(context, next);
        }

        pipeline();
    }

    /// <summary>
    ///     对当前 action 应用所有匹配的 reducer。
    ///     reducer 会按照预先计算好的稳定顺序执行，从而在多态匹配模式下仍保持确定性的状态演进。
    /// </summary>
    /// <param name="context">当前分发上下文。</param>
    /// <param name="reducers">本次分发使用的 reducer 快照。</param>
    /// <param name="stateComparer">本次分发使用的状态比较器快照。</param>
    private static void ApplyReducers(
        StoreDispatchContext<TState> context,
        IReadOnlyList<IStoreReducerAdapter> reducers,
        IEqualityComparer<TState> stateComparer)
    {
        if (reducers.Count == 0)
        {
            context.NextState = context.PreviousState;
            context.HasStateChanged = false;
            return;
        }

        var nextState = context.PreviousState;

        // 多个 reducer 共享同一 action 类型时，后一个 reducer 以前一个 reducer 的输出作为输入，
        // 从而支持按模块拆分归约逻辑，同时保持总体状态演进顺序明确。
        foreach (var reducer in reducers)
        {
            nextState = reducer.Reduce(nextState, context.Action);
        }

        context.NextState = nextState;
        context.HasStateChanged = !stateComparer.Equals(context.PreviousState, nextState);
    }

    /// <summary>
    ///     进入一次新的 dispatch 作用域，并在状态锁内抓取本次执行所需的上下文快照。
    ///     该方法只做最短路径的共享状态访问，把 middleware/reducer 的实际执行留到锁外完成。
    /// </summary>
    /// <typeparam name="TAction">action 的具体类型。</typeparam>
    /// <param name="action">本次分发的 action。</param>
    /// <param name="middlewaresSnapshot">返回本次 dispatch 使用的中间件快照。</param>
    /// <param name="reducersSnapshot">返回本次 dispatch 使用的 reducer 快照。</param>
    /// <param name="stateComparerSnapshot">返回本次 dispatch 使用的状态比较器快照。</param>
    /// <returns>已初始化的 dispatch 上下文。</returns>
    private StoreDispatchContext<TState> EnterDispatchScope<TAction>(
        TAction action,
        out IStoreMiddleware<TState>[] middlewaresSnapshot,
        out IStoreReducerAdapter[] reducersSnapshot,
        out IEqualityComparer<TState> stateComparerSnapshot)
    {
        Debug.Assert(
            Monitor.IsEntered(_dispatchGate),
            "Caller must hold _dispatchGate before entering a dispatch scope.");

        lock (_lock)
        {
            EnsureNotDispatching();
            _isDispatching = true;

            try
            {
                var context = new StoreDispatchContext<TState>(action!, _state);
                stateComparerSnapshot = _stateComparer;
                middlewaresSnapshot = CreateMiddlewareSnapshotCore();
                reducersSnapshot = CreateReducerSnapshotCore(context.ActionType);
                return context;
            }
            catch
            {
                // 进入 dispatch 标记早于快照构建；如果这里抛异常，必须同步回滚标记，避免后续调用被永久判定为嵌套分发。
                _isDispatching = false;
                throw;
            }
        }
    }

    /// <summary>
    ///     在 dispatch 管线执行完成后提交诊断信息和状态变更，并将提交后分发观察者与状态监听器按提交顺序入队。
    ///     所有通知均在退出 dispatch 作用域并释放锁后由 <see cref="DrainPendingNotifications" /> 派发。
    /// </summary>
    /// <param name="context">刚完成 middleware/reducer 管线的 dispatch 上下文。</param>
    /// <returns>若当前未处于批处理中（应立即在释放 <see cref="_dispatchGate" /> 后排空通知）则返回 <see langword="true" />。</returns>
    private bool CommitDispatchAndEnqueueNotifications(StoreDispatchContext<TState> context)
    {
        Debug.Assert(
            Monitor.IsEntered(_dispatchGate),
            "Caller must hold _dispatchGate before committing a dispatch result.");

        lock (_lock)
        {
            var dispatchRecord = new StoreDispatchRecord<TState>(
                context.Action,
                context.PreviousState,
                context.NextState,
                context.HasStateChanged,
                context.DispatchedAt);
            _lastActionType = context.ActionType;
            _lastDispatchRecord = dispatchRecord;

            var dispatchObserversSnapshot = CreateDispatchObserverSnapshotCore();
            Action<TState>[] listenersSnapshot = [];
            TState notificationState = default!;

            if (context.HasStateChanged)
            {
                ApplyCommittedStateChange(context.NextState, context.DispatchedAt, context.Action);
                listenersSnapshot = CaptureListenersOrDeferNotification(context.NextState, out notificationState);
            }

            if (dispatchObserversSnapshot.Length > 0)
            {
                _pendingNotifications.Enqueue(new PendingNotification
                {
                    DispatchObservers = dispatchObserversSnapshot,
                    DispatchRecord = dispatchRecord,
                });
            }

            if (listenersSnapshot.Length > 0)
            {
                _pendingNotifications.Enqueue(new PendingNotification
                {
                    StateListeners = listenersSnapshot,
                    State = notificationState,
                });
            }

            return _batchDepth == 0;
        }
    }

    private Action<StoreDispatchRecord<TState>>[] CreateDispatchObserverSnapshotCore()
    {
        Debug.Assert(
            Monitor.IsEntered(_lock),
            "Caller must hold _lock before invoking CreateDispatchObserverSnapshotCore.");

        if (_dispatchObservers.Count == 0)
        {
            return [];
        }

        var snapshot = new Action<StoreDispatchRecord<TState>>[_dispatchObservers.Count];
        for (var i = 0; i < _dispatchObservers.Count; i++)
        {
            snapshot[i] = _dispatchObservers[i].Observer;
        }

        return snapshot;
    }

    /// <summary>
    ///     退出当前 dispatch 作用域，允许后续 dispatch 或历史控制继续进入。
    /// </summary>
    private void ExitDispatchScope()
    {
        lock (_lock)
        {
            _isDispatching = false;
        }
    }

    /// <summary>
    ///     确保当前 Store 没有发生重入分发或在 dispatch 中执行历史控制。
    /// </summary>
    /// <exception cref="InvalidOperationException">当检测到重入分发时抛出。</exception>
    private void EnsureNotDispatching()
    {
        if (_isDispatching)
        {
            throw new InvalidOperationException("Nested dispatch on the same store is not allowed.");
        }
    }

    /// <summary>
    ///     将新的已提交状态应用到 Store。
    ///     该方法负责统一更新当前状态、最后变更时间和历史缓冲区，避免 dispatch 与 time-travel 路径产生分叉语义。
    /// </summary>
    /// <param name="nextState">要提交的新状态。</param>
    /// <param name="changedAt">状态生效时间。</param>
    /// <param name="action">触发该状态的 action；若本次变化不是由 dispatch 触发，则为 <see langword="null"/>。</param>
    private void ApplyCommittedStateChange(TState nextState, DateTimeOffset changedAt, object? action)
    {
        _state = nextState;
        _lastStateChangedAt = changedAt;
        RecordHistoryEntry(nextState, changedAt, action);
    }

    /// <summary>
    ///     从当前订阅集合中提取需要立即通知的监听器快照，并为尚未激活的初始化订阅保存待补发状态。
    /// </summary>
    /// <param name="nextState">本次分发后的最新状态。</param>
    /// <returns>需要在锁外立即调用的监听器快照。</returns>
    private Action<TState>[] SnapshotListenersForNotification(TState nextState)
    {
        if (_listeners.Count == 0)
        {
            return [];
        }

        var activeListeners = new List<Action<TState>>(_listeners.Count);
        foreach (var subscription in _listeners)
        {
            if (!subscription.IsSubscribed)
            {
                continue;
            }

            if (subscription.IsActive)
            {
                activeListeners.Add(subscription.Listener);
                continue;
            }

            subscription.PendingState = nextState;
            subscription.HasPendingState = true;
        }

        return activeListeners.Count > 0 ? [.. activeListeners] : [];
    }

    /// <summary>
    ///     根据当前批处理状态决定是立即提取监听器快照，还是把通知折叠到批处理尾部。
    /// </summary>
    /// <param name="nextState">最新状态快照。</param>
    /// <param name="notificationState">若需要立即通知，则返回要回放给监听器的状态。</param>
    /// <returns>需要立即通知的监听器快照；若处于批处理阶段则返回空数组。</returns>
    private Action<TState>[] CaptureListenersOrDeferNotification(TState nextState, out TState notificationState)
    {
        if (_batchDepth > 0)
        {
            _pendingBatchState = nextState;
            _hasPendingBatchNotification = true;
            notificationState = default!;
            return [];
        }

        notificationState = nextState;
        return SnapshotListenersForNotification(nextState);
    }

    /// <summary>
    ///     为当前中间件链创建快照。
    ///     调用该方法时必须已经持有状态锁，从而避免额外的锁重入和快照时序歧义。
    /// </summary>
    /// <returns>当前中间件链的快照；若未注册则返回空数组。</returns>
    private IStoreMiddleware<TState>[] CreateMiddlewareSnapshotCore()
    {
        Debug.Assert(
            Monitor.IsEntered(_lock),
            "Caller must hold _lock before invoking CreateMiddlewareSnapshotCore to avoid concurrency bugs.");

        if (_middlewares.Count == 0)
        {
            return [];
        }

        var snapshot = new IStoreMiddleware<TState>[_middlewares.Count];
        for (var i = 0; i < _middlewares.Count; i++)
        {
            snapshot[i] = _middlewares[i].Middleware;
        }

        return snapshot;
    }

    /// <summary>
    ///     为当前 action 类型创建 reducer 快照。
    ///     在精确匹配模式下只读取一个注册桶；在多态模式下会按稳定排序规则合并可赋值的基类和接口注册。
    /// </summary>
    /// <param name="actionType">当前分发的 action 类型。</param>
    /// <returns>对应 action 类型的 reducer 快照；若未注册则返回空数组。</returns>
    private IStoreReducerAdapter[] CreateReducerSnapshotCore(Type actionType)
    {
        Debug.Assert(
            Monitor.IsEntered(_lock),
            "Caller must hold _lock before invoking CreateReducerSnapshotCore to avoid concurrency bugs.");

        if (_actionMatchingMode == StoreActionMatchingMode.ExactTypeOnly)
        {
            return CreateExactReducerSnapshot(actionType);
        }

        return CreateAssignableReducerSnapshot(actionType);
    }

    /// <summary>
    ///     为精确类型匹配模式创建 reducer 快照。
    /// </summary>
    /// <param name="actionType">当前 action 的运行时类型。</param>
    /// <returns>精确匹配到的 reducer 快照；若未注册则返回空数组。</returns>
    private IStoreReducerAdapter[] CreateExactReducerSnapshot(Type actionType)
    {
        if (!_reducers.TryGetValue(actionType, out var exactReducers) || exactReducers.Count == 0)
        {
            return [];
        }

        var exactSnapshot = new IStoreReducerAdapter[exactReducers.Count];
        for (var i = 0; i < exactReducers.Count; i++)
        {
            exactSnapshot[i] = exactReducers[i].Adapter;
        }

        return exactSnapshot;
    }

    /// <summary>
    ///     为多态匹配模式创建 reducer 快照。
    ///     该路径会收集所有可赋值的注册桶，并按“精确类型 -> 基类距离 -> 接口 -> 注册顺序”的稳定规则排序。
    /// </summary>
    /// <param name="actionType">当前 action 的运行时类型。</param>
    /// <returns>多态模式下的 reducer 快照；若未注册则返回空数组。</returns>
    private IStoreReducerAdapter[] CreateAssignableReducerSnapshot(Type actionType)
    {
        var matches = CollectReducerMatches(actionType);
        if (matches is null || matches.Count == 0)
        {
            return [];
        }

        matches.Sort(CompareReducerMatch);

        var snapshot = new IStoreReducerAdapter[matches.Count];
        for (var i = 0; i < matches.Count; i++)
        {
            snapshot[i] = matches[i].Adapter;
        }

        return snapshot;
    }

    /// <summary>
    ///     收集当前 action 类型可命中的 reducer 注册，并附带稳定排序所需的匹配元数据。
    /// </summary>
    /// <param name="actionType">当前 action 的运行时类型。</param>
    /// <returns>匹配结果列表；若没有任何匹配则返回 <see langword="null"/>。</returns>
    private List<ReducerMatch>? CollectReducerMatches(Type actionType)
    {
        List<ReducerMatch>? matches = null;

        foreach (var reducerBucket in _reducers)
        {
            if (!TryCreateReducerMatch(actionType, reducerBucket.Key, out var matchCategory,
                    out var inheritanceDistance))
            {
                continue;
            }

            matches ??= [];
            foreach (var registration in reducerBucket.Value)
            {
                matches.Add(new ReducerMatch(
                    registration.Adapter,
                    registration.Sequence,
                    matchCategory,
                    inheritanceDistance));
            }
        }

        return matches;
    }

    /// <summary>
    ///     比较两个 reducer 匹配结果的优先级，保证多态匹配下的执行顺序稳定可预测。
    /// </summary>
    /// <param name="left">左侧匹配结果。</param>
    /// <param name="right">右侧匹配结果。</param>
    /// <returns>排序比较结果。</returns>
    private static int CompareReducerMatch(ReducerMatch left, ReducerMatch right)
    {
        var categoryComparison = left.MatchCategory.CompareTo(right.MatchCategory);
        if (categoryComparison != 0)
        {
            return categoryComparison;
        }

        var distanceComparison = left.InheritanceDistance.CompareTo(right.InheritanceDistance);
        if (distanceComparison != 0)
        {
            return distanceComparison;
        }

        return left.Sequence.CompareTo(right.Sequence);
    }

    /// <summary>
    ///     判断指定 reducer 注册类型是否能匹配当前 action 类型，并给出用于稳定排序的分类信息。
    /// </summary>
    /// <param name="actionType">当前 action 的运行时类型。</param>
    /// <param name="registeredActionType">reducer 注册时声明的 action 类型。</param>
    /// <param name="matchCategory">匹配分类：0 为精确类型，1 为基类，2 为接口。</param>
    /// <param name="inheritanceDistance">继承距离，值越小表示越接近当前 action 类型。</param>
    /// <returns>若可以匹配则返回 <see langword="true"/>。</returns>
    private static bool TryCreateReducerMatch(
        Type actionType,
        Type registeredActionType,
        out int matchCategory,
        out int inheritanceDistance)
    {
        if (registeredActionType == actionType)
        {
            matchCategory = 0;
            inheritanceDistance = 0;
            return true;
        }

        if (!registeredActionType.IsAssignableFrom(actionType))
        {
            matchCategory = default;
            inheritanceDistance = default;
            return false;
        }

        if (registeredActionType.IsInterface)
        {
            matchCategory = 2;
            inheritanceDistance = 0;
            return true;
        }

        matchCategory = 1;
        inheritanceDistance = GetInheritanceDistance(actionType, registeredActionType);
        return true;
    }

    /// <summary>
    ///     计算当前 action 类型到目标基类的继承距离。
    ///     距离越小表示基类越接近当前 action 类型，在多态匹配排序中优先级越高。
    /// </summary>
    /// <param name="actionType">当前 action 的运行时类型。</param>
    /// <param name="registeredActionType">reducer 注册时声明的基类类型。</param>
    /// <returns>从当前 action 到目标基类的继承层级数。</returns>
    private static int GetInheritanceDistance(Type actionType, Type registeredActionType)
    {
        var distance = 0;
        var currentType = actionType;

        while (currentType != registeredActionType && currentType.BaseType is not null)
        {
            currentType = currentType.BaseType;
            distance++;
        }

        return distance;
    }

    /// <summary>
    ///     记录一条新的历史快照。
    ///     当当前游标不在时间线末尾时，会先裁掉 redo 分支，再追加新的状态快照。
    /// </summary>
    /// <param name="state">要记录的状态快照。</param>
    /// <param name="recordedAt">历史记录时间。</param>
    /// <param name="action">触发该状态的 action；若为空则表示当前变化不应写入历史。</param>
    private void RecordHistoryEntry(TState state, DateTimeOffset recordedAt, object? action)
    {
        if (_historyCapacity == 0)
        {
            return;
        }

        if (action is null)
        {
            return;
        }

        if (_historyIndex >= 0 && _historyIndex < _history.Count - 1)
        {
            _history.RemoveRange(_historyIndex + 1, _history.Count - _historyIndex - 1);
        }

        _history.Add(new StoreHistoryEntry<TState>(state, recordedAt, action));
        _historyIndex = _history.Count - 1;

        if (_history.Count <= _historyCapacity)
        {
            return;
        }

        var overflow = _history.Count - _historyCapacity;
        _history.RemoveRange(0, overflow);
        _historyIndex = Math.Max(0, _historyIndex - overflow);
    }

    /// <summary>
    ///     将当前状态重置为新的历史锚点。
    ///     该操作用于 Store 初始化和显式清空历史后重新建立时间线起点。
    /// </summary>
    /// <param name="recordedAt">锚点记录时间。</param>
    private void ResetHistoryToCurrentState(DateTimeOffset recordedAt)
    {
        _history.Clear();
        _history.Add(new StoreHistoryEntry<TState>(_state, recordedAt));
        _historyIndex = 0;
    }

    /// <summary>
    ///     将当前状态移动到指定历史索引。
    ///     该方法统一承载 Undo、Redo 和显式时间旅行路径，确保通知与批处理语义保持一致。
    /// </summary>
    /// <param name="historyIndexOrOffset">目标索引或相对偏移量。</param>
    /// <param name="isRelative">是否按相对偏移量解释 <paramref name="historyIndexOrOffset"/>。</param>
    /// <param name="argumentName">参数名，用于异常信息。</param>
    /// <param name="emptyHistoryMessage">当相对跳转无可用历史时的错误信息；绝对跳转场景传 <see langword="null"/>。</param>
    private void MoveToHistoryIndex(
        int historyIndexOrOffset,
        bool isRelative,
        string argumentName,
        string? emptyHistoryMessage)
    {
        var shouldDrainNotifications = false;

        lock (_dispatchGate)
        {
            lock (_lock)
            {
                EnsureNotDispatching();
                EnsureHistoryEnabled();

                var targetIndex = isRelative ? _historyIndex + historyIndexOrOffset : historyIndexOrOffset;
                if (targetIndex < 0 || targetIndex >= _history.Count)
                {
                    if (isRelative)
                    {
                        throw new InvalidOperationException(emptyHistoryMessage);
                    }

                    throw new ArgumentOutOfRangeException(argumentName, historyIndexOrOffset,
                        "History index is out of range.");
                }

                if (targetIndex == _historyIndex)
                {
                    return;
                }

                _historyIndex = targetIndex;
                var targetState = _history[targetIndex].State;
                _state = targetState;
                _lastStateChangedAt = DateTimeOffset.UtcNow;
                var listenersSnapshot = CaptureListenersOrDeferNotification(targetState, out var notificationState);
                if (listenersSnapshot.Length > 0)
                {
                    _pendingNotifications.Enqueue(new PendingNotification
                    {
                        StateListeners = listenersSnapshot,
                        State = notificationState,
                    });
                }

                shouldDrainNotifications = _batchDepth == 0;
            }
        }

        if (shouldDrainNotifications)
        {
            DrainPendingNotifications();
        }
    }

    /// <summary>
    ///     确保当前 Store 已启用历史缓冲区。
    /// </summary>
    /// <exception cref="InvalidOperationException">当历史记录未启用时抛出。</exception>
    private void EnsureHistoryEnabled()
    {
        if (_historyCapacity == 0)
        {
            throw new InvalidOperationException("History is not enabled for this store.");
        }
    }
}
