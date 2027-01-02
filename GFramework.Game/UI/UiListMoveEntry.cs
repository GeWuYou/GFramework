// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Game.UI;

/// <summary>
///     表示列表增量 diff 中因相对顺序变化而需要重新排位移动的复用项。
/// </summary>
/// <typeparam name="TKey">项的唯一键类型。</typeparam>
/// <param name="Key">项的唯一键。</param>
/// <param name="FromIndex">该项在旧序列中的原始索引。</param>
/// <param name="ToIndex">该项在目标序列中的目标索引。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct UiListMoveEntry<TKey>(TKey Key, int FromIndex, int ToIndex)
    where TKey : notnull;
