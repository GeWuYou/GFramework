// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.InteropServices;

namespace GFramework.Core.Pool;

/// <summary>
///     零托管堆分配的泛型对象池借用作用域；退出 <see langword="using" /> 语句块时自动将实例归还至来源 <see cref="ObjectPool{T}" />。
/// </summary>
/// <typeparam name="T">池化引用对象类型。</typeparam>
/// <remarks>
///     本类型为只读值类型并实现 <see cref="IDisposable" />，可用于同步与异步 <see langword="using" /> 作用域；
///     请勿复制本结构体并对多个副本重复调用 <see cref="Dispose" />，否则重复归还将触发 <see cref="InvalidOperationException" />。
/// </remarks>
[StructLayout(LayoutKind.Auto)]
public readonly struct PooledObject<T> : IDisposable where T : class
{
    private readonly ObjectPool<T>? _pool;
    private readonly T? _value;

    /// <summary>
    ///     使用来源对象池与已租借实例初始化借用作用域。
    /// </summary>
    /// <param name="pool">拥有该实例的对象池。</param>
    /// <param name="value">已租借的对象实例。</param>
    internal PooledObject(ObjectPool<T> pool, T value)
    {
        _pool = pool;
        _value = value;
    }

    /// <summary>
    ///     获取当前作用域持有的池化对象实例。
    /// </summary>
    /// <exception cref="InvalidOperationException">对默认构造的空 <see cref="PooledObject{T}" /> 访问 <see cref="Value" /> 时抛出。</exception>
    public T Value =>
        _value ?? throw new InvalidOperationException("Cannot access Value on a default PooledObject<T>.");

    /// <summary>
    ///     将持有的实例归还到来源对象池；对默认空结构体调用为安全空操作。
    /// </summary>
    public void Dispose()
    {
        if (_pool is not null && _value is not null)
        {
            _pool.Release(_value);
        }
    }
}
