---
title: "Load Godot Resources"
description: "Choose the right resource strategy across GodotResourceRepository, GodotAssetCache, and v4.0 GodotThreadedResourceLoader for smooth progress bars, cancellation, and additive scene loading."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotResourceRepository<TKey, TResource>", "IResourceRepository<TKey, TResource>", "GodotAssetCache", "IGodotResourceLoaderBackend", "GodotThreadedResourceLoader", "GodotThreadedLoadProgress", "GodotThreadedLoadStatus", "IGodotThreadedResourceLoaderBackend"]
difficulty: "intermediate"
---

# Load Godot Resources {#overview}

Calling `GD.Load<PackedScene>(path)` inline works until your project hits real content scale—at which point three distinct resource problems show up fast:

- Loading a heavy level synchronously freezes the main thread for hundreds of milliseconds and stalls your loading screen;
- UI or 2D presentation hot paths probe optional icons, skins, or shaders every frame, repeatedly hitting `ResourceLoader.Exists` for missing files;
- Static `.tres` data assets scatter hardcoded paths across a dozen scripts and break the moment you reorganize folders.

GFramework provides three complementary Godot resource tools with clear lifetime boundaries, alongside Core's reference-counted lease manager.

## Choosing the right tool—and when not to use one {#choosing-tool}

| Tool | Best for | Lifetime model | Avoid using for |
| --- | --- | --- | --- |
| `GodotResourceRepository<TKey, TResource>` | Static `.tres` / `.res` catalogs implementing `IHasKey<TKey>` (cards, item definitions, level metadata) | Indexed once at startup (`LoadFromPath` / `LoadFromPathRecursive`), held until `Clear()` | Hundreds of megabytes of per-level scenes or textures that must unload between levels |
| `GodotAssetCache` | Optional `res://` textures, shaders, fonts, audio streams, and derived variants queried on UI/2D hot paths | Lazy load + negative caching (`cacheMissing: true`), cleared/disposed on host shutdown | Replacing async background loading for heavy scenes |
| `GodotThreadedResourceLoader` | Off-thread loading of heavy `PackedScene` / `Resource` assets with progress UI, cancellation, and additive scene mounting | Wraps `ResourceLoader.LoadThreaded*`; stateless coordinator; mounted nodes belong to caller | Tiny 20 KB icons where direct load or `GodotAssetCache` is simpler |
| Core `IResourceManager` | Shared heavy assets that must unload deterministically when all consumers release leases | Reference-counted leases via `AcquireAsync<T>` / `Retain()` (see [Core resource leases](../core/resource.md)) | Small static assets that stay resident for the whole session |

## Keyed static resource catalog (`GodotResourceRepository`) {#resource-repository}

Have your custom `Resource` implement `IHasKey<TKey>` with a stable application key (such as `"welcome"` or `"hero_archer"`), populate `GodotResourceRepository<TKey, TResource>` during startup, and inject `IResourceRepository<TKey, TResource>` into consumers:

<<< ../../Samples/GodotIntegration/GettingStarted/QuickStartResources.cs{csharp}

- Use `LoadFromPath(paths)` or `LoadFromPathRecursive(paths)` to scan directories for `.tres` and `.res` files automatically. Directory scans log a warning on duplicate keys and keep the existing entry, whereas explicit `Add(key, value)` throws `InvalidOperationException`.
- Query entries with `Get(key)` (throws `KeyNotFoundException` if missing) or `TryGet(key, out var resource)`, and inspect everything with `GetAll()`.

## Hot-path lazy loading & negative caching (`GodotAssetCache`) {#asset-cache}

When HUD, inventory, or 2D presentation code repeatedly resolves optional textures, shaders, or derived data (such as recolored textures or parsed metadata), use `GFramework.Godot.Data.GodotAssetCache`:

```csharp
using GFramework.Godot.Data;
using Godot;

public sealed class IconPresentationCache : IDisposable
{
    private readonly GodotAssetCache _cache = new(cacheMissing: true);

    public Texture2D? ResolveItemIcon(string itemId)
    {
        var path = $"res://assets/icons/{itemId}.png";
        return _cache.TryGetTexture(path, out var texture) ? texture : null;
    }

    public ShaderMaterial? CreateHighlightMaterial()
    {
        // Caches the Shader once and creates an independent ShaderMaterial per caller
        return _cache.TryCreateShaderMaterial("res://shaders/glow.gdshader");
    }

    public Vector2I GetCachedTextureSize(string path)
    {
        // Value-type metadata cache: even default(Vector2I) counts as a valid cache hit
        return _cache.GetOrAddMetadata(path, p =>
            _cache.TryGetTexture(p, out var tex) ? tex.GetSize().Floor() is var s ? new Vector2I((int)s.X, (int)s.Y) : Vector2I.Zero : Vector2I.Zero);
    }

    public void Dispose() => _cache.Dispose();
}
```

