// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Grid.Hpa;

/// <summary>
///     表示相邻两簇共享边界上的一对双向跨簇入口节点坐标。
/// </summary>
/// <param name="XA">A 侧入口格横坐标。</param>
/// <param name="YA">A 侧入口格纵坐标。</param>
/// <param name="XB">B 侧入口格横坐标。</param>
/// <param name="YB">B 侧入口格纵坐标。</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct HpaPortalPair(int XA, int YA, int XB, int YB);
