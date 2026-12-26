// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Common;

/// <summary>由会话负责同步的有序事件缓冲工具。</summary>
public static class EventBuffer
{
    /// <summary>提取独立的有序批次，复用原列表容量。</summary>
    /// <typeparam name="T">事件类型。</typeparam>
    /// <param name="events">可清空的有序列表，成功复制后会清空。</param>
    /// <returns>独立的事件数组。</returns>
    /// <exception cref="ArgumentNullException">列表为空引用。</exception>
    /// <exception cref="NotSupportedException">非空列表不支持清空。</exception>
    public static T[] Drain<T>(IList<T> events)
    {
        ArgumentNullException.ThrowIfNull(events);
        if (events.Count == 0)
        {
            return [];
        }

        var batch = new T[events.Count];
        events.CopyTo(batch, 0);
        events.Clear();
        return batch;
    }

    /// <summary>将有序批次零分配地追加到调用方复用缓冲列表并清空源列表。</summary>
    /// <typeparam name="T">事件类型。</typeparam>
    /// <param name="events">可清空的有序源列表。</param>
    /// <param name="destination">接收事件的目标列表，不会自动清空既有元素。</param>
    /// <returns>本次转移的事件数量。</returns>
    /// <exception cref="ArgumentNullException">源列表或目标列表为空引用。</exception>
    /// <exception cref="ArgumentException">源列表与目标列表为同一引用。</exception>
#pragma warning disable MA0016 // Concrete List<T> prevents aliased backing-store wrappers (e.g., Collection<T>(source)) and enables zero-allocation capacity reservation.
    public static int DrainTo<T>(List<T> events, List<T> destination)
#pragma warning restore MA0016
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(destination);
        if (ReferenceEquals(events, destination))
        {
            throw new ArgumentException("Source and destination lists must be distinct instances.", nameof(destination));
        }

        var count = events.Count;
        if (count == 0)
        {
            return 0;
        }

        destination.EnsureCapacity(checked(destination.Count + count));
        for (var i = 0; i < count; i++)
        {
            destination.Add(events[i]);
        }

        events.Clear();
        return count;
    }
}
