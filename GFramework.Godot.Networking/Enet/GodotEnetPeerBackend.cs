// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using Godot;

namespace GFramework.Godot.Networking.Enet;

/// <summary>
///     基于 Godot 原生 <see cref="ENetMultiplayerPeer" /> 的默认传输后端实现。
/// </summary>
/// <remarks>
///     线程安全：该类型直接封装 Godot <see cref="ENetMultiplayerPeer" /> 原生对象，
///     仅应在 Godot 主循环所在线程上创建、轮询、发送与释放。
/// </remarks>
public sealed class GodotEnetPeerBackend : IGodotEnetPeerBackend
{
    private ENetMultiplayerPeer? _peer;
    private bool _disposed;

    /// <inheritdoc />
    public event EventHandler<GodotEnetPeerEventArgs>? PeerConnected;

    /// <inheritdoc />
    public event EventHandler<GodotEnetPeerEventArgs>? PeerDisconnected;

    /// <inheritdoc />
    public Error CreateServer(int port, int maxClients, int maxChannels)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Close();
        var peer = new ENetMultiplayerPeer();
        var error = peer.CreateServer(port, maxClients: maxClients, maxChannels: maxChannels);
        if (error != Error.Ok)
        {
            peer.Dispose();
            return error;
        }

        AttachPeer(peer);
        return Error.Ok;
    }

    /// <inheritdoc />
    public Error CreateClient(string hostAddress, int port, int channelCount)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Close();
        var peer = new ENetMultiplayerPeer();
        var error = peer.CreateClient(hostAddress, port, channelCount: channelCount);
        if (error != Error.Ok)
        {
            peer.Dispose();
            return error;
        }

        AttachPeer(peer);
        return Error.Ok;
    }

    /// <inheritdoc />
    public void Poll()
    {
        _peer?.Poll();
    }

    /// <inheritdoc />
    public MultiplayerPeer.ConnectionStatus GetConnectionStatus()
    {
        return _peer?.GetConnectionStatus() ?? MultiplayerPeer.ConnectionStatus.Disconnected;
    }

    /// <inheritdoc />
    public int GetAvailablePacketCount()
    {
        return _peer?.GetAvailablePacketCount() ?? 0;
    }

    /// <inheritdoc />
    public int GetPacketPeer()
    {
        return _peer?.GetPacketPeer() ?? 0;
    }

    /// <inheritdoc />
    public byte[] GetPacket()
    {
        return _peer?.GetPacket() ?? [];
    }

    /// <inheritdoc />
    public Error PutPacket(
        int targetPeerId,
        byte[] payload,
        MultiplayerPeer.TransferModeEnum transferMode,
        int transferChannel)
    {
        var peer = _peer;
        if (peer is null)
        {
            return Error.ConnectionError;
        }

        peer.SetTargetPeer(targetPeerId);
        peer.TransferMode = transferMode;
        peer.TransferChannel = transferChannel;
        return peer.PutPacket(payload);
    }

    /// <inheritdoc />
    public void DisconnectPeer(int peerId, bool force)
    {
        _peer?.DisconnectPeer(peerId, force);
    }

    /// <inheritdoc />
    public void DisconnectPeerLater(int peerId)
    {
        var peer = _peer;
        if (peer is null)
        {
            return;
        }

        using var packetPeer = peer.GetPeer(peerId);
        packetPeer?.PeerDisconnectLater(0);
    }

    /// <inheritdoc />
    public void Close()
    {
        if (_peer is not { } peer)
        {
            return;
        }

        _peer = null;
        peer.PeerConnected -= OnPeerConnected;
        peer.PeerDisconnected -= OnPeerDisconnected;
        peer.Close();
        peer.Dispose();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Close();
    }

    private void AttachPeer(ENetMultiplayerPeer peer)
    {
        _peer = peer;
        peer.PeerConnected += OnPeerConnected;
        peer.PeerDisconnected += OnPeerDisconnected;
    }

    private void OnPeerConnected(long id)
    {
        PeerConnected?.Invoke(this, new GodotEnetPeerEventArgs(id));
    }

    private void OnPeerDisconnected(long id)
    {
        PeerDisconnected?.Invoke(this, new GodotEnetPeerEventArgs(id));
    }
}
