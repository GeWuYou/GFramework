// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Diagnostics;

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     纯托管 0.5 秒周期引擎指标峰值追踪器：记录每次周期采样到的渲染/场景/内存高水位峰值，
///     并可将标准 <c>peak.*</c> 指标同步发布到 <see cref="IRuntimePerformanceMonitor" />。
/// </summary>
public sealed class EngineGaugePeakTracker
{
    private readonly Lock _sync = new();
    private long _sampleCount;
    private double _peakProcessMs;
    private double _peakPhysicsMs;
    private double _peakDrawCalls;
    private double _peakPrimitives;
    private double _peakVideoMemBytes;
    private double _peakObjects;
    private double _peakNodes;
    private double _peakResources;
    private double _peakOrphanNodes;
    private double _peakManagedMemoryBytes;
    private double _peakWorkingSetBytes;

    /// <summary>
    ///     记录一次完整的 Godot 引擎与托管内存周期采样并更新各项高水位峰值。
    /// </summary>
    /// <param name="processMs"><c>time.process_ms</c> 当前采样值（毫秒）。</param>
    /// <param name="physicsMs"><c>time.physics_ms</c> 当前采样值（毫秒）。</param>
    /// <param name="drawCalls">当前单帧 Draw Call 数量。</param>
    /// <param name="primitives">当前单帧图元数量。</param>
    /// <param name="videoMemBytes">当前显存占用字节数。</param>
    /// <param name="objects">当前 Godot 对象总数。</param>
    /// <param name="nodes">当前场景树节点数。</param>
    /// <param name="resources">当前资源数。</param>
    /// <param name="orphanNodes">当前孤儿节点数。</param>
    /// <param name="managedMemoryBytes">当前 .NET 托管堆字节数。</param>
    /// <param name="workingSetBytes">当前进程工作集字节数。</param>
    public void RecordSample(
        double processMs,
        double physicsMs,
        double drawCalls,
        double primitives,
        double videoMemBytes,
        double objects,
        double nodes,
        double resources,
        double orphanNodes,
        double managedMemoryBytes,
        double workingSetBytes)
    {
        lock (_sync)
        {
            _sampleCount++;
            UpdatePeak(ref _peakProcessMs, processMs);
            UpdatePeak(ref _peakPhysicsMs, physicsMs);
            UpdatePeak(ref _peakDrawCalls, drawCalls);
            UpdatePeak(ref _peakPrimitives, primitives);
            UpdatePeak(ref _peakVideoMemBytes, videoMemBytes);
            UpdatePeak(ref _peakObjects, objects);
            UpdatePeak(ref _peakNodes, nodes);
            UpdatePeak(ref _peakResources, resources);
            UpdatePeak(ref _peakOrphanNodes, orphanNodes);
            UpdatePeak(ref _peakManagedMemoryBytes, managedMemoryBytes);
            UpdatePeak(ref _peakWorkingSetBytes, workingSetBytes);
        }
    }

    /// <summary>
    ///     仅记录跨线程安全可得的 .NET 托管堆与进程工作集内存峰值。
    /// </summary>
    /// <param name="managedMemoryBytes">当前托管堆字节数。</param>
    /// <param name="workingSetBytes">当前进程工作集字节数。</param>
    public void RecordManagedMemoryOnly(double managedMemoryBytes, double workingSetBytes)
    {
        lock (_sync)
        {
            _sampleCount++;
            UpdatePeak(ref _peakManagedMemoryBytes, managedMemoryBytes);
            UpdatePeak(ref _peakWorkingSetBytes, workingSetBytes);
        }
    }

    /// <summary>捕获当前各项引擎峰值指标的不可变快照。</summary>
    /// <returns>引擎峰值指标快照。</returns>
    public GodotEngineGaugePeaksSnapshot CaptureSnapshot()
    {
        lock (_sync)
        {
            return new GodotEngineGaugePeaksSnapshot(
                _sampleCount,
                _peakProcessMs,
                _peakPhysicsMs,
                _peakDrawCalls,
                _peakPrimitives,
                _peakVideoMemBytes,
                _peakObjects,
                _peakNodes,
                _peakResources,
                _peakOrphanNodes,
                _peakManagedMemoryBytes,
                _peakWorkingSetBytes);
        }
    }

    /// <summary>将当前已记录的引擎高水位峰值写入目标 <see cref="IRuntimePerformanceMonitor" /> 指标表。</summary>
    /// <param name="monitor">目标运行时性能监控器。</param>
    public void PublishToMonitor(IRuntimePerformanceMonitor monitor)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        var snap = CaptureSnapshot();
        monitor.SetGauge("peak.process_ms", snap.PeakProcessMs);
        monitor.SetGauge("peak.physics_ms", snap.PeakPhysicsMs);
        monitor.SetGauge("peak.draw_calls", snap.PeakDrawCalls);
        monitor.SetGauge("peak.primitives", snap.PeakPrimitives);
        monitor.SetGauge("peak.video_mem_bytes", snap.PeakVideoMemBytes);
        monitor.SetGauge("peak.godot_objects", snap.PeakObjects);
        monitor.SetGauge("peak.godot_nodes", snap.PeakNodes);
        monitor.SetGauge("peak.godot_resources", snap.PeakResources);
        monitor.SetGauge("peak.godot_orphan_nodes", snap.PeakOrphanNodes);
        monitor.SetGauge("peak.managed_bytes", snap.PeakManagedMemoryBytes);
        monitor.SetGauge("peak.working_set_bytes", snap.PeakWorkingSetBytes);
    }

    /// <summary>清空全部峰值与采样计数。</summary>
    public void Reset()
    {
        lock (_sync)
        {
            _sampleCount = 0;
            _peakProcessMs = 0.0;
            _peakPhysicsMs = 0.0;
            _peakDrawCalls = 0.0;
            _peakPrimitives = 0.0;
            _peakVideoMemBytes = 0.0;
            _peakObjects = 0.0;
            _peakNodes = 0.0;
            _peakResources = 0.0;
            _peakOrphanNodes = 0.0;
            _peakManagedMemoryBytes = 0.0;
            _peakWorkingSetBytes = 0.0;
        }
    }

    private static void UpdatePeak(ref double peak, double candidate)
    {
        if (double.IsFinite(candidate) && candidate > peak)
        {
            peak = candidate;
        }
    }
}
