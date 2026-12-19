# Networking.Abstractions

[简体中文](#简体中文) · [English](#english)

## 简体中文

提供引擎无关的对等传输（`IPeerTransport<TEnvelope>`）、报文编解码（`IPacketCodec<TEnvelope>`）与主机席位权威（`IHostSeatAuthority`）契约，面向 `netstandard2.1` 且不引入任何具体传输实现或引擎依赖。

`GFramework.Networking.Abstractions` 仅依赖 `GFramework.Core.Abstractions` 的 `LocalizedMessage` 契约，用于在断连通知与协议边界传递可延迟本地化的结构化消息。共享领域工程可只引用本包，宿主再按需安装 `GFramework.Networking`、`GFramework.Godot.Networking` 或 `GFramework.Networking.Steam`。

需要辨别广播中哪些对等体已提交时，可检测可选的 `IPeerBroadcastReport<TEnvelope>` 并读取 `PeerSendOutcome`。继续使用 `IPeerTransport<TEnvelope>.TrySend` 可只取汇总结果。

### 主要目录

- `Transport/`：对等传输接口、编解码接口、断连原因枚举与传输事件参数。
- `Authority/`：主机席位权威接口、席位名册条目、断线重连拒因与战后确认屏障状态。

[查看使用说明](https://gewuyou.github.io/GFramework/zh-CN/abstractions/networking-abstractions.html)

## English

Provides engine-independent peer transport (`IPeerTransport<TEnvelope>`), packet codec (`IPacketCodec<TEnvelope>`), and host seat authority (`IHostSeatAuthority`) contracts targeting `netstandard2.1` with no transport runtime or engine dependency.

`GFramework.Networking.Abstractions` depends only on `GFramework.Core.Abstractions` for `LocalizedMessage`, allowing disconnect notices to carry structured localization payloads across pure domain and protocol boundaries. Reference this package from shared projects and install `GFramework.Networking`, `GFramework.Godot.Networking`, or `GFramework.Networking.Steam` in the host as needed.

Detect the optional `IPeerBroadcastReport<TEnvelope>` capability to read a `PeerSendOutcome` per attempted peer. Use `IPeerTransport<TEnvelope>.TrySend` when an aggregate result is sufficient.

### Main Subdirectories

- `Transport/`: peer transport and packet codec interfaces, disconnect reason enum, and transport event arguments.
- `Authority/`: host seat authority interface, roster entries, reconnect rejection reasons, and post-match confirmation barrier state.

[Read the guide](https://gewuyou.github.io/GFramework/abstractions/networking-abstractions.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Networking.Abstractions
```
