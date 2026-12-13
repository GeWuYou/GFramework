---
title: "Resource Leases"
description: "Coalesce concurrent typed resource loads, track ownership with reference-counted IResourceHandle<T> leases, isolate caller cancellation, and shut down deterministically."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["ResourceManager", "IResourceManager", "IResourceHandle<T>", "IResourceLoader<T>", "IResourceReleaseStrategy", "AutoReleaseStrategy", "ManualReleaseStrategy"]
difficulty: "intermediate"
---

# Resource Leases {#overview}

`ResourceManager` caches loaded resources by `(typeof(T), ordinalPath)` and issues reference-counted `IResourceHandle<T>` leases instead of handing out untracked raw objects. Concurrent asynchronous requests for the same resource share a single in-flight load, caller cancellation never aborts another waiter's load, and actual loading/unloading is delegated to externally owned `IResourceLoader<T>` implementations.

## When to Use

Use `ResourceManager` whenever multiple components share expensive assets (such as textures, audio banks, configuration blobs, or packed scenes) whose unloading must wait until the last consumer finishes. For reusable mutable instances that are borrowed and reset one at a time, use [Object Pools](./pool.md).

## Coalesced Loading and Lease Lifecycle

```mermaid
sequenceDiagram
    participant A as "Caller A"
    participant B as "Caller B"
    participant RM as "ResourceManager"
    participant L as "IResourceLoader<T>"

    A->>RM: "AcquireAsync<T>(path, tokenA)"
    RM->>L: "LoadAsync(path, CancellationToken.None)"
    B->>RM: "AcquireAsync<T>(path, tokenB)"
    Note over RM: "Coalesced: shares the single in-flight load"
    B--xRM: "tokenB canceled (Caller B throws OCE; load continues)"
    L-->>RM: "Returns loaded resource"
    RM-->>A: "IResourceHandle<T> lease1 (LeaseCount = 1)"
    A->>RM: "lease1.Retain()"
    RM-->>A: "IResourceHandle<T> lease2 (LeaseCount = 2)"
    A->>RM: "lease1.Dispose() (LeaseCount = 1)"
    A->>RM: "lease2.Dispose() (LeaseCount = 0)"
    Note over RM: "If AutoReleaseStrategy & not Pinned -> detach & unload"
    RM->>L: "Unload(resource) (outside lock)"
```

## Setup

Install `GeWuYou.GFramework.Core` (targets `net8.0`, `net9.0`, and `net10.0`):

```bash
dotnet add package GeWuYou.GFramework.Core
```

## Acquire and Release {#leases}

1. Implement `IResourceLoader<T>` to own both loading and unloading of `T`.
2. Register the loader via `RegisterLoader<T>` and choose a release strategy (`ManualReleaseStrategy` is the default; switch to `AutoReleaseStrategy` to unload automatically when the last lease is disposed).
3. Obtain an `IResourceHandle<T>` via `AcquireAsync<T>` (or `Acquire<T>` for synchronous loaders), read `handle.Resource`, and dispose the handle when done.
4. Call `handle.Retain()` when handing ownership of the same resource to another component so each component can dispose its own lease independently.

```csharp
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Resource;
using GFramework.Core.Resource;

public sealed class TextAsset(string content)
{
    public string Content { get; } = content;
}

public sealed class TextAssetLoader : IResourceLoader<TextAsset>
{
    public bool CanLoad(string path) => path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase);

    public TextAsset Load(string path) => new(File.ReadAllText(path));

    public async Task<TextAsset> LoadAsync(string path, CancellationToken cancellationToken = default)
        => new(await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false));

    public void Unload(TextAsset resource)
    {
        // Release native/unmanaged state or dispose resources owned by the loader here.
    }
}

public static class ResourceDemo
{
    public static async Task RunAsync(string assetPath, CancellationToken ct)
    {
        var loader = new TextAssetLoader();
        await using var manager = new ResourceManager();
        manager.RegisterLoader(loader);
        manager.SetReleaseStrategy(new AutoReleaseStrategy());

        // Capture and dispose every lease.
        using IResourceHandle<TextAsset> primaryLease = await manager.AcquireAsync<TextAsset>(assetPath, ct);
        Console.WriteLine(primaryLease.Resource.Content);

        // Create an independent lease for a secondary consumer.
        using IResourceHandle<TextAsset> secondaryLease = primaryLease.Retain();
        Console.WriteLine($"Loaded entries: {manager.LoadedResourceCount}");
    } // Both leases disposed before manager.DisposeAsync() runs.
}
```

## Concurrent Loads {#loading}

