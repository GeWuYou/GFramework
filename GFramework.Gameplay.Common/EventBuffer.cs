// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Common;

/// <summary>由会话负责同步的有序事件缓冲工具。</summary>
public static class EventBuffer
{
    /// <summary>提取独立的有序批次，复用原列表容量。</summary>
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
