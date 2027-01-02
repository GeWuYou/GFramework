// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GFramework.Networking.Reliability;

/// <summary>
///     支持可注入时钟的确定性对等心跳监控器：负责心跳发送调度、疑似失联/超时判定与防倒退 RTT/抖动样本追踪。
/// </summary>
/// <remarks>
///     面向单线程轮询循环设计。内部经过时长全部基于单调时间戳（<see cref="TimeProvider.GetTimestamp" />）计算，
///     仅在快照展示字段记录 UTC 壁钟时间，避免系统校时向前或向后跳变导致误超时、负 RTT 或 <see cref="TimeSpan" /> 溢出。
/// </remarks>
public sealed class PeerHeartbeatMonitor
{
    private readonly PeerHeartbeatOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly Dictionary<long, PendingPingEntry> _pendingPings = [];
    private readonly LinkedList<long> _pendingPingOrder = new();

    private long _lastTimestamp;
    private TimeSpan _monotonicElapsed;
    private TimeSpan _lastReceiveElapsed;
    private TimeSpan _lastSendElapsed;
    private bool _hasSentAny;
    private long _lastSentSequence;
    private long _lastAcknowledgedSequence;
    private double? _lastRttMs;
    private double? _smoothedRttMs;
    private double? _jitterMs;
    private DateTimeOffset? _lastSentUtc;
    private DateTimeOffset? _lastReceivedUtc;

    /// <summary>
    ///     使用指定配置与可选时钟提供器创建心跳监控器实例。
    /// </summary>
    /// <param name="options">可选心跳参数配置；为 <see langword="null" /> 时使用默认配置。</param>
    /// <param name="timeProvider">可选时钟提供器；为 <see langword="null" /> 时使用 <see cref="TimeProvider.System" />。</param>
    public PeerHeartbeatMonitor(PeerHeartbeatOptions? options = null, TimeProvider? timeProvider = null)
    {
        var resolved = options ?? new PeerHeartbeatOptions();
        PeerHeartbeatOptions.Validate(resolved);

        _options = resolved;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _lastTimestamp = _timeProvider.GetTimestamp();
    }

    /// <summary>
    ///     获取当前测得的最近一次往返延迟样本（毫秒）；尚无样本时为 <see langword="null" />。
    /// </summary>
    public double? LastRttMs => _lastRttMs;

    /// <summary>
    ///     获取 EWMA 平滑后的往返延迟（毫秒）；尚无样本时为 <see langword="null" />。
    /// </summary>
    public double? SmoothedRttMs => _smoothedRttMs;

    /// <summary>
    ///     获取估算的往返延迟抖动（毫秒）；尚无样本时为 <see langword="null" />。
    /// </summary>
    public double? JitterMs => _jitterMs;

    /// <summary>
    ///     获取最近一次发出的心跳序号；尚未发出时为 <c>0</c>。
    /// </summary>
    public long LastSentSequence => _lastSentSequence;

    /// <summary>
    ///     获取最近一次确认的心跳序号；尚未确认时为 <c>0</c>。
    /// </summary>
    public long LastAcknowledgedSequence => _lastAcknowledgedSequence;

    /// <summary>
    ///     按当前单调时钟评估对端健康状态。
    /// </summary>
    /// <returns>当前的心跳健康状态。</returns>
    public PeerHeartbeatStatus Evaluate()
    {
        AdvanceMonotonicClock();
        return ComputeStatus(ComputeTimeSinceLastReceive());
    }

    /// <summary>
    ///     检查当前是否已到达心跳发送时机；若已到期则分配下一个单调递增序号并记录发送时间。
    /// </summary>
    /// <param name="sequence">到期时输出的待发送心跳序号；未到期时为 <c>0</c>。</param>
    /// <returns>应立即发送一次心跳返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    public bool TryConsumeDueHeartbeat(out long sequence)
    {
        AdvanceMonotonicClock();
        if (_hasSentAny && SafeSubtract(_monotonicElapsed, _lastSendElapsed) < _options.Interval)
        {
            sequence = 0;
            return false;
        }

        if (_lastSentSequence == long.MaxValue)
        {
            sequence = 0;
            return false;
        }

        _hasSentAny = true;
        _lastSendElapsed = _monotonicElapsed;
        _lastSentUtc = _timeProvider.GetUtcNow();
        _lastSentSequence++;
        sequence = _lastSentSequence;
        TrackPendingPing(sequence, _monotonicElapsed);
        return true;
    }

    /// <summary>
    ///     记录收到对端心跳响应或保活报文；若携带与在途探测匹配的 <paramref name="acknowledgedSequence" /> 则同步更新 RTT 与抖动统计。
    /// </summary>
    /// <param name="acknowledgedSequence">可选的已确认心跳序号。</param>
    /// <returns>当成功匹配在途序号并记录新 RTT 样本时返回 <see langword="true" />；仅刷新活跃时间时返回 <see langword="false" />。</returns>
    public bool RecordHeartbeatReceived(long? acknowledgedSequence = null)
    {
        AdvanceMonotonicClock();
        _lastReceiveElapsed = _monotonicElapsed;
        _lastReceivedUtc = _timeProvider.GetUtcNow();

        if (!acknowledgedSequence.HasValue)
        {
            return false;
        }

        var sequence = acknowledgedSequence.Value;
        if (sequence > _lastAcknowledgedSequence)
        {
            _lastAcknowledgedSequence = sequence;
        }

        if (!_pendingPings.Remove(sequence, out var entry))
        {
            return false;
        }

        _pendingPingOrder.Remove(entry.OrderNode);
        var rttMs = Math.Max(0.0, SafeSubtract(_monotonicElapsed, entry.SentElapsed).TotalMilliseconds);
        RecordRttSampleCore(rttMs);
        return true;
    }

