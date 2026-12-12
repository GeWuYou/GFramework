// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Authority;
using GFramework.Networking.Transport;
using NUnit.Framework;

namespace GFramework.Networking.Tests.Transport;

/// <summary>手动重连的阶段边界与主机超时独立推进。</summary>
[TestFixture]
[Category("Unit")]
public sealed class PeerReconnectCoordinatorTests
{
    /// <summary>连接回调允许同步到达；重复点击、重复确认与旧尝试不得影响新会话。</summary>
    [Test]
    public void RestoresOnlyTheCurrentAttempt()
    {
        var client = new PeerReconnectCoordinator();
        Assert.That(client.CanStart(), Is.False);
        client.Disconnect();
        Assert.That(client.CanStart(new Unavailable()), Is.False);
        Assert.That(client.TryStart(() => client.OnConnected(client.Attempt)), Is.True);
        var first = client.Attempt;
        Assert.That(client.OnConnected(first), Is.False);
        Assert.That(client.TryStart(() => throw new InvalidOperationException()), Is.False);
        Assert.That(client.Complete(first), Is.False);
        Assert.That(client.Fail(first), Is.True);
        Assert.That(client.TryStart(() => true), Is.True);
        var current = client.Attempt;
        Assert.That(client.OnConnected(first), Is.False);
        Assert.That(client.Fail(first), Is.False);
        Assert.That(client.OnConnected(current), Is.True);
        Assert.That(client.BeginRestore(first), Is.False);
        Assert.That(client.BeginRestore(current), Is.True);
        Assert.That(client.Complete(first), Is.False);
        Assert.That(client.Complete(current), Is.True);
        Assert.That(client.Advance(30), Is.False);
        Assert.That(client.Phase, Is.EqualTo(PeerReconnectPhase.Connected));
    }

    /// <summary>从发起连接起计算统一时限，停止后迟到的握手或断线不能重启。</summary>
    [Test]
    public void SharesDeadlineAndStopsPermanently()
    {
        var client = new PeerReconnectCoordinator(1);
        client.Disconnect();
        Assert.Throws<InvalidOperationException>(() => client.TryStart(() => throw new InvalidOperationException()));
        Assert.That(client.TryStart(() => false), Is.False);
        Assert.That(client.TryStart(() => true), Is.True);
        Assert.That(client.Advance(0.6), Is.False);
        Assert.That(client.OnConnected(client.Attempt), Is.True);
        Assert.That(client.Advance(0.4), Is.True);
        Assert.That(client.Advance(1), Is.False);
        Assert.That(client.BeginRestore(client.Attempt), Is.False);
        Assert.That(client.TryStart(() => true), Is.True);
        client.Stop();
        client.Disconnect();
        Assert.That(client.OnConnected(client.Attempt), Is.False);
        Assert.That(client.CanStart(), Is.False);
        Assert.That(client.Phase, Is.EqualTo(PeerReconnectPhase.Stopped));
    }

    /// <summary>多个席位之间不能相互取消，时间输入无效时不污染倒计时。</summary>
    [Test]
    public void ExpiresOnceOrCancelsForMatchingSeat()
    {
        var window = new ReconnectGraceWindow();
        Assert.Throws<ArgumentOutOfRangeException>(() => new PeerReconnectCoordinator(double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => window.Start(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => window.Start(1, double.PositiveInfinity));
        window.Start(1, 1e-10);
        Assert.That(window.Advance(1e-12), Is.False);
        window.Start(2, 3);
        Assert.That(window.Cancel(3), Is.False);
        Assert.Throws<ArgumentOutOfRangeException>(() => window.Advance(double.NaN));
        Assert.That(window.Advance(0.2), Is.False);
        Assert.That(window.SecondsRemaining, Is.EqualTo(3));
        Assert.That(window.Cancel(2), Is.True);
        Assert.That(window.Advance(4), Is.False);
        window.Start(1, 0.3);
        Assert.That(window.Advance(0.1), Is.False);
        Assert.That(window.Advance(0.2), Is.True);
        Assert.That(window.IsWaiting, Is.False);
        Assert.That(window.Advance(0.1), Is.False);
    }

    private sealed class Unavailable : IPeerConnectionStatus
    {
        /// <inheritdoc />
        public PeerConnectionState ConnectionState => PeerConnectionState.Disposed;

        /// <inheritdoc />
        public bool CanReconnect => false;
    }
}
