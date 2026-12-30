// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     以 0.5 秒（可配置）周期采样的 Godot 引擎与托管运行时峰值指标只读快照。
/// </summary>
/// <param name="SampleCount">累计完成的周期采样次数。</param>
/// <param name="PeakProcessMs">观测到的 <c>time.process_ms</c> 峰值（毫秒）。</param>
/// <param name="PeakPhysicsMs">观测到的 <c>time.physics_ms</c> 峰值（毫秒）。</param>
/// <param name="PeakDrawCalls">观测到的单帧最大 Draw Call 数。</param>
/// <param name="PeakPrimitives">观测到的单帧最大图元数。</param>
/// <param name="PeakVideoMemBytes">观测到的最大显存占用（字节）。</param>
/// <param name="PeakObjects">观测到的最大 Godot 对象总数。</param>
/// <param name="PeakNodes">观测到的最大场景树节点数。</param>
/// <param name="PeakResources">观测到的最大资源对象数。</param>
/// <param name="PeakOrphanNodes">观测到的最大孤儿节点数。</param>
/// <param name="PeakManagedMemoryBytes">观测到的最大 .NET 托管堆内存（字节）。</param>
/// <param name="PeakWorkingSetBytes">观测到的最大进程工作集内存（字节）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct GodotEngineGaugePeaksSnapshot(
    long SampleCount,
    double PeakProcessMs,
    double PeakPhysicsMs,
    double PeakDrawCalls,
    double PeakPrimitives,
    double PeakVideoMemBytes,
    double PeakObjects,
    double PeakNodes,
    double PeakResources,
    double PeakOrphanNodes,
    double PeakManagedMemoryBytes,
    double PeakWorkingSetBytes);
