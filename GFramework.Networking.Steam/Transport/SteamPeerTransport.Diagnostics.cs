// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     承载 <see cref="SteamPeerTransport{TEnvelope}" /> 的 <see cref="IPeerTransportDiagnostics" /> 实现与每连接遥测追踪。
/// </summary>
public sealed partial class SteamPeerTransport<TEnvelope>
{
    /// <inheritdoc />
    public bool TryCapturePeerDiagnostics(int peerId, out PeerTransportDiagnosticsSnapshot snapshot)
    {
        if (!TryResolveActiveConnection(peerId, out var connection))
        {
            snapshot = default;
            return false;
        }

        snapshot = BuildPeerDiagnosticsSnapshot(peerId, connection);
        return true;
    }

    /// <inheritdoc />
    public PeerTransportDiagnosticsSnapshot CaptureTransportDiagnostics()
    {
        var state = ConnectionState;
        if (_disposed || !IsConnected)
        {
            return new PeerTransportDiagnosticsSnapshot(0, state);
        }

        if (!_isHost)
        {
            return TryCapturePeerDiagnostics(NetworkingConstants.HostPeerId, out var clientSnapshot)
                ? clientSnapshot
                : new PeerTransportDiagnosticsSnapshot(NetworkingConstants.HostPeerId, state);
        }

        return CaptureHostAggregateDiagnostics(state);
    }

    private PeerTransportDiagnosticsSnapshot CaptureHostAggregateDiagnostics(PeerConnectionState state)
    {
        double rttSum = 0.0;
        var rttCount = 0;
        double? maxJitter = null;
        double? maxLoss = null;
        var totalQueueDepth = 0;
        long totalPendingBytes = 0;
        double totalOutRate = 0.0;
        double totalInRate = 0.0;
        DateTimeOffset? latestHeartbeat = null;
        DateTimeOffset? latestPacket = null;

        foreach (var pair in _peerToConn)
        {
            var peerSnapshot = BuildPeerDiagnosticsSnapshot(pair.Key, pair.Value);
            AccumulatePeerSnapshot(
                peerSnapshot,
                ref rttSum,
                ref rttCount,
                ref maxJitter,
                ref maxLoss,
                ref totalQueueDepth,
                ref totalPendingBytes,
                ref totalOutRate,
                ref totalInRate,
                ref latestHeartbeat,
                ref latestPacket);
        }

        var averageRtt = rttCount > 0 ? rttSum / rttCount : (double?)null;
        return new PeerTransportDiagnosticsSnapshot(
            0,
            state,
            averageRtt,
            maxJitter,
            maxLoss,
            totalQueueDepth,
            totalPendingBytes,
            totalOutRate,
            totalInRate,
            latestHeartbeat,
            latestPacket);
    }

    private static void AccumulatePeerSnapshot(
        PeerTransportDiagnosticsSnapshot peerSnapshot,
        ref double rttSum,
        ref int rttCount,
        ref double? maxJitter,
        ref double? maxLoss,
        ref int totalQueueDepth,
        ref long totalPendingBytes,
        ref double totalOutRate,
        ref double totalInRate,
        ref DateTimeOffset? latestHeartbeat,
        ref DateTimeOffset? latestPacket)
    {
        if (peerSnapshot.RoundTripTimeMs.HasValue)
        {
            rttSum += peerSnapshot.RoundTripTimeMs.Value;
            rttCount++;
        }

        maxJitter = MaxNullable(maxJitter, peerSnapshot.JitterMs);
        maxLoss = MaxNullable(maxLoss, peerSnapshot.PacketLossRatio);
        totalQueueDepth += peerSnapshot.SendQueueDepth;
        totalPendingBytes += peerSnapshot.PendingSendBytes;
        totalOutRate += peerSnapshot.OutBytesPerSecond;
        totalInRate += peerSnapshot.InBytesPerSecond;
        latestHeartbeat = MaxNullable(latestHeartbeat, peerSnapshot.LastHeartbeatUtc);
        latestPacket = MaxNullable(latestPacket, peerSnapshot.LastPacketReceivedUtc);
    }

