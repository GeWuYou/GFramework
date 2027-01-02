# GeWuYou.GFramework.Networking.Abstractions

[简体中文](#简体中文) · [English](#english)

## 简体中文

为纯领域与协议共享库提供引擎无关的对等传输、报文编解码与主机席位权威契约，面向 `net10.0` 且不引入任何具体传输实现或引擎依赖。

- **传输与编解码（`Transport/`）**：`IPeerTransport<TEnvelope>`、可选逐目标广播报告 `IPeerBroadcastReport<TEnvelope>`、实时传输诊断 `IPeerTransportDiagnostics` / `PeerTransportDiagnosticsSnapshot`、`IPacketCodec<TEnvelope>`，以及细化强类型断连原因 `PeerDisconnectReason`（含 `SupersededByReconnect`、`InboundQueueOverflow`、`AcceptFailed`）与 `IsRecoverable` 分类扩展。
- **主机权威（`Authority/`）**：`IHostSeatAuthority`、席位名册条目、断线重连拒因与战后确认屏障状态。

仅依赖 `GeWuYou.GFramework.Core.Abstractions`（用于断连通知的 `LocalizedMessage`）。共享库引用本包，宿主再按需安装 `Networking`、`Godot.Networking` 或 `Networking.Steam`。

[网络抽象契约参考](https://gewuyou.github.io/GFramework/zh-CN/abstractions/networking-abstractions.html) · [网络联机总览](https://gewuyou.github.io/GFramework/zh-CN/networking/index.html)

## English

Engine-independent `net10.0` contracts for peer transport, packet codecs, and host seat authority with no runtime transport or engine dependency.

- **Transport & codecs (`Transport/`)**: `IPeerTransport<TEnvelope>`, optional per-peer `IPeerBroadcastReport<TEnvelope>`, live `IPeerTransportDiagnostics` / `PeerTransportDiagnosticsSnapshot`, `IPacketCodec<TEnvelope>`, and granular `PeerDisconnectReason` values (`SupersededByReconnect`, `InboundQueueOverflow`, `AcceptFailed`) with `IsRecoverable` classification.
- **Host authority (`Authority/`)**: `IHostSeatAuthority`, seat roster entries, reconnect rejection reasons, and post-match confirmation barriers.

Depends only on `GeWuYou.GFramework.Core.Abstractions` (for `LocalizedMessage`). Reference this package in shared libraries and install `Networking`, `Godot.Networking`, or `Networking.Steam` in the host.

[Networking Abstractions Reference](https://gewuyou.github.io/GFramework/abstractions/networking-abstractions.html) · [Networking Overview](https://gewuyou.github.io/GFramework/networking/index.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Networking.Abstractions
```

## 最小示例 · Minimal Example

```csharp
using System;
using GFramework.Networking.Abstractions.Authority;
using GFramework.Networking.Abstractions.Transport;

public sealed class CommandRouter<TEnvelope>(IPeerTransport<TEnvelope> transport, IHostSeatAuthority authority)
{
    public void Bind(Action<int, TEnvelope> onSeatCommand) =>
        transport.MessageReceived += (_, e) =>
        {
            if (authority.TryGetSeatForPeer(e.SenderPeerId, out int seat))
                onSeatCommand(seat, e.Envelope);
        };
}
```
