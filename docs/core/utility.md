---
title: "Utilities"
description: "Choose standalone formatting, resource, and functional tools."
---

# Utilities {#overview}

Write stateless calculations as ordinary functions. Pass clocks, storage, and loaders through constructors to services that access resources.

| Need | Entry point |
| --- | --- |
| Number and compact formatting | `NumericDisplayFormatter` and [numeric extensions](../core/extensions.md) |
| Deterministic fixed-step simulation clock | `FixedTimestepClock` (`GFramework.Core.Time`) |
| Text tables and dynamic formatting | [Localization](../core/localization.md) |
| Represent missing values or failures | [Option and Result](../core/functional.md) |
| Reuse objects or resources | [Object pools](../core/pool.md) and [resource leases](../core/resource.md) |

## Simulation helpers

Use FixedTimestepClock from GeWuYou.GFramework.Gameplay.Timing. Core forwards the original type. Feed frame seconds to Advance. CaptureState and RestoreState preserve a backlog when a callback pauses or exits early. The Grid package provides GridPoint distances and orthogonal neighbors. Gameplay.Common provides EmbeddedRules.ReadJson and EventBuffer.Drain for caller-owned lists.
