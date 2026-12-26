// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Text;

namespace GFramework.Core.Pool;

/// <summary>
///     StringBuilder 对象池，提供高性能的字符串构建器复用
/// </summary>
public static class StringBuilderPool
{
    private const int DefaultCapacity = 256;
    private const int MaxRetainedCapacity = 4096;

    /// <summary>
    ///     对象池允许保留的最大 <see cref="StringBuilder" /> 实例数量，防止突发多线程借还造成无界内存滞留。
    /// </summary>
    internal const int MaxRetainedCount = 64;

    // 使用 ConcurrentBag 实现线程安全的对象池，并配合原子计数限制最大保留数量
    private static readonly ConcurrentBag<StringBuilder> Pool = [];
    private static int _pooledCount;

    /// <summary>
    ///     获取当前池中近似保留的空闲实例数量（用于诊断与测试）。
    /// </summary>
    internal static int RetainedCount => Volatile.Read(ref _pooledCount);

    /// <summary>
    ///     从池中租用一个 StringBuilder
    /// </summary>
    /// <param name="capacity">初始容量，默认为 256</param>
    /// <returns>StringBuilder 实例</returns>
    /// <remarks>
    ///     优先从池中获取可复用的实例，如果池为空则创建新实例。
    ///     使用完毕后应调用 <see cref="Return"/> 方法归还到池中以便复用。
    /// </remarks>
    /// <example>
    /// <code>
    /// var sb = StringBuilderPool.Rent();
    /// try
    /// {
    ///     sb.Append("Hello");
    ///     sb.Append(" World");
    ///     return sb.ToString();
    /// }
    /// finally
    /// {
    ///     StringBuilderPool.Return(sb);
    /// }
    /// </code>
    /// </example>
    public static StringBuilder Rent(int capacity = DefaultCapacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);

        if (Pool.TryTake(out var sb))
        {
            Interlocked.Decrement(ref _pooledCount);

            // 从池中获取到实例，确保容量满足需求
            if (sb.Capacity < capacity)
            {
                sb.Capacity = capacity;
            }

            return sb;
        }

        // 池为空，创建新实例
        return new StringBuilder(capacity);
    }

    /// <summary>
    ///     将 StringBuilder 归还到池中
    /// </summary>
    /// <param name="builder">要归还的 StringBuilder</param>
    /// <remarks>
    ///     如果 StringBuilder 的容量超过 <see cref="MaxRetainedCapacity"/> 或池中保留实例数已达到上限，
    ///     则清空后不再放回池中，直接交由 GC 回收以避免保留过大或过多的对象。
    /// </remarks>
    /// <example>
    /// <code>
    /// var sb = StringBuilderPool.Rent();
    /// try
    /// {
    ///     sb.Append("Hello World");
    ///     Console.WriteLine(sb.ToString());
    /// }
    /// finally
    /// {
    ///     StringBuilderPool.Return(sb);
    /// }
    /// </code>
    /// </example>
    public static void Return(StringBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // 如果容量过大，不放回池中
        if (builder.Capacity > MaxRetainedCapacity)
        {
            return;
        }

        // 清空内容，避免内容残留或误复用
        builder.Clear();

        // 限制池中最大保留数量，防止突发多线程借还后无限堆积
        if (Interlocked.Increment(ref _pooledCount) > MaxRetainedCount)
        {
            Interlocked.Decrement(ref _pooledCount);
            return;
        }

        Pool.Add(builder);
    }

    /// <summary>
    ///     以零托管堆分配的值类型作用域租用一个 <see cref="StringBuilder" />，在 <see langword="using"/> 块结束时自动归还至池。
    /// </summary>
    /// <param name="capacity">期望最小初始容量，默认 256。</param>
    /// <returns>零分配的 <see cref="RentScope" /> 值类型作用域。</returns>
    public static RentScope RentScoped(int capacity = DefaultCapacity)
    {
        return new RentScope(Rent(capacity));
    }

    /// <summary>
    ///     零托管堆分配的 <see cref="StringBuilder" /> 借用作用域；在退出局部 <see langword="using"/> 块时自动将实例归还至池。
    /// </summary>
    /// <remarks>
    ///     本类型为值类型，专为单作用域热路径 <c>using var scope = StringBuilderPool.RentScoped();</c> 设计；
    ///     请勿复制本结构体并多次释放。若需要跨作用域共享释放句柄或防止别名重复归还，请使用 <see cref="GetScoped" />。
    /// </remarks>
    public readonly struct RentScope : IDisposable
    {
        private readonly StringBuilder? _value;

        /// <summary>
        ///     获取当前作用域持有的 <see cref="StringBuilder" /> 实例。
        /// </summary>
        /// <exception cref="InvalidOperationException">对默认构造的空作用域访问 <see cref="Value" /> 时抛出。</exception>
        public StringBuilder Value =>
            _value ?? throw new InvalidOperationException("Cannot access Value on a default RentScope.");

        /// <summary>
        ///     使用已租借的 <see cref="StringBuilder" /> 初始化值类型作用域。
        /// </summary>
        /// <param name="value">由 <see cref="Rent" /> 租借的实例。</param>
        internal RentScope(StringBuilder value)
        {
            _value = value;
        }

        /// <summary>
        ///     将持有的 <see cref="StringBuilder" /> 归还到对象池；对默认空作用域调用为安全空操作。
        /// </summary>
        public void Dispose()
        {
            if (_value is not null)
            {
                Return(_value);
            }
        }
    }

    /// <summary>
    ///     获取一个 StringBuilder，使用完后自动归还
    /// </summary>
    /// <param name="capacity">初始容量</param>
    /// <returns>可自动释放的 StringBuilder 包装器</returns>
    /// <example>
    /// <code>
    /// using var sb = StringBuilderPool.GetScoped();
    /// sb.Value.Append("Hello");
    /// sb.Value.Append(" World");
    /// return sb.Value.ToString();
    /// </code>
    /// </example>
    public static ScopedStringBuilder GetScoped(int capacity = DefaultCapacity)
    {
        return new ScopedStringBuilder(Rent(capacity));
    }

    /// <summary>
    ///     拥有一次 StringBuilder 借用的引用令牌，重复或并发释放只归还一次。
    /// </summary>
    /// <remarks>引用别名共享同一次释放。StringBuilder 本身不支持并发使用，访问者不得与释放并发。</remarks>
    public sealed class ScopedStringBuilder : IDisposable
    {
        private StringBuilder? _value;

        /// <summary>
        ///     获取仍由此令牌拥有的 StringBuilder 实例。
        /// </summary>
        /// <exception cref="ObjectDisposedException">此借用已经归还。</exception>
        public StringBuilder Value => Volatile.Read(ref _value) ?? throw new ObjectDisposedException(nameof(ScopedStringBuilder));

        /// <summary>Transfers one rented builder into this scope's ownership.</summary>
        /// <param name="value">Builder that must be returned exclusively through this token.</param>
        internal ScopedStringBuilder(StringBuilder value)
        {
            _value = value;
        }

        /// <summary>
        ///     释放 StringBuilder 并归还到池中
        /// </summary>
        public void Dispose()
        {
            // Publish disposal before returning the builder: aliases must never clear a subsequent borrow.
            var value = Interlocked.Exchange(ref _value, value: null);
            if (value is not null)
                Return(value);
        }
    }
}
