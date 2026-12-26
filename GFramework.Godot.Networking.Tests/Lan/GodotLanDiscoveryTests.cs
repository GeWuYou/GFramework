// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using GFramework.Godot.Networking.Lan;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Codec;
using NUnit.Framework;

namespace GFramework.Godot.Networking.Tests.Lan;

/// <summary>
///     验证 <see cref="LanAddressResolver" />、<see cref="LanDiscoveryOptions" /> 与 <see cref="GodotLanDiscovery{TBeacon}" />
///     的私网排序、广播节流、魔数过滤、房间去重、超时淘汰及禁用/失败降级语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotLanDiscoveryTests
{
    private sealed record TestBeacon(int Port, int Players, string Name);

    /// <summary>验证私网 IPv4 地址按 192.168 > 10/172.16-31 排序，并排除回环/链路本地/IPv6。</summary>
    [Test]
    public void LanAddressResolver_Should_PreferPrivateIpv4AndFallbackToLoopback()
    {
        var sorted = LanAddressResolver.SelectPreferredIpv4Addresses(
        [
            "::1",
            "fe80::1",
            "127.0.0.1",
            "169.254.10.2",
            "172.15.0.1",
            "172.20.4.5",
            "10.0.0.8",
            "192.168.1.42",
            "192.168.1.42",
        ]);

        Assert.That(sorted, Is.EqualTo((string[])["192.168.1.42", "10.0.0.8", "172.20.4.5"]));
        Assert.That(LanAddressResolver.SelectPreferredIpv4Addresses(["127.0.0.1", "::1"]), Is.EqualTo((string[])["127.0.0.1"]));
    }

    /// <summary>验证广播节流、客机解包发现、魔数过滤与 TTL 超时淘汰。</summary>
    [Test]
    public void GodotLanDiscovery_Should_BroadcastReceiveFilterAndExpireRooms()
    {
        var codec = CreateCodec();
        var hostBackend = new FakeUdpDiscoveryBackend();
        var clientBackend = new FakeUdpDiscoveryBackend();
        var options = new LanDiscoveryOptions
        {
            Port = 7799,
            ProtocolMagic = "TEST_LAN_V1",
            BroadcastIntervalSeconds = 1.5,
            RoomTimeoutSeconds = 4.0,
        };

        using var host = new GodotLanDiscovery<TestBeacon>(codec, options, hostBackend);
        using var client = new GodotLanDiscovery<TestBeacon>(codec, options, clientBackend);

        var changeCount = 0;
        client.RoomsChanged += (_, _) => changeCount++;

        Assert.That(host.StartHostBroadcast(() => new TestBeacon(7788, 2, "Alpha")), Is.True);
        Assert.That(client.StartClientListen(static (ip, b) => string.Create(CultureInfo.InvariantCulture, $"{ip}:{b.Port}")), Is.True);

        // 首次 Poll 立即发出第一条广播；0.5s 内不重复发包。
        host.Poll(0.0);
        host.Poll(0.5);
        Assert.That(hostBackend.SentPackets, Has.Count.EqualTo(1));

        // 注入一条错误魔数包与一条合法主机包。
        clientBackend.Incoming.Enqueue(("192.168.1.99", Encoding.UTF8.GetBytes("bad-frame")));
        clientBackend.Incoming.Enqueue(("192.168.1.10", hostBackend.SentPackets[0].Payload));

        client.Poll(0.1);
        Assert.Multiple(() =>
        {
            Assert.That(changeCount, Is.EqualTo(1));
            Assert.That(client.ActiveRooms, Has.Count.EqualTo(1));
            Assert.That(client.ActiveRooms[0].RoomKey, Is.EqualTo("192.168.1.10:7788"));
            Assert.That(client.ActiveRooms[0].Beacon.Name, Is.EqualTo("Alpha"));
        });

        // 超过 RoomTimeoutSeconds 未收到新包时自动淘汰。
        client.Poll(4.5);
        Assert.Multiple(() =>
        {
            Assert.That(client.ActiveRooms, Is.Empty);
            Assert.That(changeCount, Is.EqualTo(2));
        });
    }

    /// <summary>验证禁用模式与端口绑定失败时静默降级不抛异常。</summary>
    [Test]
    public void GodotLanDiscovery_Should_DegradeSilentlyWhenDisabledOrBindFails()
    {
        var codec = CreateCodec();
        var backend = new FakeUdpDiscoveryBackend { AllowOpen = false };

        using var disabled = new GodotLanDiscovery<TestBeacon>(
            codec,
            new LanDiscoveryOptions { Disabled = true },
            new FakeUdpDiscoveryBackend());
        Assert.Multiple(() =>
        {
            Assert.That(disabled.StartHostBroadcast(() => new TestBeacon(7788, 1, "X")), Is.False);
            Assert.That(disabled.StartClientListen(), Is.False);
        });

        using var failing = new GodotLanDiscovery<TestBeacon>(codec, new LanDiscoveryOptions(), backend);
        Assert.Multiple(() =>
        {
            Assert.That(failing.StartHostBroadcast(() => new TestBeacon(7788, 1, "X")), Is.False);
            Assert.That(failing.StartClientListen(), Is.False);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotLanDiscovery{TBeacon}.TryEncode" /> 在合法信标下输出有效帧，
    ///     并在空信标、编解码超限与总帧超限时返回 <see langword="false" /> 且不在轮询广播中抛出异常。
    /// </summary>
    [Test]
    public void GodotLanDiscovery_TryEncodeAndBroadcastPoll_ShouldHandleEncodeFailuresWithoutThrowing()
    {
        var boundedCodec = new DelegatePacketCodec<TestBeacon>(
            static beacon => Encoding.UTF8.GetBytes(
                string.Create(CultureInfo.InvariantCulture, $"{beacon.Port}|{beacon.Players}|{beacon.Name}")),
            TryDecodeTestBeacon,
            maxPayloadBytes: 24);
        var backend = new FakeUdpDiscoveryBackend();
        var options = new LanDiscoveryOptions
        {
            ProtocolMagic = "LAN_SAFE",
            MaxPacketBytes = 32,
            BroadcastIntervalSeconds = 1.0,
        };

        var discovery = new GodotLanDiscovery<TestBeacon>(boundedCodec, options, backend);
        var ok = discovery.TryEncode(new TestBeacon(7788, 1, "Ok"), out var validFrame, out var okError);
        var nullResult = discovery.TryEncode(beacon: null, out var nullFrame, out var nullError);
        var codecOverflow = discovery.TryEncode(new TestBeacon(7788, 1, new string('X', 30)), out var codecFrame, out var codecError);
        var packetOverflow = discovery.TryEncode(new TestBeacon(7788, 1, new string('Y', 16)), out var packetFrame, out var packetError);

        Assert.Multiple(() =>
        {
            Assert.That(ok, Is.True);
            Assert.That(validFrame, Is.Not.Null);
            Assert.That(okError, Is.Null);
            Assert.That(nullResult, Is.False);
            Assert.That(nullFrame, Is.Null);
            Assert.That(nullError, Is.EqualTo("beacon_null"));
            Assert.That(codecOverflow, Is.False);
            Assert.That(codecFrame, Is.Null);
            Assert.That(codecError, Is.EqualTo("payload_too_large"));
            Assert.That(packetOverflow, Is.False);
            Assert.That(packetFrame, Is.Null);
            Assert.That(packetError, Is.EqualTo("packet_too_large"));
        });

        var sendOversized = true;
        Assert.That(
            discovery.StartHostBroadcast(() => sendOversized
                ? new TestBeacon(7788, 1, new string('Z', 40))
                : new TestBeacon(7788, 1, "Ok")),
            Is.True);

        Assert.That(() => discovery.Poll(0.0), Throws.Nothing);
        Assert.That(backend.SentPackets, Is.Empty);

        sendOversized = false;
        Assert.That(() => discovery.Poll(1.5), Throws.Nothing);
        Assert.That(backend.SentPackets, Has.Count.EqualTo(1));

        discovery.Dispose();
        Assert.Throws<ObjectDisposedException>(() => discovery.TryEncode(new TestBeacon(7788, 1, "Ok"), out _, out _));
    }

    private static DelegatePacketCodec<TestBeacon> CreateCodec()
    {
        return new DelegatePacketCodec<TestBeacon>(
            static beacon => Encoding.UTF8.GetBytes(
                string.Create(CultureInfo.InvariantCulture, $"{beacon.Port}|{beacon.Players}|{beacon.Name}")),
            TryDecodeTestBeacon);
    }

    private static bool TryDecodeTestBeacon(
        ReadOnlySpan<byte> raw,
        [NotNullWhen(true)] out TestBeacon? beacon,
        out string? error)
    {
        var parts = Encoding.UTF8.GetString(raw).Split('|');
        if (parts.Length == 3 &&
            int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var port) &&
            int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var players))
        {
            beacon = new TestBeacon(port, players, parts[2]);
            error = null;
            return true;
        }

        beacon = null;
        error = "invalid";
        return false;
    }

    private sealed class FakeUdpDiscoveryBackend : IGodotUdpDiscoveryBackend
    {
        public bool AllowOpen { get; set; } = true;
        public List<(string Address, int Port, byte[] Payload)> SentPackets { get; } = [];
        public Queue<(string SenderIp, byte[] Payload)> Incoming { get; } = new();
        public IReadOnlyList<string> LocalAddresses { get; set; } = ["192.168.1.10"];

        public bool TryOpenBroadcaster() => AllowOpen;
        public bool TryOpenListener(int port) => AllowOpen;

        public bool TrySendPacket(string address, int port, byte[] payload)
        {
            SentPackets.Add((address, port, payload));
            return true;
        }

        public bool TryReceivePacket(out string senderIp, out byte[] payload)
        {
            if (Incoming.Count > 0)
            {
                var (SenderIp, Payload) = Incoming.Dequeue();
                senderIp = SenderIp;
                payload = Payload;
                return true;
            }

            senderIp = string.Empty;
            payload = [];
            return false;
        }

        public IReadOnlyList<string> GetLocalAddresses() => LocalAddresses;
        public void Close()
        {
        }
        public void Dispose()
        {
        }
    }
}
