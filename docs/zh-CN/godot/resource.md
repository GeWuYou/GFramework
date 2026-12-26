---
title: "加载 Godot 资源"
description: "通过 GodotResourceRepository 按业务键索引 Godot Resource，并通过 GodotAssetCache 在渲染热路径按需懒加载与负缓存可选资产。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotResourceRepository<TKey, TResource>", "IResourceRepository<TKey, TResource>", "GodotAssetCache", "IGodotResourceLoaderBackend", "GodotThreadedResourceLoader", "GodotThreadedLoadProgress", "IGodotThreadedResourceLoaderBackend"]
difficulty: "intermediate"
---

# 加载 Godot 资源 {#overview}

按资源加载与释放策略的不同，GFramework 在 Godot 侧提供三类互补能力：

| 工具 | 适用场景 | 生命周期模型 |
| --- | --- | --- |
| `GodotResourceRepository<TKey, TResource>` | 实现 `IHasKey<TKey>` 的 `.tres` / `.res` 静态配置资源目录 | 启动阶段一次性索引（`LoadFromPath` / `LoadFromPathRecursive`），持有至 `Clear()` |
| `GodotAssetCache` | UI 或 2D 表现层渲染热路径反复查询的可选 `res://` 贴图、着色器、字体与派生变体 | 按需懒加载 + 负缓存（`cacheMissing: true`），宿主退出时 `Clear()` / `Dispose()` |
| `GodotThreadedResourceLoader` | 大型场景或资源的后台线程异步加载、单调进度上报、取消控制与叠加场景挂载 | 封装 `ResourceLoader.LoadThreaded*`；等待期间保留 Godot 主线程同步上下文 |
| Core `IResourceManager`（`IResourceHandle<T>`） | 需要随场景使用方退出而精确引用计数卸载的大型共享资产 | 租约制（`AcquireAsync<T>` / `Retain()`，详见[Core 资源租约](../core/resource.md)） |

## 类型化资源目录（`GodotResourceRepository<TKey, TResource>`）

让自定义 `Resource` 实现 `IHasKey<TKey>` 并赋予稳定业务键，在 Godot 可访问资源的启动组件中填充 `GodotResourceRepository<TKey, TResource>`，再将其注入使用方：

<<< ../../../Samples/GodotIntegration/GettingStarted/QuickStartResources.cs{csharp}

- 可使用 `LoadFromPath(paths)` 或 `LoadFromPathRecursive(paths)` 自动扫描目录中的 `.tres` 与 `.res` 文件；目录扫描遇到重复键会输出警告，显式调用 `Add(key, value)` 遇到重复键会抛出 `InvalidOperationException`。
- 读取时使用 `Get(key)`（缺失抛 `KeyNotFoundException`）或 `TryGet(key, out var resource)`，枚举全部已加载资源使用 `GetAll()`。

## 按需懒加载、负缓存与派生变体（`GodotAssetCache`）

当界面或 2D 表现层需要在渲染热路径反复查询可选 `res://` 贴图、着色器、字体、音频流或派生变体（如染色贴图、解析后的图集元数据）时，使用 `GFramework.Godot.Data.GodotAssetCache`：

```csharp
using GFramework.Godot.Data;

using var cache = new GodotAssetCache();
if (cache.TryGetTexture("res://assets/ui/panel.png", out var texture))
{
    sprite.Texture = texture;
}

var material = cache.TryCreateShaderMaterial("res://shaders/glow.gdshader");
```

- **默认开启负缓存（`cacheMissing: true`）**：缺失路径仅探测一次，避免每帧重复调用 `ResourceLoader.Exists`。
- **按类型与路径隔离**：缓存键为 `(typeof(TResource), resourcePath)`，提供 `TryGet<TResource>`、`TryGetTexture`、`TryGetShader`、`TryGetFont`、`TryGetAudioStream` 与 `TryCreateShaderMaterial`。
- **派生变体与值类型元数据**：
  - `TryGetOrAddVariant<TKey, TValue>(key, factory, out var value)` 用于缓存引用类型派生对象；工厂委托在缓存锁**之外**执行，可安全回调同一缓存上的 `TryGet` 而不死锁（工厂应保持幂等）。
  - `GetOrAddMetadata<TKey, TValue>(key, factory)` 用于缓存值类型（`struct`）元数据，即使返回默认值也视为有效命中。
