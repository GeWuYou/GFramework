// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     表示整数欧氏圆盘在某一相对行偏移 <paramref name="Dy" /> 上的对称横向扫描区间 <c>[MinDx, MaxDx]</c>。
/// </summary>
/// <param name="Dy">相对圆心的纵坐标偏移。</param>
/// <param name="MinDx">该行相对圆心的最小横坐标偏移。</param>
/// <param name="MaxDx">该行相对圆心的最大横坐标偏移。</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CircleRowSpan(int Dy, int MinDx, int MaxDx);
