// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     单次 EMA 检测到的帧卡顿诊断样本，存储于 <see cref="GodotPerformanceMonitorNode.Hitches" /> 环形缓冲区中。
/// </summary>
/// <param name="Sequence">单调递增卡顿序列号。</param>
/// <param name="TimestampUtc">记录时刻的 UTC 时间。</param>
/// <param name="FrameMs">本帧耗时（毫秒）。</param>
/// <param name="EmaBaselineMs">评估前的 EMA 基线耗时（毫秒）。</param>
/// <param name="EffectiveThresholdMs">本次触发的有效阈值（毫秒）。</param>
/// <param name="IsSevere">是否达到严重卡顿绝对阈值。</param>
/// <param name="GcGen0Delta">本帧 Gen0 GC 次数增量。</param>
/// <param name="GcGen1Delta">本帧 Gen1 GC 次数增量。</param>
/// <param name="GcGen2Delta">本帧 Gen2 GC 次数增量。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct GodotHitchRecord(
    long Sequence,
    DateTime TimestampUtc,
    double FrameMs,
    double EmaBaselineMs,
    double EffectiveThresholdMs,
    bool IsSevere,
    int GcGen0Delta,
    int GcGen1Delta,
    int GcGen2Delta);