- **按键失效与在途加载票据撤销**：`Invalidate(resourcePath)`、`InvalidateVariant<TKey, TValue>(key)`、`InvalidateMetadata<TKey, TValue>(key)` 与 `Clear()` 会同时撤销匹配的在途加载票据。先前发起的调用仍会返回结果，但旧结果不会回填缓存。原始资源路径与派生变体键各自独立失效。

::: tip 安全释放时机
在宿主停机且停止渲染消费方后，在 Godot 主线程调用 `cache.Clear()` 或 `cache.Dispose()`。`GodotAssetCache` 只清空托管引用，不会强行 `Dispose` 共享的 `ResourceLoader` 资源实例，交由引擎引用计数安全回收。
:::

## 后台线程加载与叠加场景（`GodotThreadedResourceLoader`）

使用 `GFramework.Godot.Data.GodotThreadedResourceLoader` 封装 `ResourceLoader.LoadThreadedRequest` / `LoadThreadedGetStatus` / `LoadThreadedGet`，在后台线程加载大型 `PackedScene` 或 `Resource`，同时提供单调递增的 `GodotThreadedLoadProgress` 进度报告、取消控制与叠加场景（Additive Scene）挂载：

```csharp
using GFramework.Godot.Data;
using Godot;

var loader = new GodotThreadedResourceLoader();
var progress = new Progress<GodotThreadedLoadProgress>(p => loadingBar.Value = p.Progress * 100.0);

// 异步加载资源而不阻塞渲染主线程
var texture = await loader.LoadAsync<Texture2D>("res://assets/world/map.png", progress, cancellationToken: ct);

// 或异步加载并以叠加方式挂载子场景到指定父节点
Node overlay = await loader.LoadSceneAdditiveAsync("res://scenes/hud_overlay.tscn", hudHost, progress, cancellationToken: ct);
```

在标准 NUnit 单元测试中可注入 `IGodotThreadedResourceLoaderBackend`（以及可选的自定义轮询延迟委托），无需真实 Godot 运行时即可测试进度上报、取消、类型校验与通用叠加编排（`LoadAdditiveAsync<TScene, TNode>`）。

## 核心 API 与契约

| 类型 | 命名空间 | 线程要求 | 所有权与释放 |
| --- | --- | --- | --- |
| `GodotResourceRepository<TKey, TResource>` | `GFramework.Godot.Data` | `LoadFromPath*` 需在 Godot 主线程执行 | 持有 `Resource` 引用直至 `Remove` / `Clear`。 |
| `GodotAssetCache` | `GFramework.Godot.Data` | 默认 `ResourceLoader` 后端需在 Godot 主线程调用；字典受互斥锁保护 | 实现 `IDisposable`；`Dispose()` 清空缓存并撤销在途票据。 |
| `IGodotResourceLoaderBackend` | `GFramework.Godot.Data` | 由后端决定 | 单元测试注入假资源加载器的测试接缝。 |
| `GodotThreadedResourceLoader` | `GFramework.Godot.Data` | 在 Godot 主线程发起与恢复；轮询等待不切换出主线程上下文 | 无状态协调器；挂载后的叠加场景节点归调用方管理。 |

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "在场景间管理资源", "description": "使用 IResourceManager 与 Retain() 在场景切换间安全移交资源租约。", "href": "/tutorials/resource-management", "badge": "教程" },
  { "title": "Core 资源租约", "description": "配置自定义加载器、AutoReleaseStrategy 与 ManualReleaseStrategy。", "href": "/core/resource", "badge": "Core" },
  { "title": "最小 Godot 接入教程", "description": "查看 QuickStartResources 如何在 UI 路由打开前完成初始化。", "href": "/tutorials/godot-integration", "badge": "快速开始" },
  { "title": "Godot 读写路径", "description": "区分 res:// 与 user:// 在原始文件与存档中的边界。", "href": "/godot/storage", "badge": "存储" }
]' />
