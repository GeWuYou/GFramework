---
title: "Quickstart"
description: "Run Samples/MinimalApp in 5 minutes to observe standard DI, Architecture composition, expected output, and deterministic shutdown."
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10 Console"
key_apis: ["Architecture", "ConfigureServices", "InitializeAsync", "OnStarted", "DestroyAsync", "Services"]
difficulty: "beginner"
---

# Quickstart {#overview}

`Samples/MinimalApp` is a small, runnable console project that demonstrates two independent adoption paths side by side:

1. **Plain `.NET` DI without GFramework** (`ServiceCollection` + `ILogger<T>`)—showing that your ordinary classes do not depend on GFramework.
2. **Optional `Architecture` orchestration**—owning a single `IServiceProvider`, default instance-level console logging, explicit startup, and deterministic shutdown.

## Step 1: Run `MinimalApp` {#run}

From the repository root, run the sample (see [Requirements](./installation.md#requirements) for the `.NET` SDK specified in `global.json`):

```bash
dotnet run --project Samples/MinimalApp -c Release
```

### Expected Console Output

You should see three log records: one from the standalone `Greeter`, one emitted during `OrderArchitecture.OnStarted()`, and one triggered by `PlaceDemoOrder`:

```text
info: MinimalApp.Greeter[0]
      Hello standalone
info: MinimalApp.OrderProcessor[0]
      Order boot processed
info: MinimalApp.OrderProcessor[0]
      Order demo-0001 processed
```

## Step 2: Inspect the Application Entry Point {#program}

Notice that `Program.cs` builds a plain `ServiceCollection` first, then starts `OrderArchitecture`, calls a domain entry point after initialization finishes, and awaits `DestroyAsync()` on exit.

<<< ../../Samples/MinimalApp/Program.cs

## Step 3: Register Application Services {#services}

`OrderArchitecture` is the composition root. `ConfigureServices` only records standard DI descriptors (never resolving services during configuration). Once the provider is built and any `AddComponent<T>` participants have started, `OnStarted` runs and can resolve services via `Services`.

<<< ../../Samples/MinimalApp/OrderArchitecture.cs

## Step 4: Understand the Lifecycle Sequence {#lifecycle}

```mermaid
sequenceDiagram
    participant Main as "Program.cs"
    participant Arch as "OrderArchitecture"
    participant DI as "IServiceProvider"
    participant Proc as "OrderProcessor"

    Main->>Arch: "new OrderArchitecture()"
    Main->>Arch: "await InitializeAsync()"
    Arch->>Arch: "ConfigureServices(services)"
    Arch->>DI: "BuildServiceProvider (ValidateOnBuild + ValidateScopes)"
    Arch->>Arch: "OnStarted()"
    Arch->>Proc: "Process(\"boot\")"
    Main->>Arch: "PlaceDemoOrder(\"demo-0001\")"
    Arch->>Proc: "Process(\"demo-0001\")"
    Main->>Arch: "await DestroyAsync()"
    Arch->>DI: "DisposeAsync() (disposes DI-owned logger factory & services)"
```

| Phase | Method | Responsibility |
| --- | --- | --- |
| Configuration | `ConfigureServices(IServiceCollection)` | Declare `AddSingleton` / `AddScoped` / `AddTransient` / `AddComponent<T>` descriptors only |
| Startup | `InitializeAsync(CancellationToken)` | Validates component descriptors, builds the provider once, starts `AddComponent<T>` participants in ascending order, then invokes `OnStarted()` (or `IAsyncArchitectureHost.StartHostAsync`) |
| Runtime | `Services.GetRequiredService<T>()` | Accessed strictly inside the composition root (`OrderArchitecture`) after startup; domain services receive collaborators via constructor injection |
| Shutdown | `DestroyAsync()` / `DisposeAsync()` | Stops started components in reverse order and disposes the owned `IServiceProvider` in one idempotent call |

::: tip When do you need `AddComponent<T>()`?
`OrderService` and `OrderProcessor` are passive services, so they use plain `AddSingleton<T>()`. Reach for `services.AddComponent<T>(order)` only when a service implements `IInitializable` / `IAsyncInitializable` / `IDestroyable` / `IAsyncDestroyable` and must participate in ordered startup and reverse shutdown. See [Core-only lifecycle example](../core/architecture.md#core-only).
:::

## Step 5: Replicate in a New Project {#new-project}

To apply this pattern in your own `.NET` 8/9/10 project outside this repository:

```bash
dotnet new console -n MyGameApp
cd MyGameApp
dotnet add package GeWuYou.GFramework.Core
```

Then create a composition root deriving from `GFramework.Core.Architectures.Architecture`, register your plain C# services inside `ConfigureServices`, call `await app.InitializeAsync()`, and guarantee `await app.DestroyAsync()` in a `try`/`finally` block (or `await using`).

## Next Steps {#next}

<NextStepCards :columns="2" :items='[{"badge":"7-Step Walkthrough","title":"First C# Application","description":"Read every file in Samples/MinimalApp step by step, including OrderService, OrderProcessor, and CoreOnlyLifecycle.","href":"/tutorials/basic/index.html"},{"badge":"Godot 4.8","title":"Integrate Godot","description":"Move from console hosting to Godot 4.8 .NET scenes, typed UI pages, and main-thread dispatch.","href":"/tutorials/godot-integration.html"}]' />
