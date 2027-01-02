// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Reliability;
using NUnit.Framework;

namespace GFramework.Networking.Tests;

/// <summary>
///     验证 Wave 1 纯 C# 联机可靠性三件套（<see cref="PeerHeartbeatMonitor" />、<see cref="AutoReconnectPolicy" /> 与
///     <see cref="PeerBackpressureController" />）的确定性状态机与边界防护契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave1NetworkingReliabilityTests
{
    /// <summary>
    ///     验证 <see cref="PeerHeartbeatMonitor" /> 在非法配置下拒绝构造，并在默认配置下正常初始化。
    /// </summary>
    [Test]
    public void HeartbeatMonitor_ShouldValidateOptions()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new PeerHeartbeatMonitor(new PeerHeartbeatOptions { Interval = TimeSpan.Zero }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new PeerHeartbeatMonitor(new PeerHeartbeatOptions { SuspectThreshold = TimeSpan.Zero }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new PeerHeartbeatMonitor(new PeerHeartbeatOptions
                {
                    SuspectThreshold = TimeSpan.FromSeconds(5),
                    TimeoutThreshold = TimeSpan.FromSeconds(4),
                }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new PeerHeartbeatMonitor(new PeerHeartbeatOptions { RttSmoothingFactor = 0.0 }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new PeerHeartbeatMonitor(new PeerHeartbeatOptions { RttSmoothingFactor = double.NaN }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new PeerHeartbeatMonitor(new PeerHeartbeatOptions { MaxTrackedPendingPings = 0 }));
        });
    }

    /// <summary>
    ///     验证 <see cref="PeerHeartbeatMonitor" /> 的心跳发送调度、RTT/抖动平滑追踪、健康度降级与活跃重置语义。
    /// </summary>
    [Test]
    public void HeartbeatMonitor_ShouldSchedulePingsTrackRttAndEvaluateTimeouts()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var monitor = new PeerHeartbeatMonitor(
            new PeerHeartbeatOptions
            {
                Interval = TimeSpan.FromSeconds(2),
                SuspectThreshold = TimeSpan.FromSeconds(5),
                TimeoutThreshold = TimeSpan.FromSeconds(10),
                RttSmoothingFactor = 0.5,
            },
            clock);

        Assert.That(monitor.TryConsumeDueHeartbeat(out var seq1), Is.True);
        Assert.That(seq1, Is.EqualTo(1L));
        Assert.That(monitor.TryConsumeDueHeartbeat(out _), Is.False);

        clock.Advance(TimeSpan.FromMilliseconds(40));
        Assert.That(monitor.RecordHeartbeatReceived(seq1), Is.True);

        clock.Advance(TimeSpan.FromSeconds(2));
        Assert.That(monitor.TryConsumeDueHeartbeat(out var seq2), Is.True);
        Assert.That(seq2, Is.EqualTo(2L));

        clock.Advance(TimeSpan.FromMilliseconds(80));
        Assert.That(monitor.RecordHeartbeatReceived(seq2), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(monitor.LastRttMs, Is.EqualTo(80.0).Within(1e-6));
            Assert.That(monitor.SmoothedRttMs, Is.EqualTo(60.0).Within(1e-6));
            Assert.That(monitor.JitterMs, Is.EqualTo(2.5).Within(1e-6));
            Assert.That(monitor.LastAcknowledgedSequence, Is.EqualTo(2L));
            Assert.That(monitor.Evaluate(), Is.EqualTo(PeerHeartbeatStatus.Healthy));
        });

        clock.Advance(TimeSpan.FromSeconds(5));
        Assert.That(monitor.Evaluate(), Is.EqualTo(PeerHeartbeatStatus.Suspect));

        clock.Advance(TimeSpan.FromSeconds(5));
        Assert.That(monitor.Evaluate(), Is.EqualTo(PeerHeartbeatStatus.TimedOut));

        monitor.RecordActivity();
        var snapshot = monitor.CaptureSnapshot();
        Assert.Multiple(() =>
        {
            Assert.That(snapshot.Status, Is.EqualTo(PeerHeartbeatStatus.Healthy));
            Assert.That(snapshot.TimeSinceLastReceive, Is.EqualTo(TimeSpan.Zero));
            Assert.That(snapshot.LastReceivedUtc, Is.EqualTo(clock.GetUtcNow()));
        });
    }

    /// <summary>
    ///     验证 <see cref="PeerHeartbeatMonitor" /> 在系统时钟回拨与超大跳变下不会产生负 RTT、误超时或溢出异常。
    /// </summary>
    [Test]
    public void HeartbeatMonitor_ShouldGuardAgainstClockRegressionAndOverflow()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));
        var monitor = new PeerHeartbeatMonitor(
            new PeerHeartbeatOptions
            {
                Interval = TimeSpan.FromSeconds(1),
                SuspectThreshold = TimeSpan.FromSeconds(4),
                TimeoutThreshold = TimeSpan.FromSeconds(8),
            },
            clock);

        Assert.That(monitor.TryConsumeDueHeartbeat(out var seq1), Is.True);
        clock.Advance(TimeSpan.FromSeconds(-30));
        Assert.That(monitor.Evaluate(), Is.EqualTo(PeerHeartbeatStatus.Healthy));
        Assert.That(monitor.RecordHeartbeatReceived(seq1), Is.True);
        Assert.That(monitor.LastRttMs, Is.EqualTo(0.0).Within(1e-9));

        clock.SetTimestamp(long.MaxValue);
        var snapshot = monitor.CaptureSnapshot();
        Assert.Multiple(() =>
        {
            Assert.That(snapshot.Status, Is.EqualTo(PeerHeartbeatStatus.TimedOut));
            Assert.That(snapshot.TimeSinceLastReceive, Is.GreaterThanOrEqualTo(TimeSpan.FromSeconds(8)));
        });

        monitor.Reset();
        Assert.Multiple(() =>
        {
            Assert.That(monitor.LastSentSequence, Is.EqualTo(0L));
            Assert.That(monitor.LastRttMs, Is.Null);
            Assert.That(monitor.Evaluate(), Is.EqualTo(PeerHeartbeatStatus.Healthy));
        });
    }

    /// <summary>
    ///     验证系统 UTC 壁钟向前或向后跳变时，<see cref="PeerHeartbeatMonitor" /> 基于单调时钟不会误判健康连接超时或污染 RTT。
    /// </summary>
    [Test]
    public void HeartbeatMonitor_WallClockJumps_ShouldNotDisconnectHealthyPeerOrSkewRtt()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));
        var monitor = new PeerHeartbeatMonitor(
            new PeerHeartbeatOptions
            {
                Interval = TimeSpan.FromSeconds(2),
                SuspectThreshold = TimeSpan.FromSeconds(5),
                TimeoutThreshold = TimeSpan.FromSeconds(10),
            },
            clock);

        Assert.That(monitor.TryConsumeDueHeartbeat(out var seq1), Is.True);
        clock.JumpWallClock(TimeSpan.FromSeconds(60));
        Assert.That(monitor.Evaluate(), Is.EqualTo(PeerHeartbeatStatus.Healthy));

        clock.Advance(TimeSpan.FromMilliseconds(25));
        clock.JumpWallClock(TimeSpan.FromSeconds(-120));
        Assert.That(monitor.RecordHeartbeatReceived(seq1), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(monitor.LastRttMs, Is.EqualTo(25.0).Within(1e-6));
            Assert.That(monitor.Evaluate(), Is.EqualTo(PeerHeartbeatStatus.Healthy));
        });
    }

    /// <summary>
    ///     验证 <see cref="PeerHeartbeatMonitor" /> 在长会话高频确认及未确认突发下严格约束在途历史队列上界且支持乱序确认。
    /// </summary>
    [Test]
    public void HeartbeatMonitor_LongRunningSession_ShouldKeepPendingHistoryBounded()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 6, 2, 0, 0, 0, TimeSpan.Zero));
        var monitor = new PeerHeartbeatMonitor(
            new PeerHeartbeatOptions
            {
                Interval = TimeSpan.FromMilliseconds(10),
                MaxTrackedPendingPings = 4,
            },
            clock);

        for (var i = 0; i < 1000; i++)
        {
            Assert.That(monitor.TryConsumeDueHeartbeat(out var seq), Is.True);
            clock.Advance(TimeSpan.FromMilliseconds(10));
            Assert.That(monitor.RecordHeartbeatReceived(seq), Is.True);
        }

        // 连续发送 6 条未确认探测，超过 MaxTrackedPendingPings = 4，最旧的 2 条应被淘汰。
        var unacked = new long[6];
        for (var i = 0; i < unacked.Length; i++)
        {
            Assert.That(monitor.TryConsumeDueHeartbeat(out unacked[i]), Is.True);
            clock.Advance(TimeSpan.FromMilliseconds(10));
        }

        Assert.Multiple(() =>
        {
            Assert.That(monitor.RecordHeartbeatReceived(unacked[0]), Is.False);
            Assert.That(monitor.RecordHeartbeatReceived(unacked[1]), Is.False);
            Assert.That(monitor.RecordHeartbeatReceived(unacked[4]), Is.True);
            Assert.That(monitor.RecordHeartbeatReceived(unacked[2]), Is.True);
            Assert.That(monitor.RecordHeartbeatReceived(unacked[5]), Is.True);
            Assert.That(monitor.RecordHeartbeatReceived(unacked[3]), Is.True);
        });
    }

    /// <summary>
    ///     验证 <see cref="AutoReconnectPolicy" /> 的参数校验、指数退避上限与确定性抖动计算语义。
    /// </summary>
    [Test]
    public void AutoReconnectPolicy_ShouldComputeExponentialBackoffWithDeterministicJitter()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new AutoReconnectPolicy(new AutoReconnectPolicyOptions { BaseDelay = TimeSpan.Zero }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new AutoReconnectPolicy(new AutoReconnectPolicyOptions
                {
                    BaseDelay = TimeSpan.FromSeconds(5),
                    MaxDelay = TimeSpan.FromSeconds(2),
                }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new AutoReconnectPolicy(new AutoReconnectPolicyOptions { BackoffMultiplier = 0.5 }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new AutoReconnectPolicy(new AutoReconnectPolicyOptions { JitterRatio = 1.5 }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new AutoReconnectPolicy(new AutoReconnectPolicyOptions { MaxAttempts = -1 }));
        });

        var sample = 0.5;
        var policy = new AutoReconnectPolicy(
            new AutoReconnectPolicyOptions
            {
                BaseDelay = TimeSpan.FromSeconds(1),
                MaxDelay = TimeSpan.FromSeconds(5),
                BackoffMultiplier = 2.0,
                JitterRatio = 0.25,
                MaxAttempts = 4,
            },
            jitterProvider: () => sample);

        var d1 = policy.ScheduleNextAttempt(PeerDisconnectReason.HostDisconnected);
        sample = 0.0;
        var d2 = policy.ScheduleNextAttempt(PeerDisconnectReason.ConnectTimeout);
        sample = 1.0;
        var d3 = policy.ScheduleNextAttempt(PeerDisconnectReason.ConnectFailed);
        sample = double.NaN;
        var d4 = policy.ScheduleNextAttempt(PeerDisconnectReason.InboundQueueOverflow);
        var d5 = policy.ScheduleNextAttempt(PeerDisconnectReason.HostDisconnected);

        Assert.Multiple(() =>
        {
            Assert.That(d1.ShouldRetry, Is.True);
            Assert.That(d1.Delay, Is.EqualTo(TimeSpan.FromSeconds(1)));
            Assert.That(d2.Delay, Is.EqualTo(TimeSpan.FromSeconds(1.5)));
            Assert.That(d3.Delay, Is.EqualTo(TimeSpan.FromSeconds(5)));
            Assert.That(d4.Delay, Is.EqualTo(TimeSpan.FromSeconds(5)));
            Assert.That(d5.ShouldRetry, Is.False);
            Assert.That(d5.State, Is.EqualTo(AutoReconnectState.Exhausted));
        });
    }

    /// <summary>
    ///     验证 <see cref="AutoReconnectPolicy" /> 的退避推进、不可恢复断连即时终止以及稳定在线冷却重置语义。
    /// </summary>
    [Test]
    public void AutoReconnectPolicy_ShouldAdvanceBackoffStopOnUnrecoverableAndResetAfterStableConnection()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero));
        var policy = new AutoReconnectPolicy(
            new AutoReconnectPolicyOptions
            {
                BaseDelay = TimeSpan.FromSeconds(2),
                MaxDelay = TimeSpan.FromSeconds(10),
                JitterRatio = 0.0,
                MaxAttempts = 3,
                StableConnectionResetDuration = TimeSpan.FromSeconds(15),
            },
            jitterProvider: static () => 0.5,
            timeProvider: clock);

        var first = policy.ScheduleNextAttempt(PeerDisconnectReason.HostDisconnected);
        Assert.That(first.State, Is.EqualTo(AutoReconnectState.WaitingBackoff));
        Assert.That(policy.Advance(0.5), Is.False);
        Assert.That(policy.Advance(TimeSpan.FromSeconds(1.5)), Is.True);
        Assert.That(policy.State, Is.EqualTo(AutoReconnectState.Attempting));
        Assert.That(policy.Advance(1.0), Is.False);

        policy.NotifyConnected();
        clock.JumpWallClock(TimeSpan.FromSeconds(60));
        Assert.That(policy.TryResetCooldownIfStable(), Is.False);

        clock.Advance(TimeSpan.FromSeconds(-10));
        Assert.That(policy.TryResetCooldownIfStable(), Is.False);

        clock.Advance(TimeSpan.FromSeconds(10));
        Assert.That(policy.TryResetCooldownIfStable(), Is.False);

        clock.Advance(TimeSpan.FromSeconds(5));
        Assert.That(policy.TryResetCooldownIfStable(), Is.True);
        Assert.That(policy.AttemptCount, Is.EqualTo(0));

        var rejected = policy.ScheduleNextAttempt(PeerDisconnectReason.RoomFull);
        Assert.Multiple(() =>
        {
            Assert.That(rejected.ShouldRetry, Is.False);
            Assert.That(rejected.State, Is.EqualTo(AutoReconnectState.Stopped));
            Assert.That(policy.ScheduleNextAttempt(PeerDisconnectReason.HostDisconnected).ShouldRetry, Is.False);
        });

        policy.Reset();
        Assert.That(policy.ScheduleNextAttempt(PeerDisconnectReason.HostDisconnected).ShouldRetry, Is.True);
    }

    /// <summary>
    ///     验证 <see cref="PeerBackpressureController" /> 在非法阈值或负水位输入下抛出异常。
    /// </summary>
    [Test]
    public void BackpressureController_ShouldValidateOptionsAndInputs()
    {
        var controller = new PeerBackpressureController();
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new PeerBackpressureController(new PeerBackpressureOptions
                {
                    LowWatermarkMessages = 20,
                    HighWatermarkMessages = 20,
                }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new PeerBackpressureController(new PeerBackpressureOptions
                {
                    HighWatermarkBytes = 100,
                    DropNonCriticalBytes = 90,
                }));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = controller.Update(-1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = controller.Update(0, -1));
        });
    }

    /// <summary>
    ///     验证 <see cref="PeerBackpressureController" /> 的双维度迟滞水位防抖动与诊断快照接入语义。
    /// </summary>
    [Test]
    public void BackpressureController_ShouldEnforceDualDimensionHysteresisAndDegradationTiers()
    {
        var controller = new PeerBackpressureController(new PeerBackpressureOptions
        {
            LowWatermarkMessages = 10,
            HighWatermarkMessages = 30,
            DropNonCriticalMessages = 60,
            DisconnectMessages = 100,
            LowWatermarkBytes = 1024,
            HighWatermarkBytes = 4096,
            DropNonCriticalBytes = 8192,
            DisconnectBytes = 16384,
        });

        var normal = controller.Update(25, 2048);
        var throttled = controller.Update(30, 512);
        var hysteresisHeld = controller.Update(20, 512);
        var dropTier = controller.Update(20, 8192);
        var disconnectTier = controller.Update(100, 512);
        var steppedDownToDrop = controller.Update(40, 2048);
        var steppedDownToThrottle = controller.Update(15, 512);
        var bytesStillHoldingThrottle = controller.Update(5, 2048);
        var recovered = controller.Update(new PeerTransportDiagnosticsSnapshot(
            PeerId: 2,
            PeerConnectionState.Connected,
            SendQueueDepth: 10,
            PendingSendBytes: 1024));

        Assert.Multiple(() =>
        {
            Assert.That(normal.Action, Is.EqualTo(BackpressureAction.Normal));
            Assert.That(normal.IsPressured, Is.False);
            Assert.That(throttled.Action, Is.EqualTo(BackpressureAction.Throttle));
            Assert.That(hysteresisHeld.Action, Is.EqualTo(BackpressureAction.Throttle));
            Assert.That(dropTier.Action, Is.EqualTo(BackpressureAction.DropNonCritical));
            Assert.That(dropTier.ShouldDropNonCritical, Is.True);
            Assert.That(disconnectTier.Action, Is.EqualTo(BackpressureAction.DisconnectProtection));
            Assert.That(disconnectTier.ShouldDisconnect, Is.True);
            Assert.That(steppedDownToDrop.Action, Is.EqualTo(BackpressureAction.DropNonCritical));
            Assert.That(steppedDownToThrottle.Action, Is.EqualTo(BackpressureAction.Throttle));
            Assert.That(bytesStillHoldingThrottle.Action, Is.EqualTo(BackpressureAction.Throttle));
            Assert.That(recovered.Action, Is.EqualTo(BackpressureAction.Normal));
        });
    }

    private sealed class ManualTimeProvider(DateTimeOffset initialUtc) : TimeProvider
    {
        private DateTimeOffset _utcNow = initialUtc;
        private long _timestamp = 1_000_000L;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public override long GetTimestamp() => _timestamp;

        public void Advance(TimeSpan delta)
        {
            _utcNow = _utcNow.Add(delta);
            _timestamp += delta.Ticks;
        }

        public void JumpWallClock(TimeSpan delta)
        {
            _utcNow = _utcNow.Add(delta);
        }

        public void SetTimestamp(long timestamp)
        {
            _timestamp = timestamp;
        }
    }
}
