---
title: "Asynchronous initialization"
description: "Await startup I/O, propagate cancellation tokens, attach async hosts, and recover safely from partial initialization failures."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["IAsyncInitializable", "IAsyncDestroyable", "IAsyncLifecycle", "IAsyncArchitectureHost", "Architecture.InitializeAsync", "Architecture.WaitUntilReadyAsync", "GF_Life_003"]
difficulty: "intermediate"
---

# Asynchronous initialization {#overview}

Games and applications routinely load configuration tables, save indexes, localization packs, or network handshakes before accepting user input. Implementing `IAsyncInitializable` (`GFramework.Core.Abstractions.Lifecycle.IAsyncInitializable`) lets you perform that work asynchronously inside `Architecture.InitializeAsync(cancellationToken)` without blocking constructors or engine threads.

`Architecture` guarantees that startup I/O completes in deterministic order before `ArchitecturePhase.Ready` is published, and automatically runs reverse cleanup on every component whose startup began if initialization fails or is canceled.

## Startup, host attachment, and failure rollback {#flow}

When `InitializeAsync(cancellationToken)` runs:

1. `Architecture` links the caller's token to an internal startup cancellation source (so a concurrent external `DestroyAsync()` also cancels in-flight startup).
2. Each `AddComponent` participant is added to the started list *before* calling `InitializeAsync(token)`.
3. After all components initialize, `Architecture` awaits `IAsyncArchitectureHost.StartHostAsync(token)` if the architecture implements `IAsyncArchitectureHost` (otherwise it invokes `OnStarted()`).
4. Only after host attachment succeeds does `Architecture` enter `ArchitecturePhase.Ready` and complete both `InitializeAsync()` and `WaitUntilReadyAsync()`.
5. If any step throws or observes cancellation, `Architecture` runs full reverse cleanup (`OnStoppingAsync` -> started components in reverse order -> `OnStoppedAsync` -> `ServiceProvider.DisposeAsync()`), transitions to `ArchitecturePhase.Faulted`, and then completes both `InitializeAsync()` and `WaitUntilReadyAsync()` with the exception or cancellation.

```mermaid
sequenceDiagram
    participant Host as "Host"
    participant Arch as "Architecture"
    participant CompA as "Component A (order: 0)"
    participant CompB as "Component B (order: 10)"

    Host->>Arch: "InitializeAsync(ct)"
    Arch->>CompA: "InitializeAsync(linkedCt)"
    CompA-->>Arch: "Completed"
    Arch->>CompB: "InitializeAsync(linkedCt)"
    CompB--xArch: "Throws IOException or OperationCanceledException"
    Arch->>Arch: "Enter Stopping + OnStoppingAsync()"
    Arch->>CompB: "DestroyAsync() (partial cleanup)"
    Arch->>CompA: "DestroyAsync() (reverse order)"
    Arch->>Arch: "OnStoppedAsync() + Provider.DisposeAsync()"
    Arch->>Arch: "Transition to Faulted"
    Arch--xHost: "Fault or Cancel InitializeAsync & WaitUntilReadyAsync"
```

If cleanup itself throws while rolling back a startup failure, `Architecture` wraps both the startup error and cleanup error in an `AggregateException("Startup and cleanup failed.", error, cleanupError)`.

## Cancellation-safe and partial-init-safe component {#example}

Always forward `cancellationToken` to awaited I/O and ensure `DestroyAsync()` safely handles partially initialized state:

```csharp
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Architectures;
using Microsoft.Extensions.DependencyInjection;

public sealed class SaveIndexComponent(string indexPath) : IAsyncLifecycle
{
    private FileStream? _lockStream;
    public string[] Entries { get; private set; } = [];

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _lockStream = File.Open(indexPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);

        using var reader = new StreamReader(_lockStream, leaveOpen: true);
        var content = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        Entries = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    public async ValueTask DestroyAsync()
    {
        // Safe even if InitializeAsync failed before _lockStream was opened.
        if (_lockStream is not null)
        {
            await _lockStream.FlushAsync().ConfigureAwait(false);
            await _lockStream.DisposeAsync().ConfigureAwait(false);
            _lockStream = null;
        }
    }
}

public sealed class AsyncHostArchitecture(string indexPath) : Architecture, IAsyncArchitectureHost
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddComponent(_ => new SaveIndexComponent(indexPath), order: 0);
    }

    public ValueTask StartHostAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Attach UI, network listeners, or scene root here after all components are ready.
        return ValueTask.CompletedTask;
    }
}
```

