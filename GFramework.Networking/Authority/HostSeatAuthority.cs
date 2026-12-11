// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
#if NET9_0_OR_GREATER
using System.Threading;
#endif
using GFramework.Networking.Abstractions.Authority;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Networking.Authority;

/// <summary>
///     线程安全的联机主机席位权威实现，负责将传输对等体标识绑定到 1 起始席位、管理断线重连令牌、
///     维护单调递增的对局代数并协调战后全员确认屏障。
/// </summary>
/// <remarks>
///     <para>
///         线程安全：全部公开属性与方法均由内部互斥锁保护，返回的集合与名册均为调用时刻的只读快照，
///         可在主循环与后台网络回调之间安全共享，但调用方仍需避免在外部持锁回调时重入产生死锁。
///     </para>
///     <para>
///         安全边界与失败模式：断线重连令牌默认使用 <see cref="RandomNumberGenerator" /> 生成并以
///         <see cref="CryptographicOperations.FixedTimeEquals" /> 执行常量时间比对，避免时序侧信道；
///         权威层不会记录或输出任何令牌原文。若自定义令牌工厂返回空白或与其他席位重复的令牌，
///         <see cref="BeginMatch" /> 与 <see cref="AdvanceGeneration" /> 将抛出 <see cref="InvalidOperationException" />
///         并保持既有对局状态不被部分破坏。
///     </para>
/// </remarks>
public sealed class HostSeatAuthority : IHostSeatAuthority
{
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif

    private readonly Dictionary<int, int> _peerToSeat = [];
    private readonly Dictionary<int, int> _seatToPeer = [];
    private readonly Dictionary<int, string> _seatReconnectTokens = [];
    private readonly HashSet<int> _postMatchConfirmed = [];
    private readonly int _reconnectTokenByteLength;
    private readonly Func<int, string>? _reconnectTokenFactory;

    private int _maxSeats;
    private int _activeSeatCount;
    private bool _matchStarted;
    private int _generation;

    /// <summary>
    ///     使用指定的最大席位数与席位上限初始化主机席位权威。
    /// </summary>
    /// <param name="maxSeats">房间初始最大席位数（2..maxSupportedSeats）。</param>
    /// <param name="maxSupportedSeats">该权威实例支持的最大席位上限（至少为 2）。</param>
    public HostSeatAuthority(int maxSeats = 2, int maxSupportedSeats = 4)
        : this(new HostSeatAuthorityOptions
        {
            MaxSeats = maxSeats,
            MaxSupportedSeats = maxSupportedSeats,
        })
    {
    }

    /// <summary>
    ///     使用完整配置对象初始化主机席位权威。
    /// </summary>
    /// <param name="options">席位与令牌配置对象。</param>
    public HostSeatAuthority(HostSeatAuthorityOptions options)
    {
        HostSeatAuthorityOptions.Validate(options);
        _maxSeats = options.MaxSeats;
        MaxSupportedSeats = options.MaxSupportedSeats;
        _reconnectTokenByteLength = options.ReconnectTokenByteLength;
        _reconnectTokenFactory = options.ReconnectTokenFactory;
    }

    /// <inheritdoc />
    public int MaxSeats
    {
        get
        {
            lock (_gate)
            {
                return _maxSeats;
            }
        }
    }

    /// <inheritdoc />
    public int MaxSupportedSeats
    {
        get;
    }

    /// <inheritdoc />
    public int ActiveSeatCount
    {
        get
        {
            lock (_gate)
            {
                return _activeSeatCount;
            }
        }
    }

    /// <inheritdoc />
    public bool MatchStarted
    {
        get
        {
            lock (_gate)
            {
                return _matchStarted;
            }
        }
    }

    /// <inheritdoc />
    public int Generation
    {
        get
        {
            lock (_gate)
            {
                return _generation;
            }
        }
    }

    /// <inheritdoc />
    public bool HasRemotePeer
    {
        get
        {
            lock (_gate)
            {
                return _peerToSeat.Count > 0;
            }
        }
    }

