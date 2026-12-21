// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Grid.Hpa;

/// <summary>
///     保存单个簇内抽象节点的坐标记录。
/// </summary>
/// <param name="X">世界横坐标。</param>
/// <param name="Y">世界纵坐标。</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct HpaClusterNodeRecord(int X, int Y);