At the host startup boundary:

```csharp
using var startupCts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
await using var app = new AsyncHostArchitecture("saves.idx");

await app.InitializeAsync(startupCts.Token).ConfigureAwait(false);
// app.IsReady is now true; open UI or accept requests.
```

## Observing readiness and threading rules {#readiness-and-threading}

### `WaitUntilReadyAsync()` vs `IsReady`

- `IsReady` is a synchronous snapshot property returning `true` only when `CurrentPhase == ArchitecturePhase.Ready` and shutdown has not started.
- `WaitUntilReadyAsync()` returns a shared `Task` backed by `TaskCreationOptions.RunContinuationsAsynchronously`. Multiple host subsystems can await it concurrently; if startup fails or is canceled, every waiter observes that exact terminal outcome after rollback finishes. If `DestroyAsync()` is called before `InitializeAsync()` ever starts, `WaitUntilReadyAsync()` faults with `ObjectDisposedException`.

### Thread affinity and `GF_Life_003`

Pure library components (such as `SaveIndexComponent` above) can use `ConfigureAwait(false)`. However, implementations of `IAsyncArchitectureHost`, `Godot.Node` subclasses, `SceneBehaviorBase<T>`, `IGodotUiLifecycle`, and `GodotUiView` often must resume on the engine or host `SynchronizationContext`. `GeWuYou.GFramework.Analyzers` emits diagnostic `GF_Life_003` whenever `ConfigureAwait(false)` appears inside those synchronization-context-bound types.

## Key API and contracts {#api-reference}

| API | Namespace | Responsibility | Contract / Constraint |
| --- | --- | --- | --- |
| `IAsyncInitializable.InitializeAsync(CancellationToken)` | `GFramework.Core.Abstractions.Lifecycle` | Async component startup | Must honor `CancellationToken` and leave state safe for `DestroyAsync` on failure |
| `IAsyncDestroyable.DestroyAsync()` | `GFramework.Core.Abstractions.Lifecycle` | Async business shutdown | Called on normal stop and partial-init rollback; must be safe if startup failed partway |
| `IAsyncArchitectureHost.StartHostAsync(CancellationToken)` | `GFramework.Core.Abstractions.Architectures` | Async host attachment after components start | Requires `InitializeAsync()`; failure triggers normal component rollback |
| `Architecture.InitializeAsync(CancellationToken)` | `GFramework.Core.Architectures` | Runs configuring, component startup, and host attachment | Single-use; throws `InvalidOperationException` if called twice |
| `Architecture.WaitUntilReadyAsync()` | `GFramework.Core.Architectures` | Awaits startup readiness or terminal failure/cancellation | Shares outcome with `InitializeAsync()`; resolves only after rollback completes on failure |

## Common pitfalls {#pitfalls}

::: warning Do not call synchronous `Initialize()` when async work is registered
Calling `Architecture.Initialize()` throws `InvalidOperationException` if the architecture implements `IAsyncArchitectureHost` or if any registered component implements `IAsyncInitializable`.
:::

::: danger Never call `DestroyAsync()` from inside `InitializeAsync()` or `StartHostAsync()`
Requesting self-destruction from inside a startup callback throws `InvalidOperationException`. Throw an exception or cancel the external `CancellationToken` instead—`Architecture` will run rollback automatically.
:::

::: warning Never expose UI or request entry points before `InitializeAsync()` completes
Wait for `await app.InitializeAsync(ct)` (or `await app.WaitUntilReadyAsync()`) before accepting user clicks, RPC requests, or gameplay ticks so callers never observe half-initialized services.
:::

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Application composition and lifecycle","description":"Review all Architecture phases, OnStoppingAsync, and OnStoppedAsync hooks.","href":"/core/architecture","badge":"Lifecycle"},
  {"title":"Lifecycle components","description":"Learn AddComponent ordering, uniqueness validation, and ownership rules.","href":"/core/lifecycle","badge":"Lifecycle"},
  {"title":"Analyzers","description":"Configure GF_Life_003 and other compile-time lifecycle diagnostics.","href":"/analyzers/index","badge":"Diagnostics"},
  {"title":"Compose a Godot host","description":"See IAsyncArchitectureHost and main-thread scheduling in Godot 4.8.","href":"/godot/architecture","badge":"Godot"}
]' />
