// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.InteropServices;
using Steamworks;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     直接转发至 <c>Steamworks.NET</c> 原生静态接口的生产级 <see cref="ISteamworksNativeSockets" /> 单例实现。
/// </summary>
internal sealed class NativeSteamworksSockets : ISteamworksNativeSockets
{
    /// <summary>共享生产单例实例。</summary>
    internal static NativeSteamworksSockets Instance { get; } = new();

    private NativeSteamworksSockets()
    {
    }

    /// <inheritdoc />
    public EResult GetConnectionRealTimeStatus(uint connection, ref SteamNetConnectionRealTimeStatus_t status)
    {
        var laneStatus = default(SteamNetConnectionRealTimeLaneStatus_t);
        return SteamNetworkingSockets.GetConnectionRealTimeStatus(
            new HSteamNetConnection(connection),
            ref status,
            0,
            ref laneStatus);
    }

    /// <inheritdoc />
    public uint CreateListenSocketP2P(int virtualPort, SteamNetworkingConfigValue_t[]? options)
    {
        return SteamNetworkingSockets.CreateListenSocketP2P(
            virtualPort,
            options?.Length ?? 0,
            pOptions: options).m_HSteamListenSocket;
    }

    /// <inheritdoc />
    public void CloseListenSocket(uint listenSocket)
    {
        SteamNetworkingSockets.CloseListenSocket(new HSteamListenSocket(listenSocket));
    }

    /// <inheritdoc />
    public uint ConnectP2P(ulong remoteSteamId, int virtualPort, SteamNetworkingConfigValue_t[]? options)
    {
        var identity = new SteamNetworkingIdentity();
        identity.SetSteamID64(remoteSteamId);
        return SteamNetworkingSockets.ConnectP2P(
            ref identity,
            virtualPort,
            options?.Length ?? 0,
            pOptions: options).m_HSteamNetConnection;
    }

    /// <inheritdoc />
    public EResult AcceptConnection(uint connection)
    {
        return SteamNetworkingSockets.AcceptConnection(new HSteamNetConnection(connection));
    }

    /// <inheritdoc />
    public void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)
    {
        SteamNetworkingSockets.CloseConnection(
            new HSteamNetConnection(connection),
            reason,
            debugReason,
            enableLinger);
    }

    /// <inheritdoc />
    public EResult SendMessageToConnection(uint connection, IntPtr data, uint size, int sendFlags)
    {
        return SteamNetworkingSockets.SendMessageToConnection(
            new HSteamNetConnection(connection),
            data,
            size,
            sendFlags,
            out _);
    }

    /// <inheritdoc />
    public void FlushMessagesOnConnection(uint connection)
    {
        SteamNetworkingSockets.FlushMessagesOnConnection(new HSteamNetConnection(connection));
    }

    /// <inheritdoc />
    public int ReceiveMessagesOnConnection(uint connection, IntPtr[] buffer, int maxMessages)
    {
        return SteamNetworkingSockets.ReceiveMessagesOnConnection(
            new HSteamNetConnection(connection),
            buffer,
            maxMessages);
    }

    /// <inheritdoc />
    public bool TryReadMessageMetadata(IntPtr messagePtr, out IntPtr payloadPtr, out int payloadSize)
    {
        var netMsg = SteamNetworkingMessage_t.FromIntPtr(messagePtr);
        payloadPtr = netMsg.m_pData;
        payloadSize = netMsg.m_cbSize;
        return true;
    }

    /// <inheritdoc />
    public void CopyPayload(IntPtr payloadPtr, byte[] destination, int length)
    {
        Marshal.Copy(payloadPtr, destination, 0, length);
    }

    /// <inheritdoc />
    public void ReleaseMessage(IntPtr messagePtr)
    {
        SteamNetworkingMessage_t.Release(messagePtr);
    }
}
