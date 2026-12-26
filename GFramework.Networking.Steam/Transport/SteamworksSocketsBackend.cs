// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using Steamworks;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     基于 Valve SDR <see cref="SteamNetworkingSockets" /> 的生产级 <see cref="ISteamSocketsBackend" /> 实现。
/// </summary>
/// <remarks>
///     <para>
///         线程安全：事件队列使用 <see cref="ConcurrentQueue{T}" />，其余套接字调用遵循 Steamworks 主线程轮询模型。
///     </para>
///     <para>
///         DoS 与关闭防护：单次 <see cref="ReceiveMessages(uint, int, Action{byte[]})" /> 强制受报文条数预算与单条载荷字节上限约束，
///         超限原生消息会在托管字节数组分配之前直接丢弃并释放；<see cref="Dispose" /> 会主动关闭已追踪的监听与连接句柄，
///         释放后一切后端调用均短路返回，避免在 <c>SteamAPI.Shutdown</c> 之后触碰原生套接字接口。
///     </para>
/// </remarks>
public sealed class SteamworksSocketsBackend : ISteamSocketsBackend
{
    /// <summary>
    ///     单次 <see cref="ReceiveMessages(uint, Action{byte[]})" /> 轮询默认允许提取的最大原生报文条数。
    /// </summary>
    public const int DefaultMaxMessagesPerReceive = 256;

    /// <summary>
    ///     单条入站原生消息允许拷贝到托管堆的默认最大字节数（1 MiB）。
    /// </summary>
    public const int DefaultMaxMessageSizeBytes = 1024 * 1024;

    private const int ReceiveBatchSize = 64;

    private readonly Action<SteamworksSocketsBackend>? _onDisposed;
    private readonly ISteamworksNativeSockets _native;
    private readonly int _maxMessagesPerReceive;
    private readonly int _maxMessageSizeBytes;
    private readonly ConcurrentQueue<SteamSocketEvent> _events = new();
    private readonly HashSet<uint> _openListenSockets = [];
    private readonly HashSet<uint> _openConnections = [];
    private readonly IntPtr[] _receiveBuffer = new IntPtr[ReceiveBatchSize];
    private bool _receiveBufferInUse;
    private SteamSocketConfigOptions _socketConfig;
    private bool _disposed;

    /// <summary>
    ///     使用默认单次轮询条数上限与单条载荷字节上限创建 Valve SDR 套接字后端实例。
    /// </summary>
    /// <param name="onDisposed">后端释放时触发的可选回调，用于宿主平台注销事件分发。</param>
    public SteamworksSocketsBackend(Action<SteamworksSocketsBackend>? onDisposed = null)
        : this(onDisposed, DefaultMaxMessagesPerReceive, DefaultMaxMessageSizeBytes, NativeSteamworksSockets.Instance)
    {
    }

    /// <summary>
    ///     使用显式单次轮询条数上限与单条载荷字节上限创建 Valve SDR 套接字后端实例。
    /// </summary>
    /// <param name="onDisposed">后端释放时触发的可选回调，用于宿主平台注销事件分发。</param>
    /// <param name="maxMessagesPerReceive">单次轮询允许提取的最大原生消息条数（必须为正数）。</param>
    /// <param name="maxMessageSizeBytes">单条入站原生消息允许分配的最大字节数（必须为正数）。</param>
    /// <exception cref="ArgumentOutOfRangeException">任一上限非正数时抛出。</exception>
    public SteamworksSocketsBackend(
        Action<SteamworksSocketsBackend>? onDisposed,
        int maxMessagesPerReceive,
        int maxMessageSizeBytes)
        : this(onDisposed, maxMessagesPerReceive, maxMessageSizeBytes, NativeSteamworksSockets.Instance)
    {
    }

