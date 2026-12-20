// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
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
    private bool _receiveBufferInUse;
    private SteamSocketConfigOptions _socketConfig;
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
    public void ConfigureSocketOptions(SteamSocketConfigOptions options)
    {
        _socketConfig = options;
    }

    /// <inheritdoc />
    public bool TryGetConnectionDiagnostics(uint connection, out SteamConnectionDiagnostics diagnostics)
    {
        if (connection == 0 || _disposed)
        {
            diagnostics = default;
            return false;
        }

        var status = default(SteamNetConnectionRealTimeStatus_t);
        var laneStatus = default(SteamNetConnectionRealTimeLaneStatus_t);
        var result = SteamNetworkingSockets.GetConnectionRealTimeStatus(
            new HSteamNetConnection(connection),
            ref status,
            0,
            ref laneStatus);
        if (result != EResult.k_EResultOK)
        {
            diagnostics = default;
            return false;
        }

        diagnostics = new SteamConnectionDiagnostics(
            status.m_nPing,
            status.m_cbPendingReliable,
            status.m_cbPendingUnreliable,
            status.m_flOutBytesPerSec,
            status.m_flInBytesPerSec,
            status.m_flConnectionQualityLocal,
            status.m_flConnectionQualityRemote);
        return true;
    }

    /// <inheritdoc />
    public uint CreateListenSocket(int virtualPort)
    {
        var nativeOptions = BuildNativeSocketConfig();
        return SteamNetworkingSockets.CreateListenSocketP2P(
            virtualPort,
            nativeOptions?.Length ?? 0,
            pOptions: nativeOptions).m_HSteamListenSocket;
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
        var nativeOptions = BuildNativeSocketConfig();
        return SteamNetworkingSockets.ConnectP2P(
            ref identity,
            virtualPort,
            nativeOptions?.Length ?? 0,
            pOptions: nativeOptions).m_HSteamNetConnection;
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
        return TrySendMessage(connection, payload, reliable, out _);
    }

    /// <inheritdoc />
    public bool TrySendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable, out string? errorCode)
    {
        if (connection == 0 || payload.IsEmpty)
        {
            errorCode = connection == 0 ? "invalid_connection" : "empty_payload";
            return false;
        }

        // 通过共享字节池租借临时缓冲区固定给原生接口，避免高频多对等体广播触发 LOH 分配风暴。
        var rented = ArrayPool<byte>.Shared.Rent(payload.Length);
        var flags = reliable
            ? Constants.k_nSteamNetworkingSend_Reliable
            : Constants.k_nSteamNetworkingSend_UnreliableNoNagle;
        GCHandle handle = default;
        try
        {
            payload.CopyTo(rented);
            handle = GCHandle.Alloc(rented, GCHandleType.Pinned);
            var result = SteamNetworkingSockets.SendMessageToConnection(
                new HSteamNetConnection(connection),
                handle.AddrOfPinnedObject(),
                (uint)payload.Length,
                flags,
                out _);
            if (result == EResult.k_EResultOK)
            {
                errorCode = null;
                return true;
            }

            errorCode = MapSendErrorCode(result);
            return false;
        }
        finally
        {
            if (handle.IsAllocated)
            {
                handle.Free();
            }

            ArrayPool<byte>.Shared.Return(rented);
        }
    }

    private SteamNetworkingConfigValue_t[]? BuildNativeSocketConfig()
    {
        if (!_socketConfig.HasAnyOption)
        {
            return null;
        }

        var options = new List<SteamNetworkingConfigValue_t>(5);
        if (_socketConfig.SendBufferSizeBytes is { } sendBufferSize)
        {
            options.Add(CreateInt32Option(
                ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendBufferSize,
                sendBufferSize));
        }

        if (_socketConfig.SendRateMinBytesPerSecond is { } sendRateMin)
        {
            options.Add(CreateInt32Option(
                ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMin,
                sendRateMin));
        }

        if (_socketConfig.SendRateMaxBytesPerSecond is { } sendRateMax)
        {
            options.Add(CreateInt32Option(
                ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMax,
                sendRateMax));
        }

        if (_socketConfig.TimeoutInitialMs is { } timeoutInitial)
        {
            options.Add(CreateInt32Option(
                ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_TimeoutInitial,
                timeoutInitial));
        }

        if (_socketConfig.TimeoutConnectedMs is { } timeoutConnected)
        {
            options.Add(CreateInt32Option(
                ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_TimeoutConnected,
                timeoutConnected));
        }

        return [.. options];
    }

    private static SteamNetworkingConfigValue_t CreateInt32Option(
        ESteamNetworkingConfigValue key,
        int value)
    {
        return new SteamNetworkingConfigValue_t
        {
            m_eValue = key,
            m_eDataType = ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32,
            m_val = new SteamNetworkingConfigValue_t.OptionValue
            {
                m_int32 = value,
            },
        };
    }

    private static string MapSendErrorCode(EResult result)
    {
        return result switch
        {
            EResult.k_EResultLimitExceeded => "steam_limit_exceeded",
            EResult.k_EResultInvalidState => "steam_invalid_state",
            EResult.k_EResultNoConnection => "steam_no_connection",
            EResult.k_EResultInvalidParam => "steam_invalid_param",
            EResult.k_EResultIgnored => "steam_ignored",
            _ => string.Create(CultureInfo.InvariantCulture, $"steam_error_{(int)result}"),
        };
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
        var usingSharedBuffer = !_receiveBufferInUse;
        var buffer = usingSharedBuffer ? _receiveBuffer : new IntPtr[_receiveBuffer.Length];
        if (usingSharedBuffer)
        {
            _receiveBufferInUse = true;
        }

        try
        {
            while (true)
            {
                var count = SteamNetworkingSockets.ReceiveMessagesOnConnection(handle, buffer, buffer.Length);
                if (count <= 0)
                {
                    break;
                }

                try
                {
                    for (var index = 0; index < count; index++)
                    {
                        var data = CopyAndReleaseNativeMessage(buffer, index);
                        if (data is not null)
                        {
                            onPayload(data);
                        }
                    }
                }
                finally
                {
                    ReleaseRemainingNativeMessages(buffer, count);
                }

                if (count < buffer.Length)
                {
                    break;
                }
            }
        }
        finally
        {
            if (usingSharedBuffer)
            {
                _receiveBufferInUse = false;
            }
        }
    }

    private static byte[]? CopyAndReleaseNativeMessage(IntPtr[] buffer, int index)
    {
        var msgPtr = buffer[index];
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
            buffer[index] = IntPtr.Zero;
        }
    }

    private static void ReleaseRemainingNativeMessages(IntPtr[] buffer, int count)
    {
        for (var index = 0; index < count; index++)
        {
            var remainingPtr = buffer[index];
            if (remainingPtr != IntPtr.Zero)
            {
                SteamNetworkingMessage_t.Release(remainingPtr);
                buffer[index] = IntPtr.Zero;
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
