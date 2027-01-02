// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Game.UI;

/// <summary>
///     表示列表增量 diff 中需要卸载或归还对象池的移除项。
/// </summary>
/// <typeparam name="TKey">项的唯一键类型。</typeparam>
/// <param name="Key">项的唯一键。</param>
/// <param name="PreviousIndex">该项在旧序列中的索引位置。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct UiListRemoveEntry<TKey>(TKey Key, int PreviousIndex)
    where TKey : notnull;
