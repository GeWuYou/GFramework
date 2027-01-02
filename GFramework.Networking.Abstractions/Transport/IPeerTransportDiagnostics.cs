// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     可选的传输层实时诊断能力契约，提供零反射、纯托管的单对等体与传输汇总诊断快照。
/// </summary>
/// <remarks>
///     与 <see cref="IPeerConnectionStatus" /> 相同，轮询驱动的传输实现应在宿主轮询线程上查询本接口，
///     且不得因诊断查询改变连接生命周期状态或抛出未处理的底层网络异常。
/// </remarks>
public interface IPeerTransportDiagnostics
{
    /// <summary>
    ///     尝试捕获指定已连接对等体的实时传输诊断快照。
    /// </summary>
    /// <param name="peerId">
    ///     目标对等体标识；主机模式传入远端客机标识，客机模式传入 <see cref="NetworkingConstants.HostPeerId" />。
    /// </param>
    /// <param name="snapshot">查询成功时输出的诊断快照；未连接、已释放或未知对等体时为默认值。</param>
    /// <returns>目标对等体当前在线且成功采集快照时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    bool TryCapturePeerDiagnostics(int peerId, out PeerTransportDiagnosticsSnapshot snapshot);

    /// <summary>
    ///     捕获当前传输实例的汇总诊断快照：客户端已连接时反映到主机的链路状态，主机已连接时聚合所有在线对等体指标。
    /// </summary>
    /// <returns>表示当前传输状态的诊断快照。</returns>
    PeerTransportDiagnosticsSnapshot CaptureTransportDiagnostics();
}
