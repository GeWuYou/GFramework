# GeWuYou.GFramework.Networking

[简体中文](#简体中文) · [English](#english)

## 简体中文

提供引擎无关的联机会话权威、安全限频、零反射报文编解码与纯 C# 内存回环测试枢纽，让你在不启动引擎或外部网络的情况下开发并验证多人协议逻辑。

- **主机席位权威（`Authority/`）**：`HostSeatAuthority`（重连令牌签发与吊销、席位名册）、`PeerSeatRateLimiter` 与单调序号防重放 `SeatCommandSequenceGuard<TVerdict>`。
- **联机可靠性原语（`Reliability/`）**：确定性心跳与 RTT 监控 `PeerHeartbeatMonitor`、指数退避自动重连策略 `AutoReconnectPolicy` 与双水位迟滞背压控制器 `PeerBackpressureController`。
- **报文编解码（`Codec/`）**：零反射 AOT 兼容的 `JsonPacketCodec<TEnvelope>`、`DelegatePacketCodec<TEnvelope>` 与 `CompressedPacketCodec<TEnvelope>`。
- **内存环回传输（`Transport/`）**：`InMemoryPeerTransportHub<TEnvelope>` / `InMemoryPeerTransport<TEnvelope>`（支持逐目标广播报告 `IPeerBroadcastReport<TEnvelope>`）。

仅依赖 `GeWuYou.GFramework.Networking.Abstractions`，零第三方依赖。接入真实传输时按需组合 `GeWuYou.GFramework.Godot.Networking`（ENet/LAN）或 `GeWuYou.GFramework.Networking.Steam`（Steamworks）。

[网络联机总览](https://gewuyou.github.io/GFramework/zh-CN/networking/index.html) · [主机席位权威](https://gewuyou.github.io/GFramework/zh-CN/networking/authority.html) · [ENet 与局域网](https://gewuyou.github.io/GFramework/zh-CN/networking/enet-lan.html)

## English

Engine-independent host seat authority, per-seat rate limiting, reflection-free packet codecs, and an in-memory loopback transport hub so you can build and verify multiplayer protocol logic in pure C#.

- **Host seat authority (`Authority/`)**: `HostSeatAuthority` (seat roster, reconnect tokens), `PeerSeatRateLimiter`, and monotonic replay protection via `SeatCommandSequenceGuard<TVerdict>`.
- **Reliability primitives (`Reliability/`)**: Deterministic `PeerHeartbeatMonitor`, exponential-backoff `AutoReconnectPolicy`, and dual-watermark hysteresis `PeerBackpressureController`.
- **Packet codecs (`Codec/`)**: AOT-friendly `JsonPacketCodec<TEnvelope>`, `DelegatePacketCodec<TEnvelope>`, and `CompressedPacketCodec<TEnvelope>`.
- **In-memory loopback (`Transport/`)**: `InMemoryPeerTransportHub<TEnvelope>` / `InMemoryPeerTransport<TEnvelope>` with per-peer `IPeerBroadcastReport<TEnvelope>`.

Depends only on `GeWuYou.GFramework.Networking.Abstractions` with zero third-party packages. Pair with `GeWuYou.GFramework.Godot.Networking` (ENet/LAN) or `GeWuYou.GFramework.Networking.Steam` (Steamworks) in your host.

[Networking Overview](https://gewuyou.github.io/GFramework/networking/index.html) · [Host Seat Authority](https://gewuyou.github.io/GFramework/networking/authority.html) · [ENet & LAN](https://gewuyou.github.io/GFramework/networking/enet-lan.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Networking
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Networking.Authority;

var authority = new HostSeatAuthority(maxSeats: 4, maxSupportedSeats: 4);
if (authority.TryAttachRemotePeer(peerId: 2, out int seat))
{
    int generation = authority.BeginMatch();
    authority.TryGetSeatForPeer(peerId: 2, out int verifiedSeat); // seat == verifiedSeat == 2
}
```
