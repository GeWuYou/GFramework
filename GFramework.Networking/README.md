# Networking

[简体中文](#简体中文) · [English](#english)

## 简体中文

提供引擎无关的主机席位权威（`HostSeatAuthority`）、按席位限频与单调序号幂等保护、零反射 JSON 报文编解码（`JsonPacketCodec<TEnvelope>`）以及用于纯 C# 自动化测试的内存环回传输（`InMemoryPeerTransportHub<TEnvelope>`）。

`GFramework.Networking` 仅依赖 `GFramework.Networking.Abstractions`，不引入任何第三方 NuGet 包，也不会把网络依赖带入 `GFramework.Core`、`GFramework.Game` 或 `GFramework.Godot`。

内存环回传输也实现可选的 `IPeerBroadcastReport<TEnvelope>`，便于在纯 C# 测试中检查广播的逐目标提交结果。

### 主要目录

- `Authority/`：`HostSeatAuthority`、`HostSeatAuthorityOptions`、`PeerSeatRateLimiter`、`SeatCommandSequenceGuard<TVerdict>`。
- `Codec/`：`JsonPacketCodec<TEnvelope>`、`DelegatePacketCodec<TEnvelope>`、`CompressedPacketCodec<TEnvelope>`、`PacketDecodeDelegate<TEnvelope>`。
- `Transport/`：`InMemoryPeerTransportHub<TEnvelope>`、`InMemoryPeerTransport<TEnvelope>`。

[查看使用说明](https://gewuyou.github.io/GFramework/zh-CN/networking/)

## English

Provides an engine-independent host seat authority (`HostSeatAuthority`), per-seat rate limiting and monotonic command sequence guards, zero-reflection `System.Text.Json` packet codecs (`JsonPacketCodec<TEnvelope>`), and an in-memory loopback transport hub (`InMemoryPeerTransportHub<TEnvelope>`) for pure C# tests.

`GFramework.Networking` depends only on `GFramework.Networking.Abstractions`, adds no third-party packages, and keeps `GFramework.Core`, `GFramework.Game`, and `GFramework.Godot` free of networking dependencies.

The in-memory transport also implements the optional `IPeerBroadcastReport<TEnvelope>` capability for testing broadcast submission outcomes per peer in pure C#.

### Main Subdirectories

- `Authority/`: `HostSeatAuthority`, `HostSeatAuthorityOptions`, `PeerSeatRateLimiter`, `SeatCommandSequenceGuard<TVerdict>`.
- `Codec/`: `JsonPacketCodec<TEnvelope>`, `DelegatePacketCodec<TEnvelope>`, `CompressedPacketCodec<TEnvelope>`, `PacketDecodeDelegate<TEnvelope>`.
- `Transport/`: `InMemoryPeerTransportHub<TEnvelope>`, `InMemoryPeerTransport<TEnvelope>`.

[Read the guide](https://gewuyou.github.io/GFramework/networking/)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Networking
```
