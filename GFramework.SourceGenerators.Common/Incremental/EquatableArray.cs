// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace GFramework.SourceGenerators.Common.Incremental;

/// <summary>
///     为 <see cref="ImmutableArray{T}" /> 提供基于元素值相等语义的包装结构，用于 Roslyn 增量源生成器管线中稳定命中缓存。
/// </summary>
/// <typeparam name="T">实现值相等语义的元素类型。</typeparam>
public readonly struct EquatableArray<T>(ImmutableArray<T> array)
    : IEquatable<EquatableArray<T>>, IEnumerable<T>
    where T : IEquatable<T>
{
    private readonly ImmutableArray<T> _array = array;

    /// <summary>
    ///     获取空的 <see cref="EquatableArray{T}" /> 实例。
    /// </summary>
    [SuppressMessage(
        "Design",
        "MA0018:Do not declare static members on generic types",
        Justification = "Mirrors ImmutableArray<T>.Empty for zero-allocation empty value construction.")]
    public static EquatableArray<T> Empty => new([]);

    /// <summary>
    ///     获取当前集合中的元素数量；默认未初始化时返回 0。
    /// </summary>
    public int Length => _array.IsDefault ? 0 : _array.Length;

    /// <summary>
    ///     指示当前集合是否为默认值或不包含任何元素。
    /// </summary>
    public bool IsDefaultOrEmpty => _array.IsDefaultOrEmpty;

    /// <summary>
    ///     按索引读取元素。
    /// </summary>
    /// <param name="index">从 0 开始的元素索引。</param>
    /// <returns>指定位置的元素。</returns>
    public T this[int index] => AsImmutableArray()[index];

    /// <summary>
    ///     返回底层不可变数组；若当前实例为默认值则返回空数组。
    /// </summary>
    /// <returns>非默认状态的 <see cref="ImmutableArray{T}" />。</returns>
    public ImmutableArray<T> AsImmutableArray()
    {
        return _array.IsDefault ? [] : _array;
    }

    /// <summary>
    ///     基于元素顺序与值相等性判断两个集合是否相等。
    /// </summary>
    /// <param name="other">待比较的另一集合。</param>
    /// <returns>长度一致且逐元素相等时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    public bool Equals(EquatableArray<T> other)
    {
        var left = AsImmutableArray();
        var right = other.AsImmutableArray();

        if (left.Length != right.Length)
        {
            return false;
        }

        for (var i = 0; i < left.Length; i++)
        {
            if (!EqualityComparer<T>.Default.Equals(left[i], right[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return obj is EquatableArray<T> other && Equals(other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var items = AsImmutableArray();
        unchecked
        {
            var hash = 17;
            for (var i = 0; i < items.Length; i++)
            {
                var item = items[i];
                hash = (hash * 397) ^ (item is null ? 0 : EqualityComparer<T>.Default.GetHashCode(item));
            }

            return hash;
        }
    }

    /// <summary>
    ///     返回不可变数组的值类型枚举器，避免装箱。
    /// </summary>
    /// <returns>当前集合的枚举器。</returns>
    public ImmutableArray<T>.Enumerator GetEnumerator()
    {
        return AsImmutableArray().GetEnumerator();
    }

    /// <inheritdoc />
    IEnumerator<T> IEnumerable<T>.GetEnumerator()
    {
        return ((IEnumerable<T>)AsImmutableArray()).GetEnumerator();
    }

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable)AsImmutableArray()).GetEnumerator();
    }

    /// <summary>
    ///     判断两个 <see cref="EquatableArray{T}" /> 是否值相等。
    /// </summary>
    /// <param name="left">左操作数。</param>
    /// <param name="right">右操作数。</param>
    /// <returns>相等时返回 <see langword="true" />。</returns>
    public static bool operator ==(EquatableArray<T> left, EquatableArray<T> right)
    {
        return left.Equals(right);
    }

    /// <summary>
    ///     判断两个 <see cref="EquatableArray{T}" /> 是否不相等。
    /// </summary>
    /// <param name="left">左操作数。</param>
    /// <param name="right">右操作数。</param>
    /// <returns>不相等时返回 <see langword="true" />。</returns>
    public static bool operator !=(EquatableArray<T> left, EquatableArray<T> right)
    {
        return !left.Equals(right);
    }
}