- **Negative caching by default (`cacheMissing: true`)**: Missing paths are probed once instead of hitting `ResourceLoader.Exists` every frame.
- **Type-and-path isolation**: Entries are keyed by `(typeof(TResource), resourcePath)` with helpers `TryGet<TResource>`, `TryGetTexture`, `TryGetShader`, `TryGetFont`, `TryGetAudioStream`, and `TryCreateShaderMaterial`.
- **Deadlock-free derived variants**: `TryGetOrAddVariant<TKey, TValue>(key, factory, out var value)` and `GetOrAddMetadata<TKey, TValue>(key, factory)` run factories **outside** the cache lock so a factory may safely call `TryGet` on the same cache (keep factories idempotent).
- **Scoped invalidation & ticket revocation**: `Invalidate(resourcePath)`, `InvalidateVariant<TKey, TValue>(key)`, `InvalidateMetadata<TKey, TValue>(key)`, and `Clear()` revoke matching in-flight load tickets so stale results from earlier calls can never repopulate the cache.

::: tip Safe shutdown cleanup
Call `cache.Clear()` or `cache.Dispose()` on the Godot main thread during shutdown after stopping render consumers. `GodotAssetCache` drops managed references without forcibly disposing shared `ResourceLoader` assets, letting Godot's reference counting reclaim them safely.
:::

## Threaded background loading & additive scenes (`GodotThreadedResourceLoader`) {#threaded-loader}

Added in v4.0, `GFramework.Godot.Data.GodotThreadedResourceLoader` wraps `ResourceLoader.LoadThreadedRequest`, `LoadThreadedGetStatus`, and `LoadThreadedGet` to stream heavy scenes and resources off the main thread with monotonic progress reporting, cancellation support, and **additive scene** mounting.

```mermaid
sequenceDiagram
    participant UI as Loading UI / Orchestrator (Main Thread)
    participant Loader as GodotThreadedResourceLoader
    participant Godot as ResourceLoader (Worker Thread)
    UI->>Loader: LoadSceneAdditiveAsync(path, host, progress, ct)
    Loader->>Godot: LoadThreadedRequest(path, "PackedScene", useSubThreads, cacheMode)
    loop Every PollInterval (default 16ms), preserving main-thread context
        Loader->>Godot: LoadThreadedGetStatus(path, out rawProgress)
        Loader-->>UI: IProgress.Report(monotonic GodotThreadedLoadProgress)
    end
    Godot-->>Loader: GodotThreadedLoadStatus.Loaded
    Loader->>Godot: LoadThreadedGet(path)
    Loader->>UI: Check CancellationToken -> Instantiate() -> parent.AddChild(node)
```

### Progress UI & cancellation pattern {#threaded-progress-cancel}

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Godot.Data;
using Godot;

public partial class LevelStreamController : Node
{
    private readonly GodotThreadedResourceLoader _loader = new();
    private CancellationTokenSource? _loadCts;

    public async Task<Node?> LoadZoneAdditiveAsync(
        string scenePath,
        Node worldHost,
        ProgressBar loadingBar,
        Label statusLabel)
    {
        CancelCurrentLoad();
        _loadCts = new CancellationTokenSource();

        var progress = new Progress<GodotThreadedLoadProgress>(snapshot =>
        {
            loadingBar.Value = snapshot.Progress * 100.0;
            statusLabel.Text = snapshot.Status switch
            {
                GodotThreadedLoadStatus.InProgress => $"Loading {snapshot.Progress:P0}",
                GodotThreadedLoadStatus.Loaded => "Loaded",
                GodotThreadedLoadStatus.Failed => "Load failed",
                _ => "Preparing...",
            };
        });

        try
        {
            // Only calls Instantiate() and worldHost.AddChild(...) if not cancelled
            return await _loader.LoadSceneAdditiveAsync(
                scenePath,
                worldHost,
                progress,
                useSubThreads: true,
                cancellationToken: _loadCts.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // Player backed out to the main menu—abandon mount safely
            return null;
        }
    }

    public void CancelCurrentLoad()
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = null;
    }

