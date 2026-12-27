// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Loopback;
using GFramework.Networking.Steam.Storage;
using NUnit.Framework;

namespace GFramework.Networking.Steam.Tests.Loopback;

/// <summary>
///     验证 <see cref="LoopbackSteamPlatform" /> 对私有大厅、大厅成员变更与实时聊天事件、
///     读侧统计与成就接口、云存储以及非破坏性 Rich Presence 的端到端回环行为。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class LoopbackSteamExtendedCapabilitiesTests
{
    /// <summary>验证私有大厅对公开检索不可见但可通过大厅 ID 加入，并端到端触发成员变更与聊天消息事件。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task PrivateLobby_MemberStateEvents_AndLobbyChat_ShouldWorkEndToEnd()
    {
        var mockDir = Path.Combine(Path.GetTempPath(), "gf-steam-ext-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(mockDir);
        try
        {
            using var host = CreateLoopbackPeer(mockDir, 76561199000020001UL);
            using var guest = CreateLoopbackPeer(mockDir, 76561199000020002UL);

            var hostMemberEvents = new List<SteamLobbyMemberStateChangedEventArgs>();
            var guestChatEvents = new List<SteamLobbyChatMessageEventArgs>();
            host.LobbyMemberStateChanged += (_, args) => hostMemberEvents.Add(args);
            guest.LobbyChatMessageReceived += (_, args) => guestChatEvents.Add(args);

            var created = await host.CreateLobbyAsync(4, SteamLobbyVisibility.Private).ConfigureAwait(false);
            var lobbyId = created.Lobby!.LobbyId;
            var publicList = await guest.RequestPublicLobbiesAsync().ConfigureAwait(false);
            var joined = await guest.JoinLobbyAsync(lobbyId).ConfigureAwait(false);
            host.RunCallbacks();

            var sentOk = await host.SendLobbyChatMessageAsync(lobbyId, "Ready for match!").ConfigureAwait(false);
            var sentEmpty = await host.SendLobbyChatMessageAsync(lobbyId, string.Empty).ConfigureAwait(false);
            guest.RunCallbacks();

            guest.LeaveLobby(lobbyId);
            host.RunCallbacks();

            Assert.Multiple(() =>
            {
                Assert.That(created.Success, Is.True);
                Assert.That(publicList.Lobbies, Is.Empty);
                Assert.That(joined.Success, Is.True);
                Assert.That(sentOk, Is.True);
                Assert.That(sentEmpty, Is.False);
                Assert.That(guestChatEvents, Has.Count.EqualTo(1));
                Assert.That(guestChatEvents[0].SenderSteamId, Is.EqualTo(host.LocalSteamId));
                Assert.That(guestChatEvents[0].Message, Is.EqualTo("Ready for match!"));
                Assert.That(hostMemberEvents, Has.Count.EqualTo(2));
                Assert.That(hostMemberEvents[0].MemberSteamId, Is.EqualTo(guest.LocalSteamId));
                Assert.That(hostMemberEvents[0].StateChange, Is.EqualTo(SteamLobbyMemberStateChange.Entered));
                Assert.That(hostMemberEvents[1].MemberSteamId, Is.EqualTo(guest.LocalSteamId));
                Assert.That(hostMemberEvents[1].StateChange, Is.EqualTo(SteamLobbyMemberStateChange.Left));
            });
        }
        finally
        {
            Directory.Delete(mockDir, recursive: true);
        }
    }

    private static LoopbackSteamPlatform CreateLoopbackPeer(string mockDir, ulong steamId)
    {
        var peer = new LoopbackSteamPlatform(new LoopbackSteamOptions
        {
            MockDirectory = mockDir,
            LocalSteamId = steamId,
        });
        peer.Initialize();
        return peer;
    }

    /// <summary>验证回环平台支持读侧统计与成就操作、成就进度上报、云存储访问以及退房时保留 steam_display。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task StatsAchievementsReadSide_CloudStorage_AndRichPresencePreservation_ShouldSucceed()
    {
        using var platform = new LoopbackSteamPlatform();
        platform.Initialize();

        platform.SetStat("STAT_KILLS", 42);
        platform.SetStat("STAT_ACCURACY", 0.875f);
        platform.UnlockAchievement("ACH_FIRST_WIN");
        var progressValid = platform.IndicateAchievementProgress("ACH_VETERAN", 5, 10);
        var progressInvalid = platform.IndicateAchievementProgress("ACH_VETERAN", 11, 10);

        var gotInt = platform.TryGetStat("STAT_KILLS", out int kills);
        var gotFloat = platform.TryGetStat("STAT_ACCURACY", out float accuracy);
        var gotMissing = platform.TryGetStat("STAT_MISSING", out int _);
        var gotAchBefore = platform.GetAchievement("ACH_FIRST_WIN", out var achievedBefore);
        var cleared = platform.ClearAchievement("ACH_FIRST_WIN");
        var gotAchAfter = platform.GetAchievement("ACH_FIRST_WIN", out var achievedAfter);

        var cloud = new SteamCloudStorage(platform.RemoteStorage);
        await cloud.WriteAsync("settings.txt", "volume=80").ConfigureAwait(false);
        var cloudRead = await cloud.ReadAsync<string>("settings.txt").ConfigureAwait(false);

        platform.SetRichPresenceDisplay("#Status_Lobby", new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["mode"] = "Coop",
        });
        var lobby = await platform.CreateLobbyAsync(2, SteamLobbyVisibility.Private).ConfigureAwait(false);
        platform.LeaveLobby(lobby.Lobby!.LobbyId);

        Assert.Multiple(() =>
        {
            Assert.That(gotInt, Is.True);
            Assert.That(kills, Is.EqualTo(42));
            Assert.That(gotFloat, Is.True);
            Assert.That(accuracy, Is.EqualTo(0.875f).Within(1e-5f));
            Assert.That(gotMissing, Is.False);
            Assert.That(gotAchBefore, Is.True);
            Assert.That(achievedBefore, Is.True);
            Assert.That(cleared, Is.True);
            Assert.That(gotAchAfter, Is.True);
            Assert.That(achievedAfter, Is.False);
            Assert.That(progressValid, Is.True);
            Assert.That(progressInvalid, Is.False);
            Assert.That(platform.AchievementProgress["ACH_VETERAN"], Is.EqualTo(new SteamAchievementProgress(5, 10)));
            Assert.That(cloudRead, Is.EqualTo("volume=80"));
            Assert.That(platform.RichPresence.ContainsKey("connect"), Is.False);
            Assert.That(platform.RichPresence["steam_display"], Is.EqualTo("#Status_Lobby"));
            Assert.That(platform.RichPresence["mode"], Is.EqualTo("Coop"));
        });
    }
}
