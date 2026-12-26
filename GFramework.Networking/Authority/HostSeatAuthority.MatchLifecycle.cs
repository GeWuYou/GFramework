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
///     承载联机主机席位权威的对局生命周期、断线重连令牌管理与战后全员确认屏障逻辑。
/// </summary>
public sealed partial class HostSeatAuthority
{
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
    public bool RevokeReconnectToken(int seat)
    {
        if (seat < 2)
        {
            return false;
        }

        lock (_gate)
        {
            return _seatReconnectTokens.Remove(seat);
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
