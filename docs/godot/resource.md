---
title: "Load Godot resources"
description: "Access Godot resources by application key through a typed repository."
---

# Load Godot resources {#overview}

Use a `GodotResourceRepository<TKey, TResource>` for `Resource` assets. Give indexed resources stable application keys. Prepare the repository at a Godot stage that can access resources and pass it to consumers.

<<< ../../Samples/GodotIntegration/GettingStarted/QuickStartResources.cs{csharp}

Use the repository to index project assets. For acquisition and unloading across consumers, use [Core resource leases](../core/resource.md) with a suitable loader.

## Lazy loading and negative caching (`GodotAssetCache`)

When UI or 2D presentation code repeatedly queries optional `res://` textures, shaders, fonts, or derived variants (such as recolored textures or parsed metadata) on hot render paths, use `GodotAssetCache`:

- Negative caching is enabled by default (`cacheMissing: true`) so missing paths are probed once instead of calling `ResourceLoader.Exists` every frame.
- Cache entries are isolated by `(Type, Path)` with typed helpers (`TryGetTexture`, `TryGetShader`, `TryGetFont`, `TryGetAudioStream`, `TryCreateShaderMaterial`).
- Store derived variants with `TryGetOrAddVariant` (factories run outside the cache lock and may re-enter `TryGet`), and call `Clear()` or `Dispose()` during host shutdown.

```csharp
using var cache = new GodotAssetCache();
if (cache.TryGetTexture("res://assets/ui/panel.png", out var texture))
{
    sprite.Texture = texture;
}
```

## Metadata and variants

GetOrAddMetadata caches value types. InvalidateMetadata and InvalidateVariant revoke outstanding loads for the selected key. An earlier caller may still receive the old result, but it cannot repopulate the cache.