- **Shared flight & caller cancellation isolation**: When multiple callers call `AcquireAsync<T>(path, ct)` concurrently for the same `(typeof(T), path)`, `ResourceManager` invokes `loader.LoadAsync(path, CancellationToken.None)` once. Canceling one caller's `CancellationToken` cancels only that caller's wait (`WaitAsync(ct)`); remaining waiters still receive valid leases. If **all** waiters cancel before completion under `AutoReleaseStrategy` (and the entry is not pinned), the finished load is detached and unloaded cleanly.
- **Do not mix sync `Acquire` with an in-flight async load**: Calling synchronous `Acquire<T>(path)` while a shared async load for the same key is still pending throws `InvalidOperationException` (`"A shared load is in flight. Use AcquireAsync()."`). Prefer `AcquireAsync<T>` whenever a loader can suspend.
- **Preloading & pinning**: `PreloadAsync<T>(path, ct)` loads and pins the entry without issuing a lease. Pinned entries stay cached even when leases drop to zero under `AutoReleaseStrategy`, until `Unload<T>(path)`, `UnloadAll()`, or manager shutdown.
- **Shutdown vs. active leases**:
  - `DisposeAsync()` rejects new acquisitions, waits for in-flight loads and in-flight releases, and releases all currently unleased entries.
  - Consumer-held leases that are still alive remain readable until individually disposed; when the final surviving lease is disposed later, its release callback still invokes `loader.Unload`.
  - Synchronous `Dispose()` throws `InvalidOperationException` if any load, release, or async shutdown is pending—always prefer `await using` / `DisposeAsync()`.

## Key API & Contract

| API | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `ResourceManager` | `GFramework.Core.Resource` | Thread-safe typed resource cache and lease issuer implementing `IResourceManager`. | Cache identity, reservations, and lease counts are lock-protected; loader `Load*` and `Unload` callbacks always execute **outside** the lock. |
| `IResourceHandle<out T>` | `GFramework.Core.Abstractions.Resource` | One independently disposable lease exposing `Resource`, `Path`, `IsValid`, and `Retain()`. | Accessing `Resource` or calling `Retain()` after disposal throws `ObjectDisposedException`. Callers must coordinate concurrent use and disposal of the same handle instance. |
| `IResourceLoader<T>` | `GFramework.Core.Abstractions.Resource` | External loader implementing `CanLoad`, `Load`, `LoadAsync`, and `Unload`. | **Externally owned**: `ResourceManager` never disposes loaders. Keep loaders alive until every issued lease has been disposed, even after manager shutdown completes. |
| `ManualReleaseStrategy` / `AutoReleaseStrategy` | `GFramework.Core.Resource` | Controls whether zero-lease unpinned entries unload automatically (`ManualReleaseStrategy` is default). | Set via `SetReleaseStrategy(IResourceReleaseStrategy)`. |
| `PreloadAsync<T>` / `Unload<T>` / `UnloadAll()` | `GFramework.Core.Abstractions.Resource` | Pins preloaded assets or unloads entries with zero active leases and zero pending reservations. | `Unload<T>` returns `false` if any lease or reservation is still active. |
| `DisposeAsync()` / `Dispose()` | `GFramework.Core.Resource` | Shuts down the manager and aggregates any closing unload errors in `AggregateException`. | Prefer `DisposeAsync()` whenever asynchronous loaders or host synchronization contexts are involved. |

## Pitfalls & Best Practices

::: danger Never Discard or Dereference a Lease Inline (`GF_Life_001`)
Writing `(await manager.AcquireAsync<Texture>("hero.png")).Resource` discards the `IResourceHandle<T>` immediately, permanently leaking the reference count so the resource can never be unloaded. Installing `GeWuYou.GFramework.Analyzers` enables error diagnostic **`GF_Life_001`**, which breaks the build whenever a handle from `IResourceManager` or `IResourceHandle<T>.Retain()` is not captured and disposed.
:::

::: warning Return Leases Before Disposing Loaders or DI Containers
Because `ResourceManager.DisposeAsync()` does not block waiting for consumer-held leases, disposing a DI `ServiceProvider` that owns a native `IResourceLoader<T>` while leases are still live will cause late `lease.Dispose()` calls to unload through a disposed loader. Always dispose all consumer leases before shutting down the container.
:::

::: warning Loader Thread Affinity
`ResourceManager` does not automatically marshal callbacks onto an engine thread (`ConfigureAwait(false)` is used internally). If an engine requires resource loading or unloading on the main thread, your `IResourceLoader<T>` adapter must handle thread affinity explicitly.
:::

## Related Topics

- [Godot Resource Integration](../godot/resource.md) — Engine-aware `ResourceLoader` adapters for Godot.
- [Resource Management Tutorial](../tutorials/resource-management.md) — Guided patterns for scene-scoped leases and preloading.
- [Static Analyzers](../analyzers/index.md) — Compile-time enforcement via `GF_Life_001`.
- [Object Pools](./pool.md) — Reuse resettable mutable objects by key.
