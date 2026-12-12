---
title: "加载 Godot 资源"
description: "用类型化资源仓储按业务键访问 Godot 资源。"
---

# 加载 Godot 资源 {#overview}

通过 `GodotResourceRepository<TKey, TResource>` 管理 `Resource` 资产。为需要按 ID 读取的资源定义稳定业务键，在 Godot 可访问资源的阶段准备仓储，再把仓储传给使用方。

<<< ../../../Samples/GodotIntegration/GettingStarted/QuickStartResources.cs{csharp}

以仓储处理项目资源的索引。在需要跨使用方跟踪获取和卸载时，使用[Core 资源租约](../core/resource.md)及相应加载器。

## 按需懒加载与负缓存（`GodotAssetCache`）

当界面或 2D 表现层需要在渲染热路径反复查询可选 `res://` 贴图、着色器、字体或派生变体（如染色贴图、解析后的图集元数据）时，使用 `GodotAssetCache`：

- 默认开启负缓存（`cacheMissing: true`），缺失路径仅探测一次，避免每帧重复触发 `ResourceLoader.Exists`。
- 按 `(Type, Path)` 隔离缓存并提供 `TryGetTexture`、`TryGetShader`、`TryGetFont`、`TryGetAudioStream` 与 `TryCreateShaderMaterial`。
- 通过 `TryGetOrAddVariant` 缓存自定义派生变体（工厂在锁外执行，可安全回调 `TryGet`），并在宿主关闭时调用 `Clear()` 或 `Dispose()` 统一释放引用。

```csharp
using var cache = new GodotAssetCache();
if (cache.TryGetTexture("res://assets/ui/panel.png", out var texture))
{
    sprite.Texture = texture;
}
```

## 变体失效

值类型元数据使用 `GetOrAddMetadata` 和 `InvalidateMetadata`。单路径或变体失效撤销对应的在途加载票据，先前调用者仍能得到结果，但该结果不会回填缓存。资源和派生键分别失效。
