// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using GFramework.Networking.Abstractions.Authority;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Authority;
using NUnit.Framework;

namespace GFramework.Networking.Tests.Authority;

/// <summary>
///     验证 <see cref="HostSeatAuthority" /> 的席位绑定、断线重连令牌、代数推进与战后全员确认屏障契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class HostSeatAuthorityTests
{
    [Test]
    public void HostPeerAlwaysResolvesToSeatOneAndUnboundPeersAreRejected()
    {
        var authority = new HostSeatAuthority(maxSeats: 4, maxSupportedSeats: 4);

        Assert.That(authority.TryGetSeatForPeer(NetworkingConstants.HostPeerId, out var hostSeat), Is.True);
        Assert.That(hostSeat, Is.EqualTo(NetworkingConstants.HostSeat));
        Assert.That(authority.TryGetPeerForSeat(NetworkingConstants.HostSeat, out var hostPeer), Is.True);
        Assert.That(hostPeer, Is.EqualTo(NetworkingConstants.HostPeerId));
        Assert.That(authority.TryGetSeatForPeer(99, out _), Is.False);
        Assert.That(authority.TryAttachRemotePeer(NetworkingConstants.HostPeerId, out _), Is.False);
        Assert.That(authority.TryAttachRemotePeer(0, out _), Is.False);
    }

    [Test]
    public void TryAttachRemotePeerAllocatesLowestVacantSeatAndReusesReleasedGaps()
    {
        var authority = new HostSeatAuthority(maxSeats: 4, maxSupportedSeats: 4);

        Assert.That(authority.TryAttachRemotePeer(10, out var seatA), Is.True);
        Assert.That(authority.TryAttachRemotePeer(20, out var seatB), Is.True);
        Assert.That(authority.TryAttachRemotePeer(30, out var seatC), Is.True);
        Assert.That(authority.TryAttachRemotePeer(40, out _), Is.False);
        Assert.That((seatA, seatB, seatC), Is.EqualTo((2, 3, 4)));
        Assert.That(authority.TryAttachRemotePeer(20, out _), Is.False);

        Assert.That(authority.DetachRemotePeer(20, out var detachedSeat), Is.True);
        Assert.That(detachedSeat, Is.EqualTo(3));
        Assert.That(authority.TryAttachRemotePeer(40, out var reclaimedGap), Is.True);
        Assert.That(reclaimedGap, Is.EqualTo(3));
        Assert.That(authority.LowestRemotePeerId, Is.EqualTo(10));
        Assert.That(authority.RemotePeerIds, Is.EqualTo([10, 30, 40]));
    }

    [Test]
    public void TrySetMaxSeatsEnforcesLobbyOnlyAndOccupiedSeatFloor()
    {
        var authority = new HostSeatAuthority(maxSeats: 4, maxSupportedSeats: 4);
        Assert.That(authority.TryAttachRemotePeerToSeat(25, targetSeat: 3), Is.True);

        Assert.That(authority.TrySetMaxSeats(2), Is.False);
        Assert.That(authority.TrySetMaxSeats(5), Is.False);
        Assert.That(authority.TrySetMaxSeats(1), Is.False);
        Assert.That(authority.TrySetMaxSeats(3), Is.True);
        Assert.That(authority.MaxSeats, Is.EqualTo(3));

        authority.BeginMatch();
        Assert.That(authority.TrySetMaxSeats(4), Is.False);
    }

    [Test]
    public void BeginMatchIssuesTokensAndTryReconnectReclaimsDisconnectedSeat()
    {
        var authority = new HostSeatAuthority(
            new HostSeatAuthorityOptions
            {
                MaxSeats = 4,
                MaxSupportedSeats = 4,
                ReconnectTokenFactory = seat => string.Create(CultureInfo.InvariantCulture, $"seat-token-{seat}"),
            });

        Assert.That(authority.TryAttachRemotePeer(11, out var seat2), Is.True);
        Assert.That(seat2, Is.EqualTo(2));
        var generation = authority.BeginMatch();
        Assert.That(generation, Is.EqualTo(1));
        Assert.That(authority.ActiveSeatCount, Is.EqualTo(2));

        var token = authority.GetReconnectToken(2);
        Assert.That(token, Is.EqualTo("seat-token-2"));

        Assert.That(authority.DetachRemotePeer(11, out _, voluntaryLeave: false), Is.True);
        Assert.That(authority.TryGetSeatForPeer(11, out _), Is.False);

        Assert.That(
            authority.TryReconnectRemotePeer(22, token, matchEnded: false, out var reclaimedSeat, out var rejectReason),
            Is.True);
        Assert.That(reclaimedSeat, Is.EqualTo(2));
        Assert.That(rejectReason, Is.EqualTo(SeatReconnectRejectReason.None));
        Assert.That(authority.TryGetSeatForPeer(22, out var resolvedSeat), Is.True);
        Assert.That(resolvedSeat, Is.EqualTo(2));
    }

    [Test]
    public void VoluntaryLeaveRevokesReconnectTokenAndAllReconnectRejectReasonsWork()
    {
        var authority = new HostSeatAuthority(
            new HostSeatAuthorityOptions
            {
                MaxSeats = 3,
                MaxSupportedSeats = 3,
                ReconnectTokenFactory = seat => string.Create(CultureInfo.InvariantCulture, $"reconnect-seat-{seat}"),
            });

        Assert.That(authority.TryAttachRemotePeer(10, out _), Is.True);
        Assert.That(authority.TryAttachRemotePeer(12, out _), Is.True);

        Assert.That(
            authority.TryReconnectRemotePeer(1, "reconnect-seat-2", matchEnded: false, out _, out var invalidPeer),
            Is.False);
        Assert.That(invalidPeer, Is.EqualTo(SeatReconnectRejectReason.InvalidPeer));

        Assert.That(
            authority.TryReconnectRemotePeer(20, " ", matchEnded: false, out _, out var missingToken),
            Is.False);
        Assert.That(missingToken, Is.EqualTo(SeatReconnectRejectReason.MissingToken));

        Assert.That(
            authority.TryReconnectRemotePeer(20, "reconnect-seat-2", matchEnded: false, out _, out var notStarted),
            Is.False);
        Assert.That(notStarted, Is.EqualTo(SeatReconnectRejectReason.MatchNotStarted));

        authority.BeginMatch();

        Assert.That(
            authority.TryReconnectRemotePeer(20, "reconnect-seat-2", matchEnded: true, out _, out var ended),
            Is.False);
        Assert.That(ended, Is.EqualTo(SeatReconnectRejectReason.MatchAlreadyEnded));

        Assert.That(
            authority.TryReconnectRemotePeer(10, "reconnect-seat-2", matchEnded: false, out _, out var alreadyBound),
            Is.False);
        Assert.That(alreadyBound, Is.EqualTo(SeatReconnectRejectReason.PeerAlreadyBound));

        Assert.That(
            authority.TryReconnectRemotePeer(20, "reconnect-seat-2", matchEnded: false, out _, out var stillOnline),
            Is.False);
        Assert.That(stillOnline, Is.EqualTo(SeatReconnectRejectReason.SeatAlreadyConnected));

        Assert.That(authority.DetachRemotePeer(10, out _, voluntaryLeave: true), Is.True);
        Assert.That(authority.GetReconnectToken(2), Is.Null);
        Assert.That(
            authority.TryReconnectRemotePeer(20, "reconnect-seat-2", matchEnded: false, out _, out var invalidToken),
            Is.False);
        Assert.That(invalidToken, Is.EqualTo(SeatReconnectRejectReason.InvalidToken));
    }

    [Test]
    public void PresetReconnectTokensAndAdvanceGenerationAndEndMatchMaintainInvariants()
    {
        var authority = new HostSeatAuthority(maxSeats: 3, maxSupportedSeats: 3);
        Assert.That(authority.TryAttachRemotePeer(15, out _), Is.True);

        var gen1 = authority.BeginMatch(
            activeSeatCount: 3,
            issueReconnectTokens: false,
            presetReconnectTokens: new Dictionary<int, string>
            {
                [2] = "preset-seat-2",
            });
        Assert.That(gen1, Is.EqualTo(1));
        Assert.That(authority.GetReconnectToken(2), Is.EqualTo("preset-seat-2"));

        Assert.That(authority.TrySetReconnectToken(3, "preset-seat-2"), Is.False);
        Assert.That(authority.TrySetReconnectToken(3, "preset-seat-3"), Is.True);

        var gen2 = authority.AdvanceGeneration(resetPostMatchConfirmations: true, reissueReconnectTokens: true);
        Assert.That(gen2, Is.EqualTo(2));
        Assert.That(authority.GetReconnectToken(2), Is.Not.Null.And.Not.EqualTo("preset-seat-2"));
        Assert.That(authority.GetReconnectToken(3), Is.EqualTo("preset-seat-3"));
        Assert.That(
            authority.TryReconnectRemotePeer(28, "preset-seat-3", matchEnded: false, out var reclaimedOfflineSeat, out var rejectReason),
            Is.True);
        Assert.That(reclaimedOfflineSeat, Is.EqualTo(3));
        Assert.That(rejectReason, Is.EqualTo(SeatReconnectRejectReason.None));

        authority.EndMatch(clearReconnectTokens: true);
        Assert.That(authority.MatchStarted, Is.False);
        Assert.That(authority.ActiveSeatCount, Is.EqualTo(0));
        Assert.That(authority.GetReconnectToken(2), Is.Null);
        Assert.That(() => authority.AdvanceGeneration(), Throws.InvalidOperationException);
    }

    [Test]
    public void PostMatchConfirmationBarrierTracksTogglesDisconnectsAndRejections()
    {
        var authority = new HostSeatAuthority(maxSeats: 3, maxSupportedSeats: 3);
        Assert.That(authority.TryAttachRemotePeer(10, out _), Is.True);
        Assert.That(authority.TryAttachRemotePeer(20, out _), Is.True);

        var beforeStart = authority.SetPostMatchConfirmation(1, 1, confirmed: true, matchEnded: true);
        Assert.That(beforeStart.Accepted, Is.False);
        Assert.That(beforeStart.RejectReason, Is.EqualTo(PostMatchConfirmationRejectReason.MatchNotStarted));

        var gen = authority.BeginMatch();

        var unauth = authority.SetPostMatchConfirmation(99, gen, confirmed: true, matchEnded: true);
        Assert.That(unauth.RejectReason, Is.EqualTo(PostMatchConfirmationRejectReason.UnauthorizedPeer));

        var stale = authority.SetPostMatchConfirmation(1, gen - 1, confirmed: true, matchEnded: true);
        Assert.That(stale.RejectReason, Is.EqualTo(PostMatchConfirmationRejectReason.StaleGeneration));

        var ongoing = authority.SetPostMatchConfirmation(1, gen, confirmed: true, matchEnded: false);
        Assert.That(ongoing.RejectReason, Is.EqualTo(PostMatchConfirmationRejectReason.MatchNotEnded));

        var hostConfirm = authority.SetPostMatchConfirmation(1, gen, confirmed: true, matchEnded: true);
        Assert.That(hostConfirm.Accepted, Is.True);
        Assert.That(hostConfirm.State!.ConfirmedSeats, Is.EqualTo([1]));
        Assert.That(hostConfirm.State.RequiredCount, Is.EqualTo(3));
        Assert.That(hostConfirm.State.AllConfirmed, Is.False);

        var peer2Confirm = authority.SetPostMatchConfirmation(10, gen, confirmed: true, matchEnded: true);
        Assert.That(peer2Confirm.State!.ConfirmedSeats, Is.EqualTo([1, 2]));
        Assert.That(peer2Confirm.State.AllConfirmed, Is.False);

        var peer2Cancel = authority.SetPostMatchConfirmation(10, gen, confirmed: false, matchEnded: true);
        Assert.That(peer2Cancel.State!.ConfirmedSeats, Is.EqualTo([1]));

        Assert.That(authority.DetachRemotePeer(20, out _, voluntaryLeave: false, clearPostMatchConfirmation: true), Is.True);
        var finalConfirm = authority.SetPostMatchConfirmation(10, gen, confirmed: true, matchEnded: true);
        Assert.That(finalConfirm.State!.RequiredCount, Is.EqualTo(2));
        Assert.That(finalConfirm.State.AllConfirmed, Is.True);

        var afterComplete = authority.SetPostMatchConfirmation(1, gen, confirmed: false, matchEnded: true);
        Assert.That(afterComplete.Accepted, Is.False);
        Assert.That(afterComplete.RejectReason, Is.EqualTo(PostMatchConfirmationRejectReason.AlreadyCompleted));
    }

    [Test]
    public void BuildRosterRespectsActiveSeatsOnlyFlag()
    {
        var authority = new HostSeatAuthority(maxSeats: 4, maxSupportedSeats: 4);
        Assert.That(authority.TryAttachRemotePeer(10, out _), Is.True);
        authority.BeginMatch();

        var fullRoster = authority.BuildRoster(activeSeatsOnly: false);
        var activeRoster = authority.BuildRoster(activeSeatsOnly: true);

        Assert.That(fullRoster.Count, Is.EqualTo(4));
        Assert.That(activeRoster.Count, Is.EqualTo(2));
        Assert.That(activeRoster[0], Is.EqualTo(new HostSeatRosterEntry(1, IsConnected: true, IsHost: true, 1)));
        Assert.That(activeRoster[1], Is.EqualTo(new HostSeatRosterEntry(2, IsConnected: true, IsHost: false, 10)));

        // After BeginMatch locks ActiveSeatCount to 2, attaching beyond seat 2 must fail so roster and barrier stay consistent.
        Assert.That(authority.TryAttachRemotePeer(30, out _), Is.False);
        Assert.That(authority.TryAttachRemotePeerToSeat(30, targetSeat: 3), Is.False);
        Assert.That(authority.GetPostMatchBarrierState().RequiredCount, Is.EqualTo(2));
    }

    [Test]
    public void TryAttachRemotePeer_DuringActiveMatch_ShouldNotHijackSeatsReservedByReconnectTokens()
    {
        var authority = new HostSeatAuthority(
            new HostSeatAuthorityOptions
            {
                MaxSeats = 3,
                MaxSupportedSeats = 3,
                ReconnectTokenFactory = seat => string.Create(CultureInfo.InvariantCulture, $"tok-{seat}"),
            });

        Assert.That(authority.TryAttachRemotePeer(10, out var seat2), Is.True);
        Assert.That(seat2, Is.EqualTo(2));
        authority.BeginMatch(activeSeatCount: 3);

        // 席位 2 意外断线后仍保留重连令牌；席位 3 未签发令牌且空闲。
        Assert.That(authority.DetachRemotePeer(10, out _, voluntaryLeave: false), Is.True);

        // 显式指定目标席位 2 必须被拒绝。
        Assert.That(authority.TryAttachRemotePeerToSeat(20, targetSeat: 2), Is.False);

        // 自动分配必须跳过受保护的席位 2，仅分配未保留的席位 3。
        Assert.That(authority.TryAttachRemotePeer(20, out var assignedSeat), Is.True);
        Assert.That(assignedSeat, Is.EqualTo(3));

        // 此时仅剩保留的席位 2，未经重连令牌认领的新对等体无法接入。
        Assert.That(authority.TryAttachRemotePeer(30, out _), Is.False);

        // 持有有效重连令牌的原玩家仍可重新认领席位 2。
        Assert.That(
            authority.TryReconnectRemotePeer(40, "tok-2", matchEnded: false, out var reclaimedSeat, out var rejectReason),
            Is.True);
        Assert.That(reclaimedSeat, Is.EqualTo(2));
        Assert.That(rejectReason, Is.EqualTo(SeatReconnectRejectReason.None));

        // 主动离开吊销令牌后，席位 2 恢复为可普通接入的空位。
        Assert.That(authority.DetachRemotePeer(40, out _, voluntaryLeave: true), Is.True);
        Assert.That(authority.TryAttachRemotePeerToSeat(50, targetSeat: 2), Is.True);
    }

    /// <summary>
    ///     验证 <see cref="IHostSeatAuthority.RevokeReconnectToken" /> 可显式吊销指定席位重连令牌、
    ///     阻止旧令牌重连并释放对局中离线席位供普通接入，且对主机席位与不存在令牌具备幂等保护。
    /// </summary>
    [Test]
    public void RevokeReconnectToken_ShouldInvalidateTokenAndAllowSeatReattachment()
    {
        var authority = new HostSeatAuthority(
            new HostSeatAuthorityOptions
            {
                MaxSeats = 3,
                MaxSupportedSeats = 3,
                ReconnectTokenFactory = seat => string.Create(CultureInfo.InvariantCulture, $"revoke-tok-{seat}"),
            });

        Assert.That(authority.TryAttachRemotePeer(10, out var seat2), Is.True);
        Assert.That(seat2, Is.EqualTo(2));
        authority.BeginMatch(activeSeatCount: 3);

        Assert.Multiple(() =>
        {
            Assert.That(authority.RevokeReconnectToken(0), Is.False);
            Assert.That(authority.RevokeReconnectToken(NetworkingConstants.HostSeat), Is.False);
            Assert.That(authority.RevokeReconnectToken(3), Is.False);
        });

        Assert.That(authority.DetachRemotePeer(10, out _, voluntaryLeave: false), Is.True);
        Assert.That(authority.TryAttachRemotePeerToSeat(20, targetSeat: 2), Is.False);

        Assert.Multiple(() =>
        {
            Assert.That(authority.RevokeReconnectToken(2), Is.True);
            Assert.That(authority.RevokeReconnectToken(2), Is.False);
            Assert.That(authority.GetReconnectToken(2), Is.Null);
            Assert.That(
                authority.TryReconnectRemotePeer(20, "revoke-tok-2", matchEnded: false, out _, out var reason),
                Is.False);
            Assert.That(reason, Is.EqualTo(SeatReconnectRejectReason.InvalidToken));
            Assert.That(authority.TryAttachRemotePeerToSeat(20, targetSeat: 2), Is.True);
        });
    }
}
