// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Game.UI;

/// <summary>
///     表示列表增量 diff 中保留并复用的既有项及其新旧索引映射。
/// </summary>
/// <typeparam name="TKey">项的唯一键类型。</typeparam>
/// <param name="Key">项的唯一键。</param>
/// <param name="PreviousIndex">该项在旧序列中的索引位置。</param>
/// <param name="NewIndex">该项在新序列中的索引位置。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct UiListReuseEntry<TKey>(TKey Key, int PreviousIndex, int NewIndex)
    where TKey : notnull;
