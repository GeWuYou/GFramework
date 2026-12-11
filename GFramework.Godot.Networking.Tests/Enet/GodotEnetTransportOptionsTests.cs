// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using GFramework.Godot.Networking.Enet;
using GFramework.Networking.Codec;
using NUnit.Framework;

namespace GFramework.Godot.Networking.Tests.Enet;

/// <summary>
///     验证 <see cref="GodotEnetTransportOptions" /> 的参数边界校验。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotEnetTransportOptionsTests
{
    private static readonly DelegatePacketCodec<string> StringCodec = new(
        static value => Encoding.UTF8.GetBytes(value),
        DecodeUtf8String);

    private static bool DecodeUtf8String(
        ReadOnlySpan<byte> payload,
        [NotNullWhen(true)] out string? envelope,
        out string? error)
    {
        envelope = Encoding.UTF8.GetString(payload);
        error = null;
        return true;
    }

    [TestCase(0.0)]
    [TestCase(-1.0)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    public void InvalidConnectTimeoutThrows(double timeoutSeconds)
    {
        Assert.That(
            () => new GodotEnetPeerTransport<string>(
                StringCodec,
                new GodotEnetTransportOptions
                {
                    ConnectTimeoutSeconds = timeoutSeconds,
                }),
            Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void InvalidThresholdsChannelsAndClientLimitThrow()
    {
        Assert.That(
            () => new GodotEnetPeerTransport<string>(
                StringCodec,
                new GodotEnetTransportOptions
                {
                    ReliableUpgradeThresholdBytes = -1,
                }),
            Throws.TypeOf<ArgumentOutOfRangeException>());

        Assert.That(
            () => new GodotEnetPeerTransport<string>(
                StringCodec,
                new GodotEnetTransportOptions
                {
                    ChannelCount = 1,
                }),
            Throws.TypeOf<ArgumentOutOfRangeException>());

        Assert.That(
            () => new GodotEnetPeerTransport<string>(
                StringCodec,
                new GodotEnetTransportOptions
                {
                    ChannelCount = 2,
                    ReliableChannel = 2,
                }),
            Throws.TypeOf<ArgumentOutOfRangeException>());

        Assert.That(
            () => new GodotEnetPeerTransport<string>(
                StringCodec,
                new GodotEnetTransportOptions
                {
                    ChannelCount = 2,
                    UnreliableChannel = -1,
                }),
            Throws.TypeOf<ArgumentOutOfRangeException>());

        Assert.That(
            () => new GodotEnetPeerTransport<string>(
                StringCodec,
                new GodotEnetTransportOptions
                {
                    MaxSupportedClients = 0,
                }),
            Throws.TypeOf<ArgumentOutOfRangeException>());

        Assert.That(
            () => new GodotEnetPeerTransport<string>(
                StringCodec,
                new GodotEnetTransportOptions
                {
                    MaxPacketsPerPoll = -1,
                }),
            Throws.TypeOf<ArgumentOutOfRangeException>());
    }
}
