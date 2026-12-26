// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Godot.Networking.Lan;

/// <summary>
///     基于 UDP 广播的轻量级泛型局域网房间自动发现服务：主机按固定间隔广播由 <see cref="IPacketCodec{TEnvelope}" />
///     编码的信标载荷，客机按魔数前缀校验并维护带超时淘汰的活跃房间列表；套接字受限或禁用时静默降级，不影响手动直连。
/// </summary>
/// <typeparam name="TBeacon">由应用定义的房间信标载荷类型。</typeparam>
public sealed class GodotLanDiscovery<TBeacon> : IDisposable where TBeacon : class
{
    private readonly IPacketCodec<TBeacon> _codec;
    private readonly LanDiscoveryOptions _options;
    private readonly IGodotUdpDiscoveryBackend _backend;
    private readonly bool _ownsBackend;
    private readonly IEqualityComparer<TBeacon> _beaconComparer;
    private readonly byte[] _magicBytes;
    private readonly Dictionary<string, LanDiscoveredRoom<TBeacon>> _rooms = new(StringComparer.Ordinal);
    private readonly List<string> _expiredKeys = [];

    private Func<TBeacon>? _beaconProvider;
    private Func<string, TBeacon, string>? _roomKeySelector;
    private bool _isBroadcasting;
    private bool _isListening;
    private double _elapsed;
    private double _nextBroadcastAt;
    private bool _hasPendingRoomsChanged;
    private bool _disposed;

    /// <summary>
    ///     使用默认 Godot UDP 后端初始化局域网房间发现服务。
    /// </summary>
    /// <param name="codec">用于序列化与反序列化信标的编解码器（如 <c>JsonPacketCodec&lt;TBeacon&gt;</c>）。</param>
    /// <param name="options">可选的发现端口、魔数与超时配置。</param>
    /// <param name="beaconComparer">可选的信标内容相等性比较器；为空时使用 <see cref="EqualityComparer{T}.Default" />。</param>
    /// <exception cref="ArgumentNullException"><paramref name="codec" /> 为 <see langword="null" /> 时抛出。</exception>
    public GodotLanDiscovery(
        IPacketCodec<TBeacon> codec,
        LanDiscoveryOptions? options = null,
        IEqualityComparer<TBeacon>? beaconComparer = null)
        : this(codec, options, new GodotUdpDiscoveryBackend(), ownsBackend: true, beaconComparer)
    {
    }

    /// <summary>
    ///     使用可替换 UDP 后端初始化局域网房间发现服务（供单元测试或自定义传输注入）。
    /// </summary>
    /// <param name="codec">信标编解码器。</param>
    /// <param name="options">发现配置。</param>
    /// <param name="backend">UDP 发现后端实现。</param>
    /// <param name="ownsBackend">释放时是否一并释放 <paramref name="backend" />。</param>
    /// <param name="beaconComparer">可选的信标内容相等性比较器；为空时使用 <see cref="EqualityComparer{T}.Default" />。</param>
    /// <exception cref="ArgumentNullException"><paramref name="codec" /> 或 <paramref name="backend" /> 为 <see langword="null" /> 时抛出。</exception>
    public GodotLanDiscovery(
        IPacketCodec<TBeacon> codec,
        LanDiscoveryOptions? options,
        IGodotUdpDiscoveryBackend backend,
        bool ownsBackend = false,
        IEqualityComparer<TBeacon>? beaconComparer = null)
    {
        _codec = codec ?? throw new ArgumentNullException(nameof(codec));
        _options = options ?? new LanDiscoveryOptions();
        _options.Validate();
        _backend = backend ?? throw new ArgumentNullException(nameof(backend));
        _ownsBackend = ownsBackend;
        _beaconComparer = beaconComparer ?? EqualityComparer<TBeacon>.Default;
        _magicBytes = Encoding.UTF8.GetBytes(_options.ProtocolMagic);
        if (_magicBytes.Length > ushort.MaxValue || _magicBytes.Length + 2 > _options.MaxPacketBytes)
        {
            throw new ArgumentException("ProtocolMagic length exceeds configured MaxPacketBytes.", nameof(options));
        }
    }

    /// <summary>
    ///     当活跃局域网房间集合发生变化（新增、载荷更新或超时移除）时触发。
    /// </summary>
    public event EventHandler? RoomsChanged;

    /// <summary>
    ///     获取当前是否处于主机广播状态。
    /// </summary>
    public bool IsBroadcasting => _isBroadcasting;

