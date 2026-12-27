# GeWuYou.GFramework.Godot.Networking

[简体中文](#简体中文) · [English](#english)

## 简体中文

为 Godot 4.8 `.NET`（`net10.0`）提供独立的 ENet UDP 对等传输与局域网广播发现适配器，实现 `IPeerTransport<TEnvelope>` 且绝不触碰 `SceneTree.Multiplayer` 全局状态。

- **独立 ENet 传输（`Enet/`）**：`GodotEnetPeerTransport<TEnvelope>` 自管 `ENetMultiplayerPeer` 生命周期，内置超 MTU 自动升级可靠信道、建连超时、断连前冲刷、快速重连（`IsConnecting` / `CanReconnect`）以及逐目标广播结果 `IPeerBroadcastReport<TEnvelope>`（每次广播仅编码一次）。
- **局域网发现（`Lan/`）**：`GodotLanDiscovery<TBeacon>`、`LanDiscoveryOptions`、`LanDiscoveredRoom<TBeacon>` 与 `LanAddressResolver`。

仅依赖 `GodotSharp` 与 `GeWuYou.GFramework.Networking.Abstractions`，不会向 `GeWuYou.GFramework.Godot` 引入网络依赖，也包含在 `GeWuYou.GFramework.Godot.All` 中。

[ENet 与局域网联机手册](https://gewuyou.github.io/GFramework/zh-CN/networking/enet-lan.html) · [网络联机总览](https://gewuyou.github.io/GFramework/zh-CN/networking/index.html)

## English

Standalone Godot 4.8 `.NET` (`net10.0`) ENet UDP peer transport and LAN room discovery implementing `IPeerTransport<TEnvelope>` without mutating `SceneTree.Multiplayer`.

- **Standalone ENet transport (`Enet/`)**: `GodotEnetPeerTransport<TEnvelope>` owns its `ENetMultiplayerPeer` with automatic reliable upgrade above MTU, connect timeouts, pre-disconnect draining, client reconnect (`IsConnecting` / `CanReconnect`), and single-encode per-peer `IPeerBroadcastReport<TEnvelope>`.
- **LAN discovery (`Lan/`)**: `GodotLanDiscovery<TBeacon>`, `LanDiscoveryOptions`, `LanDiscoveredRoom<TBeacon>`, and `LanAddressResolver`.

Depends only on `GodotSharp` and `GeWuYou.GFramework.Networking.Abstractions`, keeping `GeWuYou.GFramework.Godot` free of networking dependencies. Also included in `GeWuYou.GFramework.Godot.All`.

[ENet & LAN Networking Manual](https://gewuyou.github.io/GFramework/networking/enet-lan.html) · [Networking Overview](https://gewuyou.github.io/GFramework/networking/index.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot.Networking
```

## 最小示例 · Minimal Example

```csharp
using System;
using GFramework.Godot.Networking.Enet;
using GFramework.Networking.Abstractions.Transport;
using Godot;

public static class EnetHostBootstrap
{
    public static GodotEnetPeerTransport<TEnvelope> Start<TEnvelope>(IPacketCodec<TEnvelope> codec, int port)
    {
        var transport = new GodotEnetPeerTransport<TEnvelope>(codec);
        var error = transport.StartHost(port, maxClients: 4);
        if (error != Error.Ok)
        {
            transport.Dispose();
            throw new InvalidOperationException($"Failed to start ENet host on port {port}: {error}");
        }

        return transport; // Call transport.Poll(delta) each frame.
    }
}
```
