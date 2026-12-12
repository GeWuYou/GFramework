// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Networking.Transport;

/// <summary>管理已建立会话的手动重连。游戏负责凭证、消息验证、订阅解绑及传输关闭。</summary>
/// <remarks>仅在轮询线程使用。每次订阅应捕获该次尝试编号，避免迟到回调推进新的尝试。不同阶段共用一次超时预算。</remarks>
public sealed class PeerReconnectCoordinator
{
    private readonly double _timeoutSeconds;
    private double _remaining;

    /// <summary>为已连接的客户端创建协调器。</summary>
    /// <param name="timeoutSeconds">单次尝试的总时限，以秒为单位。</param>
    /// <exception cref="ArgumentOutOfRangeException">时限不是有限正数。</exception>
    public PeerReconnectCoordinator(double timeoutSeconds = 15)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(timeoutSeconds);
        if (!double.IsFinite(timeoutSeconds))
        {
            throw new ArgumentOutOfRangeException(nameof(timeoutSeconds));
        }

        _timeoutSeconds = timeoutSeconds;
    }

    /// <summary>当前会话的恢复阶段。</summary>
    public PeerReconnectPhase Phase { get; private set; } = PeerReconnectPhase.Connected;

    /// <summary>每次发起时递增的本地编号，不需要写入网络协议。</summary>
    public long Attempt
    {
        get; private set;
    }

    /// <summary>连接、握手或状态恢复正在进行。</summary>
    public bool IsReconnecting => Phase is PeerReconnectPhase.Connecting or
        PeerReconnectPhase.AwaitingHandshake or PeerReconnectPhase.Restoring;

    /// <summary>报告当前会话掉线。仅针对当前传输调用；尝试的异步失败请使用带编号的 Fail。</summary>
    public void Disconnect()
    {
        if (Phase != PeerReconnectPhase.Stopped)
        {
            Phase = PeerReconnectPhase.Disconnected;
        }
    }

    /// <summary>查询手动尝试的可用性，调用方另行检查业务资格。</summary>
    /// <param name="status">传输未提供此能力时传空。</param>
    /// <returns>仅掉线或失败且底层允许时为真。</returns>
    public bool CanStart(IPeerConnectionStatus? status = null) =>
        (Phase is PeerReconnectPhase.Disconnected or PeerReconnectPhase.Failed) && (status?.CanReconnect ?? true);

    /// <summary>尝试连接一次，保留同步回调产生的阶段变化。连接异常在标记失败后向上传播。</summary>
    /// <param name="connect">启动底层连接的同步委托。进入该委托时已分配编号。</param>
    /// <param name="status">传输的可选重连资格。</param>
    /// <returns>本次尝试已启动且未被同步取消或拒绝。</returns>
    /// <exception cref="ArgumentNullException">连接委托为空。</exception>
    public bool TryStart(Func<bool> connect, IPeerConnectionStatus? status = null)
    {
        ArgumentNullException.ThrowIfNull(connect);
        if (!CanStart(status))
        {
            return false;
        }

        // 在调用传输前占用尝试，防止同步连接事件再次发起重连。
        var attempt = ++Attempt;
        Phase = PeerReconnectPhase.Connecting;
        _remaining = _timeoutSeconds;
        try
        {
            if (connect())
            {
                return attempt == Attempt && (IsReconnecting || Phase == PeerReconnectPhase.Connected);
            }
        }
        catch
        {
            Fail(attempt);
            throw;
        }

        Fail(attempt);
        return false;
    }

    /// <summary>接收底层连通通知，仅首次成功转换时发送握手。</summary>
    /// <param name="attempt">订阅时捕获的编号。</param>
    /// <returns>是否进入握手阶段。</returns>
    public bool OnConnected(long attempt) =>
        Move(attempt, PeerReconnectPhase.Connecting, PeerReconnectPhase.AwaitingHandshake);

    /// <summary>握手内容通过应用校验后开始恢复。</summary>
    /// <param name="attempt">握手对应的编号。</param>
    /// <returns>是否允许应用此次恢复数据。</returns>
    public bool BeginRestore(long attempt) =>
        Move(attempt, PeerReconnectPhase.AwaitingHandshake, PeerReconnectPhase.Restoring);

    /// <summary>应用已恢复所有状态时重新开放会话。</summary>
    /// <param name="attempt">恢复对应的编号。</param>
    /// <returns>是否完成当前尝试。</returns>
    public bool Complete(long attempt) =>
        Move(attempt, PeerReconnectPhase.Restoring, PeerReconnectPhase.Connected);

    /// <summary>拒绝或取消当前尝试，不自动重试。</summary>
    /// <param name="attempt">失败对应的编号。</param>
    /// <returns>是否终止了当前尝试。</returns>
    public bool Fail(long attempt) => IsReconnecting && Move(attempt, Phase, PeerReconnectPhase.Failed);

    /// <summary>以主机循环的真实时间推进超时。到期后由调用者关闭传输并报告错误。</summary>
    /// <param name="deltaSeconds">自上次轮询以来的秒数。</param>
    /// <returns>仅发生超时的那次调用返回真。</returns>
    /// <exception cref="ArgumentOutOfRangeException">时间为负数或非有限值。</exception>
    public bool Advance(double deltaSeconds)
    {
        if (!IsReconnecting)
        {
            return false;
        }

        _remaining = ReconnectTimer.Advance(_remaining, deltaSeconds);
        return _remaining == 0 && Fail(Attempt);
    }

    /// <summary>永久停止此协调器。新会话应使用新实例。</summary>
    public void Stop() => Phase = PeerReconnectPhase.Stopped;

    private bool Move(long attempt, PeerReconnectPhase from, PeerReconnectPhase to)
    {
        if (attempt != Attempt || Phase != from)
        {
            return false;
        }

        Phase = to;
        return true;
    }
}