    /// <summary>
    ///     获取当前是否处于客机监听状态。
    /// </summary>
    public bool IsListening => _isListening;

    /// <summary>
    ///     获取按房间键排序的活跃局域网房间只读快照。
    /// </summary>
    public IReadOnlyList<LanDiscoveredRoom<TBeacon>> ActiveRooms =>
        [.. _rooms.Values.OrderBy(static r => r.RoomKey, StringComparer.Ordinal)];

    /// <summary>
    ///     获取按局域网私网优先级排序的本机 IPv4 地址列表。
    /// </summary>
    /// <returns>优先本机私网 IPv4 地址列表（无私网时回退 <c>127.0.0.1</c>）。</returns>
    public IReadOnlyList<string> GetPreferredLanIpv4Addresses()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return LanAddressResolver.SelectPreferredIpv4Addresses(_backend.GetLocalAddresses());
    }

    /// <summary>
    ///     启动主机局域网广播；若配置为禁用或端口绑定失败则静默降级返回 <see langword="false" />。
    /// </summary>
    /// <param name="beaconProvider">每次广播时调用以生成最新信标快照的工厂委托。</param>
    /// <returns>成功开启广播返回 <see langword="true" />；被禁用或绑定失败时返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="beaconProvider" /> 为 <see langword="null" /> 时抛出。</exception>
    public bool StartHostBroadcast(Func<TBeacon> beaconProvider)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(beaconProvider);
        Stop();

        if (_options.Disabled || !_backend.TryOpenBroadcaster())
        {
            return false;
        }

        _beaconProvider = beaconProvider;
        _isBroadcasting = true;
        _nextBroadcastAt = _elapsed;
        return true;
    }

    /// <summary>
    ///     启动客机局域网广播监听；若配置为禁用或端口绑定失败则静默降级返回 <see langword="false" />。
    /// </summary>
    /// <param name="roomKeySelector">
    ///     可选的房间去重键构造器（接收来源 IP 与解码信标）；为空时默认以来源 IP 作为键。
    /// </param>
    /// <returns>成功开启监听返回 <see langword="true" />；被禁用或绑定失败时返回 <see langword="false" />。</returns>
    public bool StartClientListen(Func<string, TBeacon, string>? roomKeySelector = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Stop();

        if (_options.Disabled || !_backend.TryOpenListener(_options.Port))
        {
            return false;
        }

        _roomKeySelector = roomKeySelector;
        _isListening = true;
        return true;
    }

    /// <summary>
    ///     推进一次轮询（应在宿主主循环中定期调用）：主机按间隔发送信标，客机接收新包并清理超时房间。
    /// </summary>
    /// <param name="deltaSeconds">距上次轮询的增量秒数（非正值按 0 处理）。</param>
    public void Poll(double deltaSeconds)
    {
        if (_disposed)
        {
            return;
        }

        if (double.IsFinite(deltaSeconds) && deltaSeconds > 0.0)
        {
            _elapsed += deltaSeconds;
        }

        if (_isBroadcasting && _beaconProvider is not null && _elapsed >= _nextBroadcastAt)
        {
            _nextBroadcastAt = _elapsed + _options.BroadcastIntervalSeconds;
            SendBeaconOnce();
        }

        if (_isListening)
        {
            PollIncomingAndExpire();
        }
    }

    /// <summary>
    ///     停止广播或监听并清空已缓存的局域网房间列表。
    /// </summary>
    public void Stop()
    {
        var shouldNotify = _rooms.Count > 0 || _hasPendingRoomsChanged;
        _hasPendingRoomsChanged = false;
        _rooms.Clear();
        _beaconProvider = null;
        _roomKeySelector = null;
        _isBroadcasting = false;
        _isListening = false;
        _backend.Close();

        if (shouldNotify)
        {
            RoomsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _disposed = true;
        if (_ownsBackend)
        {
            _backend.Dispose();
        }
    }

    /// <summary>
    ///     尝试将房间信标编码并封装为带魔数前缀的 UDP 发现帧；
    ///     当信标为空、编解码失败、产生空载荷或总字节数超过 <see cref="LanDiscoveryOptions.MaxPacketBytes" /> 时返回 <see langword="false" /> 而非抛出异常。
    /// </summary>
    /// <param name="beacon">待编码的房间信标。</param>
    /// <param name="frame">成功时输出完整的 UDP 发现帧字节数组；失败时为 <see langword="null" />。</param>
    /// <param name="error">失败时输出机器可读的错误码；成功时为 <see langword="null" />。</param>
    /// <returns>编码与封装成功返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    /// <exception cref="ObjectDisposedException">发现服务已释放时抛出。</exception>
    public bool TryEncode(
        TBeacon? beacon,
        [NotNullWhen(true)] out byte[]? frame,
        out string? error)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (beacon is null)
        {
            frame = null;
            error = "beacon_null";
            return false;
        }

        if (!_codec.TryEncode(beacon, out var payload, out var codecError) || payload.Length == 0)
        {
            frame = null;
            error = string.IsNullOrWhiteSpace(codecError) ? "encode_failed" : codecError;
            return false;
        }

        var totalLength = 2 + _magicBytes.Length + payload.Length;
        if (totalLength > _options.MaxPacketBytes)
        {
            frame = null;
            error = "packet_too_large";
            return false;
        }

        frame = new byte[totalLength];
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(0, 2), (ushort)_magicBytes.Length);
        Buffer.BlockCopy(_magicBytes, 0, frame, 2, _magicBytes.Length);
        Buffer.BlockCopy(payload, 0, frame, 2 + _magicBytes.Length, payload.Length);
        error = null;
        return true;
    }

    private void SendBeaconOnce()
    {
        var beacon = _beaconProvider?.Invoke();
        if (beacon is null || !TryEncode(beacon, out var frame, out _))
        {
            return;
        }

        _ = _backend.TrySendPacket(_options.BroadcastAddress, _options.Port, frame);
    }

    private void PollIncomingAndExpire()
    {
        if (ExpireTimedOutRooms())
        {
            _hasPendingRoomsChanged = true;
        }

        for (var i = 0; i < _options.MaxPacketsPerPoll; i++)
        {
            if (!_backend.TryReceivePacket(out var senderIp, out var frame))
            {
                break;
            }

            if (!TryUnwrapFrame(frame, out var payload) || !_codec.TryDecode(payload.Span, out var beacon, out _) || beacon is null)
            {
                continue;
            }

            var key = _roomKeySelector?.Invoke(senderIp, beacon) ?? senderIp;
            if (string.IsNullOrWhiteSpace(key))
            {
                key = senderIp;
            }

            var isExisting = _rooms.TryGetValue(key, out var existing);
            if (!isExisting && _rooms.Count >= _options.MaxDiscoveredRooms)
            {
                continue;
            }

            var updated = new LanDiscoveredRoom<TBeacon>(key, senderIp, beacon, _elapsed);
            if (!isExisting ||
                !string.Equals(existing!.HostIp, senderIp, StringComparison.Ordinal) ||
                !_beaconComparer.Equals(existing.Beacon, beacon))
            {
                _hasPendingRoomsChanged = true;
            }

            _rooms[key] = updated;
        }

        if (_hasPendingRoomsChanged)
        {
            _hasPendingRoomsChanged = false;
            RoomsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private bool ExpireTimedOutRooms()
    {
        // 先淘汰过期房间，避免陈旧条目占满 MaxDiscoveredRooms 配额而阻挡新房间入队。
        _expiredKeys.Clear();
        foreach (var pair in _rooms)
        {
            if (_elapsed - pair.Value.LastSeenSeconds > _options.RoomTimeoutSeconds)
            {
                _expiredKeys.Add(pair.Key);
            }
        }

        if (_expiredKeys.Count == 0)
        {
            return false;
        }

        for (var i = 0; i < _expiredKeys.Count; i++)
        {
            _rooms.Remove(_expiredKeys[i]);
        }

        return true;
    }

    private bool TryUnwrapFrame(byte[] frame, out ReadOnlyMemory<byte> payload)
    {
        payload = ReadOnlyMemory<byte>.Empty;
        if (frame.Length > _options.MaxPacketBytes || frame.Length < 2 + _magicBytes.Length)
        {
            return false;
        }

        var magicLen = BinaryPrimitives.ReadUInt16BigEndian(frame.AsSpan(0, 2));
        if (magicLen != _magicBytes.Length)
        {
            return false;
        }

        if (!frame.AsSpan(2, magicLen).SequenceEqual(_magicBytes))
        {
            return false;
        }

        payload = frame.AsMemory(2 + magicLen);
        return !payload.IsEmpty;
    }
}
