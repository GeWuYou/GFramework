---
title: "加载 Godot 资源"
description: "按生命周期与性能边界选用 GodotResourceRepository、GodotAssetCache 与 v4.0 GodotThreadedResourceLoader，优雅实现后台加载进度条、取消控制与叠加场景挂载。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotResourceRepository<TKey, TResource>", "IResourceRepository<TKey, TResource>", "GodotAssetCache", "IGodotResourceLoaderBackend", "GodotThreadedResourceLoader", "GodotThreadedLoadProgress", "GodotThreadedLoadStatus", "IGodotThreadedResourceLoaderBackend"]
difficulty: "intermediate"
---

# 加载 Godot 资源 {#overview}

在 Godot 里随手写一句 `GD.Load<PackedScene>(path)` 看似省事，但项目稍微变大后，很快就会撞上三种完全不同的性能与生命周期痛点：

- 切入大地图或高资源量关卡时，同步加载直接把主线程冻住几百毫秒，加载动画卡成 PPT；
- UI 或 2D 渲染热路径每帧查询可选皮肤、着色器或图标，文件不存在时每帧都在反复探测 `ResourceLoader.Exists`；
- 静态配置型 `.tres` 资源散落在十几个脚本的硬编码路径里，重构目录名就大面积失效。

GFramework 在 Godot 侧提供三类职责清晰互补的资源工具，并与 Core 层的租约式卸载机制自然衔接。

## 何时用哪一个（以及何时不要用） {#choosing-tool}

| 工具 | 最适合的场景 | 生命周期模型 | 不要用来做什么 |
| --- | --- | --- | --- |
| `GodotResourceRepository<TKey, TResource>` | 实现 `IHasKey<TKey>` 的静态 `.tres` / `.res` 配置目录（角色卡片、关卡元数据） | 启动期一次性扫描建索引，常驻至 `Clear()` | 不要把几百 MB 的大场景或按关卡卸载的高清贴图全塞进常驻仓储 |
| `GodotAssetCache` | UI / 2D 渲染热路径反复读取的可选 `res://` 贴图、着色器、字体、音频流与派生变体 | 按需懒加载 + 默认负缓存（`cacheMissing: true`），停机时 `Clear()` / `Dispose()` | 不要替代大场景的异步后台加载 |
| `GodotThreadedResourceLoader` | 大型 `PackedScene` / `Resource` 的后台多线程加载、加载条进度上报、取消控制与叠加场景挂载 | 封装 `ResourceLoader.LoadThreaded*`，无状态协调器；挂载后的节点归调用方管理 | 不要拿它去加载几十 KB 的小图标（直接同步或走 `GodotAssetCache` 更干脆） |
| Core `IResourceManager` | 需要跨场景精确引用计数卸载的共享重型资产 | 租约制（`AcquireAsync<T>` / `Retain()`，详见 [Core 资源租约](../core/resource.md)） | 不需要引用计数卸载的小型静态资源无需套租约 |

## 类型化静态资源目录（`GodotResourceRepository`） {#resource-repository}

如果你的自定义 `Resource` 资产在运行期间需要按稳定业务键（例如 `"welcome"`、`"hero_archer"`）快速查找，让资源类实现 `IHasKey<TKey>`，在启动阶段通过 `GodotResourceRepository<TKey, TResource>` 装载目录，再把接口 `IResourceRepository<TKey, TResource>` 注入消费方：

<<< ../../../Samples/GodotIntegration/GettingStarted/QuickStartResources.cs{csharp}

- 使用 `LoadFromPath(paths)` 或 `LoadFromPathRecursive(paths)` 自动扫描目录中的 `.tres` 与 `.res` 文件；扫描遇到重复键会输出警告并保留既有条目，而显式调用 `Add(key, value)` 遇到重复键则会抛出 `InvalidOperationException`。
- 读取时用 `Get(key)`（缺失抛 `KeyNotFoundException`）或 `TryGet(key, out var resource)`，遍历全部资源用 `GetAll()`。

## 渲染热路径懒加载与负缓存（`GodotAssetCache`） {#asset-cache}

