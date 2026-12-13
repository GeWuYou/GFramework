---
title: "3. Manage Order State"
description: "See how OrderService holds application state as a plain C# class with zero GFramework inheritance or container coupling."
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10 Console"
key_apis: ["OrderService"]
difficulty: "beginner"
---

# 3. Manage Order State {#overview}

## Learning Goal {#goal}

Learn why GFramework treats domain state (`Model`) as a **responsibility convention** rather than a mandatory framework base class, using `OrderService.cs` as the baseline.

## Concept & Why {#concept}

In many game frameworks, state classes inherit from a base class that exposes a global container or static context. That coupling makes unit tests harder to write and lets UI or engine code mutate state from anywhere.

In GFramework:

- **No framework base class required**: A state owner is a plain C# class (`internal sealed class OrderService`).
- **Private mutable backing collection**: `_orders` is private so callers cannot call `.Clear()` or insert unchecked values directly.
- **Explicit deterministic comparison**: `new HashSet<string>(StringComparer.Ordinal)` avoids culture-sensitive string bugs across locales and platforms.

## Code Walkthrough {#walkthrough}

Inspect `Samples/MinimalApp/OrderService.cs`:

<<< ../../../Samples/MinimalApp/OrderService.cs

Key observations:

| Line / Member | Design Choice | Why It Matters |
| --- | --- | --- |
| `using System; using System.Collections.Generic;` | Zero `GFramework.*` or `Microsoft.Extensions.*` imports | The class can live in a pure domain assembly with zero runtime dependencies |
| `internal sealed class OrderService` | `sealed` plain CLR class | No virtual dispatch overhead; no accidental inheritance hierarchies |
| `private readonly HashSet<string> _orders = new(StringComparer.Ordinal);` | Encapsulated state with ordinal comparison | Prevents duplicate order IDs and eliminates locale-dependent string mismatches |
| `public void Register(string orderId)` | Explicit mutation method | Every state change flows through a named domain operation |

::: info How does this relate to `Model` in GFramework?
In GFramework's architecture vocabulary, a class that owns mutable domain state and protects its invariants plays the **Model** role. You do not need to inherit from a framework base class or implement a marker interface unless a specific feature (like ordered startup via `IInitializable`) actually needs a lifecycle callback. See [Domain State (Model)](../../core/model.md).
:::

## How to Verify {#verify}

Because `OrderService` has no framework dependencies, you can instantiate and test it directly with `new OrderService()`—no `Architecture`, no DI container, and no engine runtime required:

```csharp
var orders = new OrderService();
orders.Register("boot");
orders.Register("demo-0001");
```

Check `Samples/MinimalApp/OrderService.cs` to confirm that it compiles cleanly as part of:

```bash
dotnet build Samples/MinimalApp -c Release
```

## Next Step {#next}

Continue to [Step 4: Define Domain Rules](./04-model-refactor.md) to see how to grow a simple state object with invariants, validation, and read-only snapshots for UI and saves.
