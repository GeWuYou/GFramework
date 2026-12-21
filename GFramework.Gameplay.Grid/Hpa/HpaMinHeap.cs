// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Grid.Hpa;

/// <summary>
///     零装箱的 64 位打包最小二叉堆操作集：高 32 位存优先级（无符号比较），低 32 位存节点索引。
/// </summary>
internal static class HpaMinHeap
{
    /// <summary>
    ///     向堆中压入一条 <c>(priority, index)</c> 记录；容量不足时自动倍增。
    /// </summary>
    /// <param name="heap">堆存储数组。</param>
    /// <param name="count">当前元素数量。</param>
    /// <param name="priority">非负优先级键值。</param>
    /// <param name="index">节点或单元索引。</param>
    public static void Push(ref ulong[] heap, ref int count, int priority, int index)
    {
        if (count == heap.Length)
        {
            Array.Resize(ref heap, checked(heap.Length * 2));
        }

        var entry = ((ulong)(uint)priority << 32) | (uint)index;
        var child = count++;
        while (child > 0)
        {
            var parent = (child - 1) >> 1;
            var parentEntry = heap[parent];
            if (parentEntry <= entry)
            {
                break;
            }

            heap[child] = parentEntry;
            child = parent;
        }

        heap[child] = entry;
    }

    /// <summary>
    ///     弹出最小优先级元素并返回其低 32 位节点索引。
    /// </summary>
    /// <param name="heap">堆存储数组（调用方须保证 <paramref name="count" /> 大于 0）。</param>
    /// <param name="count">当前元素数量。</param>
    /// <returns>最小优先级对应的索引。</returns>
    public static int Pop(ulong[] heap, ref int count)
    {
        var result = (int)(heap[0] & 0xFFFFFFFFUL);
        var last = heap[--count];
        if (count == 0)
        {
            return result;
        }

        var parent = 0;
        var half = count >> 1;
        while (parent < half)
        {
            var left = (parent << 1) + 1;
            var smallest = left;
            var smallestEntry = heap[left];

            var right = left + 1;
            if (right < count && heap[right] < smallestEntry)
            {
                smallest = right;
                smallestEntry = heap[right];
            }

            if (last <= smallestEntry)
            {
                break;
            }

            heap[parent] = smallestEntry;
            parent = smallest;
        }

        heap[parent] = last;
        return result;
    }
}