当 HUD、物品栏或 2D 单位渲染需要频繁按路径查找可选贴图、着色器或派生对象（例如染色贴图、解析后的图集元数据）时，使用 `GFramework.Godot.Data.GodotAssetCache`：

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
        // 着色器本身被缓存，每次调用返回独立的 ShaderMaterial 实例以免互相污染参数
        return _cache.TryCreateShaderMaterial("res://shaders/glow.gdshader");
    }

    public Vector2I GetCachedTextureSize(string path)
    {
        // 值类型元数据缓存：即使返回 default(Vector2I) 也视为有效命中
        return _cache.GetOrAddMetadata(path, p =>
            _cache.TryGetTexture(p, out var tex) ? tex.GetSize().Floor() is var s ? new Vector2I((int)s.X, (int)s.Y) : Vector2I.Zero : Vector2I.Zero);
    }

    public void Dispose() => _cache.Dispose();
}
```

- **默认开启负缓存（`cacheMissing: true`）**：某个可选路径缺失时只会探测一次，后续帧直接命中负缓存，避免反复触发 `ResourceLoader.Exists`。
- **类型与路径双维度隔离**：缓存键为 `(typeof(TResource), resourcePath)`，内置 `TryGet<TResource>`、`TryGetTexture`、`TryGetShader`、`TryGetFont`、`TryGetAudioStream` 与 `TryCreateShaderMaterial`。
- **派生变体与防死锁**：`TryGetOrAddVariant<TKey, TValue>(key, factory, out var value)` 与 `GetOrAddMetadata<TKey, TValue>(key, factory)` 都会在缓存锁**之外**执行工厂委托，因此工厂里可以安全再调同一实例的 `TryGet` 而不会死锁（保持工厂幂等即可）。
- **失效与在途票据撤销**：`Invalidate(resourcePath)`、`InvalidateVariant<TKey, TValue>(key)`、`InvalidateMetadata<TKey, TValue>(key)` 与 `Clear()` 会同步撤销对应的在途加载票据——旧调用仍会拿到它的返回值，但过时结果绝不会回填污染新缓存。

::: tip 安全释放时机
在宿主停机且停止渲染消费方后，在 Godot 主线程调用 `cache.Clear()` 或 `cache.Dispose()`。`GodotAssetCache` 只清空托管引用，不会强行 `Dispose` 共享的引擎资源，由 Godot 引用计数安全回收。
:::

## 后台多线程加载与叠加场景（`GodotThreadedResourceLoader`） {#threaded-loader}

从 v4.0 开始，你可以用 `GFramework.Godot.Data.GodotThreadedResourceLoader` 直接封装 `ResourceLoader.LoadThreadedRequest` / `LoadThreadedGetStatus` / `LoadThreadedGet`，在不卡死渲染主线程的前提下完成重型资源加载、单调递增进度上报、取消控制以及**叠加场景（Additive Scene）**挂载。

```mermaid
sequenceDiagram
    participant UI as 加载界面 / 场景编排器 (主线程)
    participant Loader as GodotThreadedResourceLoader
    participant Godot as ResourceLoader (后台线程)
    UI->>Loader: LoadSceneAdditiveAsync(path, host, progress, ct)
    Loader->>Godot: LoadThreadedRequest(path, "PackedScene", useSubThreads, cacheMode)
    loop 每 PollInterval (默认 16ms) 且保持主线程上下文
        Loader->>Godot: LoadThreadedGetStatus(path, out rawProgress)
        Loader-->>UI: IProgress.Report(单调钳制的 GodotThreadedLoadProgress)
    end
    Godot-->>Loader: GodotThreadedLoadStatus.Loaded
    Loader->>Godot: LoadThreadedGet(path)
    Loader->>UI: 检查 CancellationToken -> Instantiate() -> parent.AddChild(node)
