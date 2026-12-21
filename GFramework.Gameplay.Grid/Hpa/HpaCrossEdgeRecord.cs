// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Grid.Hpa;

/// <summary>
///     保存跨簇有向边的临时打包记录。
/// </summary>
/// <param name="Target">目标全局节点索引。</param>
/// <param name="Weight">目标入口格的进入代价。</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct HpaCrossEdgeRecord(int Target, int Weight);
