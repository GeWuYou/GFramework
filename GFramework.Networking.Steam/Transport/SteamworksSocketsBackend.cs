// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using Steamworks;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     基于 Valve SDR <see cref="SteamNetworkingSockets" /> 的生产级 <see cref="ISteamSocketsBackend" /> 实现。
/// </summary>
/// <remarks>
///     线程安全：事件队列使用 <see cref="ConcurrentQueue{T}" />，其余套接字调用遵循 Steamworks 主线程轮询模型。
/// </remarks>
/// <remarks>
///     创建 Valve SDR 套接字后端实例。
/// </remarks>
/// <param name="onDisposed">后端释放时触发的可选回调，用于宿主平台注销事件分发。</param>
public sealed class SteamworksSocketsBackend(Action<SteamworksSocketsBackend>? onDisposed = null) : ISteamSocketsBackend
{
    private readonly Action<SteamworksSocketsBackend>? _onDisposed = onDisposed;
    private readonly ConcurrentQueue<SteamSocketEvent> _events = new();
    private readonly IntPtr[] _receiveBuffer = new IntPtr[64];
    private bool _disposed;

    /// <summary>
    ///     将 Steamworks 回调层收到的连接状态变更压入本后端事件队列。
    /// </summary>
    /// <param name="socketEvent">标准化的套接字状态变更事件。</param>
    internal void EnqueueEvent(SteamSocketEvent socketEvent)
    {
        if (!_disposed)
        {
            _events.Enqueue(socketEvent);
        }
    }

    /// <inheritdoc />
    public uint CreateListenSocket(int virtualPort)
    {
        return SteamNetworkingSockets.CreateListenSocketP2P(virtualPort, 0, pOptions: null).m_HSteamListenSocket;
    }

    /// <inheritdoc />
    public void CloseListenSocket(uint listenSocket)
    {
        if (listenSocket != 0)
        {
            SteamNetworkingSockets.CloseListenSocket(new HSteamListenSocket(listenSocket));
        }
    }

    /// <inheritdoc />
    public uint Connect(ulong remoteSteamId, int virtualPort)
    {
        var identity = new SteamNetworkingIdentity();
        identity.SetSteamID64(remoteSteamId);
        return SteamNetworkingSockets.ConnectP2P(ref identity, virtualPort, 0, pOptions: null).m_HSteamNetConnection;
    }

    /// <inheritdoc />
    public bool AcceptConnection(uint connection)
    {
        return connection != 0 &&
               SteamNetworkingSockets.AcceptConnection(new HSteamNetConnection(connection)) == EResult.k_EResultOK;
    }

    /// <inheritdoc />
    public void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)
    {
        if (connection != 0)
        {
            SteamNetworkingSockets.CloseConnection(
                new HSteamNetConnection(connection),
                reason,
                debugReason ?? string.Empty,
                enableLinger);
        }
    }

    /// <inheritdoc />
    public bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable)
    {
        if (connection == 0 || payload.IsEmpty)
        {
            return false;
        }

        var buffer = payload.ToArray();
        var flags = reliable
            ? Constants.k_nSteamNetworkingSend_Reliable
            : Constants.k_nSteamNetworkingSend_UnreliableNoNagle;
        var handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
        try
        {
            var result = SteamNetworkingSockets.SendMessageToConnection(
                new HSteamNetConnection(connection),
                handle.AddrOfPinnedObject(),
                (uint)buffer.Length,
                flags,
                out _);
            return result == EResult.k_EResultOK;
        }
        finally
        {
            handle.Free();
        }
    }

    /// <inheritdoc />
    public void FlushMessages(uint connection)
    {
        if (connection != 0)
        {
            SteamNetworkingSockets.FlushMessagesOnConnection(new HSteamNetConnection(connection));
        }
    }

    /// <inheritdoc />
    public void ReceiveMessages(uint connection, Action<byte[]> onPayload)
    {
        ArgumentNullException.ThrowIfNull(onPayload);
        if (connection == 0)
        {
            return;
        }

        var handle = new HSteamNetConnection(connection);
        while (true)
        {
            var count = SteamNetworkingSockets.ReceiveMessagesOnConnection(handle, _receiveBuffer, _receiveBuffer.Length);
            if (count <= 0)
            {
                break;
            }

            try
            {
                for (var index = 0; index < count; index++)
                {
                    var data = CopyAndReleaseNativeMessage(index);
                    if (data is not null)
                    {
                        onPayload(data);
                    }
                }
            }
            finally
            {
                ReleaseRemainingNativeMessages(count);
            }

            if (count < _receiveBuffer.Length)
            {
                break;
            }
        }
    }

    private byte[]? CopyAndReleaseNativeMessage(int index)
    {
        var msgPtr = _receiveBuffer[index];
        if (msgPtr == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            var netMsg = SteamNetworkingMessage_t.FromIntPtr(msgPtr);
            if (netMsg.m_cbSize > 0 && netMsg.m_pData != IntPtr.Zero)
            {
                var data = new byte[netMsg.m_cbSize];
                Marshal.Copy(netMsg.m_pData, data, 0, netMsg.m_cbSize);
                return data;
            }

            return null;
        }
        finally
        {
            // 先释放并清零原生消息句柄，再返回给业务回调，确保回调抛异常时不会泄漏任何消息。
            SteamNetworkingMessage_t.Release(msgPtr);
            _receiveBuffer[index] = IntPtr.Zero;
        }
    }

    private void ReleaseRemainingNativeMessages(int count)
    {
        for (var index = 0; index < count; index++)
        {
            var remainingPtr = _receiveBuffer[index];
            if (remainingPtr != IntPtr.Zero)
            {
                SteamNetworkingMessage_t.Release(remainingPtr);
                _receiveBuffer[index] = IntPtr.Zero;
            }
        }
    }

    /// <inheritdoc />
    public void DrainEvents(Action<SteamSocketEvent> onEvent)
    {
        ArgumentNullException.ThrowIfNull(onEvent);
        while (_events.TryDequeue(out var socketEvent))
        {
            onEvent(socketEvent);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _onDisposed?.Invoke(this);
    }
}
