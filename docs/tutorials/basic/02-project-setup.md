---
title: "2. Understand the Entry Point"
description: "Compare plain Microsoft.Extensions.DependencyInjection against GFramework Architecture orchestration in Program.cs and Greeter.cs."
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10 Console"
key_apis: ["ServiceCollection", "ILogger", "Architecture", "InitializeAsync", "DestroyAsync"]
difficulty: "beginner"
---

# 2. Understand the Entry Point {#overview}

## Learning Goal {#goal}

Understand how `Program.cs` runs two completely independent composition paths—plain `.NET` DI (`Greeter`) and GFramework `Architecture` (`OrderArchitecture`)—and know when adding `Architecture` actually pays off.

## Concept & Why {#concept}

GFramework does **not** hijack your application's `Main` method or force you to wrap every small utility in a framework host.

| Adoption Path | When to Use It | What You Manage Yourself |
| --- | --- | --- |
| **Plain `ServiceCollection`** (Lines 15–21) | Simple CLI tools, isolated utilities, or libraries with no ordered multi-component startup/shutdown | Building and disposing `ServiceProvider`, configuring logging |
| **`Architecture` composition root** (Lines 25–28) | Games and multi-module apps needing ordered startup (`AddComponent<T>`), single-use phase checks, shared idempotent shutdown, and host hooks (`OnStarted` / `IAsyncArchitectureHost`) | Subclassing `Architecture`, calling `InitializeAsync` and `DestroyAsync` |

## Code Walkthrough {#walkthrough}

### `Samples/MinimalApp/Program.cs`

<<< ../../../Samples/MinimalApp/Program.cs

Line-by-line highlights:

- **Lines 15–21 (Plain `.NET` DI)**: Registers `Greeter` as a singleton, configures `AddSimpleConsole()`, builds the provider with `await using`, and calls `greeter.Greet("standalone")`. GFramework is not involved at all.
- **Lines 25–28 (`Architecture` path)**:
  - `new OrderArchitecture()` creates the composition root without activating any services yet.
  - `await architecture.InitializeAsync()` builds the owned `IServiceProvider` (with `ValidateOnBuild = true` and `ValidateScopes = true`), creates a default architecture-owned console `ILoggerFactory`, runs `OnStarted()`, and transitions to `ArchitecturePhase.Ready`.
  - `architecture.PlaceDemoOrder("demo-0001")` invokes the application through an explicit entry point on the composition root.
  - `await architecture.DestroyAsync()` stops any started lifecycle components in reverse order and disposes the DI-owned `ILoggerFactory` and services.

### `Samples/MinimalApp/Greeter.cs`

<<< ../../../Samples/MinimalApp/Greeter.cs

Notice that `Greeter` depends **only** on `Microsoft.Extensions.Logging.ILogger<Greeter>` via primary-constructor injection and checks `logger.IsEnabled(LogLevel.Information)` before logging. It has zero `using GFramework.*` directives.

::: tip Always guard `DestroyAsync()` in production code
In real applications, wrap the post-initialization work in a `try { ... } finally { await architecture.DestroyAsync(); }` block (or use `await using var architecture = new OrderArchitecture();`) so shutdown and disposal still execute when an exception is thrown.
:::

## How to Verify {#verify}

Run the sample from the repository root:

```bash
dotnet run --project Samples/MinimalApp -c Release
```

Match the two halves of `Program.cs` to the console output:

```text
info: MinimalApp.Greeter[0]
      Hello standalone
info: MinimalApp.OrderProcessor[0]
      Order boot processed
info: MinimalApp.OrderProcessor[0]
      Order demo-0001 processed
```

1. `Hello standalone` comes from the plain `ServiceCollection` path.
2. `Order boot processed` is emitted inside `OrderArchitecture.OnStarted()`.
3. `Order demo-0001 processed` is emitted by `architecture.PlaceDemoOrder("demo-0001")`.

## Next Step {#next}

Continue to [Step 3: Manage Order State](./03-counter-basic.md) to inspect `OrderService.cs`.
