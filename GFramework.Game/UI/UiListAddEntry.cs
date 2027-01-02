// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Game.UI;

/// <summary>
///     表示列表增量 diff 中需要新创建或从节点池取出的项。
/// </summary>
/// <typeparam name="TKey">项的唯一键类型。</typeparam>
/// <param name="Key">项的唯一键。</param>
/// <param name="NewIndex">该项在目标序列中的索引位置。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct UiListAddEntry<TKey>(TKey Key, int NewIndex)
    where TKey : notnull;
