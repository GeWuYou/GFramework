---
title: "网络"
description: "按需组合独立可选的主机席位权威、零反射报文编解码与 Godot ENet 传输适配器。"
---

# 网络 {#overview}

GFramework 将联机网络能力拆分为三个独立可选包，单机项目与既有 `Core`、`Game`、`Godot` 消费者不会引入任何传递性网络依赖：

| 包 | 目标框架 | 职责 |
| --- | --- | --- |
| `GeWuYou.GFramework.Networking.Abstractions` | `netstandard2.1` | `IPeerTransport<TEnvelope>`、`IPacketCodec<TEnvelope>`、`IHostSeatAuthority`、断连原因与事件参数 |
| `GeWuYou.GFramework.Networking` | `net8.0;net9.0;net10.0` | `HostSeatAuthority`、`PeerSeatRateLimiter`、`SeatCommandSequenceGuard<TVerdict>`、`JsonPacketCodec<TEnvelope>`、`DelegatePacketCodec<TEnvelope>`、`InMemoryPeerTransportHub<TEnvelope>` |
| `GeWuYou.GFramework.Godot.Networking` | `net10.0` | `GodotEnetPeerTransport<TEnvelope>`、`GodotEnetTransportOptions` 与 `IGodotEnetPeerBackend` |

## 主机席位权威 {#authority}

在权威主机侧使用 `HostSeatAuthority`，将受信任的传输对等体标识绑定到 1 起始席位（`1` 固定为主机，`2..MaxSeats` 分配给远程客机），在 `BeginMatch` 时签发密码学随机重连令牌，校验离线席位认领，并按单调递增的对局代数协调战后全员确认屏障。对局进行期间，仍保留断线重连令牌的离线席位仅允许通过 `TryReconnectRemotePeer` 凭令牌认领，在主动离开吊销令牌或对局结束前不会被 `TryAttachRemotePeer` / `TryAttachRemotePeerToSeat` 分配给新连接。

```csharp
using GFramework.Networking.Abstractions.Authority;
using GFramework.Networking.Authority;

var authority = new HostSeatAuthority(maxSeats: 4, maxSupportedSeats: 4);
if (authority.TryAttachRemotePeer(peerId: 2, out var seat))
{
    var generation = authority.BeginMatch();
    var token = authority.GetReconnectToken(seat);

    authority.DetachRemotePeer(peerId: 2, out _, voluntaryLeave: false);
    if (authority.TryReconnectRemotePeer(
            newPeerId: 7,
            token,
            matchEnded: false,
            out var reclaimedSeat,
            out var rejectReason))
    {
        var decision = authority.SetPostMatchConfirmation(
            senderPeerId: 7,
            generation,
            confirmed: true,
            matchEnded: true);
    }
}
```

## 报文编解码与内存环回测试 {#codec-and-loopback}

使用 `JsonPacketCodec<TEnvelope>` 配合源生成的 `JsonTypeInfo<TEnvelope>` 实现零反射编解码、最大报文体积拦截与可选结构校验；配合 `InMemoryPeerTransportHub<TEnvelope>` 可在不启动 Godot 的纯 C# 环境中确定性地测试主机与多客机联机闭环。

```csharp
using System.Text.Json.Serialization;
using GFramework.Networking.Codec;
using GFramework.Networking.Transport;

var codec = new JsonPacketCodec<MyEnvelope>(
    MyJsonContext.Default.MyEnvelope,
    maxPayloadBytes: 256 * 1024);

var hub = new InMemoryPeerTransportHub<MyEnvelope>(codec);
using var host = hub.CreateHost(maxClients: 3, port: 7788);
using var client = hub.CreateClient("127.0.0.1", port: 7788);
host.Poll();
client.Poll();
```

## Godot ENet 传输适配 {#godot-enet}

`GodotEnetPeerTransport<TEnvelope>` 自主管理独立的 `ENetMultiplayerPeer`，绝不篡改 `SceneTree.Multiplayer`。超过 `ReliableUpgradeThresholdBytes`（默认 `1200` 字节）的不可靠报文会自动升级为可靠有序信道；可通过 `MaxPacketsPerPoll`（默认 `0`，不限制）限制单次 `Poll` 最多派发的入站报文数；客户端在断连帧会先排空已到达报文再触发 `Disconnected`，确保主机最后发出的可靠终止通知不被吞掉。

```csharp
using GFramework.Godot.Networking.Enet;
using GFramework.Networking.Abstractions.Transport;
using Godot;

public partial class CoopNetworkNode : Node
{
    private GodotEnetPeerTransport<MyEnvelope>? _transport;

    public bool StartHosting(IPacketCodec<MyEnvelope> codec)
    {
        _transport?.Dispose();
        _transport = new GodotEnetPeerTransport<MyEnvelope>(
            codec,
            new GodotEnetTransportOptions
            {
                ConnectTimeoutSeconds = 8.0,
                ReliableUpgradeThresholdBytes = 1200
            });

        Error startError = _transport.StartHost(port: 7788, maxClients: 3);
        if (startError != Error.Ok)
        {
            _transport.Dispose();
            _transport = null;
            return false;
        }

        return true;
    }

    public override void _Process(double delta)
    {
        _transport?.Poll(delta);
    }

    public override void _ExitTree()
    {
        _transport?.Dispose();
        _transport = null;
    }
}
```

若共享工程只需引用接口契约，请查看[网络接口](../abstractions/networking-abstractions.md)；联机同步架构实践见[接入游戏网络同步](../best-practices/multiplayer.md)。

## 客户端重连

直接构造 `GodotEnetPeerTransport<TEnvelope>` 并提供编解码器和连接选项。IsConnecting 仅表示客户端正在握手。CanReconnect 表示非活动客户端保留了可重试的端点。TryReconnect 成功只代表发起连接，继续 Poll 并等待 PeerConnected。身份恢复、房间重入和快照同步仍由协议负责。
