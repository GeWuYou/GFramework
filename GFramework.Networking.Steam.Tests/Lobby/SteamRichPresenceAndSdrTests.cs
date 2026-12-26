// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Loopback;
using GFramework.Networking.Steam.Transport;
using NUnit.Framework;
using Steamworks;

namespace GFramework.Networking.Steam.Tests.Lobby;

/// <summary>
///     验证非破坏性 <see cref="SteamRichPresenceHelper" />、<see cref="SteamRelayNetworkHelper" />、
///     原生位掩码映射以及离线/空平台安全降级契约。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class SteamRichPresenceAndSdrTests
{
    /// <summary>验证 SteamRichPresenceHelper 更新与清理 steam_display 时绝不破坏 connect、status 或外部自定义键。</summary>
    [Test]
    public void SteamRichPresenceHelper_ShouldUpdateAndClearNonDestructively()
    {
        using var platform = new LoopbackSteamPlatform();
        platform.Initialize();
        platform.SetRichPresenceKey("connect", "+connect_lobby 12345");
        platform.SetRichPresenceStatus("Online", "Lobby");
        platform.SetRichPresenceKey("external_tag", "keep-me");

        var helper = new SteamRichPresenceHelper(platform);
        helper.SetDisplay("#Status_InMatch", new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["map"] = "Arena",
            ["score"] = "3-1",
        });

        Assert.Multiple(() =>
        {
            Assert.That(platform.RichPresence["steam_display"], Is.EqualTo("#Status_InMatch"));
            Assert.That(platform.RichPresence["map"], Is.EqualTo("Arena"));
            Assert.That(platform.RichPresence["score"], Is.EqualTo("3-1"));
            Assert.That(platform.RichPresence["connect"], Is.EqualTo("+connect_lobby 12345"));
            Assert.That(platform.RichPresence["status"], Is.EqualTo("Online: Lobby"));
            Assert.That(platform.RichPresence["external_tag"], Is.EqualTo("keep-me"));
        });

        // 切换模板时自动清理旧托管键 score，但保留 connect/status/external_tag。
        helper.SetDisplay("#Status_Menu", new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["screen"] = "Title",
        });

        Assert.Multiple(() =>
        {
            Assert.That(platform.RichPresence["steam_display"], Is.EqualTo("#Status_Menu"));
            Assert.That(platform.RichPresence["screen"], Is.EqualTo("Title"));
            Assert.That(platform.RichPresence.ContainsKey("map"), Is.False);
            Assert.That(platform.RichPresence.ContainsKey("score"), Is.False);
            Assert.That(platform.RichPresence["connect"], Is.EqualTo("+connect_lobby 12345"));
            Assert.That(platform.RichPresence["external_tag"], Is.EqualTo("keep-me"));
        });

        helper.ClearDisplay();
        Assert.Multiple(() =>
        {
            Assert.That(helper.CurrentDisplayToken, Is.Null);
            Assert.That(platform.RichPresence.ContainsKey("steam_display"), Is.False);
            Assert.That(platform.RichPresence.ContainsKey("screen"), Is.False);
            Assert.That(platform.RichPresence["connect"], Is.EqualTo("+connect_lobby 12345"));
            Assert.That(platform.RichPresence["status"], Is.EqualTo("Online: Lobby"));
            Assert.That(platform.RichPresence["external_tag"], Is.EqualTo("keep-me"));
            Assert.Throws<ArgumentException>(() => helper.SetToken("connect", "forbidden"));
            Assert.Throws<ArgumentException>(() => helper.SetToken("steam_display", "forbidden"));
        });
    }

    /// <summary>验证 SDR 就绪助手在就绪、终态失败与超时三种路径下的返回语义。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task WaitForRelayNetworkReadyAsync_ShouldHandleReadyTerminalFailureAndTimeout()
    {
        using var readyPlatform = new LoopbackSteamPlatform(new LoopbackSteamOptions
        {
            SimulatedRelayAvailability = SteamRelayNetworkAvailability.NeverTried,
        });
        readyPlatform.Initialize();

        var readyStatus = await readyPlatform.WaitForRelayNetworkReadyAsync(
            TimeSpan.FromMilliseconds(200),
            TimeSpan.FromMilliseconds(10)).ConfigureAwait(false);

        using var failedPlatform = new LoopbackSteamPlatform(new LoopbackSteamOptions
        {
            SimulatedRelayAvailability = SteamRelayNetworkAvailability.Failed,
        });
        failedPlatform.Initialize();
        var failedStatus = await failedPlatform.WaitForRelayNetworkReadyAsync(
            TimeSpan.FromMilliseconds(200),
            TimeSpan.FromMilliseconds(10)).ConfigureAwait(false);

        using var waitingPlatform = new LoopbackSteamPlatform(new LoopbackSteamOptions
        {
            SimulatedRelayAvailability = SteamRelayNetworkAvailability.Attempting,
        });
        waitingPlatform.Initialize();
        var timedOutStatus = await waitingPlatform.WaitForRelayNetworkReadyAsync(
            TimeSpan.FromMilliseconds(35),
            TimeSpan.FromMilliseconds(10)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(readyPlatform.RelayAccessRequested, Is.True);
            Assert.That(readyStatus.IsReady, Is.True);
            Assert.That(failedStatus.IsTerminalFailure, Is.True);
            Assert.That(timedOutStatus.IsReady, Is.False);
            Assert.That(timedOutStatus.Availability, Is.EqualTo(SteamRelayNetworkAvailability.Attempting));
        });
    }

    /// <summary>验证原生枚举位掩码映射以及空平台和未初始化原生平台对全部新接口的安全降级。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task NativeMappings_AndNullOrUninitializedPlatforms_ShouldDegradeSafely()
    {
        var combinedFlags = (uint)(EChatMemberStateChange.k_EChatMemberStateChangeLeft
            | EChatMemberStateChange.k_EChatMemberStateChangeDisconnected);
        var mappedChange = SteamworksPlatform.MapMemberStateChange(combinedFlags);
        var mappedRelay = SteamworksPlatform.MapRelayAvailability(ESteamNetworkingAvailability.k_ESteamNetworkingAvailability_Current);

        using var nullPlatform = new NullSteamPlatform();
        using var uninitialized = new SteamworksPlatform();

        var nullChat = await nullPlatform.SendLobbyChatMessageAsync(123UL, "hi").ConfigureAwait(false);
        var uninitChat = await uninitialized.SendLobbyChatMessageAsync(123UL, "hi").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(mappedChange, Is.EqualTo(SteamLobbyMemberStateChange.Left | SteamLobbyMemberStateChange.Disconnected));
            Assert.That(mappedRelay, Is.EqualTo(SteamRelayNetworkAvailability.Current));

            Assert.That(nullPlatform.RemoteStorage.IsAvailable, Is.False);
            Assert.That(nullPlatform.TryGetStat("k", out int _), Is.False);
            Assert.That(nullPlatform.TryGetStat("k", out float _), Is.False);
            Assert.That(nullPlatform.GetAchievement("a", out _), Is.False);
            Assert.That(nullPlatform.ClearAchievement("a"), Is.False);
            Assert.That(nullPlatform.IndicateAchievementProgress("a", 1, 10), Is.False);
            Assert.That(nullPlatform.GetRelayNetworkStatus().IsTerminalFailure, Is.True);
            Assert.That(nullPlatform.SetRichPresenceKey("k", "v"), Is.False);
            Assert.That(nullChat, Is.False);

            Assert.That(uninitialized.RemoteStorage.IsAvailable, Is.False);
            Assert.That(uninitialized.TryGetStat("k", out int _), Is.False);
            Assert.That(uninitialized.TryGetStat("k", out float _), Is.False);
            Assert.That(uninitialized.GetAchievement("a", out _), Is.False);
            Assert.That(uninitialized.ClearAchievement("a"), Is.False);
            Assert.That(uninitialized.IndicateAchievementProgress("a", 1, 10), Is.False);
            Assert.That(uninitialized.GetRelayNetworkStatus().IsTerminalFailure, Is.True);
            Assert.That(uninitialized.SetRichPresenceKey("k", "v"), Is.False);
            Assert.That(uninitChat, Is.False);
        });
    }
}
