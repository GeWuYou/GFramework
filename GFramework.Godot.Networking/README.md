# Godot.Networking

[简体中文](#简体中文) · [English](#english)

## 简体中文

为 Godot .NET 4.8（`net10.0`）项目提供独立的 ENet UDP 传输适配器（`GodotEnetPeerTransport<TEnvelope>`），实现 `GFramework.Networking.Abstractions` 的 `IPeerTransport<TEnvelope>` 契约。

该适配器自主管理 `ENetMultiplayerPeer` 生命周期，绝不修改 `SceneTree.Multiplayer` 全局多人状态，内置超 MTU 自动升级可靠信道、客户端建连超时、断连前冲刷已到达报文与客户端快速重连能力。`GFramework.Godot.Networking` 仅依赖 `GodotSharp` 与 `GFramework.Networking.Abstractions`，不会向 `GFramework.Godot` 引入网络依赖。

主机可通过 `IPeerBroadcastReport<TEnvelope>` 取得 ENet 广播的逐目标提交结果。每次广播只编码一次。

### 主要目录

- `Enet/`：`GodotEnetPeerTransport<TEnvelope>`、`GodotEnetTransportOptions`、`IGodotEnetPeerBackend`、`GodotEnetPeerBackend`。
- `Lan/`：`GodotLanDiscovery<TBeacon>`、`LanDiscoveryOptions`、`LanDiscoveredRoom<TBeacon>`、`LanAddressResolver`、`IGodotUdpDiscoveryBackend`、`GodotUdpDiscoveryBackend`。

[查看使用说明](https://gewuyou.github.io/GFramework/zh-CN/networking/) · [从 Godot 4.7 / 1.x 升级](https://gewuyou.github.io/GFramework/zh-CN/getting-started/installation.html#migration-godot-4-8)（Godot 4.7 或 `net8.0` / `net9.0` 项目请固定 `1.5.x`）

## English

Provides a standalone Godot .NET 4.8 (`net10.0`) ENet UDP transport adapter (`GodotEnetPeerTransport<TEnvelope>`) implementing `IPeerTransport<TEnvelope>` from `GFramework.Networking.Abstractions`.

The adapter owns its `ENetMultiplayerPeer` instance without touching `SceneTree.Multiplayer`, and includes automatic reliable upgrade for packets exceeding MTU thresholds, client connect timeouts, pre-disconnect packet draining, and client reconnect support. `GFramework.Godot.Networking` depends only on `GodotSharp` and `GFramework.Networking.Abstractions`, keeping `GFramework.Godot` free of networking dependencies.

Hosts can use `IPeerBroadcastReport<TEnvelope>` to get the submission outcome for each attempted ENet peer. The transport encodes the envelope once per broadcast.

### Main Subdirectories

- `Enet/`: `GodotEnetPeerTransport<TEnvelope>`, `GodotEnetTransportOptions`, `IGodotEnetPeerBackend`, `GodotEnetPeerBackend`.
- `Lan/`: `GodotLanDiscovery<TBeacon>`, `LanDiscoveryOptions`, `LanDiscoveredRoom<TBeacon>`, `LanAddressResolver`, `IGodotUdpDiscoveryBackend`, `GodotUdpDiscoveryBackend`.

[Read the guide](https://gewuyou.github.io/GFramework/networking/) · [Upgrading from Godot 4.7 / 1.x](https://gewuyou.github.io/GFramework/getting-started/installation.html#migration-godot-4-8) (pin `1.5.x` on Godot 4.7 or `net8.0` / `net9.0`)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot.Networking
```

Use `IsConnecting` for a pending client handshake and `CanReconnect` for a disconnected endpoint. See [connection states](https://github.com/GeWuYou/GFramework/blob/main/docs/zh-CN/networking/index.md).
