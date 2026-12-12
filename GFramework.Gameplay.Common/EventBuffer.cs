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
}
