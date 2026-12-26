// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;
#if NET9_0_OR_GREATER
using System.Threading;
#endif

namespace GFramework.Networking.Replication;

/// <summary>
///     引擎无关的权威主机对等体复制状态追踪器：按对等体维护全量基线需求标记、已发送与已确认逻辑刻、
///     连续发送失败计数及累计出站流量，供主机复制引擎决定向每个客机下发全量快照还是增量帧。
/// </summary>
/// <remarks>
///     线程安全：全部公开属性与方法均由内部互斥锁同步，返回的快照集合均为调用时刻的不可变副本，
///     可安全在主仿真线程与网络轮询/诊断线程之间并发访问。
/// </remarks>
public sealed class AuthoritativePeerReplicationTracker
{
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif

    private readonly Dictionary<int, MutablePeerState> _peers = [];

    /// <summary>获取当前追踪的远程对等体数量。</summary>
    public int TrackedPeerCount
    {
        get
        {
            lock (_gate)
            {
                return _peers.Count;
            }
        }
    }

    /// <summary>开始追踪一个新连入的远程对等体（默认标记需要发送初始全量快照）。</summary>
    /// <param name="peerId">远程对等体标识（必须大于 0）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="peerId" /> 小于等于 0 时抛出。</exception>
    public void TrackPeer(int peerId)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(peerId, 0);
        lock (_gate)
        {
            _peers[peerId] = new MutablePeerState
            {
                PeerId = peerId,
                RequiresFullSync = true,
            };
        }
    }

    /// <summary>停止追踪已断开连接的远程对等体。</summary>
    /// <param name="peerId">远程对等体标识。</param>
    /// <returns>曾被追踪并成功移除返回 <see langword="true" />。</returns>
    public bool RemovePeer(int peerId)
    {
        lock (_gate)
        {
            return _peers.Remove(peerId);
        }
    }

    /// <summary>清空全部对等体追踪记录。</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _peers.Clear();
        }
    }

    /// <summary>标记指定对等体下一次必须接收全量快照。</summary>
    /// <param name="peerId">目标对等体标识。</param>
    public void MarkFullSyncRequired(int peerId)
    {
        lock (_gate)
        {
            if (_peers.TryGetValue(peerId, out var state))
            {
                state.RequiresFullSync = true;
            }
        }
    }

    /// <summary>标记全部已追踪对等体均需重新接收全量快照（如切图、读档或重开对局）。</summary>
    public void MarkAllFullSyncRequired()
    {
        lock (_gate)
        {
            foreach (var state in _peers.Values)
            {
                state.RequiresFullSync = true;
            }
        }
    }

    /// <summary>查询指定对等体当前是否需要发送全量快照。</summary>
    /// <param name="peerId">目标对等体标识。</param>
    /// <returns>未追踪或需要全量同步时返回 <see langword="true" />。</returns>
    public bool RequiresFullSync(int peerId)
    {
        lock (_gate)
        {
            return !_peers.TryGetValue(peerId, out var state) || state.RequiresFullSync;
        }
    }

    /// <summary>
    ///     记录一次出站快照或增量帧的发送结果；若发送失败则自动递增连续失败计数并按需回退到全量同步。
    /// </summary>
    /// <param name="peerId">目标对等体标识。</param>
    /// <param name="tick">本次发送对应的逻辑刻。</param>
    /// <param name="isFullSync">本次是否为全量基线快照。</param>
    /// <param name="succeeded">底层传输提交是否成功。</param>
    /// <param name="encodedByteCount">本次载荷字节数。</param>
    public void RecordDelivery(
        int peerId,
        long tick,
        bool isFullSync,
        bool succeeded,
        int encodedByteCount)
    {
        lock (_gate)
        {
            if (!_peers.TryGetValue(peerId, out var state))
            {
                return;
            }

            if (succeeded)
            {
                state.LastSentTick = Math.Max(state.LastSentTick, tick);
                state.ConsecutiveSendFailures = 0;
                state.TotalBytesSent += Math.Max(0, encodedByteCount);
                if (isFullSync)
                {
                    state.RequiresFullSync = false;
                }
            }
            else
            {
                state.ConsecutiveSendFailures++;
                state.RequiresFullSync = true;
            }
        }
    }

    /// <summary>记录远端对等体确认收到的最新逻辑刻（单调不减）。</summary>
    /// <param name="peerId">对等体标识。</param>
    /// <param name="acknowledgedTick">远端确认的逻辑刻。</param>
    public void RecordAck(int peerId, long acknowledgedTick)
    {
        lock (_gate)
        {
            if (_peers.TryGetValue(peerId, out var state) && acknowledgedTick > state.LastAcknowledgedTick)
            {
                state.LastAcknowledgedTick = acknowledgedTick;
            }
        }
    }

    /// <summary>获取指定对等体的当前复制状态快照。</summary>
    /// <param name="peerId">对等体标识。</param>
    /// <param name="snapshot">命中时输出只读状态快照。</param>
    /// <returns>对等体正在被追踪返回 <see langword="true" />。</returns>
    public bool TryGetState(int peerId, out PeerReplicationState snapshot)
    {
        lock (_gate)
        {
            if (_peers.TryGetValue(peerId, out var state))
            {
                snapshot = state.ToSnapshot();
                return true;
            }

            snapshot = default;
            return false;
        }
    }

    /// <summary>获取所有已追踪对等体的只读状态快照（按 PeerId 升序）。</summary>
    /// <returns>只读状态列表。</returns>
    public IReadOnlyList<PeerReplicationState> CaptureSnapshots()
    {
        lock (_gate)
        {
            return [.. _peers.Values.OrderBy(static s => s.PeerId).Select(static s => s.ToSnapshot())];
        }
    }

    private sealed class MutablePeerState
    {
        /// <summary>对等体标识。</summary>
        public int PeerId;

        /// <summary>最近一次成功发送的逻辑刻。</summary>
        public long LastSentTick;

        /// <summary>远端已确认的最新逻辑刻。</summary>
        public long LastAcknowledgedTick;

        /// <summary>下一次下发是否需要全量基线快照。</summary>
        public bool RequiresFullSync;

        /// <summary>连续发送失败次数。</summary>
        public int ConsecutiveSendFailures;

        /// <summary>累计成功发送字节总数。</summary>
        public long TotalBytesSent;

        /// <summary>将当前可变状态投影为不可变快照结构体。</summary>
        /// <returns>只读状态快照。</returns>
        public PeerReplicationState ToSnapshot() => new(
            PeerId,
            LastSentTick,
            LastAcknowledgedTick,
            RequiresFullSync,
            ConsecutiveSendFailures,
            TotalBytesSent);
    }
}
