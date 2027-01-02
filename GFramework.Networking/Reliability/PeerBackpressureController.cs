// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Networking.Reliability;

/// <summary>
///     基于在途消息数与待发字节双维度低/高水位迟滞阈值的对等背压控制器，输出稳定且防抖动的可控降级建议。
/// </summary>
/// <remarks>
///     任一维度触及更高水位时立即升级降级建议；仅当消息数与待发字节两个维度同时回落到对应迟滞低水位以下时才逐步解除背压，
///     避免在阈值附近频繁在正常与限流之间抖动切换。
/// </remarks>
public sealed class PeerBackpressureController
{
    private readonly PeerBackpressureOptions _options;

    /// <summary>
    ///     使用指定水位配置创建背压控制器实例。
    /// </summary>
    /// <param name="options">可选的背压水位配置；为 <see langword="null" /> 时使用默认配置。</param>
    public PeerBackpressureController(PeerBackpressureOptions? options = null)
    {
        var resolved = options ?? new PeerBackpressureOptions();
        PeerBackpressureOptions.Validate(resolved);

        _options = resolved;
        CurrentState = new PeerBackpressureState(BackpressureAction.Normal, 0, 0);
    }

    /// <summary>
    ///     获取最近一次评估产出的背压状态快照。
    /// </summary>
    public PeerBackpressureState CurrentState
    {
        get; private set;
    }

    /// <summary>
    ///     根据当前在途消息数与待发字节数更新背压状态机并返回最新降级建议。
    /// </summary>
    /// <param name="inFlightMessages">当前排队或尚未确认的消息数量（非负）。</param>
    /// <param name="pendingSendBytes">当前待发送或待确认的字节总数（非负）。</param>
    /// <returns>更新后的背压状态快照。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="inFlightMessages" /> 或 <paramref name="pendingSendBytes" /> 为负数时抛出。</exception>
    public PeerBackpressureState Update(int inFlightMessages, long pendingSendBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(inFlightMessages);
        ArgumentOutOfRangeException.ThrowIfNegative(pendingSendBytes);

        var nextAction = EvaluateNextAction(CurrentState.Action, inFlightMessages, pendingSendBytes);
        CurrentState = new PeerBackpressureState(nextAction, inFlightMessages, pendingSendBytes);
        return CurrentState;
    }

    /// <summary>
    ///     使用 <see cref="PeerTransportDiagnosticsSnapshot" /> 中的发送队列深度与待发字节数更新背压状态机。
    /// </summary>
    /// <param name="diagnostics">传输层实时诊断快照。</param>
    /// <returns>更新后的背压状态快照。</returns>
    public PeerBackpressureState Update(PeerTransportDiagnosticsSnapshot diagnostics)
    {
        var messages = Math.Max(0, diagnostics.SendQueueDepth);
        var bytes = Math.Max(0L, diagnostics.PendingSendBytes);
        return Update(messages, bytes);
    }

    /// <summary>
    ///     将背压控制器重置回 <see cref="BackpressureAction.Normal" /> 初始状态。
    /// </summary>
    public void Reset()
    {
        CurrentState = new PeerBackpressureState(BackpressureAction.Normal, 0, 0);
    }

    private BackpressureAction EvaluateNextAction(
        BackpressureAction current,
        int inFlightMessages,
        long pendingSendBytes)
    {
        if (inFlightMessages >= _options.DisconnectMessages || pendingSendBytes >= _options.DisconnectBytes)
        {
            return BackpressureAction.DisconnectProtection;
        }

        if (inFlightMessages >= _options.DropNonCriticalMessages || pendingSendBytes >= _options.DropNonCriticalBytes)
        {
            return BackpressureAction.DropNonCritical;
        }

        if (inFlightMessages >= _options.HighWatermarkMessages || pendingSendBytes >= _options.HighWatermarkBytes)
        {
            return current is BackpressureAction.DropNonCritical or BackpressureAction.DisconnectProtection
                ? BackpressureAction.DropNonCritical
                : BackpressureAction.Throttle;
        }

        if (inFlightMessages <= _options.LowWatermarkMessages && pendingSendBytes <= _options.LowWatermarkBytes)
        {
            return BackpressureAction.Normal;
        }

        return current == BackpressureAction.Normal
            ? BackpressureAction.Normal
            : BackpressureAction.Throttle;
    }
}