```

### 带进度条与取消控制的加载示例 {#threaded-progress-cancel}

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
                GodotThreadedLoadStatus.InProgress => $"加载中 {snapshot.Progress:P0}",
                GodotThreadedLoadStatus.Loaded => "加载完成",
                GodotThreadedLoadStatus.Failed => "加载失败",
                _ => "准备中...",
            };
        });

        try
        {
            // 仅在加载完成且未被取消后才 Instantiate() 并挂载到 worldHost
            return await _loader.LoadSceneAdditiveAsync(
                scenePath,
                worldHost,
                progress,
                useSubThreads: true,
                cancellationToken: _loadCts.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // 玩家中途返回主菜单时安全放弃本次挂载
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

除了 `LoadSceneAdditiveAsync`，`GodotThreadedResourceLoader` 还提供两个直接入口：
- **`LoadAsync<TResource>(resourcePath, progress, typeHint, useSubThreads, cacheMode, cancellationToken)`**：加载任意 `class` 资源（如 `Texture2D`、`PackedScene`、`AudioStream`），加载完成后校验类型，不匹配时立即上报 `GodotThreadedLoadStatus.Failed` 并抛出 `InvalidOperationException`。
- **`LoadAdditiveAsync<TScene, TNode>(scenePath, instantiate, attach, progress, useSubThreads, cacheMode, cancellationToken)`**：将实例化和挂载抽成委托，搭配自定义 `IGodotThreadedResourceLoaderBackend` 与 `delayAsync` 委托，即可在纯 NUnit 单元测试中以毫秒级速度覆盖进度单调性、失败状态与取消后不挂载节点等边界。

::: warning 为什么轮询等待绝不切出主线程？
`GodotThreadedResourceLoader` 内部轮询显式使用 `.ConfigureAwait(true)`，以保留调用方的 Godot 主线程同步上下文。你也应在所有调用它的 Godot 节点方法里保持 `.ConfigureAwait(true)`（或省略），确保 `progress` 回调修改 `ProgressBar` 与最后的 `parent.AddChild(node)` 始终落在主线程。
:::

## 核心 API 与契约 {#api-contracts}

| 类型 | 命名空间 | 线程要求 | 所有权与释放 |
| --- | --- | --- | --- |
| `GodotResourceRepository<TKey, TResource>` | `GFramework.Godot.Data` | `LoadFromPath*` 须在 Godot 主线程执行 | 持有资源引用直至 `Remove` / `Clear`。 |
| `GodotAssetCache` | `GFramework.Godot.Data` | 默认后端须在 Godot 主线程查询；内部表受锁保护 | 实现 `IDisposable`；`Dispose()` 清空引用并撤销在途票据。 |
| `GodotThreadedResourceLoader` | `GFramework.Godot.Data` | 在 Godot 主线程发起与恢复，内部保留同步上下文 | 无状态协调器；挂载后的叠加节点归父节点 / 调用方管理。 |
| `GodotThreadedLoadProgress` / `GodotThreadedLoadStatus` | `GFramework.Godot.Data` | 不可变值类型与枚举 | 记录 `(ResourcePath, Progress, Status)` 单调进度快照。 |
| `IGodotResourceLoaderBackend` / `IGodotThreadedResourceLoaderBackend` | `GFramework.Godot.Data` | 由实现决定 | 纯 C# 单元测试替换引擎加载器的接缝接口。 |

## 常见踩坑 {#pitfalls}

1. **在 `LoadAsync` 之后切进了线程池再去操作节点**：在异步加载方法外层写了 `.ConfigureAwait(false)`，结果一执行 `worldHost.AddChild(...)` 或更新 `ProgressBar.Value` 就触发跨线程异常。开启 `GodotStrict` 预设后 `GF_Life_003` 会直接编译报错拦截。
2. **退出场景或切换目标时忘记取消在途 `LoadSceneAdditiveAsync`**：如果旧场景已经准备卸载而后台加载刚好完成，未取消的回调可能把新场景挂到正在销毁的宿主下。务必把 `CancellationTokenSource` 绑定到宿主生命周期并在 `_ExitTree()` 取消。
3. **热重载资产后 `GodotAssetCache` 仍返回旧结果或缺失负缓存**：开发期动态生成或替换文件后，调用 `cache.Invalidate(resourcePath)`（以及对应的 `InvalidateVariant` / `InvalidateMetadata`），否则负缓存会继续认为该路径不存在。
4. **把 `useSubThreads: true` 用在包含循环引用或不兼容子资源的旧场景上**：Godot 后台子线程加载对复杂依赖敏感；遇到异常时先尝试保持默认 `useSubThreads: false` 验证是否为资源依赖问题。

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  { "title": "Godot 渲染与视口", "description": "在后台加载完成后配合 GodotShaderPrewarmer 预热着色器，彻底消除首帧掉帧。", "href": "/godot/rendering", "badge": "性能衔接" },
  { "title": "在场景间管理资源", "description": "使用 Core IResourceManager 与 Retain() 在场景切换间精确移交引用计数租约。", "href": "/tutorials/resource-management", "badge": "教程" },
  { "title": "Core 资源租约", "description": "了解 AutoReleaseStrategy、ManualReleaseStrategy 与自定义加载器。", "href": "/core/resource", "badge": "Core" },
  { "title": "Godot 读写路径", "description": "区分 res:// 只读资产与 user:// 存档和配置目录的安全边界。", "href": "/godot/storage", "badge": "存储" }
]' />
