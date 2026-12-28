// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Testing.Time;
using Godot;

namespace GFramework.Godot.Testing;

/// <summary>
///     无原生 Godot 进程即可运行的纯内存确定性场景步进驱动器：
///     每步推进固定逻辑/物理步长并同步推进内置 <see cref="ManualTimeSource" />，适合在常规 NUnit 套件中测试帧驱动逻辑。
/// </summary>
public sealed class DeterministicSceneDriver : IHeadlessSceneDriver
{
    private readonly double _processDeltaSeconds;
    private readonly double _physicsDeltaSeconds;
    private readonly Action<long, double>? _onProcessFrame;
    private readonly Action<long, double>? _onPhysicsFrame;

    /// <summary>
    ///     初始化确定性内存场景步进驱动器。
    /// </summary>
    /// <param name="processDeltaSeconds">每个逻辑帧步进的秒数（默认 1/60 秒）。</param>
    /// <param name="physicsDeltaSeconds">每个物理帧步进的秒数（默认 1/60 秒）。</param>
    /// <param name="timeSource">可选外部手动时钟；为空时自动创建独立 <see cref="ManualTimeSource" />。</param>
    /// <param name="onProcessFrame">可选逻辑帧步进回调（参数为帧序号与步长秒数）。</param>
    /// <param name="onPhysicsFrame">可选物理帧步进回调（参数为物理帧序号与步长秒数）。</param>
    public DeterministicSceneDriver(
        double processDeltaSeconds = 1.0 / 60.0,
        double physicsDeltaSeconds = 1.0 / 60.0,
        ManualTimeSource? timeSource = null,
        Action<long, double>? onProcessFrame = null,
        Action<long, double>? onPhysicsFrame = null)
    {
        if (!double.IsFinite(processDeltaSeconds) || processDeltaSeconds <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(processDeltaSeconds), "Process delta must be positive and finite.");
        }

        if (!double.IsFinite(physicsDeltaSeconds) || physicsDeltaSeconds <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(physicsDeltaSeconds), "Physics delta must be positive and finite.");
        }

        _processDeltaSeconds = processDeltaSeconds;
        _physicsDeltaSeconds = physicsDeltaSeconds;
        TimeSource = timeSource ?? new ManualTimeSource();
        _onProcessFrame = onProcessFrame;
        _onPhysicsFrame = onPhysicsFrame;
    }

    /// <summary>获取与此驱动器联动的手动时间源。</summary>
    public ManualTimeSource TimeSource
    {
        get;
    }

    /// <inheritdoc />
    public long ProcessFrameCount
    {
        get; private set;
    }

    /// <inheritdoc />
    public long PhysicsFrameCount
    {
        get; private set;
    }

    /// <inheritdoc />
    public double ElapsedSeconds
    {
        get; private set;
    }

    /// <inheritdoc />
    public Task StepProcessFrameAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ProcessFrameCount++;
        ElapsedSeconds += _processDeltaSeconds;
        TimeSource.Advance(TimeSpan.FromSeconds(_processDeltaSeconds));
        _onProcessFrame?.Invoke(ProcessFrameCount, _processDeltaSeconds);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StepPhysicsFrameAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        PhysicsFrameCount++;
        ElapsedSeconds += _physicsDeltaSeconds;
        TimeSource.Advance(TimeSpan.FromSeconds(_physicsDeltaSeconds));
        _onPhysicsFrame?.Invoke(PhysicsFrameCount, _physicsDeltaSeconds);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public bool TryMountNode(Node node) => false;

    /// <inheritdoc />
    public Node? FindNode(string nodePath) => null;
}
