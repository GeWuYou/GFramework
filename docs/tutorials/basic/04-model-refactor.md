---
title: "4. Define Domain Rules"
description: "Evolve a plain state service by enforcing invariants inside domain methods and exposing immutable snapshots to views and persistence."
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis: ["BindableProperty", "Store", "Result", "Option"]
difficulty: "beginner"
---

# 4. Define Domain Rules {#overview}

## Learning Goal {#goal}

Learn how to evolve a minimal state container (like `OrderService`) into a resilient domain model that enforces invariants on every write and returns clean snapshots for UI or save systems.

## Concept & Why {#concept}

`OrderService` in `MinimalApp` is intentionally tiny so the sample stays readable. In a real game or application, two problems quickly appear if state is exposed directly:

1. **Scattered validation**: If UI scripts, network handlers, and save loaders each validate inputs differently, invalid state slips in (blank IDs, duplicate registrations, negative balances).
2. **Aliased mutable references**: Returning the internal `HashSet<string>` or `List<T>` lets a caller mutate domain state behind the owner's back—or causes collection-modified exceptions during rendering or async save serialization.

Keeping state and its permitted transitions together solves both problems:

- **Guard writes inside the state owner**: Validate inputs and enforce uniqueness/business rules in one place.
- **Return immutable snapshots on reads**: Hand UI views and serializers a value record or read-only copy representing the exact state at that moment.

## Code Walkthrough {#walkthrough}

Here is how the minimal `OrderService` from Step 3 naturally evolves when you add explicit domain rules and a snapshot contract (this snippet illustrates the refactoring pattern without modifying `Samples/MinimalApp`):

```csharp
using System;
using System.Collections.Generic;
using System.Linq;

namespace MyGame.Domain;

public sealed record OrderSnapshot(int TotalCount, IReadOnlyList<string> OrderIds);

public sealed class OrderLedger
{
    private readonly HashSet<string> _orders = new(StringComparer.Ordinal);

    /// <summary>Registers a non-empty order ID; returns false if already recorded.</summary>
    public bool TryRegister(string orderId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(orderId);
        return _orders.Add(orderId.Trim());
    }

    /// <summary>Produces a detached snapshot safe for UI display or async save serialization.</summary>
    public OrderSnapshot CaptureSnapshot()
    {
        var sorted = _orders.OrderBy(static id => id, StringComparer.Ordinal).ToArray();
        return new OrderSnapshot(sorted.Length, sorted);
    }
}
```

### When to Add Core Reactive or Functional Primitives

Stay with plain C# methods until a concrete consumer needs more:

| Consumer Need | Recommended GFramework Primitive | Guide |
| --- | --- | --- |
| Explicit failure reasons without throwing exceptions on expected rule rejections | `Result<T>` / `Option<T>` | [Option & Result](../../core/functional.md) |
| A UI label or HUD widget observing a single scalar value (e.g., score, HP) | `BindableProperty<T>` | [Bindable Properties](../../core/property.md) |
| Centralized immutable state with reducers, middleware hooks, and diagnostics | `Store<TState>` | [Shared State Management](../../core/state-management.md) |
| Decoupled broadcast when a domain transition completes | `IEventBus` | [Synchronous Event Bus](../../core/events.md) |

::: tip Keep persistence and UI schemas decoupled
Returning a dedicated snapshot record (like `OrderSnapshot`) prevents UI formatting or JSON save migration attributes from leaking into your core domain model. For a complete real-world example inside a Godot game, see `Samples/DodgeTheCreeps.Advanced` in [Structure an Advanced Godot Project](../godot-advanced-project.md).
:::

## How to Verify {#verify}

Verify domain rules with plain unit tests before wiring any host or engine:

1. Assert that whitespace or `null` input throws `ArgumentException` (or returns a failed `Result`).
2. Assert that registering the same ID twice returns `false` on the second call and does not increase `TotalCount`.
3. Assert that mutating external arrays or continuing to register new IDs after `CaptureSnapshot()` does not alter the previously captured snapshot.

See [Test Game Rules & Use Cases](../unit-testing.md) for full NUnit test patterns.

## Next Step {#next}

Continue to [Step 5: Run an Application Use Case](./05-command-system.md) to see how `OrderProcessor` coordinates `OrderService` and `ILogger<OrderProcessor>`.
