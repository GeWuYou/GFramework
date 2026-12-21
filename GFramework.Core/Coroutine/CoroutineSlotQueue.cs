// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Coroutine;

/// <summary>
///     轻量级侵入式双向链表队列，直接复用 <see cref="CoroutineSlot" /> 上的链表指针，避免 <see cref="System.Collections.Generic.LinkedListNode{T}" /> 堆分配。
/// </summary>
/// <remarks>
///     所有操作均假设在调度器驱动线程上执行。<see cref="AddLast" /> 与 <see cref="Remove" /> 通过 <see cref="CoroutineSlot.InActiveQueue" /> 保持幂等。
/// </remarks>
internal struct CoroutineSlotQueue
{
    /// <summary>获取队列头节点。</summary>
    internal CoroutineSlot? Head;

    /// <summary>获取队列尾节点。</summary>
    internal CoroutineSlot? Tail;

    /// <summary>获取当前位于该队列中的节点数量。</summary>
    internal int Count;

    /// <summary>
    ///     将尚未入队的槽位追加到队尾。
    /// </summary>
    /// <param name="slot">要加入活跃队列的槽位。</param>
    internal void AddLast(CoroutineSlot slot)
    {
        if (slot.InActiveQueue)
        {
            return;
        }

        slot.Prev = Tail;
        slot.Next = null;
        if (Tail != null)
        {
            Tail.Next = slot;
        }
        else
        {
            Head = slot;
        }

        Tail = slot;
        slot.InActiveQueue = true;
        Count++;
    }

    /// <summary>
    ///     将槽位从队列中移除；若槽位当前不在活跃队列中则直接返回。
    /// </summary>
    /// <param name="slot">要移除的槽位。</param>
    internal void Remove(CoroutineSlot slot)
    {
        if (!slot.InActiveQueue)
        {
            return;
        }

        var prev = slot.Prev;
        var next = slot.Next;
        if (prev != null)
        {
            prev.Next = next;
        }
        else
        {
            Head = next;
        }

        if (next != null)
        {
            next.Prev = prev;
        }
        else
        {
            Tail = prev;
        }

        slot.Prev = null;
        slot.Next = null;
        slot.InActiveQueue = false;
        Count--;
    }
}
