// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Common;

/// <summary>
///     基于 Fisher-Yates 洗牌算法的通用无放回随机抽取袋，支持避免跨轮连续重复。
/// </summary>
/// <typeparam name="T">抽取元素类型。</typeparam>
/// <remarks>
///     适用于提示语轮播、随机音轨选择、无重复掉落池等场景；内部使用可复现的确定性伪随机状态，不依赖引擎或全局时钟。
/// </remarks>
public sealed class ShuffleBag<T>
{
    private readonly T[] _initialItems;
    private readonly int[] _order;
    private readonly bool _avoidConsecutiveRepeat;
    private readonly IEqualityComparer<T> _comparer;
    private readonly ulong _initialSeed;
    private DeterministicRandom _random;
    private int _cursor;
    private int _lastIndex = -1;

    /// <summary>
    ///     使用元素集合与可选种子初始化无放回抽取袋。
    /// </summary>
    /// <param name="items">候选元素集合（至少包含一个元素）。</param>
    /// <param name="seed">确定性随机种子。</param>
    /// <param name="avoidConsecutiveRepeat">
    ///     新一轮洗牌时，若存在与上一轮末项不等的候选元素且首项重复，是否自动与不同元素交换以避免跨轮连续重复；
    ///     当袋内全部元素按 <paramref name="comparer" /> 均相等时无法避免重复，将按正常洗牌顺序返回。
    /// </param>
    /// <param name="comparer">可选元素相等比较器；为空时使用 <see cref="EqualityComparer{T}.Default" />。</param>
    /// <exception cref="ArgumentNullException"><paramref name="items" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="items" /> 为空集合时抛出。</exception>
    public ShuffleBag(
        IReadOnlyCollection<T> items,
        ulong seed = 0x9E3779B97F4A7C15UL,
        bool avoidConsecutiveRepeat = true,
        IEqualityComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0)
        {
            throw new ArgumentException("ShuffleBag requires at least one item.", nameof(items));
        }

        _initialItems = new T[items.Count];
        _order = new int[items.Count];
        var index = 0;
        foreach (var item in items)
        {
            _initialItems[index] = item;
            _order[index] = index;
            index++;
        }

        _initialSeed = seed;
        _avoidConsecutiveRepeat = avoidConsecutiveRepeat;
        _comparer = comparer ?? EqualityComparer<T>.Default;
        _random = new DeterministicRandom(seed);
        _cursor = _order.Length;
    }

    /// <summary>
    ///     获取抽取袋中的候选元素总数。
    /// </summary>
    public int Count => _initialItems.Length;

    /// <summary>
    ///     抽取下一个元素；当当前轮次耗尽时自动重新洗牌。
    /// </summary>
    /// <returns>抽取到的元素。</returns>
    public T Next()
    {
        if (_cursor >= _order.Length)
        {
            Refill();
        }

        var itemIndex = _order[_cursor++];
        _lastIndex = itemIndex;
        return _initialItems[itemIndex];
    }

    /// <summary>
    ///     导出当前抽取袋的完整确定性状态快照，供存档或回放保存。
    /// </summary>
    /// <returns>独立的状态快照。</returns>
    public ShuffleBagState CaptureState()
    {
        var orderCopy = new int[_order.Length];
        Array.Copy(_order, orderCopy, _order.Length);
        return new ShuffleBagState(_random.CaptureState(), _cursor, _lastIndex, orderCopy);
    }

    /// <summary>
    ///     从先前导出的状态快照恢复抽取袋的伪随机序列、当前排列与游标。
    /// </summary>
    /// <param name="state">由同容量抽取袋导出的状态快照。</param>
    /// <exception cref="ArgumentException">快照排列长度不匹配或包含非法/重复索引时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">游标或末项索引越界时抛出。</exception>
    public void RestoreState(ShuffleBagState state)
    {
        if (state.Order is null || state.Order.Length != _order.Length)
        {
            throw new ArgumentException("State order length must match ShuffleBag item count.", nameof(state));
        }

        if ((uint)state.Cursor > (uint)_order.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(state), state.Cursor, "Cursor is out of range.");
        }

        if (state.LastIndex < -1 || state.LastIndex >= _order.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(state), state.LastIndex, "LastIndex is out of range.");
        }

        var seen = new bool[_order.Length];
        for (var i = 0; i < state.Order.Length; i++)
        {
            var idx = state.Order[i];
            if ((uint)idx >= (uint)_order.Length || seen[idx])
            {
                throw new ArgumentException("State order must be a valid permutation of item indices.", nameof(state));
            }

            seen[idx] = true;
        }

        Array.Copy(state.Order, _order, _order.Length);
        _random.RestoreState(state.RandomState);
        _cursor = state.Cursor;
        _lastIndex = state.LastIndex;
    }

    /// <summary>
    ///     重置伪随机序列与抽取游标至初始种子状态。
    /// </summary>
    /// <param name="seed">可选的新种子；为空时恢复构造时的初始种子。</param>
    public void Reset(ulong? seed = null)
    {
        for (var i = 0; i < _order.Length; i++)
        {
            _order[i] = i;
        }

        _random = new DeterministicRandom(seed ?? _initialSeed);
        _cursor = _order.Length;
        _lastIndex = -1;
    }

    private void Refill()
    {
        for (var i = _order.Length - 1; i > 0; i--)
        {
            var swapIndex = _random.NextInt(i + 1);
            (_order[i], _order[swapIndex]) = (_order[swapIndex], _order[i]);
        }

        if (_avoidConsecutiveRepeat && _lastIndex >= 0 && _order.Length > 1)
        {
            var lastItem = _initialItems[_lastIndex];
            if (_comparer.Equals(_initialItems[_order[0]], lastItem))
            {
                SwapFirstWithDistinct(lastItem);
            }
        }

        _cursor = 0;
    }

    private void SwapFirstWithDistinct(T lastItem)
    {
        var distinctCount = 0;
        for (var i = 1; i < _order.Length; i++)
        {
            if (!_comparer.Equals(_initialItems[_order[i]], lastItem))
            {
                distinctCount++;
            }
        }

        if (distinctCount == 0)
        {
            return;
        }

        var pick = _random.NextInt(distinctCount);
        for (var i = 1; i < _order.Length; i++)
        {
            if (_comparer.Equals(_initialItems[_order[i]], lastItem))
            {
                continue;
            }

            if (pick-- == 0)
            {
                (_order[0], _order[i]) = (_order[i], _order[0]);
                return;
            }
        }
    }
}
