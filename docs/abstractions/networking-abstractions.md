---
title: "Networking contracts"
description: "Share peer transport, packet codec, and host seat authority contracts without runtime dependencies."
---

# Networking contracts {#overview}

`GeWuYou.GFramework.Networking.Abstractions` targets `netstandard2.1` and defines `IPeerTransport<TEnvelope>`, `IPacketCodec<TEnvelope>`, `IHostSeatAuthority`, `NetworkingConstants`, disconnect reasons, roster snapshots, and post-match barrier contracts.

It depends only on `GeWuYou.GFramework.Core.Abstractions` so disconnect events can carry `LocalizedMessage` payloads across engine-independent domain layers. For runtime implementations and Godot ENet integration, see [Networking](../networking/index.md).