    /// <summary>
    ///     使用可替换原生接口创建套接字后端实例，供纯托管单元测试验证资源清理与边界防护逻辑。
    /// </summary>
    /// <param name="onDisposed">后端释放时触发的可选回调。</param>
    /// <param name="maxMessagesPerReceive">单次轮询允许提取的最大原生消息条数。</param>
    /// <param name="maxMessageSizeBytes">单条入站原生消息允许分配的最大字节数。</param>
    /// <param name="native">底层原生套接字操作实现。</param>
    internal SteamworksSocketsBackend(
        Action<SteamworksSocketsBackend>? onDisposed,
        int maxMessagesPerReceive,
        int maxMessageSizeBytes,
        ISteamworksNativeSockets native)
    {
        if (maxMessagesPerReceive <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxMessagesPerReceive),
                maxMessagesPerReceive,
                "maxMessagesPerReceive must be positive.");
        }

        if (maxMessageSizeBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxMessageSizeBytes),
                maxMessageSizeBytes,
                "maxMessageSizeBytes must be positive.");
        }

        _onDisposed = onDisposed;
        _maxMessagesPerReceive = maxMessagesPerReceive;
        _maxMessageSizeBytes = maxMessageSizeBytes;
        _native = native ?? throw new ArgumentNullException(nameof(native));
    }

    /// <summary>
    ///     获取后端是否已被释放并禁止继续调用原生套接字接口。
    /// </summary>
    internal bool IsDisposed => _disposed;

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
        var result = _native.GetConnectionRealTimeStatus(connection, ref status);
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
        if (_disposed)
        {
            return 0;
        }

        var nativeOptions = BuildNativeSocketConfig();
        var handle = _native.CreateListenSocketP2P(virtualPort, nativeOptions);
        if (handle != 0)
        {
            _openListenSockets.Add(handle);
        }

        return handle;
    }

    /// <inheritdoc />
    public void CloseListenSocket(uint listenSocket)
    {
        if (_disposed || listenSocket == 0)
        {
            return;
        }

        _openListenSockets.Remove(listenSocket);
        _native.CloseListenSocket(listenSocket);
    }

    /// <inheritdoc />
    public uint Connect(ulong remoteSteamId, int virtualPort)
    {
        if (_disposed)
        {
            return 0;
        }

        var nativeOptions = BuildNativeSocketConfig();
        var handle = _native.ConnectP2P(remoteSteamId, virtualPort, nativeOptions);
        if (handle != 0)
        {
            _openConnections.Add(handle);
        }

        return handle;
    }

    /// <inheritdoc />
    public bool AcceptConnection(uint connection)
    {
        if (_disposed || connection == 0)
        {
            return false;
        }

        var accepted = _native.AcceptConnection(connection) == EResult.k_EResultOK;
        if (accepted)
        {
            _openConnections.Add(connection);
        }

        return accepted;
    }

    /// <inheritdoc />
    public void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)
    {
        if (_disposed || connection == 0)
        {
            return;
        }

        _openConnections.Remove(connection);
        _native.CloseConnection(connection, reason, debugReason ?? string.Empty, enableLinger);
    }

    /// <inheritdoc />
    public bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable)
    {
        return TrySendMessage(connection, payload, reliable, out _);
    }

    /// <inheritdoc />
    public bool TrySendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable, out string? errorCode)
    {
        if (_disposed)
        {
            errorCode = "backend_disposed";
            return false;
        }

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
            var result = _native.SendMessageToConnection(
                connection,
                handle.AddrOfPinnedObject(),
                (uint)payload.Length,
                flags);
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
        if (!_disposed && connection != 0)
        {
            _native.FlushMessagesOnConnection(connection);
        }
    }

    /// <inheritdoc />
    public void ReceiveMessages(uint connection, Action<byte[]> onPayload)
    {
        ReceiveMessages(connection, _maxMessagesPerReceive, onPayload);
    }

    /// <inheritdoc />
    public void ReceiveMessages(uint connection, int maxMessages, Action<byte[]> onPayload)
    {
        var limit = maxMessages > 0
            ? Math.Min(maxMessages, _maxMessagesPerReceive)
            : _maxMessagesPerReceive;
        ReceiveMessagesCore(connection, limit, onPayload);
    }

    /// <inheritdoc />
    public void ReceiveAllPendingMessages(uint connection, Action<byte[]> onPayload)
    {
        ReceiveMessagesCore(connection, maxMessages: null, onPayload);
    }

    private void ReceiveMessagesCore(uint connection, int? maxMessages, Action<byte[]> onPayload)
    {
        ArgumentNullException.ThrowIfNull(onPayload);
        if (_disposed || connection == 0)
        {
            return;
        }

        var remaining = maxMessages ?? int.MaxValue;
        var usingSharedBuffer = !_receiveBufferInUse;
        var buffer = usingSharedBuffer ? _receiveBuffer : new IntPtr[_receiveBuffer.Length];
        if (usingSharedBuffer)
        {
            _receiveBufferInUse = true;
        }

        try
        {
            while (remaining > 0 && !_disposed)
            {
                var batchLimit = Math.Min(buffer.Length, remaining);
                var count = _native.ReceiveMessagesOnConnection(connection, buffer, batchLimit);
                if (count <= 0)
                {
                    break;
                }

                var clampedCount = Math.Min(count, batchLimit);
                if (maxMessages.HasValue)
                {
                    remaining -= clampedCount;
                }

                DeliverNativeBatch(buffer, clampedCount, onPayload);

                if (clampedCount < batchLimit)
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

    private void DeliverNativeBatch(IntPtr[] buffer, int clampedCount, Action<byte[]> onPayload)
    {
        try
        {
            for (var index = 0; index < clampedCount; index++)
            {
                var data = CopyAndReleaseNativeMessage(buffer, index);
                if (data is not null && !_disposed)
                {
                    onPayload(data);
                }
            }
        }
        finally
        {
            ReleaseRemainingNativeMessages(buffer, clampedCount);
        }
    }

    private byte[]? CopyAndReleaseNativeMessage(IntPtr[] buffer, int index)
    {
        var msgPtr = buffer[index];
        if (msgPtr == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            if (!_native.TryReadMessageMetadata(msgPtr, out var payloadPtr, out var payloadSize) ||
                payloadSize <= 0 ||
                payloadPtr == IntPtr.Zero)
            {
                return null;
            }

            if (payloadSize > _maxMessageSizeBytes)
            {
                // 在分配托管缓冲区之前直接拒绝超限载荷，由 finally 保证原生消息仍被释放。
                return null;
            }

            var data = new byte[payloadSize];
            _native.CopyPayload(payloadPtr, data, payloadSize);
            return data;
        }
        finally
        {
            // 先释放并清零原生消息句柄，再返回给业务回调，确保回调抛异常或载荷超限时都不会泄漏任何消息。
            _native.ReleaseMessage(msgPtr);
            buffer[index] = IntPtr.Zero;
        }
    }

    private void ReleaseRemainingNativeMessages(IntPtr[] buffer, int count)
    {
        for (var index = 0; index < count; index++)
        {
            var remainingPtr = buffer[index];
            if (remainingPtr != IntPtr.Zero)
            {
                _native.ReleaseMessage(remainingPtr);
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
        try
        {
            foreach (var connection in _openConnections.ToArray())
            {
                _native.CloseConnection(connection, 1000, "backend_disposed", enableLinger: false);
            }

            _openConnections.Clear();

            foreach (var listenSocket in _openListenSockets.ToArray())
            {
                _native.CloseListenSocket(listenSocket);
            }

            _openListenSockets.Clear();

            while (_events.TryDequeue(out _))
            {
            }
        }
        finally
        {
            _onDisposed?.Invoke(this);
        }
    }
}
