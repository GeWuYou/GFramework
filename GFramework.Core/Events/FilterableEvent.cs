// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Events;

namespace GFramework.Core.Events;

/// <summary>
///     支持过滤器和统计的泛型事件类
///     线程安全：使用锁保护监听器列表和过滤器列表的修改
/// </summary>
/// <typeparam name="T">事件数据类型</typeparam>
/// <remarks>
///     构造函数
/// </remarks>
/// <param name="statistics">事件统计对象（可选）</param>
public sealed class FilterableEvent<T>(EventStatistics? statistics = null)
{
    private readonly List<IEventFilter<T>> _filters = [];
    private IEventFilter<T>[] _filtersSnapshot = [];
#if NET9_0_OR_GREATER
    // net9.0 及以上目标使用专用 Lock，以满足分析器对专用同步原语的建议。
    private readonly System.Threading.Lock _lock = new();
#else
    // net8.0 目标仍回退到 object 锁，以保持多目标编译兼容性。
    private readonly object _lock = new();
#endif
    private readonly EventStatistics? _statistics = statistics;
    private Action<T>? _onEvent;

    /// <summary>
    ///     注册事件监听器
    /// </summary>
    /// <param name="onEvent">事件处理回调</param>
    /// <returns>反注册接口</returns>
    public IDisposable Register(Action<T> onEvent)
    {
        lock (_lock)
        {
            _onEvent += onEvent;
            UpdateListenerCount();
        }

        return new Subscription(() => UnRegister(onEvent));
    }

    /// <summary>
    ///     注销事件监听器
    /// </summary>
    /// <param name="onEvent">事件处理回调</param>
    public void UnRegister(Action<T> onEvent)
    {
        lock (_lock)
        {
            _onEvent -= onEvent;
            UpdateListenerCount();
        }
    }

    /// <summary>
    ///     触发事件
    /// </summary>
    /// <param name="data">事件数据</param>
    public void Trigger(T data)
    {
        // 记录发布统计
        _statistics?.RecordPublish(typeof(T).Name);

        // 在单个锁中读取不可变过滤器快照和监听器引用，避免触发热路径分配数组
        Action<T>? handlers;
        IEventFilter<T>[] filtersSnapshot;

        lock (_lock)
        {
            filtersSnapshot = _filtersSnapshot;
            handlers = _onEvent;
        }

        // 在锁外执行过滤逻辑，避免 LINQ 闭包分配
        for (var i = 0; i < filtersSnapshot.Length; i++)
        {
            if (filtersSnapshot[i].ShouldFilter(data))
            {
                return;
            }
        }

        if (handlers == null)
            return;

        // 在锁外调用监听器，避免死锁与 Cast<T>() 迭代器分配
        var invocationList = handlers.GetInvocationList();
        for (var i = 0; i < invocationList.Length; i++)
        {
            var handler = (Action<T>)invocationList[i];
            try
            {
                handler(data);
                _statistics?.RecordHandle();
            }
            catch
            {
                _statistics?.RecordFailure();
                throw;
            }
        }
    }

    /// <summary>
    ///     添加事件过滤器
    /// </summary>
    /// <param name="filter">过滤器</param>
    public void AddFilter(IEventFilter<T> filter)
    {
        lock (_lock)
        {
            _filters.Add(filter);
            _filtersSnapshot = [.. _filters];
        }
    }

    /// <summary>
    ///     移除事件过滤器
    /// </summary>
    /// <param name="filter">过滤器</param>
    public void RemoveFilter(IEventFilter<T> filter)
    {
        lock (_lock)
        {
            if (_filters.Remove(filter))
            {
                _filtersSnapshot = _filters.Count > 0 ? [.. _filters] : [];
            }
        }
    }

    /// <summary>
    ///     清除所有过滤器
    /// </summary>
    public void ClearFilters()
    {
        lock (_lock)
        {
            _filters.Clear();
            _filtersSnapshot = [];
        }
    }

    /// <summary>
    ///     获取当前监听器数量
    /// </summary>
    public int GetListenerCount()
    {
        lock (_lock)
        {
            return _onEvent?.GetInvocationList().Length ?? 0;
        }
    }

    /// <summary>
    ///     更新监听器数量统计
    /// </summary>
    private void UpdateListenerCount()
    {
        if (_statistics == null)
            return;

        var count = _onEvent?.GetInvocationList().Length ?? 0;
        _statistics.UpdateListenerCount(typeof(T).Name, count);
    }
}
