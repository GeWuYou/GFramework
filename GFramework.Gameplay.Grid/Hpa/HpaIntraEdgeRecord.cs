// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Grid.Hpa;

/// <summary>
///     保存簇内两个局部入口节点之间的有向最短边记录。
/// </summary>
/// <param name="LocalFrom">起点局部索引。</param>
/// <param name="LocalTo">终点局部索引。</param>
/// <param name="Weight">离开起点进入终点的累积步进代价。</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct HpaIntraEdgeRecord(int LocalFrom, int LocalTo, int Weight);
