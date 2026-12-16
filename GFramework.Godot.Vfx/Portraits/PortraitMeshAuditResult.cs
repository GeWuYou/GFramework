// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     分层立绘网格完整性审计结果，报告采样周期内的翻转三角形数量与边长拉伸极值。
/// </summary>
/// <param name="FlippedTriangles">全部采样相位中累计出现非正有向面积的翻转三角形数。</param>
/// <param name="MinEdgeStretch">全部采样相位中观测到的最小边长拉伸比。</param>
/// <param name="MaxEdgeStretch">全部采样相位中观测到的最大边长拉伸比。</param>
/// <param name="IsValid">是否同时满足零翻转且边长拉伸比落在 <c>[0.65, 1.35]</c> 安全区间内。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct PortraitMeshAuditResult(
    int FlippedTriangles,
    float MinEdgeStretch,
    float MaxEdgeStretch,
    bool IsValid);