    private PeerTransportDiagnosticsSnapshot BuildPeerDiagnosticsSnapshot(int peerId, uint connection)
    {
        var telemetry = GetOrCreateTelemetry(connection);

        // Steam SDR 仅报告出站待发字节数而不暴露出站报文条数；绝不可把入站延迟队列计入 SendQueueDepth，
        // 避免高入站流量在出站空闲时误触发 PeerBackpressureController 节流或断开保护。
        const int outboundQueueDepth = 0;

        if (!_backend.TryGetConnectionDiagnostics(connection, out var backendDiag))
        {
            return new PeerTransportDiagnosticsSnapshot(
                peerId,
                PeerConnectionState.Connected,
                telemetry.LastPingMs,
                telemetry.JitterMs,
                PacketLossRatio: null,
                outboundQueueDepth,
                0L,
                0.0,
                0.0,
                telemetry.LastHeartbeatUtc,
                telemetry.LastPacketReceivedUtc);
        }

        var now = _timeProvider.GetUtcNow();
        telemetry.LastHeartbeatUtc = MaxNullable(telemetry.LastHeartbeatUtc, now);
        var rttMs = backendDiag.PingMs >= 0 ? (double?)backendDiag.PingMs : null;
        UpdateJitter(telemetry, rttMs);

        var lossRatio = ComputePacketLossRatio(
            backendDiag.LocalConnectionQuality,
            backendDiag.RemoteConnectionQuality);
        var pendingBytes = Math.Max(0L, backendDiag.PendingReliableBytes) +
            Math.Max(0L, backendDiag.PendingUnreliableBytes);
        var outRate = float.IsFinite(backendDiag.OutBytesPerSecond)
            ? Math.Max(0.0, backendDiag.OutBytesPerSecond)
            : 0.0;
        var inRate = float.IsFinite(backendDiag.InBytesPerSecond)
            ? Math.Max(0.0, backendDiag.InBytesPerSecond)
            : 0.0;

        return new PeerTransportDiagnosticsSnapshot(
            peerId,
            PeerConnectionState.Connected,
            rttMs,
            telemetry.JitterMs,
            lossRatio,
            outboundQueueDepth,
            pendingBytes,
            outRate,
            inRate,
            telemetry.LastHeartbeatUtc,
            telemetry.LastPacketReceivedUtc);
    }

    private bool TryResolveActiveConnection(int peerId, out uint connection)
    {
        if (_disposed || !IsActive)
        {
            connection = 0;
            return false;
        }

        if (_isHost)
        {
            return _peerToConn.TryGetValue(peerId, out connection);
        }

        if (peerId == NetworkingConstants.HostPeerId && _wasConnected && _clientConnection != 0)
        {
            connection = _clientConnection;
            return true;
        }

        connection = 0;
        return false;
    }

    private void RecordPeerConnectedTelemetry(uint connection)
    {
        var telemetry = GetOrCreateTelemetry(connection);
        telemetry.LastHeartbeatUtc = _timeProvider.GetUtcNow();
    }

    private void RecordPacketReceivedTelemetry(uint connection)
    {
        var now = _timeProvider.GetUtcNow();
        var telemetry = GetOrCreateTelemetry(connection);
        telemetry.LastPacketReceivedUtc = now;
        telemetry.LastHeartbeatUtc = now;
    }

    private void RemoveConnectionTelemetry(uint connection)
    {
        _peerTelemetry.Remove(connection);
    }

    private void ClearConnectionTelemetry()
    {
        _peerTelemetry.Clear();
    }

    private PeerConnectionTelemetry GetOrCreateTelemetry(uint connection)
    {
        if (!_peerTelemetry.TryGetValue(connection, out var telemetry))
        {
            telemetry = new PeerConnectionTelemetry();
            _peerTelemetry[connection] = telemetry;
        }

        return telemetry;
    }

    private static void UpdateJitter(PeerConnectionTelemetry telemetry, double? currentRttMs)
    {
        if (!currentRttMs.HasValue)
        {
            return;
        }

        if (telemetry.LastPingMs.HasValue)
        {
            var diff = Math.Abs(currentRttMs.Value - telemetry.LastPingMs.Value);
            var previousJitter = telemetry.JitterMs ?? 0.0;
            telemetry.JitterMs = previousJitter + ((diff - previousJitter) / 16.0);
        }
        else
        {
            telemetry.JitterMs = 0.0;
        }

        telemetry.LastPingMs = currentRttMs.Value;
    }

    private static double? ComputePacketLossRatio(float localQuality, float remoteQuality)
    {
        var hasLocal = float.IsFinite(localQuality) && localQuality is >= 0.0f and <= 1.0f;
        var hasRemote = float.IsFinite(remoteQuality) && remoteQuality is >= 0.0f and <= 1.0f;
        if (!hasLocal && !hasRemote)
        {
            return null;
        }

        var effectiveQuality = hasLocal && hasRemote
            ? Math.Min(localQuality, remoteQuality)
            : hasLocal
                ? localQuality
                : remoteQuality;
        return Math.Clamp(1.0 - effectiveQuality, 0.0, 1.0);
    }

    private static double? MaxNullable(double? current, double? candidate)
    {
        if (!candidate.HasValue)
        {
            return current;
        }

        return current.HasValue ? Math.Max(current.Value, candidate.Value) : candidate.Value;
    }

    private static DateTimeOffset? MaxNullable(DateTimeOffset? current, DateTimeOffset? candidate)
    {
        if (!candidate.HasValue)
        {
            return current;
        }

        return current.HasValue && current.Value >= candidate.Value ? current : candidate;
    }

    private sealed class PeerConnectionTelemetry
    {
        public double? LastPingMs
        {
            get; set;
        }

        public double? JitterMs
        {
            get; set;
        }

        public DateTimeOffset? LastHeartbeatUtc
        {
            get; set;
        }

        public DateTimeOffset? LastPacketReceivedUtc
        {
            get; set;
        }
    }
}
