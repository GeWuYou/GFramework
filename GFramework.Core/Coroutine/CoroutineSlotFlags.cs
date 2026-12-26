// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Coroutine;

/// <summary>压缩在 <see cref="CoroutineSlot" /> 上的高频布尔状态位，减少槽位体积并提升大规模遍历时的缓存局部性。</summary>
[Flags]
internal enum CoroutineSlotFlags : ushort
{
    /// <summary>无任何状态标志置位。</summary>
    None = 0,
    /// <summary>槽位当前位于某个阶段与优先级的侵入式活跃队列中。</summary>
    InActiveQueue = 1 << 0,
    /// <summary>槽位停泊在另一个存活协程的等待观察者集合上。</summary>
    ParkedOnWaiter = 1 << 1,
    /// <summary>槽位拥有停泊定时器（位于最小堆中或因暂停而挂起）。</summary>
    HasParkedTimer = 1 << 2,
    /// <summary>停泊定时器当前因自身或祖先暂停而处于挂起态。</summary>
    TimerSuspended = 1 << 3,
    /// <summary>当前定时器版本在最小堆中持有已计数的活跃条目。</summary>
    TimerQueued = 1 << 4,
    /// <summary>停泊定时器使用真实时间单调时钟。</summary>
    TimerRealtime = 1 << 5,
    /// <summary>停泊定时器使用忽略宿主暂停的单调时钟。</summary>
    TimerIgnorePause = 1 << 6,
    /// <summary>宿主暂停时仍继续推进该协程。</summary>
    IgnorePause = 1 << 7,
    /// <summary>协程自身独立的暂停请求。</summary>
    Paused = 1 << 8,
    /// <summary>用户迭代器或工厂代码当前位于调用栈上。</summary>
    Executing = 1 << 9,
    /// <summary>迭代器主体已结束，正在等待拥有的子协程收尾。</summary>
    BodyCompleted = 1 << 10,
    /// <summary>已向所有子协程发送终结取消请求。</summary>
    ChildrenCancellationRequested = 1 << 11,
    /// <summary>已取消该协程上下文的异步取消源。</summary>
    CancellationRequested = 1 << 12,
    /// <summary>槽位停泊在推模式事件等待指令上，不位于活跃队列。</summary>
    ParkedOnPushWait = 1 << 13,
    /// <summary>槽位因自身或存活祖先被暂停而处于有效暂停态，用于 O(1) 暂停查询与增量统计。</summary>
    EffectivePaused = 1 << 14,
}
