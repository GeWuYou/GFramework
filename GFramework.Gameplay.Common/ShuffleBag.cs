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
    private readonly T[] _items;
    private readonly bool _avoidConsecutiveRepeat;
    private readonly IEqualityComparer<T> _comparer;
    private readonly ulong _initialSeed;
    private DeterministicRandom _random;
    private int _cursor;
    private bool _hasLast;
    private T _last = default!;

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
        _items = new T[items.Count];
        var index = 0;
        foreach (var item in items)
        {
            _initialItems[index] = item;
            _items[index] = item;
            index++;
        }

        _initialSeed = seed;
        _avoidConsecutiveRepeat = avoidConsecutiveRepeat;
        _comparer = comparer ?? EqualityComparer<T>.Default;
        _random = new DeterministicRandom(seed);
        _cursor = _items.Length;
    }

    /// <summary>
    ///     获取抽取袋中的候选元素总数。
    /// </summary>
    public int Count => _items.Length;

    /// <summary>
    ///     抽取下一个元素；当当前轮次耗尽时自动重新洗牌。
    /// </summary>
    /// <returns>抽取到的元素。</returns>
    public T Next()
    {
        if (_cursor >= _items.Length)
        {
            Refill();
        }

        var value = _items[_cursor++];
        _last = value;
        _hasLast = true;
        return value;
    }

    /// <summary>
    ///     重置伪随机序列与抽取游标至初始种子状态。
    /// </summary>
    /// <param name="seed">可选的新种子；为空时恢复构造时的初始种子。</param>
    public void Reset(ulong? seed = null)
    {
        Array.Copy(_initialItems, _items, _initialItems.Length);
        _random = new DeterministicRandom(seed ?? _initialSeed);
        _cursor = _items.Length;
        _hasLast = false;
        _last = default!;
    }

    private void Refill()
    {
        for (var i = _items.Length - 1; i > 0; i--)
        {
            var swapIndex = _random.NextInt(i + 1);
            (_items[i], _items[swapIndex]) = (_items[swapIndex], _items[i]);
        }

        if (_avoidConsecutiveRepeat && _hasLast && _items.Length > 1 && _comparer.Equals(_items[0], _last))
        {
            var distinctCount = 0;
            for (var i = 1; i < _items.Length; i++)
            {
                if (!_comparer.Equals(_items[i], _last))
                {
                    distinctCount++;
                }
            }

            if (distinctCount > 0)
            {
                var pick = _random.NextInt(distinctCount);
                for (var i = 1; i < _items.Length; i++)
                {
                    if (_comparer.Equals(_items[i], _last))
                    {
                        continue;
                    }

                    if (pick-- == 0)
                    {
                        (_items[0], _items[i]) = (_items[i], _items[0]);
                        break;
                    }
                }
            }
        }

        _cursor = 0;
    }
}
