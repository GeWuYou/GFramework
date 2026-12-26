// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Abstractions.StateManagement;
using GFramework.Core.Events;
using Microsoft.Extensions.Logging;

namespace GFramework.Core.StateManagement;

/// <summary>
///     集中式状态容器的默认实现，用于统一管理复杂状态树的读取、归约和订阅通知。
///     该类型定位于现有 BindableProperty 之上的可选能力，适合跨模块共享、需要统一变更入口、
///     支持调试历史或需要中间件/诊断能力的状态场景，而不是替代所有简单字段级响应式属性。
/// </summary>
/// <typeparam name="TState">状态树的根状态类型。</typeparam>
public sealed partial class Store<TState> : IStore<TState>, IStoreDiagnostics<TState>
{
    /// <summary>
    ///     当前 Store 使用的 action 匹配策略。
    /// </summary>
    private readonly StoreActionMatchingMode _actionMatchingMode;

    /// <summary>
    ///     Dispatch 串行化门闩。
    ///     该锁保证任意时刻只有一个 action 管线或历史跳转在提交状态，从而保持状态演进顺序确定，
    ///     同时避免让耗时 middleware / reducer 长时间占用状态锁。
    /// </summary>
    private readonly object _dispatchGate = new();

    /// <summary>
    ///     历史快照缓冲区。
    ///     当容量为 0 时该集合始终为空；启用后会保留当前时间线上的最近若干个状态快照。
    /// </summary>
    private readonly List<StoreHistoryEntry<TState>> _history = [];

    /// <summary>
    ///     历史缓冲区容量。
    ///     该容量包含当前状态锚点，因此容量越小，可撤销的步数也越少。
    /// </summary>
    private readonly int _historyCapacity;

    /// <summary>
    ///     当前状态变化订阅者列表。
    ///     使用显式订阅对象而不是委托链，便于处理原子初始化订阅、挂起补发和精确解绑。
    /// </summary>
    private readonly List<ListenerSubscription> _listeners = [];

    /// <summary>
    ///     Store 内部所有可变状态的同步锁。
    ///     该锁仅保护状态快照、订阅集合、缓存选择视图、历史记录和注册表本身的短临界区访问。
    /// </summary>
    private readonly object _lock = new();

    /// <summary>
    ///     已注册的中间件链，按添加顺序执行。
    ///     每个条目都持有稳定身份，便于通过注销句柄精确移除而不影响其他同类中间件。
    ///     Dispatch 开始时会抓取快照，因此运行中的分发不会受到后续注册变化影响。
    /// </summary>
    private readonly List<MiddlewareRegistration> _middlewares = [];

    /// <summary>
    ///     已注册的提交后分发观察者列表，用于在状态提交并释放分发锁之后发布桥接事件。
    /// </summary>
    private readonly List<DispatchObserverRegistration> _dispatchObservers = [];

    /// <summary>
    ///     按 action 注册类型组织的 reducer 注册表。
    ///     默认使用精确类型匹配；启用多态匹配时，会在分发时按确定性的优先级扫描可赋值类型。
    /// </summary>
    private readonly Dictionary<Type, List<ReducerRegistration>> _reducers = [];

    /// <summary>
    ///     已缓存的局部状态选择视图。
    ///     该缓存用于避免高频访问的 Model 属性在每次 getter 调用时都创建新的选择对象。
    /// </summary>
    private readonly Dictionary<string, object> _selectionCache = [];

    /// <summary>
    ///     用于判断状态是否发生有效变化的比较器。
    /// </summary>
    private readonly IEqualityComparer<TState> _stateComparer;

    /// <summary>
    ///     当前最外层批处理进入前的初始状态快照，用于在批处理结束时判断净状态是否发生变化。
    /// </summary>
    private TState _batchInitialState = default!;

    /// <summary>
    ///     当前批处理嵌套深度。
    ///     大于 0 时会推迟状态通知，直到最外层批处理结束。
    /// </summary>
    private int _batchDepth;

    /// <summary>
    ///     当前批处理中是否有待发送的最终状态通知。
    /// </summary>
    private bool _hasPendingBatchNotification;
    private readonly Queue<PendingNotification> _pendingNotifications = new();
    private bool _isDrainingNotifications;

