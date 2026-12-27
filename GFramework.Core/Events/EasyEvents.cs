// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using GFramework.Core.Abstractions.Events;

namespace GFramework.Core.Events;

/// <summary>
///     实例级事件管理器类，用于按事件类型注册、获取和管理强类型事件实例。
///     提供了类型安全的事件容器，支持泛型事件的按需创建与检索。
///     线程安全：所有公共方法均为线程安全。
/// </summary>
public class EasyEvents
{
    /// <summary>
    ///     存储事件类型与事件实例映射关系的字典（线程安全）
    /// </summary>
    private readonly ConcurrentDictionary<Type, IEvent> _mTypeEvents = new();

    /// <summary>
    ///     添加指定类型的事件到事件字典中
    /// </summary>
    /// <typeparam name="T">事件类型，必须实现IEasyEvent接口且具有无参构造函数</typeparam>
    /// <exception cref="ArgumentException">当事件类型已存在时抛出。</exception>
    public void AddEvent<T>() where T : IEvent, new()
    {
        if (!_mTypeEvents.TryAdd(typeof(T), new T()))
        {
#pragma warning disable MA0015 // Preserve the public ArgumentException contract without inventing a fake parameter name.
            throw new ArgumentException($"Event type {typeof(T).Name} already registered.");
#pragma warning restore MA0015
        }
    }

    /// <summary>
    ///     获取指定类型的事件实例
    /// </summary>
    /// <typeparam name="T">事件类型，必须实现IEasyEvent接口</typeparam>
    /// <returns>指定类型的事件实例，如果不存在则返回默认值</returns>
    public T GetEvent<T>() where T : IEvent
    {
        return _mTypeEvents.TryGetValue(typeof(T), out var e) ? (T)e : default!;
    }

    /// <summary>
    ///     获取指定类型的事件实例，如果不存在则创建并添加到事件字典中
    /// </summary>
    /// <typeparam name="T">事件类型，必须实现IEasyEvent接口且具有无参构造函数</typeparam>
    /// <returns>指定类型的事件实例</returns>
    public T GetOrAddEvent<T>() where T : IEvent, new()
    {
        return (T)_mTypeEvents.GetOrAdd(typeof(T), _ => new T());
    }
}
