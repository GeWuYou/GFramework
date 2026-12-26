// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using GFramework.Godot.Networking.Enet;
using GFramework.Godot.Networking.Lan;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Codec;
using Godot;
using NUnit.Framework;

namespace GFramework.Godot.Networking.Tests.Enet;

/// <summary>
///     验证 ENet 主机断连前冲刷报文与载荷长度透传，以及局域网发现房间上限约束。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotNetworkingHardeningTests
{
    private sealed record DummyBeacon(int Port, string Name);

    /// <summary>
    ///     验证主机侧在收到对等体断开信号前会先排空同帧已到达报文并透传 <see cref="PeerMessageReceivedEventArgs{TEnvelope}.PayloadLength" />。
    /// </summary>
    [Test]
    public void GodotEnetPeerTransport_HostShouldDrainPacketsBeforePeerDisconnected()
    {
        var codec = new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            DecodeUtf8);
        var backend = new FakeEnetBackend();
        using var host = new GodotEnetPeerTransport<string>(codec, () => backend);

        var timeline = new List<string>();
        var payloadLength = -1;
        host.MessageReceived += (_, e) =>
        {
            timeline.Add("msg:" + e.Envelope);
            payloadLength = e.PayloadLength;
        };
        host.PeerDisconnected += (_, e) => timeline.Add(string.Create(CultureInfo.InvariantCulture, $"disc:{e.PeerId}"));

        Assert.That(host.StartHost(7788, maxClients: 2), Is.EqualTo(Error.Ok));
        backend.RaiseConnected(2);
        backend.Packets.Enqueue((2, Encoding.UTF8.GetBytes("final-packet")));
        backend.RaiseDisconnected(2);

        string[] expected = ["msg:final-packet", "disc:2"];
        Assert.Multiple(() =>
        {
            Assert.That(timeline, Is.EqualTo(expected));
            Assert.That(payloadLength, Is.EqualTo(12));
            Assert.That(host.ConnectedPeers, Is.Not.InstanceOf<int[]>());
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotEnetPeerTransport{TEnvelope}.ConnectedPeers" /> 返回不可写快照包装，外部强转无法篡改缓存或 <see cref="GodotEnetPeerTransport{TEnvelope}.RemotePeerId" />。
    /// </summary>
    [Test]
    public void GodotEnetPeerTransport_ConnectedPeersShouldBeImmutableReadOnlySnapshot()
    {
        var codec = new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            DecodeUtf8);
        var backend = new FakeEnetBackend();
        using var host = new GodotEnetPeerTransport<string>(codec, () => backend);

        Assert.That(host.StartHost(7790, maxClients: 2), Is.EqualTo(Error.Ok));
        backend.RaiseConnected(2);

        var snapshot = host.ConnectedPeers;
        Assert.Multiple(() =>
        {
            Assert.That(snapshot, Is.Not.InstanceOf<int[]>());
            Assert.That(snapshot, Is.InstanceOf<IList<int>>());
            Assert.Throws<NotSupportedException>(() => ((IList<int>)snapshot)[0] = 99);
            Assert.That(host.RemotePeerId, Is.EqualTo(2));
            Assert.That(host.ConnectedPeers, Is.EqualTo((int[])[2]));
        });
    }

    /// <summary>
    ///     验证断连前排空尾部报文期间若用户回调抛出异常，主机仍会立即释放席位，并在后续 <c>Poll()</c> 排空剩余报文后补发断连通知。
    /// </summary>
    [Test]
    public void GodotEnetPeerTransport_HostShouldReleaseSeatWhenDrainPacketCallbackThrows()
    {
        var codec = new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            DecodeUtf8);
        var backend = new FakeEnetBackend();
        using var host = new GodotEnetPeerTransport<string>(codec, () => backend);

        var timeline = new List<string>();
        var shouldThrow = true;
        host.MessageReceived += (_, e) =>
        {
            if (shouldThrow)
            {
                shouldThrow = false;
                throw new InvalidOperationException("callback_boom");
            }

            timeline.Add("msg:" + e.Envelope);
        };
        host.PeerDisconnected += (_, e) => timeline.Add(string.Create(CultureInfo.InvariantCulture, $"peer_disc:{e.PeerId}"));
        host.Disconnected += (_, e) => timeline.Add(string.Create(CultureInfo.InvariantCulture, $"disc:{e.PeerId}"));

        Assert.That(host.StartHost(7789, maxClients: 1), Is.EqualTo(Error.Ok));
        backend.RaiseConnected(2);
        backend.Packets.Enqueue((2, Encoding.UTF8.GetBytes("packet-1")));
        backend.Packets.Enqueue((2, Encoding.UTF8.GetBytes("packet-2")));

        Assert.Throws<InvalidOperationException>(() => backend.RaiseDisconnected(2));

        Assert.Multiple(() =>
        {
            Assert.That(host.ConnectedPeers, Is.Empty);
            Assert.That(host.IsConnected, Is.False);
            Assert.That(timeline, Is.Empty);
        });

        // 后续 Poll 应先排空剩余尾部报文，再补发 PeerDisconnected 与 Disconnected 通知。
        host.Poll();
        string[] expectedTimeline = ["msg:packet-2", "peer_disc:2", "disc:2"];
        Assert.That(timeline, Is.EqualTo(expectedTimeline));

        // 席位释放后，新对等体应能立即连入。
        backend.RaiseConnected(3);
        Assert.That(host.ConnectedPeers, Is.EqualTo((int[])[3]));
    }

    /// <summary>
    ///     验证房间超时淘汰后若自定义 <c>roomKeySelector</c> 抛出异常，淘汰对应的 <see cref="GodotLanDiscovery{TBeacon}.RoomsChanged" /> 通知不会丢失。
    /// </summary>
    [Test]
    public void GodotLanDiscovery_ShouldRetainPendingRoomsChangedWhenKeySelectorThrows()
    {
        var codec = new DelegatePacketCodec<DummyBeacon>(
            static b => Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"{b.Port}|{b.Name}")),
            DecodeBeacon);
        var backend = new FakeUdpBackend();
        var options = new LanDiscoveryOptions
        {
            ProtocolMagic = "EXC_V1",
            MaxDiscoveredRooms = 4,
            RoomTimeoutSeconds = 2.0,
        };

        var throwNextKey = false;
        var changeCount = 0;
        using var discovery = new GodotLanDiscovery<DummyBeacon>(codec, options, backend);
        discovery.RoomsChanged += (_, _) => changeCount++;
        Assert.That(discovery.StartClientListen((ip, _) => throwNextKey ? throw new InvalidOperationException("selector_boom") : ip), Is.True);

        backend.Incoming.Enqueue(("192.168.1.10", WrapFrame("EXC_V1", codec.Encode(new DummyBeacon(7010, "A")))));
        discovery.Poll(0.5);
        Assert.That(changeCount, Is.EqualTo(1));

        // 让房间 A 超时并在同一次 Poll 中触发 roomKeySelector 异常。
        throwNextKey = true;
        backend.Incoming.Enqueue(("192.168.1.11", WrapFrame("EXC_V1", codec.Encode(new DummyBeacon(7011, "B")))));
        Assert.Throws<InvalidOperationException>(() => discovery.Poll(3.0));
        Assert.Multiple(() =>
        {
            Assert.That(discovery.ActiveRooms, Is.Empty);
            Assert.That(changeCount, Is.EqualTo(1));
        });

        // 下一次空队列 Poll 必须补发已提交淘汰的 RoomsChanged 通知。
        throwNextKey = false;
        discovery.Poll(0.0);
        Assert.That(changeCount, Is.EqualTo(2));
    }

    /// <summary>
    ///     验证 <see cref="LanDiscoveryOptions.MaxDiscoveredRooms" /> 上限拦截溢出新房间并在过期后释放配额。
    /// </summary>
    [Test]
    public void GodotLanDiscovery_ShouldEnforceMaxDiscoveredRoomsCapAndAllowUpdates()
    {
        Assert.Throws<InvalidOperationException>(() => new LanDiscoveryOptions { MaxDiscoveredRooms = 0 }.Validate());

        var codec = new DelegatePacketCodec<DummyBeacon>(
            static b => Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"{b.Port}|{b.Name}")),
            DecodeBeacon);
        var backend = new FakeUdpBackend();
        var options = new LanDiscoveryOptions
        {
            ProtocolMagic = "CAP_V1",
            MaxDiscoveredRooms = 2,
            RoomTimeoutSeconds = 3.0,
        };

        using var discovery = new GodotLanDiscovery<DummyBeacon>(codec, options, backend);
        Assert.That(discovery.StartClientListen(), Is.True);

        backend.Incoming.Enqueue(("192.168.1.1", WrapFrame("CAP_V1", codec.Encode(new DummyBeacon(7001, "R1")))));
        backend.Incoming.Enqueue(("192.168.1.2", WrapFrame("CAP_V1", codec.Encode(new DummyBeacon(7002, "R2")))));
        backend.Incoming.Enqueue(("192.168.1.3", WrapFrame("CAP_V1", codec.Encode(new DummyBeacon(7003, "R3")))));
        backend.Incoming.Enqueue(("192.168.1.1", WrapFrame("CAP_V1", codec.Encode(new DummyBeacon(7001, "R1-Updated")))));
        discovery.Poll(0.5);

        Assert.Multiple(() =>
        {
            Assert.That(discovery.ActiveRooms, Has.Count.EqualTo(2));
            Assert.That(discovery.ActiveRooms[0].Beacon.Name, Is.EqualTo("R1-Updated"));
            Assert.That(discovery.ActiveRooms[1].HostIp, Is.EqualTo("192.168.1.2"));
        });

        // 推进超过超时后，旧房间被先淘汰，新房间可正常入队。
        backend.Incoming.Enqueue(("192.168.1.4", WrapFrame("CAP_V1", codec.Encode(new DummyBeacon(7004, "R4")))));
        discovery.Poll(4.0);

        Assert.Multiple(() =>
        {
            Assert.That(discovery.ActiveRooms, Has.Count.EqualTo(1));
            Assert.That(discovery.ActiveRooms[0].HostIp, Is.EqualTo("192.168.1.4"));
        });
    }

    private static bool DecodeUtf8(ReadOnlySpan<byte> bytes, [NotNullWhen(true)] out string? envelope, out string? error)
    {
        envelope = Encoding.UTF8.GetString(bytes);
        error = null;
        return true;
    }

    private static bool DecodeBeacon(ReadOnlySpan<byte> bytes, [NotNullWhen(true)] out DummyBeacon? beacon, out string? error)
    {
        var parts = Encoding.UTF8.GetString(bytes).Split('|');
        beacon = new DummyBeacon(int.Parse(parts[0], CultureInfo.InvariantCulture), parts[1]);
        error = null;
        return true;
    }

    private static byte[] WrapFrame(string magic, byte[] payload)
    {
        var magicBytes = Encoding.UTF8.GetBytes(magic);
        var frame = new byte[2 + magicBytes.Length + payload.Length];
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(0, 2), (ushort)magicBytes.Length);
        Buffer.BlockCopy(magicBytes, 0, frame, 2, magicBytes.Length);
        Buffer.BlockCopy(payload, 0, frame, 2 + magicBytes.Length, payload.Length);
        return frame;
    }

    private sealed class FakeEnetBackend : IGodotEnetPeerBackend
    {
        public Queue<(int Sender, byte[] Payload)> Packets
        {
            get;
        } = new();

        public event EventHandler<GodotEnetPeerEventArgs>? PeerConnected;
        public event EventHandler<GodotEnetPeerEventArgs>? PeerDisconnected;

        public void RaiseConnected(long peerId) => PeerConnected?.Invoke(this, new GodotEnetPeerEventArgs(peerId));

        public void RaiseDisconnected(long peerId) => PeerDisconnected?.Invoke(this, new GodotEnetPeerEventArgs(peerId));

        public Error CreateServer(int port, int maxClients, int maxChannels) => Error.Ok;

        public Error CreateClient(string address, int port, int maxChannels) => Error.Ok;

        public void Poll()
        {
        }

        public MultiplayerPeer.ConnectionStatus GetConnectionStatus() => MultiplayerPeer.ConnectionStatus.Connected;

        public int GetAvailablePacketCount() => Packets.Count;

        public int GetPacketPeer() => Packets.Peek().Sender;

        public byte[] GetPacket() => Packets.Dequeue().Payload;

        public Error PutPacket(int targetPeerId, byte[] payload, MultiplayerPeer.TransferModeEnum transferMode, int transferChannel) => Error.Ok;

        public void DisconnectPeer(int peerId, bool force)
        {
        }

        public void DisconnectPeerLater(int peerId)
        {
        }

        public void Close()
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class FakeUdpBackend : IGodotUdpDiscoveryBackend
    {
        public Queue<(string SenderIp, byte[] Frame)> Incoming
        {
            get;
        } = new();

        public IReadOnlyList<string> GetLocalAddresses() => ["192.168.1.1"];

        public bool TryOpenBroadcaster() => true;

        public bool TryOpenListener(int port) => true;

        public bool TrySendPacket(string address, int port, byte[] payload) => true;

        public bool TryReceivePacket(out string senderIp, out byte[] payload)
        {
            if (Incoming.Count > 0)
            {
                (senderIp, payload) = Incoming.Dequeue();
                return true;
            }

            senderIp = string.Empty;
            payload = [];
            return false;
        }

        public void Close()
        {
        }

        public void Dispose()
        {
        }
    }
}