    /// <summary>
    ///     当前历史游标位置。
    ///     当未启用历史记录时，该值保持为 -1。
    /// </summary>
    private int _historyIndex = -1;

    /// <summary>
    ///     标记当前 Store 是否正在执行分发。
    ///     该标记用于阻止同一 Store 的重入分发或在 dispatch 中执行历史跳转，避免产生难以推导的执行顺序。
    /// </summary>
    private bool _isDispatching;

    /// <summary>
    ///     最近一次分发的 action 类型。
    /// </summary>
    private Type? _lastActionType;

    /// <summary>
    ///     最近一次分发记录。
    /// </summary>
    private StoreDispatchRecord<TState>? _lastDispatchRecord;

    /// <summary>
    ///     最近一次真正改变状态的时间戳。
    /// </summary>
    private DateTimeOffset? _lastStateChangedAt;

    /// <summary>
    ///     reducer 注册序号。
    ///     该序号用于在多态匹配时为不同注册桶提供跨类型的稳定排序键。
    /// </summary>
    private long _nextReducerSequence;

    /// <summary>
    ///     当前批处理中最后一个应通知给订阅者的状态快照。
    /// </summary>
    private TState _pendingBatchState = default!;

    /// <summary>
    ///     当前 Store 持有的状态快照。
    /// </summary>
    private TState _state;

    /// <summary>
    ///     初始化一个新的 Store。
    /// </summary>
    /// <param name="initialState">Store 的初始状态。</param>
    /// <param name="comparer">状态比较器；未提供时使用 <see cref="EqualityComparer{T}.Default"/>。</param>
    /// <param name="historyCapacity">历史缓冲区容量；0 表示不启用历史记录。</param>
    /// <param name="actionMatchingMode">reducer 的 action 匹配策略。</param>
    /// <param name="observerLogger">Diagnostics for committed-state observers; defaults to Trace.</param>
    /// <exception cref="ArgumentOutOfRangeException">当 <paramref name="historyCapacity"/> 小于 0 时抛出。</exception>
    public Store(
        TState initialState,
        IEqualityComparer<TState>? comparer = null,
        int historyCapacity = 0,
        StoreActionMatchingMode actionMatchingMode = StoreActionMatchingMode.ExactTypeOnly,
        ILogger? observerLogger = null)
    {
        if (historyCapacity < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(historyCapacity), historyCapacity,
                "History capacity cannot be negative.");
        }

        _observerLogger = observerLogger;
        _state = initialState;
        _stateComparer = comparer ?? EqualityComparer<TState>.Default;
        _historyCapacity = historyCapacity;
        _actionMatchingMode = actionMatchingMode;

