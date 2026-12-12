// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Events;
using GFramework.Core.Property;

namespace GFramework.Benchmarks.Core;

/// <summary>
///     测量核心事件分发机制（<see cref="EventBus" />、<see cref="EasyEvent" /> 与 <see cref="BindableProperty{T}" />）的稳态吞吐与托管分配。
/// </summary>
[BenchmarkCategory("Micro", "Allocation")]
public class EventDispatchBenchmarks
{
    private readonly List<IDisposable> _subscriptions = [];
    private EventBus _eventBus = null!;
    private EventBus _untilHandledBus = null!;
    private EasyEvent _easyEvent = null!;
    private BindableProperty<string> _bindableString = null!;
    private string _sameValue = "steady";
    private string _alternateValue = "changed";
    private int _counter;

    /// <summary>
    ///     获取或设置每个事件通道的订阅者数量。
    /// </summary>
    [Params(0, 1, 10, 100)]
    public int SubscriberCount
    {
        get; set;
    }

    /// <summary>
    ///     初始化事件总线、简单事件与可绑定属性实例。
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _subscriptions.Clear();
        _eventBus = new EventBus(enableStatistics: false);
        _untilHandledBus = new EventBus(enableStatistics: false);
        _easyEvent = new EasyEvent();
        _bindableString = new BindableProperty<string>(_sameValue);

        for (var i = 0; i < SubscriberCount; i++)
        {
            var priority = i % 5;
            _subscriptions.Add(_eventBus.Subscribe<int>(_ => _counter++, priority));

            var isTopHandler = i == 0;
            _subscriptions.Add(_untilHandledBus.SubscribeWithContext<int>(
                ctx =>
                {
                    _counter += ctx.Data;
                    if (isTopHandler)
                    {
                        ctx.MarkAsHandled();
                    }
                },
                priority: isTopHandler ? 100 : priority));

            _subscriptions.Add(_easyEvent.Register(() => _counter++));
            _subscriptions.Add(_bindableString.Register(_ => _counter++));
        }
    }

    /// <summary>
    ///     释放基准期间注册的全部事件订阅。
    /// </summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
    }

    /// <summary>
    ///     测量 <see cref="EventBus.Publish{T}" /> 在全量广播模式下的分发开销。
    /// </summary>
    /// <returns>累计回调计数，防止 JIT 消除调用。</returns>
    [Benchmark]
    public int EventBus_Publish_All()
    {
        _eventBus.Publish(1, EventPropagation.All);
        return _counter;
    }

    /// <summary>
    ///     测量 <see cref="EventBus.Publish{T}" /> 在首个高优先级处理器标记已处理时的短路分发开销。
    /// </summary>
    /// <returns>累计回调计数。</returns>
    [Benchmark]
    public int EventBus_Publish_UntilHandled()
    {
        _untilHandledBus.Publish(1, EventPropagation.UntilHandled);
        return _counter;
    }

    /// <summary>
    ///     测量 <see cref="EasyEvent.Trigger" /> 的无参委托广播开销。
    /// </summary>
    /// <returns>累计回调计数。</returns>
    [Benchmark]
    public int EasyEvent_Trigger()
    {
        _easyEvent.Trigger();
        return _counter;
    }

    /// <summary>
    ///     测量 <see cref="BindableProperty{T}" /> 写入相同引用值时的短路路径开销。
    /// </summary>
    /// <returns>当前属性值长度。</returns>
    [Benchmark]
    public int BindableProperty_SetUnchanged()
    {
        _bindableString.Value = _sameValue;
        return _bindableString.Value.Length;
    }

    /// <summary>
    ///     测量 <see cref="BindableProperty{T}" /> 值变化并通知订阅者的开销。
    /// </summary>
    /// <returns>累计回调计数。</returns>
    [Benchmark]
    public int BindableProperty_SetChanged()
    {
        (_sameValue, _alternateValue) = (_alternateValue, _sameValue);
        _bindableString.Value = _sameValue;
        return _counter;
    }
}
