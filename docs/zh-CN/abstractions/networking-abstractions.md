---
title: "网络接口"
description: "在不引入运行时与引擎依赖的前提下共享对等传输、报文编解码与主机席位权威契约。"
---

# 网络接口 {#overview}

`GeWuYou.GFramework.Networking.Abstractions` 面向 `netstandard2.1`，提供 `IPeerTransport<TEnvelope>`、`IPacketCodec<TEnvelope>`、`IHostSeatAuthority`、`NetworkingConstants`、断连原因、席位名册与战后确认屏障契约。

该包仅依赖 `GeWuYou.GFramework.Core.Abstractions`，以便断连事件在纯 C# 领域层直接携带 `LocalizedMessage` 结构化本地化消息。运行时实现与 Godot ENet 接入见[网络](../networking/index.md)。