    public override void _ExitTree() => CancelCurrentLoad();
}
```

Alongside `LoadSceneAdditiveAsync`, `GodotThreadedResourceLoader` exposes two direct entry points:
- **`LoadAsync<TResource>(resourcePath, progress, typeHint, useSubThreads, cacheMode, cancellationToken)`**: Loads any reference-type resource (`Texture2D`, `PackedScene`, `AudioStream`) and validates its runtime type, reporting `GodotThreadedLoadStatus.Failed` and throwing `InvalidOperationException` on mismatch.
- **`LoadAdditiveAsync<TScene, TNode>(scenePath, instantiate, attach, progress, useSubThreads, cacheMode, cancellationToken)`**: Accepts custom instantiation and attach delegates. Paired with a fake `IGodotThreadedResourceLoaderBackend` and custom `delayAsync` delegate, you can unit-test monotonic progress, failure paths, and post-cancel non-attachment in milliseconds without Godot.

::: warning Keep polling on the Godot main-thread context
`GodotThreadedResourceLoader` explicitly awaits with `.ConfigureAwait(true)` so `GetResource`, progress updates, and `parent.AddChild(node)` resume on the caller's Godot main thread. Keep `.ConfigureAwait(true)` (or omit it) in your calling node methods as well.
:::

## Core APIs & contracts {#api-contracts}

| Type | Namespace | Threading | Ownership & disposal |
| --- | --- | --- | --- |
| `GodotResourceRepository<TKey, TResource>` | `GFramework.Godot.Data` | `LoadFromPath*` on Godot main thread | Holds resource references until `Remove` / `Clear`. |
| `GodotAssetCache` | `GFramework.Godot.Data` | Default backend on Godot main thread; dictionary protected by lock | Implements `IDisposable`; `Dispose()` clears entries and revokes in-flight tickets. |
| `GodotThreadedResourceLoader` | `GFramework.Godot.Data` | Start and resume on Godot main thread; preserves `SynchronizationContext` | Stateless coordinator; mounted additive nodes belong to parent / caller. |
| `GodotThreadedLoadProgress` / `GodotThreadedLoadStatus` | `GFramework.Godot.Data` | Immutable value struct & enum | Carries monotonic `(ResourcePath, Progress, Status)` snapshots. |
| `IGodotResourceLoaderBackend` / `IGodotThreadedResourceLoaderBackend` | `GFramework.Godot.Data` | Implementation-defined | Test seams for injecting fake loaders in pure C# unit tests. |

## Common pitfalls {#pitfalls}

1. **Adding `.ConfigureAwait(false)` around `LoadAsync` in a Godot node**: Resuming on a thread-pool thread and touching `ProgressBar.Value` or `AddChild` crashes or corrupts scene state. Turn on the `GodotStrict` preset so `GF_Life_003` blocks this at compile time.
2. **Forgetting to cancel in-flight `LoadSceneAdditiveAsync` on scene exit**: If the host leaves the tree while a background load finishes, an uncancelled task can try mounting onto a freeing parent. Tie a `CancellationTokenSource` to the host and cancel it in `_ExitTree()`.
3. **Stale negative hits in `GodotAssetCache` after hot-reloading files**: If you generate or replace an asset at runtime, call `cache.Invalidate(resourcePath)` (plus any matching `InvalidateVariant` / `InvalidateMetadata`) so negative caching does not keep reporting it missing.
4. **Turning on `useSubThreads: true` for scenes with cyclic sub-resources**: Godot's sub-threaded loader can be sensitive to cyclic dependencies. If a specific scene stalls or errors with `useSubThreads: true`, retry with the default `useSubThreads: false` to isolate dependency issues.

## Where to go next {#next-steps}

<NextStepCards :columns="2" :items='[
  { "title": "Godot Rendering & Viewports", "description": "Chain GodotShaderPrewarmer right after async loading to eliminate first-frame shader hitches.", "href": "/godot/rendering", "badge": "Performance" },
  { "title": "Manage Resources Between Scenes", "description": "Hand off reference-counted leases safely across scene transitions with IResourceManager.", "href": "/tutorials/resource-management", "badge": "Tutorial" },
  { "title": "Core Resource Leases", "description": "Configure AutoReleaseStrategy, ManualReleaseStrategy, and custom loaders.", "href": "/core/resource", "badge": "Core" },
  { "title": "Godot Storage Paths", "description": "Separate read-only res:// assets from writable user:// saves and configs.", "href": "/godot/storage", "badge": "Storage" }
]' />