    /// <summary>
    ///     记录收到任意业务入站报文以刷新对端活跃时间，不改动心跳确认序号与 RTT 统计。
    /// </summary>
    public void RecordActivity()
    {
        AdvanceMonotonicClock();
        _lastReceiveElapsed = _monotonicElapsed;
        _lastReceivedUtc = _timeProvider.GetUtcNow();
    }

    /// <summary>
    ///     捕获当前心跳监控器的完整只读诊断快照。
    /// </summary>
    /// <returns>包含健康状态、序号、RTT、抖动与时间戳的不可变快照。</returns>
    public PeerHeartbeatSnapshot CaptureSnapshot()
    {
        AdvanceMonotonicClock();
        var silence = ComputeTimeSinceLastReceive();
        return new PeerHeartbeatSnapshot(
            ComputeStatus(silence),
            _lastSentSequence,
            _lastAcknowledgedSequence,
            _lastRttMs,
            _smoothedRttMs,
            _jitterMs,
            silence,
            _lastSentUtc,
            _lastReceivedUtc);
    }

    /// <summary>
    ///     重置心跳状态与样本统计，并以当前单调时钟重新锚定计时起点。
    /// </summary>
    public void Reset()
    {
        _pendingPings.Clear();
        _pendingPingOrder.Clear();
        _lastTimestamp = _timeProvider.GetTimestamp();
        _monotonicElapsed = TimeSpan.Zero;
        _lastReceiveElapsed = TimeSpan.Zero;
        _lastSendElapsed = TimeSpan.Zero;
        _hasSentAny = false;
        _lastSentSequence = 0;
        _lastAcknowledgedSequence = 0;
        _lastRttMs = null;
        _smoothedRttMs = null;
        _jitterMs = null;
        _lastSentUtc = null;
        _lastReceivedUtc = null;
    }

    private void AdvanceMonotonicClock()
    {
        var nowTimestamp = _timeProvider.GetTimestamp();
        var delta = ComputeSafeElapsed(_timeProvider, _lastTimestamp, nowTimestamp);
        if (delta > TimeSpan.Zero)
        {
            _monotonicElapsed = SaturatingAdd(_monotonicElapsed, delta);
        }

        _lastTimestamp = nowTimestamp;
    }

    private void TrackPendingPing(long sequence, TimeSpan sentElapsed)
    {
        if (_pendingPings.Remove(sequence, out var existing))
        {
            _pendingPingOrder.Remove(existing.OrderNode);
        }

        var node = _pendingPingOrder.AddLast(sequence);
        _pendingPings[sequence] = new PendingPingEntry(sentElapsed, node);
        while (_pendingPings.Count > _options.MaxTrackedPendingPings && _pendingPingOrder.First is { } oldest)
        {
            _pendingPingOrder.RemoveFirst();
            _pendingPings.Remove(oldest.Value);
        }
    }

    private void RecordRttSampleCore(double rttMs)
    {
        if (!double.IsFinite(rttMs) || rttMs < 0.0)
        {
            return;
        }

        if (_lastRttMs.HasValue)
        {
            var diff = Math.Abs(rttMs - _lastRttMs.Value);
            var previousJitter = _jitterMs ?? 0.0;
            _jitterMs = previousJitter + ((diff - previousJitter) / 16.0);
        }
        else
        {
            _jitterMs = 0.0;
        }

        _lastRttMs = rttMs;
        _smoothedRttMs = _smoothedRttMs.HasValue
            ? (_smoothedRttMs.Value * (1.0 - _options.RttSmoothingFactor)) + (rttMs * _options.RttSmoothingFactor)
            : rttMs;
    }

    private TimeSpan ComputeTimeSinceLastReceive() => SafeSubtract(_monotonicElapsed, _lastReceiveElapsed);

    private PeerHeartbeatStatus ComputeStatus(TimeSpan silence)
    {
        if (silence >= _options.TimeoutThreshold)
        {
            return PeerHeartbeatStatus.TimedOut;
        }

        return silence >= _options.SuspectThreshold
            ? PeerHeartbeatStatus.Suspect
            : PeerHeartbeatStatus.Healthy;
    }

    private static TimeSpan ComputeSafeElapsed(TimeProvider timeProvider, long startTimestamp, long endTimestamp)
    {
        if (endTimestamp <= startTimestamp)
        {
            return TimeSpan.Zero;
        }

        if (unchecked((ulong)(endTimestamp - startTimestamp)) > (ulong)long.MaxValue)
        {
            return TimeSpan.MaxValue;
        }

        try
        {
            var delta = timeProvider.GetElapsedTime(startTimestamp, endTimestamp);
            return delta > TimeSpan.Zero ? delta : TimeSpan.Zero;
        }
        catch (OverflowException)
        {
            return TimeSpan.MaxValue;
        }
    }

    private static TimeSpan SaturatingAdd(TimeSpan left, TimeSpan right)
    {
        if (right <= TimeSpan.Zero)
        {
            return left;
        }

        var remaining = TimeSpan.MaxValue.Ticks - left.Ticks;
        return right.Ticks >= remaining
            ? TimeSpan.MaxValue
            : new TimeSpan(left.Ticks + right.Ticks);
    }

    private static TimeSpan SafeSubtract(TimeSpan current, TimeSpan earlier)
    {
        return current <= earlier ? TimeSpan.Zero : current - earlier;
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct PendingPingEntry(TimeSpan SentElapsed, LinkedListNode<long> OrderNode);
}
