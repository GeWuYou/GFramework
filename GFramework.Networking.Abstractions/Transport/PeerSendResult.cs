// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     表示一次出站报文编码与传输提交的同步结构化结果，无需通过可变标志位监听
///     <see cref="IPeerTransport{TEnvelope}.PacketSendFailed" /> 即可获知编码字节数与发送成功/失败数量。
/// </summary>
/// <param name="Succeeded">编码与全部目标发送均成功时为 <see langword="true" />；未激活、无目标或存在失败时为 <see langword="false" />。</param>
/// <param name="EncodedByteCount">本次编码后的线协议载荷字节数；编码失败或未进入编码阶段时为 0。</param>
/// <param name="SentPeerCount">成功提交到底层传输的目标对等体数量。</param>
/// <param name="FailedPeerCount">发送被拒绝的目标对等体数量（编码失败时为 1）。</param>
/// <param name="Error">首条错误码或原因说明；成功时为 <see langword="null" />。</param>
public readonly record struct PeerSendResult(
    bool Succeeded,
    int EncodedByteCount,
    int SentPeerCount,
    int FailedPeerCount,
    string? Error = null)
{
    /// <summary>获取未激活或无可达目标时的空结果。</summary>
    public static PeerSendResult NotSent(string? error = null) => new(Succeeded: false, 0, 0, 0, error);

    /// <summary>创建编码失败结果。</summary>
    /// <param name="error">编码错误码。</param>
    /// <returns>编码失败的发送结果。</returns>
    public static PeerSendResult EncodeFailed(string? error) => new(Succeeded: false, 0, 0, 1, error ?? "encode_failed");
}