    /// <inheritdoc />
    public int? LowestRemotePeerId
    {
        get
        {
            lock (_gate)
            {
                return _peerToSeat.Count > 0 ? _peerToSeat.Keys.Min() : null;
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<int, int> ConnectedRemotePeers
    {
        get
        {
            lock (_gate)
            {
                return new Dictionary<int, int>(_peerToSeat);
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyCollection<int> RemotePeerIds
    {
        get
        {
            lock (_gate)
            {
                return [.. _peerToSeat.Keys.Order()];
            }
        }
    }

    /// <inheritdoc />
    public bool TrySetMaxSeats(int maxSeats)
    {
        if (maxSeats < 2 || maxSeats > MaxSupportedSeats)
        {
            return false;
        }

        lock (_gate)
        {
            if (_matchStarted)
            {
                return false;
            }

            var highestOccupied = GetHighestOccupiedSeatLocked();
            if (maxSeats < highestOccupied)
            {
                return false;
            }

            _maxSeats = maxSeats;
            return true;
        }
    }

    /// <inheritdoc />
    public bool TryAttachRemotePeer(int peerId, out int assignedSeat)
    {
        assignedSeat = 0;
        if (peerId <= NetworkingConstants.HostPeerId)
        {
            return false;
        }

        lock (_gate)
        {
            if (_peerToSeat.ContainsKey(peerId))
            {
                return false;
            }

            var upperSeat = GetAttachableSeatLimitLocked();
            for (var seat = 2; seat <= upperSeat; seat++)
            {
                if (_seatToPeer.ContainsKey(seat))
                {
                    continue;
                }

                _peerToSeat[peerId] = seat;
                _seatToPeer[seat] = peerId;
                assignedSeat = seat;
                return true;
            }

            return false;
        }
    }

    /// <inheritdoc />
    public bool TryAttachRemotePeerToSeat(int peerId, int targetSeat)
    {
        if (peerId <= NetworkingConstants.HostPeerId)
        {
            return false;
        }

        lock (_gate)
        {
            var upperSeat = GetAttachableSeatLimitLocked();
            if (targetSeat < 2 || targetSeat > upperSeat)
            {
                return false;
            }

            if (_peerToSeat.ContainsKey(peerId) || _seatToPeer.ContainsKey(targetSeat))
            {
                return false;
            }

            _peerToSeat[peerId] = targetSeat;
            _seatToPeer[targetSeat] = peerId;
            return true;
        }
    }

    /// <inheritdoc />
    public bool TryGetSeatForPeer(int peerId, out int seat)
    {
        lock (_gate)
        {
            return TryGetSeatForPeerLocked(peerId, out seat);
        }
    }

    /// <inheritdoc />
    public bool TryGetPeerForSeat(int seat, out int peerId)
    {
        if (seat == NetworkingConstants.HostSeat)
        {
            peerId = NetworkingConstants.HostPeerId;
            return true;
        }

        lock (_gate)
        {
            return _seatToPeer.TryGetValue(seat, out peerId);
        }
    }

    /// <inheritdoc />
    public bool DetachRemotePeer(
        int peerId,
        out int detachedSeat,
        bool voluntaryLeave = false,
        bool clearPostMatchConfirmation = false)
    {
        detachedSeat = 0;
        lock (_gate)
        {
            if (!_peerToSeat.Remove(peerId, out var seat))
            {
                return false;
            }

            _seatToPeer.Remove(seat);
            detachedSeat = seat;

            if (voluntaryLeave)
            {
                _seatReconnectTokens.Remove(seat);
            }

            if (clearPostMatchConfirmation)
            {
                _postMatchConfirmed.Remove(seat);
            }

            return true;
        }
    }

    /// <inheritdoc />
    public int BeginMatch(
        int? activeSeatCount = null,
        bool issueReconnectTokens = true,
        IReadOnlyDictionary<int, string>? presetReconnectTokens = null)
    {
        lock (_gate)
        {
            var highestOccupied = GetHighestOccupiedSeatLocked();
            var resolvedSeatCount = ResolveActiveSeatCountLocked(activeSeatCount, highestOccupied);
            var preparedTokens = BuildMatchTokensLocked(
                resolvedSeatCount,
                issueReconnectTokens,
                presetReconnectTokens);

            var nextGeneration = checked(_generation + 1);
            _postMatchConfirmed.Clear();
            _seatReconnectTokens.Clear();
            foreach (var entry in preparedTokens)
            {
                _seatReconnectTokens[entry.Key] = entry.Value;
            }

            _activeSeatCount = resolvedSeatCount;
            _matchStarted = true;
            _generation = nextGeneration;
            return _generation;
        }
    }

    /// <inheritdoc />
    public int AdvanceGeneration(
        bool resetPostMatchConfirmations = true,
        bool reissueReconnectTokens = false)
    {
        lock (_gate)
        {
            if (!_matchStarted)
            {
                throw new InvalidOperationException("Cannot advance generation before a match has started.");
            }

            Dictionary<int, string>? nextTokens = null;
            if (reissueReconnectTokens)
            {
                // Preserve retained reconnect tokens for disconnected seats while rotating tokens for online remote seats.
                var preservedOfflineTokens = new Dictionary<int, string>();
                foreach (var entry in _seatReconnectTokens)
                {
                    if (entry.Key >= 2 && entry.Key <= _activeSeatCount && !_seatToPeer.ContainsKey(entry.Key))
                    {
                        preservedOfflineTokens[entry.Key] = entry.Value;
                    }
                }

                nextTokens = BuildMatchTokensLocked(
                    _activeSeatCount,
                    issueReconnectTokens: true,
                    preservedOfflineTokens);
            }

            var nextGeneration = checked(_generation + 1);
            if (resetPostMatchConfirmations)
            {
                _postMatchConfirmed.Clear();
            }

            if (nextTokens is not null)
            {
                _seatReconnectTokens.Clear();
                foreach (var entry in nextTokens)
                {
                    _seatReconnectTokens[entry.Key] = entry.Value;
                }
            }

            _generation = nextGeneration;
            return _generation;
        }
    }

    /// <inheritdoc />
    public void EndMatch(bool clearReconnectTokens = true)
    {
        lock (_gate)
        {
            _matchStarted = false;
            _activeSeatCount = 0;
            _postMatchConfirmed.Clear();
            if (clearReconnectTokens)
            {
                _seatReconnectTokens.Clear();
            }
        }
    }

    /// <inheritdoc />
    public string? GetReconnectToken(int seat)
    {
        lock (_gate)
        {
            return _seatReconnectTokens.TryGetValue(seat, out var token) ? token : null;
        }
    }

    /// <inheritdoc />
    public bool TrySetReconnectToken(int seat, string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        lock (_gate)
        {
            var upperSeat = _matchStarted && _activeSeatCount > 0 ? _activeSeatCount : _maxSeats;
            if (seat < 2 || seat > upperSeat)
            {
                return false;
            }

            foreach (var entry in _seatReconnectTokens)
            {
                if (entry.Key != seat && string.Equals(entry.Value, token, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            _seatReconnectTokens[seat] = token;
            return true;
        }
    }

    /// <inheritdoc />
    public bool TryReconnectRemotePeer(
        int newPeerId,
        string? reconnectToken,
        bool matchEnded,
        out int reclaimedSeat,
        out SeatReconnectRejectReason rejectReason)
    {
        reclaimedSeat = 0;
        if (newPeerId <= NetworkingConstants.HostPeerId)
        {
            rejectReason = SeatReconnectRejectReason.InvalidPeer;
            return false;
        }

        if (string.IsNullOrWhiteSpace(reconnectToken))
        {
            rejectReason = SeatReconnectRejectReason.MissingToken;
            return false;
        }

        var candidateBytes = Encoding.UTF8.GetBytes(reconnectToken);
        lock (_gate)
        {
            if (!CanAttemptReconnectLocked(newPeerId, matchEnded, out rejectReason))
            {
                return false;
            }

            var matchedSeat = FindSeatByTokenConstantTimeLocked(candidateBytes);
            if (matchedSeat == 0)
            {
                rejectReason = SeatReconnectRejectReason.InvalidToken;
                return false;
            }

            if (_seatToPeer.ContainsKey(matchedSeat))
            {
                rejectReason = SeatReconnectRejectReason.SeatAlreadyConnected;
                return false;
            }

            _peerToSeat[newPeerId] = matchedSeat;
            _seatToPeer[matchedSeat] = newPeerId;
            reclaimedSeat = matchedSeat;
            rejectReason = SeatReconnectRejectReason.None;
            return true;
        }
    }

    /// <inheritdoc />
    public HostPostMatchDecision SetPostMatchConfirmation(
        int senderPeerId,
        int generation,
        bool confirmed,
        bool matchEnded,
        bool rejectWhenAlreadyCompleted = true)
    {
        lock (_gate)
        {
            if (!TryValidatePostMatchConfirmationLocked(
                    senderPeerId,
                    generation,
                    matchEnded,
                    rejectWhenAlreadyCompleted,
                    out var seat,
                    out var rejection))
            {
                return rejection!;
            }

            if (confirmed)
            {
                _postMatchConfirmed.Add(seat);
            }
            else
            {
                _postMatchConfirmed.Remove(seat);
            }

            return new HostPostMatchDecision(
                Accepted: true,
                PostMatchConfirmationRejectReason.None,
                BuildPostMatchBarrierStateLocked());
        }
    }

    private bool TryValidatePostMatchConfirmationLocked(
        int senderPeerId,
        int generation,
        bool matchEnded,
        bool rejectWhenAlreadyCompleted,
        out int seat,
        out HostPostMatchDecision? rejection)
    {
        rejection = null;
        if (!TryGetSeatForPeerLocked(senderPeerId, out seat))
        {
            rejection = new HostPostMatchDecision(
                Accepted: false,
                PostMatchConfirmationRejectReason.UnauthorizedPeer,
                State: null);
            return false;
        }

        if (!_matchStarted)
        {
            rejection = new HostPostMatchDecision(
                Accepted: false,
                PostMatchConfirmationRejectReason.MatchNotStarted,
                State: null);
            return false;
        }

        if (generation != _generation)
        {
            rejection = new HostPostMatchDecision(
                Accepted: false,
                PostMatchConfirmationRejectReason.StaleGeneration,
                State: null);
            return false;
        }

        if (!matchEnded)
        {
            rejection = new HostPostMatchDecision(
                Accepted: false,
                PostMatchConfirmationRejectReason.MatchNotEnded,
                State: null);
            return false;
        }

        if (rejectWhenAlreadyCompleted)
        {
            var current = BuildPostMatchBarrierStateLocked();
            if (current.AllConfirmed)
            {
                rejection = new HostPostMatchDecision(
                    Accepted: false,
                    PostMatchConfirmationRejectReason.AlreadyCompleted,
                    current);
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc />
    public HostPostMatchBarrierState GetPostMatchBarrierState()
    {
        lock (_gate)
        {
            return BuildPostMatchBarrierStateLocked();
        }
    }

    /// <inheritdoc />
    public void ResetPostMatchConfirmations()
    {
        lock (_gate)
        {
            _postMatchConfirmed.Clear();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<HostSeatRosterEntry> BuildRoster(bool activeSeatsOnly = false)
    {
        lock (_gate)
        {
            var seatCount = activeSeatsOnly && _matchStarted && _activeSeatCount > 0
                ? _activeSeatCount
                : _maxSeats;
            var entries = new HostSeatRosterEntry[seatCount];
            entries[0] = new HostSeatRosterEntry(
                NetworkingConstants.HostSeat,
                IsConnected: true,
                IsHost: true,
                NetworkingConstants.HostPeerId);

            for (var seat = 2; seat <= seatCount; seat++)
            {
                var isConnected = _seatToPeer.TryGetValue(seat, out var peerId);
                entries[seat - 1] = new HostSeatRosterEntry(
                    seat,
                    isConnected,
                    IsHost: false,
                    isConnected ? peerId : null);
            }

            return Array.AsReadOnly(entries);
        }
    }

    private int GetAttachableSeatLimitLocked()
    {
        return _matchStarted && _activeSeatCount > 0 ? _activeSeatCount : _maxSeats;
    }

    private int GetHighestOccupiedSeatLocked()
    {
        return _seatToPeer.Count > 0 ? _seatToPeer.Keys.Max() : NetworkingConstants.HostSeat;
    }

    private int ResolveActiveSeatCountLocked(int? requestedActiveSeatCount, int highestOccupied)
    {
        if (!requestedActiveSeatCount.HasValue)
        {
            return Math.Clamp(Math.Max(2, highestOccupied), 2, _maxSeats);
        }

        var value = requestedActiveSeatCount.Value;
        if (value < 2 || value > _maxSeats || value < highestOccupied)
        {
            throw new ArgumentOutOfRangeException(
                nameof(requestedActiveSeatCount),
                value,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Active seat count must be between {Math.Max(2, highestOccupied)} and {_maxSeats}."));
        }

        return value;
    }

    private Dictionary<int, string> BuildMatchTokensLocked(
        int resolvedSeatCount,
        bool issueReconnectTokens,
        IReadOnlyDictionary<int, string>? presetReconnectTokens)
    {
        var tokens = new Dictionary<int, string>();
        var usedTokens = new HashSet<string>(StringComparer.Ordinal);

        if (presetReconnectTokens is not null)
        {
            foreach (var entry in presetReconnectTokens)
            {
                if (entry.Key < 2 || entry.Key > resolvedSeatCount)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(presetReconnectTokens),
                        entry.Key,
                        "Preset reconnect token seat is outside the active remote seat range.");
                }

                if (string.IsNullOrWhiteSpace(entry.Value))
                {
                    throw new ArgumentException(
                        "Preset reconnect token cannot be null or whitespace.",
                        nameof(presetReconnectTokens));
                }

                if (!usedTokens.Add(entry.Value))
                {
                    throw new ArgumentException(
                        "Preset reconnect tokens must be unique across seats.",
                        nameof(presetReconnectTokens));
                }

                tokens[entry.Key] = entry.Value;
            }
        }

        if (!issueReconnectTokens)
        {
            return tokens;
        }

        for (var seat = 2; seat <= resolvedSeatCount; seat++)
        {
            if (tokens.ContainsKey(seat) || !_seatToPeer.ContainsKey(seat))
            {
                continue;
            }

            var generated = GenerateUniqueToken(seat, usedTokens);
            tokens[seat] = generated;
        }

        return tokens;
    }

    private string GenerateUniqueToken(int seat, HashSet<string> usedTokens)
    {
        if (_reconnectTokenFactory is not null)
        {
            var customToken = _reconnectTokenFactory(seat);
            if (string.IsNullOrWhiteSpace(customToken))
            {
                throw new InvalidOperationException("ReconnectTokenFactory returned a null or whitespace token.");
            }

            if (!usedTokens.Add(customToken))
            {
                throw new InvalidOperationException("ReconnectTokenFactory returned a duplicate reconnect token.");
            }

            return customToken;
        }

        while (true)
        {
            var candidate = Convert.ToHexString(RandomNumberGenerator.GetBytes(_reconnectTokenByteLength));
            if (usedTokens.Add(candidate))
            {
                return candidate;
            }
        }
    }

    private bool CanAttemptReconnectLocked(
        int newPeerId,
        bool matchEnded,
        out SeatReconnectRejectReason rejectReason)
    {
        if (!_matchStarted)
        {
            rejectReason = SeatReconnectRejectReason.MatchNotStarted;
            return false;
        }

        if (matchEnded)
        {
            rejectReason = SeatReconnectRejectReason.MatchAlreadyEnded;
            return false;
        }

        if (_peerToSeat.ContainsKey(newPeerId))
        {
            rejectReason = SeatReconnectRejectReason.PeerAlreadyBound;
            return false;
        }

        rejectReason = SeatReconnectRejectReason.None;
        return true;
    }

    private int FindSeatByTokenConstantTimeLocked(byte[] candidateBytes)
    {
        var matchedSeat = 0;
        // Scan all stored tokens without short-circuiting so execution time does not reveal seat order.
        foreach (var entry in _seatReconnectTokens)
        {
            var expectedBytes = Encoding.UTF8.GetBytes(entry.Value);
            var isEqual = expectedBytes.Length == candidateBytes.Length
                          && CryptographicOperations.FixedTimeEquals(expectedBytes, candidateBytes);
            if (isEqual && matchedSeat == 0)
            {
                matchedSeat = entry.Key;
            }
        }

        return matchedSeat;
    }

    private bool TryGetSeatForPeerLocked(int peerId, out int seat)
    {
        if (peerId == NetworkingConstants.HostPeerId)
        {
            seat = NetworkingConstants.HostSeat;
            return true;
        }

        return _peerToSeat.TryGetValue(peerId, out seat);
    }

    private HostPostMatchBarrierState BuildPostMatchBarrierStateLocked()
    {
        var activeSeats = new HashSet<int>
        {
            NetworkingConstants.HostSeat,
        };
        foreach (var seat in _peerToSeat.Values)
        {
            activeSeats.Add(seat);
        }

        var confirmed = _postMatchConfirmed
            .Where(activeSeats.Contains)
            .Order()
            .ToArray();
        var requiredCount = activeSeats.Count;
        var allConfirmed = confirmed.Length >= requiredCount;
        return new HostPostMatchBarrierState(_generation, confirmed, requiredCount, allConfirmed);
    }
}
