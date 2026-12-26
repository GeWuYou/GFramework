---
title: "Load Godot Resources"
description: "Index Godot Resource assets by stable key with GodotResourceRepository and cache optional render-path assets with GodotAssetCache."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotResourceRepository<TKey, TResource>", "IResourceRepository<TKey, TResource>", "GodotAssetCache", "IGodotResourceLoaderBackend", "GodotThreadedResourceLoader", "GodotThreadedLoadProgress", "IGodotThreadedResourceLoaderBackend"]
difficulty: "intermediate"
---

# Load Godot Resources {#overview}

GFramework provides three complementary resource tools depending on how your project loads and releases assets:

| Tool | Best For | Lifetime Model |
| --- | --- | --- |
| `GodotResourceRepository<TKey, TResource>` | Static lookup catalogs of `.tres` / `.res` `Resource` assets implementing `IHasKey<TKey>` | Loaded once at startup (`LoadFromPath` / `LoadFromPathRecursive`), held until `Clear()` |
| `GodotAssetCache` | Optional `res://` textures, shaders, fonts, audio streams, and derived variants queried on UI/2D hot paths | Lazy load + negative caching (`cacheMissing: true`), cleared/disposed on host shutdown |
| `GodotThreadedResourceLoader` | Async background loading of heavy scenes or resources with progress reporting, cancellation, and additive scene mounting | Wraps `ResourceLoader.LoadThreaded*`; preserves Godot main-thread context on await |
| Core `IResourceManager` (`IResourceHandle<T>`) | Shared heavy assets that must unload deterministically when all scene consumers release their leases | Reference-counted leases via `AcquireAsync<T>` / `Retain()` (see [Core resource leases](../core/resource.md)) |

## Keyed Resource Catalog (`GodotResourceRepository<TKey, TResource>`)

Derive your `Resource` subclass with `IHasKey<TKey>`, assign stable application keys, populate `GodotResourceRepository<TKey, TResource>` during a Godot-ready startup component, and inject the repository into consumers:

<<< ../../Samples/GodotIntegration/GettingStarted/QuickStartResources.cs{csharp}

- Use `LoadFromPath(paths)` or `LoadFromPathRecursive(paths)` to scan directories for `.tres` and `.res` files automatically; duplicate keys log a warning during directory scan and throw `InvalidOperationException` when added explicitly via `Add(key, value)`.
- Use `Get(key)` (throws `KeyNotFoundException` if missing) or `TryGet(key, out var resource)` for lookups, and `GetAll()` to inspect all loaded entries.

## Lazy Loading, Negative Caching, and Derived Variants (`GodotAssetCache`)

When UI or 2D presentation code repeatedly queries optional `res://` textures, shaders, fonts, audio streams, or derived variants (such as recolored textures or parsed atlas metadata) on hot render paths, use `GFramework.Godot.Data.GodotAssetCache`:

```csharp
using GFramework.Godot.Data;

using var cache = new GodotAssetCache();
if (cache.TryGetTexture("res://assets/ui/panel.png", out var texture))
{
    sprite.Texture = texture;
}

var material = cache.TryCreateShaderMaterial("res://shaders/glow.gdshader");
```

- **Negative caching by default (`cacheMissing: true`)**: Missing paths are probed once instead of calling `ResourceLoader.Exists` every frame.
- **Typed isolation**: Resource entries are isolated by `(typeof(TResource), resourcePath)` with helpers `TryGet<TResource>`, `TryGetTexture`, `TryGetShader`, `TryGetFont`, `TryGetAudioStream`, and `TryCreateShaderMaterial`.
- **Derived variants & value-type metadata**:
  - `TryGetOrAddVariant<TKey, TValue>(key, factory, out var value)` caches reference-type derived objects. Factories execute **outside** the cache lock so they may safely call `TryGet` on the same cache without deadlocking (keep factories idempotent).
  - `GetOrAddMetadata<TKey, TValue>(key, factory)` caches value-type (`struct`) metadata (default values count as valid hits).
- **Scoped invalidation & in-flight ticket revocation**: `Invalidate(resourcePath)`, `InvalidateVariant<TKey, TValue>(key)`, `InvalidateMetadata<TKey, TValue>(key)`, and `Clear()` revoke matching in-flight load tickets. An earlier caller still receives its loaded result, but stale results can never repopulate the cache after invalidation. Resource keys and derived variant keys invalidate independently.

::: tip Safe Shutdown Cleanup
Call `cache.Clear()` or `cache.Dispose()` on the Godot main thread during host shutdown after stopping render consumers. `GodotAssetCache` clears its managed references without forcibly disposing shared `ResourceLoader` instances, allowing Godot's reference counting to reclaim them safely.
:::

## Threaded Background Loading & Additive Scenes (`GodotThreadedResourceLoader`)

Use `GFramework.Godot.Data.GodotThreadedResourceLoader` to load heavy `PackedScene` or `Resource` assets off the main thread via `ResourceLoader.LoadThreadedRequest`/`LoadThreadedGetStatus`/`LoadThreadedGet` while reporting monotonic `GodotThreadedLoadProgress` snapshots and honoring `CancellationToken`:

```csharp
using GFramework.Godot.Data;
using Godot;

var loader = new GodotThreadedResourceLoader();
var progress = new Progress<GodotThreadedLoadProgress>(p => loadingBar.Value = p.Progress * 100.0);

// Load a resource asynchronously without blocking the render thread
var texture = await loader.LoadAsync<Texture2D>("res://assets/world/map.png", progress, cancellationToken: ct);

// Or load and mount an additive scene under an existing parent node
Node overlay = await loader.LoadSceneAdditiveAsync("res://scenes/hud_overlay.tscn", hudHost, progress, cancellationToken: ct);
```

Inject `IGodotThreadedResourceLoaderBackend` (and optionally a custom poll delay delegate) to unit-test progress reporting, cancellation, type validation, and additive load orchestration (`LoadAdditiveAsync<TScene, TNode>`) in standard NUnit without a live Godot runtime.

## Key APIs & Contracts

| Type | Namespace | Threading | Ownership / Disposal |
| --- | --- | --- | --- |
| `GodotResourceRepository<TKey, TResource>` | `GFramework.Godot.Data` | Godot main thread for `LoadFromPath*` | Holds `Resource` references until `Remove` / `Clear`. |
| `GodotAssetCache` | `GFramework.Godot.Data` | Godot main thread with default `ResourceLoader` backend; lock-safe dictionary | Implements `IDisposable`; `Dispose()` clears entries and revokes pending tickets. |
| `IGodotResourceLoaderBackend` | `GFramework.Godot.Data` | Backend-defined | Test seam for injecting fake loaders in unit tests. |
| `GodotThreadedResourceLoader` | `GFramework.Godot.Data` | Invoked from Godot main thread; preserves sync context across poll awaits | Stateless coordinator; caller owns mounted additive scene nodes. |

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Manage Resources Between Scenes", "description": "Use IResourceManager and Retain() to hand off leased assets across scene transitions.", "href": "/tutorials/resource-management", "badge": "Tutorial" },
  { "title": "Core Resource Leases", "description": "Configure custom loaders, AutoReleaseStrategy, and ManualReleaseStrategy.", "href": "/core/resource", "badge": "Core" },
  { "title": "Minimal Godot Tutorial", "description": "See QuickStartResources initialized before UI routes open.", "href": "/tutorials/godot-integration", "badge": "Quick Start" },
  { "title": "Godot Storage Paths", "description": "Understand res:// vs user:// boundaries for raw files and saves.", "href": "/godot/storage", "badge": "Storage" }
]' />
