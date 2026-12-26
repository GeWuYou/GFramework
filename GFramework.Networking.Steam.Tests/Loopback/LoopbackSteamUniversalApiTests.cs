// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using System.Threading.Tasks;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Loopback;
using NUnit.Framework;

namespace GFramework.Networking.Steam.Tests.Loopback;

/// <summary>
///     验证 <see cref="ISteamPlatform" /> 新增通用接口（语言、大厅成员判定、DLC 订阅查询、商店页 Overlay、用户统计写入）
///     在 <see cref="LoopbackSteamPlatform" />、<see cref="NullSteamPlatform" /> 与未初始化 <see cref="SteamworksPlatform" /> 上的行为契约。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class LoopbackSteamUniversalApiTests
{
    /// <summary>验证回环平台支持语言、大厅成员判定、App 订阅、商店页 Overlay 与整数/浮点统计写入。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoopbackSteamPlatform_UniversalPlatformMethods_Should_BehaveDeterministically()
    {
        var mockDir = Path.Combine(Path.GetTempPath(), "gf-steam-uni-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(mockDir);
        try
        {
            using var host = new LoopbackSteamPlatform(new LoopbackSteamOptions
            {
                MockDirectory = mockDir,
                LocalSteamId = 76561199000010001UL,
                SimulatedGameLanguage = "schinese",
                SubscribedAppIds = [1001u, 2002u],
            });
            using var guest = new LoopbackSteamPlatform(new LoopbackSteamOptions
            {
                MockDirectory = mockDir,
                LocalSteamId = 76561199000010002UL,
            });

            host.Initialize();
            guest.Initialize();

            var created = await host.CreateLobbyAsync(4, SteamLobbyVisibility.Public).ConfigureAwait(false);
            var lobbyId = created.Lobby!.LobbyId;
            _ = await guest.JoinLobbyAsync(lobbyId).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(host.GetCurrentGameLanguage(), Is.EqualTo("schinese"));
                Assert.That(guest.GetCurrentGameLanguage(), Is.Null);
                Assert.That(host.IsLobbyMember(lobbyId, host.LocalSteamId), Is.True);
                Assert.That(host.IsLobbyMember(lobbyId, guest.LocalSteamId), Is.True);
                Assert.That(host.IsLobbyMember(lobbyId, 76561199000019999UL), Is.False);
                Assert.That(host.IsLobbyMember(999999UL, host.LocalSteamId), Is.Null);
                Assert.That(host.IsSubscribedApp(1001u), Is.True);
                Assert.That(host.IsSubscribedApp(9999u), Is.False);
                Assert.That(host.OpenStoreOverlay(1001u), Is.True);
                Assert.That(host.OpenStoreOverlay(0u), Is.False);
                Assert.That(host.OpenedStoreAppIds, Is.EqualTo((uint[])[1001u]));
                Assert.That(host.SetStat("STAT_WINS", 12), Is.True);
                Assert.That(host.SetStat("STAT_RATE", 0.75f), Is.True);
                Assert.That(host.SetStat("STAT_NAN", float.NaN), Is.False);
                Assert.That(host.IntStats["STAT_WINS"], Is.EqualTo(12));
                Assert.That(host.FloatStats["STAT_RATE"], Is.EqualTo(0.75f));
            });
        }
        finally
        {
            Directory.Delete(mockDir, recursive: true);
        }
    }

    /// <summary>验证空平台与未初始化原生平台安全降级并返回中性默认值。</summary>
    [Test]
    public void NullAndUninitializedPlatforms_UniversalPlatformMethods_Should_DegradeSafely()
    {
        using var nullPlatform = new NullSteamPlatform();
        using var uninitialized = new SteamworksPlatform();

        Assert.Multiple(() =>
        {
            Assert.That(nullPlatform.GetCurrentGameLanguage(), Is.Null);
            Assert.That(nullPlatform.IsLobbyMember(123UL, 456UL), Is.Null);
            Assert.That(nullPlatform.IsSubscribedApp(1001u), Is.False);
            Assert.That(nullPlatform.OpenStoreOverlay(1001u), Is.False);
            Assert.That(nullPlatform.SetStat("STAT_WINS", 1), Is.False);
            Assert.That(nullPlatform.SetStat("STAT_RATE", 1.0f), Is.False);

            Assert.That(uninitialized.GetCurrentGameLanguage(), Is.Null);
            Assert.That(uninitialized.IsLobbyMember(123UL, 456UL), Is.Null);
            Assert.That(uninitialized.IsSubscribedApp(1001u), Is.False);
            Assert.That(uninitialized.OpenStoreOverlay(1001u), Is.False);
            Assert.That(uninitialized.SetStat("STAT_WINS", 1), Is.False);
            Assert.That(uninitialized.SetStat("STAT_RATE", 1.0f), Is.False);
        });
    }
}
