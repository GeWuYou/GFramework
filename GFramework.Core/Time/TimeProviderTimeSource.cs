// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Coroutine;

namespace GFramework.Core.Time;

/// <summary>
///     基于 <see cref="TimeProvider" /> 单调时间戳的 <see cref="ITimeSource" /> 实现，无需外部引擎依赖。
/// </summary>
/// <param name="timeProvider">提供单调时间戳的时间源；为 <see langword="null" /> 时使用系统默认实现。</param>
/// <remarks>
///     首次调用 <see cref="Update" /> 仅建立时间戳基准并将 <see cref="DeltaTime" /> 置为 <c>0</c>；
///     后续调用按单调经过时间推进，若底层时钟发生回拨则将增量钳制为 <c>0</c>。
/// </remarks>
public sealed class TimeProviderTimeSource(TimeProvider? timeProvider = null) : ITimeSource
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;
    private long _lastTimestamp;
    private bool _initialized;

    /// <inheritdoc />
    public double CurrentTime
    {
        get; private set;
    }

    /// <inheritdoc />
    public double DeltaTime
    {
        get; private set;
    }

    /// <inheritdoc />
    public void Update()
    {
        var now = _timeProvider.GetTimestamp();
        if (!_initialized)
        {
            _initialized = true;
            _lastTimestamp = now;
            DeltaTime = 0;
            return;
        }

        var elapsed = _timeProvider.GetElapsedTime(_lastTimestamp, now).TotalSeconds;
        _lastTimestamp = now;
        DeltaTime = elapsed > 0 ? elapsed : 0;
        CurrentTime += DeltaTime;
    }
}
