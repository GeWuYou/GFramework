// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Codec;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Loopback;
using GFramework.Networking.Steam.Transport;
using NUnit.Framework;

namespace GFramework.Networking.Steam.Tests.Loopback;

/// <summary>
///     验证 <see cref="LoopbackSteamPlatform" /> 与 <see cref="LoopbackSteamSocketsBackend" /> 的端到端大厅发现、
///     好友邀请、TCP 回环传输与断线重连闭环。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class LoopbackSteamPlatformTests
{
    private static readonly IPacketCodec<string> Utf8Codec = new DelegatePacketCodec<string>(
        value => Encoding.UTF8.GetBytes(value),
        TryDecodeUtf8);

    private static bool TryDecodeUtf8(
        ReadOnlySpan<byte> payload,
        [NotNullWhen(true)] out string? envelope,
        out string? error)
    {
        envelope = Encoding.UTF8.GetString(payload);
        error = null;
        return true;
    }

    [Test]
    public async Task PublicLobbyDiscoveryAndInvitesShouldRespectVisibilityAndFilters()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-lobby-test-").FullName;
        try
        {
            using var hostPlatform = CreatePlatform(mockDir, 76561199000000101UL, "HostAlpha");
            using var clientPlatform = CreatePlatform(mockDir, 76561199000000102UL, "GuestBeta");

            var metadata = new Dictionary<string, string>(StringComparer.Ordinal) { ["game"] = "sample_td", ["proto"] = "4" };
            var created = await hostPlatform.CreateLobbyAsync(2, SteamLobbyVisibility.FriendsOnly, metadata);
            Assert.That(created.Success, Is.True);

            var query = new SteamLobbyQueryOptions { StringFilters = metadata };
            var hiddenList = await clientPlatform.RequestPublicLobbiesAsync(query);
            Assert.That(hiddenList.Success, Is.True);
            Assert.That(hiddenList.Lobbies, Is.Empty);

            var lobbyId = created.Lobby!.LobbyId;
            hostPlatform.SetLobbyVisibility(lobbyId, SteamLobbyVisibility.Public);
            hostPlatform.SetLobbyMemberLimit(lobbyId, 3);
            hostPlatform.UpdateLobbyMetadata(lobbyId, new Dictionary<string, string>(StringComparer.Ordinal) { ["map"] = "sector_01" });

            var publicList = await clientPlatform.RequestPublicLobbiesAsync(query);
            Assert.That(publicList.Success, Is.True);
            Assert.That(publicList.Lobbies.Count, Is.EqualTo(1));
            Assert.That(publicList.Lobbies[0].LobbyId, Is.EqualTo(lobbyId));
            Assert.That(publicList.Lobbies[0].MaxMembers, Is.EqualTo(3));
            Assert.That(publicList.Lobbies[0].Metadata["map"], Is.EqualTo("sector_01"));

            ulong invitedLobby = 0;
            clientPlatform.LobbyJoinRequested += (_, args) => invitedLobby = args.LobbyId;
            hostPlatform.SendMockInvite(lobbyId, clientPlatform.LocalSteamId);
            clientPlatform.RunCallbacks();
            Assert.That(invitedLobby, Is.EqualTo(lobbyId));
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    [Test]
    public void RichPresenceAchievementsAndOverlaySimulationShouldRecordState()
    {
        using var platform = CreatePlatform(mockDir: null, 76561199000000109UL, "SoloTester");
        Assert.That(platform.IsMockMode, Is.True);
        Assert.That(platform.DiagnosticsMode, Is.EqualTo("mock"));

        platform.SetRichPresenceStatus("in_lobby", "sector_01");
        Assert.That(platform.RichPresence["status"], Is.EqualTo("in_lobby: sector_01"));

        platform.UnlockAchievement("ACH_FIRST_WIN");
        platform.SyncUnlockedAchievements(["ACH_SECOND_WIN"]);
        Assert.That(platform.SyncedAchievements, Does.Contain("ACH_FIRST_WIN"));
        Assert.That(platform.SyncedAchievements, Does.Contain("ACH_SECOND_WIN"));

        bool? overlayState = null;
        platform.OverlayActivated += (_, args) => overlayState = args.IsActive;
        platform.SimulateOverlayActivated(active: true);
        Assert.That(overlayState, Is.True);
    }

    [Test]
    public async Task TcpLoopbackTransportShouldConnectExchangeMessagesAndReconnect()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-tcp-test-").FullName;
        try
        {
            using var hostPlatform = CreatePlatform(mockDir, 76561199000000201UL, "TcpHost");
            using var clientPlatform = CreatePlatform(mockDir, 76561199000000202UL, "TcpGuest");

            var created = await hostPlatform.CreateLobbyAsync(2, SteamLobbyVisibility.Public);
            var lobbyId = created.Lobby!.LobbyId;
            var joined = await clientPlatform.JoinLobbyAsync(lobbyId);
            Assert.That(joined.Success, Is.True);

            using var hostTransport = hostPlatform.CreateHostTransport(Utf8Codec, lobbyId, maxClients: 2);
            using var clientTransport = clientPlatform.CreateClientTransport(Utf8Codec, lobbyId, hostPlatform.LocalSteamId);

            var hostReceived = new List<string>();
            var clientReceived = new List<string>();
            hostTransport.MessageReceived += (_, args) => hostReceived.Add(args.Envelope);
            clientTransport.MessageReceived += (_, args) => clientReceived.Add(args.Envelope);

            WaitUntil(() => PollBoth(hostTransport, clientTransport) && hostTransport.IsConnected && clientTransport.IsConnected,
                "Loopback host and client did not connect.");

            clientTransport.Send("ping-from-guest");
            hostTransport.Send("pong-from-host");
            WaitUntil(() => PollBoth(hostTransport, clientTransport) && hostReceived.Contains("ping-from-guest") && clientReceived.Contains("pong-from-host"),
                "Loopback host and client did not exchange messages.");

            // Close() 仅断开套接字并保留大厅归属，随后 TryReconnect() 可重新连回主机。
            clientTransport.Close();
            Assert.That(clientPlatform.ActiveLobbyId, Is.EqualTo(lobbyId));
            WaitUntil(() => { hostTransport.Poll(0.016); return !hostTransport.IsConnected; }, "Host did not observe disconnect.");

            Assert.That(clientTransport.TryReconnect(), Is.True);
            WaitUntil(() => PollBoth(hostTransport, clientTransport) && hostTransport.IsConnected && clientTransport.IsConnected,
                "Loopback client failed to reconnect.");

            clientTransport.Send("reconnected-ok");
            WaitUntil(() => PollBoth(hostTransport, clientTransport) && hostReceived.Contains("reconnected-ok"),
                "Host did not receive message after reconnect.");

            clientTransport.Dispose();
            Assert.That(clientPlatform.ActiveLobbyId, Is.EqualTo(0UL));
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    [Test]
    public async Task SameProcessHostsShouldAllocateDistinctLobbiesAndDisposeShouldCleanUpMembers()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-multi-host-test-").FullName;
        try
        {
            using var hostA = CreatePlatform(mockDir, 76561199000000301UL, "HostA");
            using var hostB = CreatePlatform(mockDir, 76561199000000302UL, "HostB");
            using var browser = CreatePlatform(mockDir, 76561199000000303UL, "Browser");

            var lobbyA = await hostA.CreateLobbyAsync(2, SteamLobbyVisibility.Public);
            var lobbyB = await hostB.CreateLobbyAsync(2, SteamLobbyVisibility.Public);
            Assert.That(lobbyA.Success, Is.True);
            Assert.That(lobbyB.Success, Is.True);
            Assert.That(lobbyA.Lobby!.LobbyId, Is.Not.EqualTo(lobbyB.Lobby!.LobbyId));

            var both = await browser.RequestPublicLobbiesAsync();
            Assert.That(both.Lobbies.Count, Is.EqualTo(2));

            // 客机加入后直接 Dispose 应释放成员槽位，使其他客机仍可加入。
            var guestA = CreatePlatform(mockDir, 76561199000000304UL, "GuestA");
            var joinFirst = await guestA.JoinLobbyAsync(lobbyA.Lobby.LobbyId);
            Assert.That(joinFirst.Success, Is.True);
            guestA.Dispose();

            using var guestB = CreatePlatform(mockDir, 76561199000000305UL, "GuestB");
            var joinSecond = await guestB.JoinLobbyAsync(lobbyA.Lobby.LobbyId);
            Assert.That(joinSecond.Success, Is.True);
            Assert.That(joinSecond.Lobby!.MemberCount, Is.EqualTo(2));

            // 房主 Dispose 应删除大厅文件，公开列表不再返回该房间。
            hostA.Dispose();
            var remaining = await browser.RequestPublicLobbiesAsync();
            Assert.That(remaining.Lobbies.Count, Is.EqualTo(1));
            Assert.That(remaining.Lobbies[0].LobbyId, Is.EqualTo(lobbyB.Lobby.LobbyId));
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    [Test]
    public async Task ConcurrentJoinsShouldRespectMaxMembersWithoutOverwritingMembers()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-lock-test-").FullName;
        try
        {
            using var host = CreatePlatform(mockDir, 76561199000000401UL, "LockHost");
            using var guest1 = CreatePlatform(mockDir, 76561199000000402UL, "LockGuest1");
            using var guest2 = CreatePlatform(mockDir, 76561199000000403UL, "LockGuest2");

            var created = await host.CreateLobbyAsync(2, SteamLobbyVisibility.Public);
            var lobbyId = created.Lobby!.LobbyId;

            var tasks = new[]
            {
                Task.Run(() => guest1.JoinLobbyAsync(lobbyId)),
                Task.Run(() => guest2.JoinLobbyAsync(lobbyId)),
            };
            var results = await Task.WhenAll(tasks);

            var succeeded = (results[0].Success ? 1 : 0) + (results[1].Success ? 1 : 0);
            Assert.That(succeeded, Is.EqualTo(1));
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    [Test]
    public async Task PublicLobbyQueryShouldPreserveRemoteCapacityAndHonorMaxResults()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-capacity-test-").FullName;
        try
        {
            using var hostA = CreatePlatform(mockDir, 76561199000000501UL, "LargeHostA", maxLobbyMembers: 8);
            using var hostB = CreatePlatform(mockDir, 76561199000000502UL, "LargeHostB", maxLobbyMembers: 8);
            using var browser = CreatePlatform(mockDir, 76561199000000503UL, "SmallBrowser", maxLobbyMembers: 2);

            var lobbyA = await hostA.CreateLobbyAsync(6, SteamLobbyVisibility.Public);
            var lobbyB = await hostB.CreateLobbyAsync(6, SteamLobbyVisibility.Public);
            Assert.That(lobbyA.Success, Is.True);
            Assert.That(lobbyB.Success, Is.True);

            var filtered = await browser.RequestPublicLobbiesAsync(new SteamLobbyQueryOptions
            {
                MinimumAvailableSlots = 2,
                MaxResults = 10,
            });
            Assert.That(filtered.Success, Is.True);
            Assert.That(filtered.Lobbies.Count, Is.EqualTo(2));
            Assert.That(filtered.Lobbies[0].MaxMembers, Is.EqualTo(6));

            var truncated = await browser.RequestPublicLobbiesAsync(new SteamLobbyQueryOptions
            {
                MinimumAvailableSlots = 2,
                MaxResults = 1,
            });
            Assert.That(truncated.Success, Is.True);
            Assert.That(truncated.Lobbies.Count, Is.EqualTo(1));
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    [Test]
    public async Task PreCancelledTokenShouldFailWithoutMutatingActiveLobbyState()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-cancel-test-").FullName;
        try
        {
            using var host = CreatePlatform(mockDir, 76561199000000601UL, "CancelHost");
            using var browser = CreatePlatform(mockDir, 76561199000000602UL, "CancelBrowser");

            var created = await host.CreateLobbyAsync(2, SteamLobbyVisibility.Public);
            Assert.That(created.Success, Is.True);
            var activeLobbyId = created.Lobby!.LobbyId;

            using var cancelledCts = new CancellationTokenSource();
            await cancelledCts.CancelAsync();

            var cancelledCreate = await host.CreateLobbyAsync(2, SteamLobbyVisibility.Public, cancellationToken: cancelledCts.Token);
            var cancelledJoin = await host.JoinLobbyAsync(activeLobbyId + 1, cancelledCts.Token);
            var cancelledList = await browser.RequestPublicLobbiesAsync(cancellationToken: cancelledCts.Token);

            Assert.That(cancelledCreate.Success, Is.False);
            Assert.That(cancelledJoin.Success, Is.False);
            Assert.That(cancelledList.Success, Is.False);
            Assert.That(host.ActiveLobbyId, Is.EqualTo(activeLobbyId));

            var stillDiscoverable = await browser.RequestPublicLobbiesAsync(cancellationToken: CancellationToken.None);
            Assert.That(stillDiscoverable.Lobbies.Count, Is.EqualTo(1));
            Assert.That(stillDiscoverable.Lobbies[0].LobbyId, Is.EqualTo(activeLobbyId));
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    [Test]
    public async Task ShutdownShouldDisposeActiveTransportsAndOldTransportShouldPreserveReplacementRoute()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-route-owner-test-").FullName;
        try
        {
            using var hostPlatform = CreatePlatform(mockDir, 76561199000000701UL, "RouteHost");
            using var clientPlatform = CreatePlatform(mockDir, 76561199000000702UL, "RouteGuest");

            var created = await hostPlatform.CreateLobbyAsync(2, SteamLobbyVisibility.Public);
            var lobbyId = created.Lobby!.LobbyId;

            var oldTransport = hostPlatform.CreateHostTransport(Utf8Codec, lobbyId, maxClients: 2);
            var newTransport = hostPlatform.CreateHostTransport(Utf8Codec, lobbyId, maxClients: 2);

            // 释放旧传输不得误删新传输发布的同 SteamID 路由文件。
            oldTransport.Dispose();
            var routePath = LoopbackSteamPlatform.HostRoutePath(mockDir, hostPlatform.LocalSteamId);
            Assert.That(File.Exists(routePath), Is.True);

            using var clientTransport = clientPlatform.CreateClientTransport(Utf8Codec, lobbyId, hostPlatform.LocalSteamId);
            WaitUntil(
                () => PollBoth(newTransport, clientTransport) && newTransport.IsConnected && clientTransport.IsConnected,
                "Client failed to connect to replacement host transport.");

            // 平台 Shutdown 应主动释放托管传输并清理路由文件。
            hostPlatform.Shutdown();
            Assert.That(newTransport.ConnectionState, Is.EqualTo(PeerConnectionState.Disposed));
            Assert.That(File.Exists(routePath), Is.False);
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    /// <summary>
    ///     验证本机回环协调文件通过源码生成 <see cref="LoopbackSteamJsonContext" /> 原子写入与读取往返保持字段完整。
    /// </summary>
    [Test]
    public void SourceGeneratedLoopbackJsonContextShouldRoundTripAllCoordinationRecords()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-json-roundtrip-").FullName;
        try
        {
            var lobbyPath = Path.Combine(mockDir, "lobby.json");
            var lobby = new LoopbackSteamPlatform.MockLobbyRecord(
                109775240000000123UL,
                76561199000000901UL,
                Joinable: true,
                MaxMembers: 4,
                SteamLobbyVisibility.FriendsOnly,
                [76561199000000901UL, 76561199000000902UL],
                new Dictionary<string, string>(StringComparer.Ordinal) { ["mode"] = "coop", ["region"] = "ap" });
            LoopbackSteamPlatform.WriteJsonAtomic(lobbyPath, lobby, LoopbackSteamJsonContext.Default.MockLobbyRecord);
            var readLobby = LoopbackSteamPlatform.ReadJson(lobbyPath, LoopbackSteamJsonContext.Default.MockLobbyRecord);

            var invitePath = Path.Combine(mockDir, "invite.json");
            var invite = new LoopbackSteamPlatform.MockInviteRecord(lobby.LobbyId, lobby.HostSteamId, "nonce-42");
            LoopbackSteamPlatform.WriteJsonAtomic(invitePath, invite, LoopbackSteamJsonContext.Default.MockInviteRecord);
            var readInvite = LoopbackSteamPlatform.ReadJson(invitePath, LoopbackSteamJsonContext.Default.MockInviteRecord);

            var chatPath = Path.Combine(mockDir, "chat.json");
            var chatLog = new LoopbackSteamPlatform.MockLobbyChatLog(
                2,
                [
                    new LoopbackSteamPlatform.MockLobbyChatEntry(1, lobby.HostSteamId, "hello"),
                    new LoopbackSteamPlatform.MockLobbyChatEntry(2, 76561199000000902UL, "ready"),
                ]);
            LoopbackSteamPlatform.WriteJsonAtomic(chatPath, chatLog, LoopbackSteamJsonContext.Default.MockLobbyChatLog);
            var readChat = LoopbackSteamPlatform.ReadJson(chatPath, LoopbackSteamJsonContext.Default.MockLobbyChatLog);

            var routePath = Path.Combine(mockDir, "route.json");
            var route = new LoopbackSteamSocketsBackend.LoopbackHostRouteRecord(lobby.HostSteamId, 47015, "owner-token");
            LoopbackSteamPlatform.WriteJsonAtomic(routePath, route, LoopbackSteamJsonContext.Default.LoopbackHostRouteRecord);
            var readRoute = LoopbackSteamPlatform.ReadJson(routePath, LoopbackSteamJsonContext.Default.LoopbackHostRouteRecord);

            Assert.Multiple(() =>
            {
                Assert.That(readLobby, Is.Not.Null);
                Assert.That(readLobby!.LobbyId, Is.EqualTo(lobby.LobbyId));
                Assert.That(readLobby.Visibility, Is.EqualTo(SteamLobbyVisibility.FriendsOnly));
                Assert.That(readLobby.Members, Is.EqualTo(lobby.Members));
                Assert.That(readLobby.Metadata, Is.EqualTo(lobby.Metadata));
                Assert.That(readInvite, Is.EqualTo(invite));
                Assert.That(readChat!.NextChatId, Is.EqualTo(2));
                Assert.That(readChat.Entries, Is.EqualTo(chatLog.Entries));
                Assert.That(readRoute, Is.EqualTo(route));
            });
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    private static LoopbackSteamPlatform CreatePlatform(
        string? mockDir,
        ulong steamId,
        string name,
        int maxLobbyMembers = 4)
    {
        var platform = new LoopbackSteamPlatform(new LoopbackSteamOptions
        {
            MockDirectory = mockDir,
            LocalSteamId = steamId,
            PersonaName = name,
            PlatformOptions = new SteamPlatformOptions { MaxLobbyMembers = maxLobbyMembers },
        });
        platform.Initialize();
        return platform;
    }

    private static bool PollBoth(SteamPeerTransport<string> host, SteamPeerTransport<string> client)
    {
        host.Poll(0.016);
        client.Poll(0.016);
        return true;
    }

    private static void TryDeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private static void WaitUntil(Func<bool> predicate, string failureMessage)
    {
        var stopwatch = Stopwatch.StartNew();
        while (!predicate())
        {
            if (stopwatch.Elapsed > TimeSpan.FromSeconds(5))
            {
                Assert.Fail(failureMessage);
            }

            Thread.Sleep(10);
        }
    }
}