        if (_historyCapacity > 0)
        {
            ResetHistoryToCurrentState(DateTimeOffset.UtcNow);
        }
    }

    /// <summary>
    ///     获取当前状态快照。
    /// </summary>
    public TState State
    {
        get
        {
            lock (_lock)
            {
                return _state;
            }
        }
    }

    /// <summary>
    ///     获取当前是否可以撤销到更早的历史状态。
    /// </summary>
    public bool CanUndo
    {
        get
        {
            lock (_lock)
            {
                return _historyCapacity > 0 && _historyIndex > 0;
            }
        }
    }

    /// <summary>
    ///     获取当前是否可以重做到更晚的历史状态。
    /// </summary>
    public bool CanRedo
    {
        get
        {
            lock (_lock)
            {
                return _historyCapacity > 0 && _historyIndex >= 0 && _historyIndex < _history.Count - 1;
            }
        }
    }

    /// <summary>
    ///     分发一个 action 并按顺序执行匹配的 reducer。
    /// </summary>
    /// <typeparam name="TAction">action 的具体类型。</typeparam>
    /// <param name="action">要分发的 action。</param>
    /// <exception cref="ArgumentNullException">当 <paramref name="action"/> 为 <see langword="null"/> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">当同一 Store 发生重入分发时抛出。</exception>
    public void Dispatch<TAction>(TAction action)
    {
        ArgumentNullException.ThrowIfNull(action);

        var enteredDispatchScope = false;
        var shouldDrainNotifications = false;

        lock (_dispatchGate)
        {
            try
            {
                var context = EnterDispatchScope(
                    action,
                    out var middlewaresSnapshot,
                    out var reducersSnapshot,
                    out var stateComparerSnapshot);

                enteredDispatchScope = true;

                // middleware 和 reducer 可能包含较重的同步逻辑，因此仅持有 dispatch 串行门，
                // 不占用状态锁，让读取、订阅和注册操作只在需要访问共享状态时短暂阻塞。
                ExecuteDispatchPipeline(context, middlewaresSnapshot, reducersSnapshot, stateComparerSnapshot);

                shouldDrainNotifications = CommitDispatchAndEnqueueNotifications(context);
            }
            finally
            {
                if (enteredDispatchScope)
                {
                    ExitDispatchScope();
                }
            }
        }

        if (shouldDrainNotifications)
        {
            DrainPendingNotifications();
        }
    }

    /// <summary>
    ///     将当前状态回退到上一个历史点。
    /// </summary>
    /// <exception cref="InvalidOperationException">当历史缓冲区未启用，或当前已经没有可撤销的历史点时抛出。</exception>
    public void Undo()
    {
        MoveToHistoryIndex(-1, isRelative: true, nameof(Undo), "No earlier history entry is available for undo.");
    }

    /// <summary>
    ///     将当前状态前进到下一个历史点。
    /// </summary>
    /// <exception cref="InvalidOperationException">当历史缓冲区未启用，或当前已经没有可重做的历史点时抛出。</exception>
    public void Redo()
    {
        MoveToHistoryIndex(1, isRelative: true, nameof(Redo), "No later history entry is available for redo.");
    }

    /// <summary>
    ///     跳转到指定索引的历史点。
    /// </summary>
    /// <param name="historyIndex">目标历史索引，从 0 开始。</param>
    /// <exception cref="InvalidOperationException">当历史缓冲区未启用时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">当 <paramref name="historyIndex"/> 超出历史范围时抛出。</exception>
    public void TimeTravelTo(int historyIndex)
    {
        MoveToHistoryIndex(historyIndex, isRelative: false, nameof(historyIndex), emptyHistoryMessage: null);
    }

    /// <summary>
    ///     清空当前撤销/重做历史，并以当前状态作为新的历史锚点。
    /// </summary>
    public void ClearHistory()
    {
        lock (_dispatchGate)
        {
            lock (_lock)
            {
                EnsureNotDispatching();
                if (_historyCapacity == 0)
                {
                    return;
                }

                ResetHistoryToCurrentState(DateTimeOffset.UtcNow);
            }
        }
    }

    /// <summary>
    ///     将多个状态操作合并到一个批处理中执行。
    ///     批处理会独占分发门闩 <see cref="_dispatchGate" />，避免并发线程的分发被劫持到当前批次；
    ///     批处理内的状态变化会立即提交，通知会在最外层批处理结束后折叠为一次最终回放（若净状态未变化则跳过通知）。
    /// </summary>
    /// <param name="batchAction">批处理主体。</param>
    /// <exception cref="ArgumentNullException">当 <paramref name="batchAction"/> 为 <see langword="null"/> 时抛出。</exception>
    public void RunInBatch(Action batchAction)
    {
        ArgumentNullException.ThrowIfNull(batchAction);

        var shouldDrainNotifications = false;
        Exception? batchException = null;

        try
        {
            lock (_dispatchGate)
            {
                lock (_lock)
                {
                    if (_batchDepth == 0)
                    {
                        _batchInitialState = _state;
                    }

                    _batchDepth++;
                }

                try
                {
                    batchAction();
                }
                catch (Exception ex)
                {
                    batchException = ex;
                    throw;
                }
                finally
                {
                    lock (_lock)
                    {
                        var listenersSnapshot = CompleteBatchLocked(out var notificationState);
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
            }
        }
        finally
        {
            // 在释放 _dispatchGate 之后按提交顺序排空已提交的通知与事件（即便批次后续步骤抛异常），
            // 既避免监听器等待其他线程 Dispatch 时死锁，又防止先前已提交的状态变化滞留在队列中。
            if (shouldDrainNotifications)
            {
                DrainPendingNotificationsAfterBatch(batchException);
            }
        }
    }

    private void DrainPendingNotificationsAfterBatch(Exception? batchException)
    {
        if (batchException is null)
        {
            DrainPendingNotifications();
            return;
        }

        try
        {
            DrainPendingNotifications();
        }
        catch
        {
            // 优先向外传播触发批处理失败的原始异常。
        }
    }

    private void DrainPendingNotifications()
    {
        lock (_lock)
        {
            if (_isDrainingNotifications)
            {
                return;
            }

            _isDrainingNotifications = true;
        }

        try
        {
            while (true)
            {
                PendingNotification next;
                lock (_lock)
                {
                    if (_pendingNotifications.Count == 0)
                    {
                        _isDrainingNotifications = false;
                        return;
                    }

                    next = _pendingNotifications.Dequeue();
                }

                if (next.DispatchObservers is { } dispatchObservers && next.DispatchRecord is { } dispatchRecord)
                {
                    NotifyDispatchObservers(dispatchObservers, dispatchRecord);
                }
                else if (next.StateListeners is { } stateListeners)
                {
                    NotifyListeners(stateListeners, next.State);
                }
            }
        }
        catch
        {
            lock (_lock)
            {
                _isDrainingNotifications = false;
            }

            throw;
        }
    }

    private Action<TState>[] CompleteBatchLocked(out TState notificationState)
    {
        notificationState = default!;
        if (_batchDepth == 0)
        {
            Debug.Fail("Batch depth is already zero during RunInBatch cleanup.");
            return [];
        }

        _batchDepth--;
        if (_batchDepth != 0)
        {
            return [];
        }

        var batchInitialState = _batchInitialState;
        _batchInitialState = default!;
        if (!_hasPendingBatchNotification)
        {
            return [];
        }

        var finalBatchState = _pendingBatchState;
        _pendingBatchState = default!;
        _hasPendingBatchNotification = false;

        // 仅当最外层批处理结束后的净状态相对进入批处理前确实发生变化时才通知监听器。
        if (_stateComparer.Equals(batchInitialState, finalBatchState))
        {
            return [];
        }

        notificationState = finalBatchState;
        return SnapshotListenersForNotification(notificationState);
    }

    /// <summary>
    ///     订阅状态变化通知。
    /// </summary>
    /// <param name="listener">状态变化时的监听器。</param>
    /// <returns>用于取消订阅的句柄。</returns>
    /// <exception cref="ArgumentNullException">当 <paramref name="listener"/> 为 <see langword="null"/> 时抛出。</exception>
    public IDisposable Subscribe(Action<TState> listener)
    {
        ArgumentNullException.ThrowIfNull(listener);

        var subscription = new ListenerSubscription(listener);

        lock (_lock)
        {
            _listeners.Add(subscription);
        }

        return new Subscription(() => UnSubscribe(subscription));
    }

    /// <summary>
    ///     订阅状态变化通知，并立即回放当前状态。
    ///     若初始回放期间发生并发状态提交，会保持挂起并按序排空后再原子切换为正式订阅，防止旧补发状态晚于新实时通知到达。
    /// </summary>
    /// <param name="listener">状态变化时的监听器。</param>
    /// <returns>用于取消订阅的句柄。</returns>
    /// <exception cref="ArgumentNullException">当 <paramref name="listener"/> 为 <see langword="null"/> 时抛出。</exception>
    public IDisposable SubscribeWithInitValue(Action<TState> listener)
    {
        ArgumentNullException.ThrowIfNull(listener);

        var subscription = new ListenerSubscription(listener)
        {
            IsActive = false,
        };
        TState currentState;

        lock (_lock)
        {
            currentState = _state;
            _listeners.Add(subscription);
        }

        try
        {
            listener(currentState);
        }
        catch
        {
            UnSubscribe(subscription);
            throw;
        }

        // 保持非激活状态直到所有并发写入按序排空，随后在同一锁内原子切换为正式订阅，防止较早的补发状态晚于新实时通知到达。
        while (true)
        {
            TState pendingState;
            lock (_lock)
            {
                if (!subscription.IsSubscribed)
                {
                    return new Subscription(() => { });
                }

                if (!subscription.HasPendingState)
                {
                    subscription.IsActive = true;
                    break;
                }

                pendingState = subscription.PendingState;
                subscription.HasPendingState = false;
                subscription.PendingState = default!;
            }

            try
            {
                listener(pendingState);
            }
            catch
            {
                UnSubscribe(subscription);
                throw;
            }
        }

        return new Subscription(() => UnSubscribe(subscription));
    }

    /// <summary>
    ///     取消订阅指定监听器。
    /// </summary>
    /// <param name="listener">需要移除的监听器。</param>
    /// <exception cref="ArgumentNullException">当 <paramref name="listener"/> 为 <see langword="null"/> 时抛出。</exception>
    public void UnSubscribe(Action<TState> listener)
    {
        ArgumentNullException.ThrowIfNull(listener);

        lock (_lock)
        {
            var index = _listeners.FindIndex(subscription => subscription.Listener == listener);
            if (index < 0)
            {
                return;
            }

            _listeners[index].IsSubscribed = false;
            _listeners.RemoveAt(index);
        }
    }

    /// <summary>
    ///     获取最近一次分发的 action 类型。
    /// </summary>
    public Type? LastActionType
    {
        get
        {
            lock (_lock)
            {
                return _lastActionType;
            }
        }
    }

    /// <summary>
    ///     获取最近一次真正改变状态的时间戳。
    /// </summary>
    public DateTimeOffset? LastStateChangedAt
    {
        get
        {
            lock (_lock)
            {
                return _lastStateChangedAt;
            }
        }
    }

    /// <summary>
    ///     获取当前订阅者数量。
    /// </summary>
    public int SubscriberCount
    {
        get
        {
            lock (_lock)
            {
                return _listeners.Count;
            }
        }
    }

    /// <summary>
    ///     获取最近一次分发记录。
    /// </summary>
    public StoreDispatchRecord<TState>? LastDispatchRecord
    {
        get
        {
            lock (_lock)
            {
                return _lastDispatchRecord;
            }
        }
    }

    /// <summary>
    ///     获取当前 Store 使用的 action 匹配策略。
    /// </summary>
    public StoreActionMatchingMode ActionMatchingMode => _actionMatchingMode;

    /// <summary>
    ///     获取历史缓冲区容量。
    /// </summary>
    public int HistoryCapacity => _historyCapacity;

    /// <summary>
    ///     获取当前可见历史记录数量。
    /// </summary>
    public int HistoryCount
    {
        get
        {
            lock (_lock)
            {
                return _history.Count;
            }
        }
    }

    /// <summary>
    ///     获取当前状态在历史缓冲区中的索引。
    /// </summary>
    public int HistoryIndex
    {
        get
        {
            lock (_lock)
            {
                return _historyIndex;
            }
        }
    }

    /// <summary>
    ///     获取当前是否处于批处理阶段。
    /// </summary>
    public bool IsBatching
    {
        get
        {
            lock (_lock)
            {
                return _batchDepth > 0;
            }
        }
    }

    /// <summary>
    ///     获取当前历史快照列表的只读快照。
    ///     该方法以方法语义显式表达会分配并返回集合副本，避免把快照克隆隐藏在属性访问中。
    /// </summary>
    /// <returns>当前历史快照列表；若未启用历史记录或当前没有历史，则返回空数组。</returns>
    public IReadOnlyList<StoreHistoryEntry<TState>> GetHistoryEntriesSnapshot()
    {
        lock (_lock)
        {
            return _history.Count == 0 ? Array.Empty<StoreHistoryEntry<TState>>() : [.. _history];
        }
    }

    /// <summary>
    ///     创建一个用于当前状态类型的 Store 构建器。
    /// </summary>
    /// <returns>新的 Store 构建器实例。</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0018",
        Justification = "The builder returns this exact TState-specific store contract; preserve the existing public factory.")]
    public static StoreBuilder<TState> CreateBuilder()
    {
        return new StoreBuilder<TState>();
    }
}
