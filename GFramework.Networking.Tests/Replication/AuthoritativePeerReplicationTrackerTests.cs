// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Networking.Replication;
using NUnit.Framework;

namespace GFramework.Networking.Tests.Replication;

/// <summary>
///     验证 <see cref="AuthoritativePeerReplicationTracker" /> 的状态流转、参数校验与多线程并发安全契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class AuthoritativePeerReplicationTrackerTests
{
    /// <summary>
    ///     验证对等体追踪、全量/增量标记、发送记录、确认单调递增、快照排序与清理契约。
    /// </summary>
    [Test]
    public void Tracker_ShouldMaintainStateInvariantsAndSortedSnapshots()
    {
        var tracker = new AuthoritativePeerReplicationTracker();
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => tracker.TrackPeer(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => tracker.TrackPeer(-5));
            Assert.That(tracker.RequiresFullSync(99), Is.True);
            Assert.That(tracker.TryGetState(99, out _), Is.False);
        });

        tracker.TrackPeer(20);
        tracker.TrackPeer(10);
        tracker.RecordDelivery(10, tick: 50, isFullSync: true, succeeded: true, encodedByteCount: 256);
        tracker.RecordDelivery(10, tick: 40, isFullSync: false, succeeded: true, encodedByteCount: -10);
        tracker.RecordAck(10, 50);
        tracker.RecordAck(10, 30);

        var snapshots = tracker.CaptureSnapshots();
        Assert.Multiple(() =>
        {
            Assert.That(tracker.TrackedPeerCount, Is.EqualTo(2));
            Assert.That(snapshots, Has.Count.EqualTo(2));
            Assert.That(snapshots[0].PeerId, Is.EqualTo(10));
            Assert.That(snapshots[0].LastSentTick, Is.EqualTo(50));
            Assert.That(snapshots[0].LastAcknowledgedTick, Is.EqualTo(50));
            Assert.That(snapshots[0].TotalBytesSent, Is.EqualTo(256));
            Assert.That(snapshots[0].RequiresFullSync, Is.False);
            Assert.That(snapshots[1].PeerId, Is.EqualTo(20));
            Assert.That(snapshots[1].RequiresFullSync, Is.True);
        });

        tracker.MarkAllFullSyncRequired();
        Assert.That(tracker.RequiresFullSync(10), Is.True);

        Assert.That(tracker.RemovePeer(10), Is.True);
        Assert.That(tracker.RemovePeer(10), Is.False);
        tracker.Clear();
        Assert.That(tracker.TrackedPeerCount, Is.EqualTo(0));
    }

    /// <summary>
    ///     验证多线程并发执行追踪、移除、投递记录、确认与快照采集时不发生集合损坏或未处理异常。
    /// </summary>
    [Test]
    public async Task Tracker_ShouldHandleConcurrentReadsAndWritesSafelyAsync()
    {
        var tracker = new AuthoritativePeerReplicationTracker();
        using var startGate = new ManualResetEventSlim(initialState: false);
        var tasks = new List<Task>(6);

        for (var worker = 0; worker < 4; worker++)
        {
            var workerId = worker;
            tasks.Add(Task.Run(() => RunConcurrentWriterLoop(tracker, startGate, workerId), CancellationToken.None));
        }

        for (var reader = 0; reader < 2; reader++)
        {
            tasks.Add(Task.Run(() => RunConcurrentReaderLoop(tracker, startGate), CancellationToken.None));
        }

        startGate.Set();
        await Task.WhenAll(tasks).ConfigureAwait(false);
        Assert.That(tracker.TrackedPeerCount, Is.GreaterThanOrEqualTo(0));
    }

    private static void RunConcurrentWriterLoop(
        AuthoritativePeerReplicationTracker tracker,
        ManualResetEventSlim startGate,
        int workerId)
    {
        startGate.Wait();
        for (var iteration = 0; iteration < 250; iteration++)
        {
            var peerId = (workerId * 8) + (iteration % 8) + 1;
            tracker.TrackPeer(peerId);
            tracker.RecordDelivery(
                peerId,
                iteration + 1,
                isFullSync: iteration % 4 == 0,
                succeeded: iteration % 5 != 0,
                encodedByteCount: 64);
            tracker.RecordAck(peerId, iteration);
            if (iteration % 11 == 0)
            {
                tracker.MarkFullSyncRequired(peerId);
            }

            if (iteration % 23 == 0)
            {
                tracker.RemovePeer(peerId);
            }
        }
    }

    private static void RunConcurrentReaderLoop(
        AuthoritativePeerReplicationTracker tracker,
        ManualResetEventSlim startGate)
    {
        startGate.Wait();
        for (var iteration = 0; iteration < 250; iteration++)
        {
            _ = tracker.TrackedPeerCount;
            _ = tracker.RequiresFullSync((iteration % 32) + 1);
            _ = tracker.TryGetState((iteration % 32) + 1, out _);
            var snapshots = tracker.CaptureSnapshots();
            for (var i = 1; i < snapshots.Count; i++)
            {
                Assert.That(snapshots[i].PeerId, Is.GreaterThan(snapshots[i - 1].PeerId));
            }

            if (iteration % 25 == 0)
            {
                tracker.MarkAllFullSyncRequired();
            }
        }
    }
}
