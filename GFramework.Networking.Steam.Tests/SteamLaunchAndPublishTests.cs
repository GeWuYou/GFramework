// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Networking.Steam.Lobby;
using NUnit.Framework;

namespace GFramework.Networking.Steam.Tests;

/// <summary>
///     验证 <see cref="SteamLaunchArguments" /> 的纯内存命令行参数解析契约。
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
}
