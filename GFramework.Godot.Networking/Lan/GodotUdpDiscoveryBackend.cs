// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Godot;

namespace GFramework.Godot.Networking.Lan;

/// <summary>
///     基于 Godot 原生 <see cref="PacketPeerUdp" /> 与 <see cref="IP" /> 的默认局域网 UDP 后端实现。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Invokes Godot PacketPeerUdp and IP native network interfaces.")]
public sealed class GodotUdpDiscoveryBackend : IGodotUdpDiscoveryBackend
{
    private PacketPeerUdp? _sender;
    private PacketPeerUdp? _listener;

    /// <inheritdoc />
    public bool TryOpenBroadcaster()
    {
        Close();
        var peer = new PacketPeerUdp();
        peer.SetBroadcastEnabled(enabled: true);
        if (peer.Bind(0) != Error.Ok)
        {
            peer.Close();
            peer.Dispose();
            return false;
        }

        _sender = peer;
        return true;
    }

    /// <inheritdoc />
    public bool TryOpenListener(int port)
    {
        Close();
        var peer = new PacketPeerUdp();
        if (peer.Bind(port) != Error.Ok)
        {
            peer.Close();
            peer.Dispose();
            return false;
        }

        _listener = peer;
        return true;
    }

    /// <inheritdoc />
    public bool TrySendPacket(string address, int port, byte[] payload)
    {
        if (_sender is null)
        {
            return false;
        }

        if (_sender.SetDestAddress(address, port) != Error.Ok)
        {
            return false;
        }

        return _sender.PutPacket(payload) == Error.Ok;
    }

    /// <inheritdoc />
    public bool TryReceivePacket(out string senderIp, out byte[] payload)
    {
        if (_listener is null || _listener.GetAvailablePacketCount() <= 0)
        {
            senderIp = string.Empty;
            payload = [];
            return false;
        }

        var packet = _listener.GetPacket();
        var packetError = _listener.GetPacketError();
        var ip = _listener.GetPacketIP();
        if (packetError != Error.Ok || packet is null || packet.Length == 0 || string.IsNullOrWhiteSpace(ip))
        {
            senderIp = string.Empty;
            payload = [];
            return false;
        }

        senderIp = ip;
        payload = packet;
        return true;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetLocalAddresses()
    {
        return IP.GetLocalAddresses();
    }

    /// <inheritdoc />
    public void Close()
    {
        if (_sender is not null)
        {
            _sender.Close();
            _sender.Dispose();
            _sender = null;
        }

        if (_listener is not null)
        {
            _listener.Close();
            _listener.Dispose();
            _listener = null;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Close();
    }
}
