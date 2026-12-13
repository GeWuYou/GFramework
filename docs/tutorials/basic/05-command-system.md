---
title: "5. Run an Application Use Case"
description: "Walk through OrderProcessor.cs to see how constructor-injected application services coordinate domain state and structured logging."
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10 Console"
key_apis: ["OrderProcessor", "OrderService", "ILogger", "ICqrsRuntime"]
difficulty: "beginner"
---

# 5. Run an Application Use Case {#overview}

## Learning Goal {#goal}

See how an application use-case service (`OrderProcessor`) receives its collaborators via standard constructor injection, coordinates state changes with logging, and stays completely free of DI container lookups.

## Concept & Why {#concept}

A state object like `OrderService` should stay focused on domain invariants—it does not need to know about logging, telemetry, persistence, or notifications. Those cross-cutting orchestration steps belong in an **application service / use case** (`System` or command handler).

In GFramework:

- **Constructor injection over service location**: Every collaborator (`OrderService`, `ILogger<OrderProcessor>`) appears explicitly in the constructor signature. If a class accumulates too many dependencies, the constructor makes that design smell immediately visible.
- **No `IServiceProvider` in domain or use-case code**: `GeWuYou.GFramework.Analyzers` enforces this boundary automatically via `GF_Arch_002`.
- **Instance-level logging**: `ILogger<T>` comes from standard `Microsoft.Extensions.Logging`—never from a static global logger—so every `Architecture` instance owns and disposes its own logging pipeline cleanly.

## Code Walkthrough {#walkthrough}

Inspect `Samples/MinimalApp/OrderProcessor.cs`:

<<< ../../../Samples/MinimalApp/OrderProcessor.cs

Key observations:

1. **Primary constructor dependencies (`OrderService orders, ILogger<OrderProcessor> logger`)**: Standard DI resolves both automatically when `OrderArchitecture` activates `OrderProcessor`.
2. **Clear orchestration order in `Process(string orderId)`**:
   - First updates domain state (`orders.Register(orderId)`).
   - Then emits a structured log record (`logger.LogInformation("Order {OrderId} processed", orderId)`) guarded by `logger.IsEnabled(LogLevel.Information)` to avoid unnecessary argument boxing when the log level is disabled.
3. **Plain C# method vs CQRS**: When a project only has a handful of direct entry points, a plain method like `Process(string orderId)` is ideal. Once you need cross-cutting validation, logging, authorization, or transaction pipeline behaviors across many commands and queries, introduce `GeWuYou.GFramework.Cqrs` (`ICqrsRuntime`).

| Approach | Package | Best Fit |
| --- | --- | --- |
| Direct use-case class (`OrderProcessor.Process`) | Plain C# / `Core` | Small-to-medium apps or internal workflows with clear direct callers |
| Typed CQRS command/query (`ICqrsRuntime`) | `GeWuYou.GFramework.Cqrs` (+ `Cqrs.SourceGenerators`) | Larger apps needing unified middleware pipelines, request scoping, or decoupled dispatchers |

## How to Verify {#verify}

Because `OrderProcessor` uses constructor injection and standard `ILogger<T>`, you can test it in isolation with `NullLogger<OrderProcessor>.Instance`—no `Architecture` required:

```csharp
using Microsoft.Extensions.Logging.Abstractions;

var orders = new OrderService();
var processor = new OrderProcessor(orders, NullLogger<OrderProcessor>.Instance);
processor.Process("test-0001");
```

Then run the full sample to observe `OrderProcessor` running inside `OrderArchitecture`:

```bash
dotnet run --project Samples/MinimalApp -c Release
```

You should see both `Order boot processed` and `Order demo-0001 processed` logged under category `MinimalApp.OrderProcessor`.

## Next Step {#next}

Continue to [Step 6: Compose Dependencies](./06-utility-system.md) to inspect `OrderArchitecture.cs` and `CoreOnlyLifecycle.cs`.
