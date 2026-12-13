// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Core.Abstractions.Localization;
using GFramework.Networking.Steam.Lobby;
using NUnit.Framework;

namespace GFramework.Networking.Steam.Tests.Lobby;

/// <summary>
///     验证 <see cref="SteamEndpointAddress" /> 与 <see cref="SteamPlatformOptions" /> 的解析与失败文案映射契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SteamEndpointAddressTests
{
    [Test]
    public void FormatAndParseHostAddressShouldRoundTripValidSteamIds()
    {
        const ulong steamId = 76561198123456789UL;
        var formatted = SteamEndpointAddress.FormatHostAddress(steamId);
        Assert.That(formatted, Is.EqualTo("steam:76561198123456789"));

        Assert.That(SteamEndpointAddress.TryParseHostAddress(formatted, out var parsed), Is.True);
        Assert.That(parsed, Is.EqualTo(steamId));

        Assert.That(SteamEndpointAddress.TryParseHostAddress("  STEAM:76561198123456789  ", out var upperParsed), Is.True);
        Assert.That(upperParsed, Is.EqualTo(steamId));

        Assert.That(SteamEndpointAddress.TryParseHostAddress("steam:0", out _), Is.False);
        Assert.That(SteamEndpointAddress.TryParseHostAddress("127.0.0.1", out _), Is.False);
        Assert.Throws<ArgumentOutOfRangeException>(() => SteamEndpointAddress.FormatHostAddress(0));
    }

    [TestCase("109775241234567890", 109775241234567890UL)]
    [TestCase("steam:109775241234567890", 109775241234567890UL)]
    [TestCase("lobby:109775241234567890", 109775241234567890UL)]
    [TestCase("#109775241234567890", 109775241234567890UL)]
    [TestCase("  # 109775241234567890  ", 109775241234567890UL)]
    public void TryParseLobbyIdShouldAcceptRawAndPrefixedRoomCodes(string rawCode, ulong expectedLobbyId)
    {
        Assert.That(SteamEndpointAddress.TryParseLobbyId(rawCode, out var actual), Is.True);
        Assert.That(actual, Is.EqualTo(expectedLobbyId));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("0")]
    [TestCase("steam:abc")]
    [TestCase("lobby:0")]
    public void TryParseLobbyIdShouldRejectInvalidRoomCodes(string? rawCode)
    {
        Assert.That(SteamEndpointAddress.TryParseLobbyId(rawCode, out var actual), Is.False);
        Assert.That(actual, Is.EqualTo(0UL));
    }

    [TestCase("+connect_lobby 109775241234567890", 109775241234567890UL)]
    [TestCase("+connect_lobby=109775241234567890", 109775241234567890UL)]
    [TestCase("  --other +connect_lobby \"109775241234567890\" ", 109775241234567890UL)]
    public void TryParseConnectStringShouldExtractLobbyId(string connectString, ulong expectedLobbyId)
    {
        Assert.That(SteamEndpointAddress.TryParseConnectString(connectString, out var actual), Is.True);
        Assert.That(actual, Is.EqualTo(expectedLobbyId));
    }

    [Test]
    public void TryParseConnectLobbyArgsShouldHandleSeparateAndInlineTokens()
    {
        Assert.That(
            SteamEndpointAddress.TryParseConnectLobbyArgs(["--headless", "+connect_lobby", "109775240000000042"], out var separateId),
            Is.True);
        Assert.That(separateId, Is.EqualTo(109775240000000042UL));

        Assert.That(
            SteamEndpointAddress.TryParseConnectLobbyArgs(["+connect_lobby=109775240000000099"], out var inlineId),
            Is.True);
        Assert.That(inlineId, Is.EqualTo(109775240000000099UL));

        Assert.That(SteamEndpointAddress.TryParseConnectLobbyArgs(["+connect_lobby", "0"], out _), Is.False);
        Assert.That(SteamEndpointAddress.TryParseConnectLobbyArgs(args: null, out _), Is.False);
    }

    [Test]
    public void ResolveInitFailureNoticeShouldDistinguishVersionMismatchFromOffline()
    {
        var options = new SteamPlatformOptions
        {
            UnavailableNoticeKey = "test.unavailable",
            VersionMismatchNoticeKey = "test.version_mismatch",
            VersionMismatchGenericNoticeKey = "test.version_mismatch_generic",
        };

        Assert.That(
            options.ResolveInitFailureNotice(SteamInitFailureKind.VersionMismatch, "  No SteamUtils011  "),
            Is.EqualTo(LocalizedMessage.Of("test.version_mismatch", "No SteamUtils011")));

        Assert.That(
            options.ResolveInitFailureNotice(SteamInitFailureKind.VersionMismatch, "   "),
            Is.EqualTo(LocalizedMessage.Of("test.version_mismatch_generic")));

        Assert.That(
            options.ResolveInitFailureNotice(SteamInitFailureKind.NotRunning, "Steam not running"),
            Is.EqualTo(LocalizedMessage.Of("test.unavailable")));

        Assert.That(
            options.ResolveInitFailureNotice(SteamInitFailureKind.NativeLoadFailed, "Missing DLL"),
            Is.EqualTo(LocalizedMessage.Of("test.unavailable")));
    }

    [Test]
    public void AreLobbyMetadataEntriesValidShouldEnforceSteamworksByteLimits()
    {
        Assert.That(SteamworksPlatform.AreLobbyMetadataEntriesValid(metadata: null), Is.True);
        Assert.That(
            SteamworksPlatform.AreLobbyMetadataEntriesValid(
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["game"] = "sample",
                    ["title"] = "房间标题",
                }),
            Is.True);

        var oversizedKey = new string('k', 256);
        Assert.That(
            SteamworksPlatform.AreLobbyMetadataEntriesValid(
                new Dictionary<string, string>(StringComparer.Ordinal) { [oversizedKey] = "ok" }),
            Is.False);

        var oversizedValue = new string('v', 8193);
        Assert.That(
            SteamworksPlatform.AreLobbyMetadataEntriesValid(
                new Dictionary<string, string>(StringComparer.Ordinal) { ["payload"] = oversizedValue }),
            Is.False);
    }

    [Test]
    public void LobbyQueryOptionsValidationShouldRejectInvalidBounds()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SteamLobbyQueryOptions.Validate(new SteamLobbyQueryOptions { MaxResults = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SteamLobbyQueryOptions.Validate(new SteamLobbyQueryOptions { MinimumAvailableSlots = -1 }));
    }
}
