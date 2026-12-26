// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Common;

/// <summary>
///     保存 <see cref="ShuffleBag{T}" /> 的可序列化确定性状态快照，支持局内存档与回放恢复。
/// </summary>
/// <param name="RandomState">底层确定性伪随机数状态。</param>
/// <param name="Cursor">当前轮次抽取游标（位于 <c>[0, Order.Length]</c>）。</param>
/// <param name="LastIndex">上一次抽取的元素在初始集合中的索引；尚未抽取时为 <c>-1</c>。</param>
/// <param name="Order">当前轮次的元素索引排列副本。</param>
public readonly record struct ShuffleBagState(
    DeterministicRandomState RandomState,
    int Cursor,
    int LastIndex,
    int[] Order);
