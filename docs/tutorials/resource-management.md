---
title: "Manage Resources Between Scenes"
description: "Acquire typed resource leases per scene consumer, transfer ownership across transitions with Retain(), and verify deterministic unloading."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Godot"]
host: ".NET 8 / 9 / 10 (Host-agnostic) & Godot 4.8 .NET"
key_apis: ["ResourceManager", "IResourceManager", "IResourceHandle<T>", "IResourceLoader<T>", "AutoReleaseStrategy", "ManualReleaseStrategy"]
difficulty: "intermediate"
---

# Manage Resources Between Scenes {#overview}

When Scene A transitions to Scene B and both scenes share a heavy asset (for example a tileset atlas or audio bank), naive loading either reloads the asset twice or unloads it while Scene B still needs it. `GFramework.Core.Resource.ResourceManager` solves this with independent, reference-counted leases (`IResourceHandle<T>`): each consumer owns its own lease, and calling `Retain()` hands off an independent lease to the next scene **before** the previous scene disposes its own.

```mermaid
sequenceDiagram
    participant SceneA as "Scene A (Outgoing)"
    participant RM as "ResourceManager (AutoReleaseStrategy)"
    participant Loader as "IResourceLoader<T>"
    participant SceneB as "Scene B (Incoming)"
    SceneA->>RM: "AcquireAsync<Atlas>(path)"
    RM->>Loader: "LoadAsync(path) (1st load)"
    RM-->>SceneA: "leaseA (refCount = 1)"
    SceneA->>SceneB: "leaseB = leaseA.Retain() (refCount = 2)"
    SceneA->>RM: "leaseA.Dispose() (refCount = 1, stays loaded)"
    Note over SceneB: "Scene B uses leaseB.Resource without reloading"
    SceneB->>RM: "leaseB.Dispose() (refCount = 0)"
    RM->>Loader: "Unload(resource) (Unloaded once)"
```

## Prerequisites & Goal

- **Prerequisites**: .NET 8 / 9 / 10 SDK and `GeWuYou.GFramework.Core` (add `GeWuYou.GFramework.Godot` when wrapping Godot `ResourceLoader` on the main thread).
- **Goal**: Acquire a lease in Scene A, transfer ownership to Scene B via `Retain()`, dispose Scene A's lease without triggering an unload, and verify the loader unloads the asset once Scene B exits.

## Step-by-Step Lease Handoff

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Resource;
using GFramework.Core.Resource;

public sealed class FakeAtlas(string path)
{
    public string Path { get; } = path;
}

public sealed class CountingAtlasLoader : IResourceLoader<FakeAtlas>
{
    public int LoadCount { get; private set; }
    public int UnloadCount { get; private set; }

    public FakeAtlas Load(string path)
    {
        LoadCount++;
        return new FakeAtlas(path);
    }

    public Task<FakeAtlas> LoadAsync(string path) => Task.FromResult(Load(path));

    public void Unload(FakeAtlas resource) => UnloadCount++;
}

public static class SceneResourceTransitionExample
{
    public static async Task RunAsync(CancellationToken cancellationToken = default)
    {
        var loader = new CountingAtlasLoader();
        await using var resources = new ResourceManager();
        resources.RegisterLoader(loader);
        resources.SetReleaseStrategy(new AutoReleaseStrategy());

        // 1. Scene A acquires its own lease (LoadCount == 1)
        var sceneALease = await resources.AcquireAsync<FakeAtlas>("atlases/world", cancellationToken);

        // 2. Before Scene A exits, create an independent lease for Scene B
        var sceneBLease = sceneALease.Retain();

        // 3. Scene A exits and disposes its lease; asset remains loaded because Scene B still holds a lease
        sceneALease.Dispose();
        // loader.LoadCount == 1, loader.UnloadCount == 0, resources.LoadedResourceCount == 1

        // 4. Scene B uses its lease safely, then exits and disposes it
        _ = sceneBLease.Resource.Path;
        sceneBLease.Dispose();
        // loader.UnloadCount == 1, resources.LoadedResourceCount == 0
    }
}
```

::: warning Important Ownership & Threading Rules
- **Return every lease before disposing the host/DI container**: `ResourceManager` keeps externally registered loaders owned by the caller; a loader's `Unload` capability must remain valid until every issued `IResourceHandle<T>` is disposed.
- **No automatic engine thread dispatch**: `ResourceManager` does not dispatch loader callbacks to Godot's main thread. If your loader touches Godot native APIs, dispatch explicitly via `IGameDispatcher`.
- **Choose the right release strategy**: `ResourceManager` defaults to `ManualReleaseStrategy` (requiring explicit `Unload<T>` / `UnloadAll()`); switch to `AutoReleaseStrategy` when assets should unload automatically as soon as their last lease is disposed. Note that `PreloadAsync<T>` pins an entry until explicit `Unload<T>` or manager disposal.
:::

## Verification Checklist

Write a small unit test around your transition flow (using a counting `IResourceLoader<T>` like `CountingAtlasLoader` above) and assert:
1. **Single load**: `LoadCount` stays `1` across Scene A acquisition and Scene B handoff.
2. **Safe cancellation**: Cancelling one caller's `AcquireAsync<T>(path, ct)` cancels only that waiter without breaking concurrent waiters sharing the same in-flight load.
3. **Invalidated lease guard**: Accessing `leaseA.Resource` after `leaseA.Dispose()` throws while `leaseB.IsValid` remains `true`.
4. **Deterministic unload**: `UnloadCount` increments to `1` and `LoadedResourceCount` drops to `0` only after `sceneBLease.Dispose()`.

Run Core resource tests from the repository root to inspect full reference scenarios:

```bash
dotnet test GFramework.Core.Tests -c Release --filter "FullyQualifiedName~Resource"
```

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Core Resource Leases", "description": "Full API reference for ResourceManager, strategies, and preloading.", "href": "/core/resource", "badge": "Core" },
  { "title": "Load Godot Resources", "description": "Compare GodotResourceRepository, GodotAssetCache, and Core resource leases.", "href": "/godot/resource", "badge": "Godot" },
  { "title": "Mount Godot Scenes", "description": "Connect resource ownership to SceneRouter scene lifecycles.", "href": "/godot/scene", "badge": "Scenes" }
]' />
