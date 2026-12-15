// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Loopback;
using NUnit.Framework;

namespace GFramework.Networking.Steam.Tests;

/// <summary>
///     验证 <see cref="SteamLaunchArguments" /> 与 <see cref="SteamPlatformLobbyExtensions.CreateAndPublishPublicLobbyAsync" />。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SteamLaunchAndPublishTests
{
    /// <summary>验证 +connect_lobby 与 loopback mock 启动参数解析。</summary>
    [Test]
    public void SteamLaunchArguments_Should_ParseLobbyAndMockFlags()
    {
        var parsed = SteamLaunchArguments.Parse(
        [
            "--other",
            "+connect_lobby",
            "109775240999999999",
            "--steam-mock-user",
            "Commander",
            "--steam-mock-steam-id",
            "76561198000000042",
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(parsed.ConnectLobbyId, Is.EqualTo(109775240999999999UL));
            Assert.That(parsed.UseLoopbackMock, Is.True);
            Assert.That(parsed.MockPersonaName, Is.EqualTo("Commander"));
            Assert.That(parsed.MockSteamId, Is.EqualTo(76561198000000042UL));
        });
    }

    /// <summary>验证两阶段公开大厅辅助方法在元数据写齐后再对公开列表可见。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task CreateAndPublishPublicLobbyAsync_Should_PopulateMetadataAndPublish()
    {
        var root = Path.Combine(Path.GetTempPath(), $"gframework-steam-v3-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            using var platform = new LoopbackSteamPlatform(new LoopbackSteamOptions
            {
                MockDirectory = root,
                LocalSteamId = 76561198000000101UL,
                PersonaName = "HostPlayer",
            });
            platform.Initialize();

            var created = await platform.CreateAndPublishPublicLobbyAsync(
                maxMembers: 4,
                metadata: new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["protocol"] = "3",
                    ["mode"] = "coop",
                }).ConfigureAwait(false);

            using var browser = new LoopbackSteamPlatform(new LoopbackSteamOptions
            {
                MockDirectory = root,
                LocalSteamId = 76561198000000202UL,
                PersonaName = "ClientPlayer",
            });
            browser.Initialize();

            var listed = await browser.RequestPublicLobbiesAsync().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(created.Success, Is.True);
                Assert.That(created.Lobby, Is.Not.Null);
                Assert.That(created.Lobby!.Metadata["protocol"], Is.EqualTo("3"));
                Assert.That(created.Lobby.Metadata["mode"], Is.EqualTo("coop"));
                Assert.That(listed.Success, Is.True);
                Assert.That(listed.Lobbies.Any(l => l.LobbyId == created.Lobby.LobbyId && string.Equals(l.Metadata["mode"], "coop", StringComparison.Ordinal)), Is.True);
            });
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    /// <summary>验证两阶段公开大厅在元数据非法时拒绝创建且不会发布残缺公开房间。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task CreateAndPublishPublicLobbyAsync_Should_FailWithoutPublishingWhenMetadataIsInvalid()
    {
        var root = Path.Combine(Path.GetTempPath(), $"gframework-steam-v3-invalid-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            using var platform = new LoopbackSteamPlatform(new LoopbackSteamOptions
            {
                MockDirectory = root,
                LocalSteamId = 76561198000000303UL,
                PersonaName = "HostInvalid",
            });
            platform.Initialize();

            var created = await platform.CreateAndPublishPublicLobbyAsync(
                maxMembers: 4,
                metadata: new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [new string('k', 300)] = "oversized-key",
                }).ConfigureAwait(false);

            using var browser = new LoopbackSteamPlatform(new LoopbackSteamOptions
            {
                MockDirectory = root,
                LocalSteamId = 76561198000000404UL,
                PersonaName = "ClientBrowser",
            });
            browser.Initialize();

            var listed = await browser.RequestPublicLobbiesAsync().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(created.Success, Is.False);
                Assert.That(created.Lobby, Is.Null);
                Assert.That(listed.Success, Is.True);
                Assert.That(listed.Lobbies, Is.Empty);
            });
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
