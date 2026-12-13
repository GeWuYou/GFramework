---
title: "资源租约"
description: "合并并发类型化资源加载，使用引用计数的 IResourceHandle<T> 租约追踪所有权，隔离调用方取消并确定性关停。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["ResourceManager", "IResourceManager", "IResourceHandle<T>", "IResourceLoader<T>", "IResourceReleaseStrategy", "AutoReleaseStrategy", "ManualReleaseStrategy"]
difficulty: "intermediate"
---

# 资源租约 {#overview}

`ResourceManager` 按 `(typeof(T), ordinalPath)` 缓存已加载资源，并签发基于引用计数的 `IResourceHandle<T>` 租约，而不是直接暴露无所有权追踪的裸对象。针对同一资源的并发异步请求会合并为单次加载，单个调用方的取消不会中断其他等待者，底层加载与卸载则委托给外部拥有的 `IResourceLoader<T>` 实现。

## 适用场景

当多个组件共享加载成本较高的资源（如纹理、音频库、配置数据包或打包场景），且必须等最后一个使用者释放后再卸载资源时，使用 `ResourceManager`。如果需求是按次借用、重置并归还可变对象实例，请改用[对象池](./pool.md)。

## 合并加载与租约生命周期

```mermaid
sequenceDiagram
    participant A as "调用方 A"
    participant B as "调用方 B"
    participant RM as "ResourceManager"
    participant L as "IResourceLoader<T>"

    A->>RM: "AcquireAsync<T>(path, tokenA)"
    RM->>L: "LoadAsync(path, CancellationToken.None)"
    B->>RM: "AcquireAsync<T>(path, tokenB)"
    Note over RM: "请求合并：共享同一次在途加载"
    B--xRM: "tokenB 取消（仅调用方 B 抛出 OCE，共享加载继续）"
    L-->>RM: "返回加载完成的资源"
    RM-->>A: "IResourceHandle<T> lease1 (LeaseCount = 1)"
    A->>RM: "lease1.Retain()"
    RM-->>A: "IResourceHandle<T> lease2 (LeaseCount = 2)"
    A->>RM: "lease1.Dispose() (LeaseCount = 1)"
    A->>RM: "lease2.Dispose() (LeaseCount = 0)"
    Note over RM: "若启用 AutoReleaseStrategy 且未 Pin -> 脱离缓存并卸载"
    RM->>L: "Unload(resource)（在锁外执行）"
```

## 安装

安装 `GeWuYou.GFramework.Core`（支持 `net8.0`、`net9.0` 与 `net10.0`）：

```bash
dotnet add package GeWuYou.GFramework.Core
```

## 获取与释放 {#leases}

1. 实现 `IResourceLoader<T>`，同时负责 `T` 的加载与对应卸载。
2. 通过 `RegisterLoader<T>` 注册加载器，并选择释放策略（默认为 `ManualReleaseStrategy`；切换为 `AutoReleaseStrategy` 可在最后一份租约释放时自动卸载）。
3. 通过 `AcquireAsync<T>`（或针对同步加载器的 `Acquire<T>`）取得 `IResourceHandle<T>`，通过 `handle.Resource` 访问对象，并在使用结束后释放句柄。
4. 需要把同一资源的使用权移交给其他组件时，调用 `handle.Retain()` 生成一份独立租约，各组件各自释放互不影响。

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
        // 在此处释放原生/非托管状态或由加载器拥有的底层资源。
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

        // 必须捕获并释放每一份租约。
        using IResourceHandle<TextAsset> primaryLease = await manager.AcquireAsync<TextAsset>(assetPath, ct);
        Console.WriteLine(primaryLease.Resource.Content);

        // 为第二个使用方创建独立租约。
        using IResourceHandle<TextAsset> secondaryLease = primaryLease.Retain();
        Console.WriteLine($"Loaded entries: {manager.LoadedResourceCount}");
    } // 两份租约均在 manager.DisposeAsync() 之前归还。
}
```

## 并发加载 {#loading}

- **共享加载与调用方取消隔离**：多个调用方并发请求相同 `(typeof(T), path)` 时，`ResourceManager` 仅调用一次 `loader.LoadAsync(path, CancellationToken.None)`。取消单个调用方的 `CancellationToken` 只会取消该调用方自身的等待（`WaitAsync(ct)`），不会影响其他等待者。如果在 `AutoReleaseStrategy` 下**所有**等待者都已取消且条目未被预加载固定，加载完成后会自动脱离缓存并执行卸载。
- **勿在异步在途加载期间调用同步 `Acquire`**：当同一键的共享异步加载尚未完成时调用同步 `Acquire<T>(path)` 会抛出 `InvalidOperationException`（`"A shared load is in flight. Use AcquireAsync()."`）。只要加载器可能挂起，就应优先使用 `AcquireAsync<T>`。
- **预加载固定（Pinning）**：`PreloadAsync<T>(path, ct)` 会加载并固定缓存条目而不签发租约。即使在 `AutoReleaseStrategy` 下租约计数降为 0，被固定的条目仍会保留，直到显式调用 `Unload<T>(path)`、`UnloadAll()` 或关闭管理器。
- **停机等待与存活租约**：
  - `DisposeAsync()` 会拒绝新请求、等待所有在途加载与在途卸载完成，并卸载所有当前无租约的条目。
  - 已被消费端持有的活跃租约在关闭后仍可继续读取，直到各自调用 `Dispose()` 时再经由原加载器卸载。
  - 若仍有在途加载、卸载或异步关闭未完成，同步 `Dispose()` 会抛出 `InvalidOperationException`，因此请优先使用 `await using` / `DisposeAsync()`。

## 核心 API 与契约

| API | 命名空间 | 职责 | 线程模型与所有权 |
| --- | --- | --- | --- |
| `ResourceManager` | `GFramework.Core.Resource` | 实现 `IResourceManager` 的线程安全类型化缓存与租约签发器。 | 缓存键、预留计数与租约计数由内部锁保护；加载器的 `Load*` 与 `Unload` 回调始终在**锁外**执行。 |
| `IResourceHandle<out T>` | `GFramework.Core.Abstractions.Resource` | 独立可释放的资源租约，提供 `Resource`、`Path`、`IsValid` 与 `Retain()`。 | 释放后访问 `Resource` 或调用 `Retain()` 抛出 `ObjectDisposedException`；同一句柄实例的并发使用与释放由调用方协调。 |
| `IResourceLoader<T>` | `GFramework.Core.Abstractions.Resource` | 外部加载器，实现 `CanLoad`、`Load`、`LoadAsync` 与 `Unload`。 | **外部所有权**：`ResourceManager` 从不释放加载器；调用方必须确保加载器及其卸载能力存活至最后一份租约归还。 |
| `ManualReleaseStrategy` / `AutoReleaseStrategy` | `GFramework.Core.Resource` | 控制零租约且未固定条目是否自动卸载（默认为 `ManualReleaseStrategy`）。 | 通过 `SetReleaseStrategy(IResourceReleaseStrategy)` 切换。 |
| `PreloadAsync<T>` / `Unload<T>` / `UnloadAll()` | `GFramework.Core.Abstractions.Resource` | 固定预加载资源，或卸载零租约且无等待预留的条目。 | 若仍有活跃租约或等待预留，`Unload<T>` 返回 `false`。 |
| `DisposeAsync()` / `Dispose()` | `GFramework.Core.Resource` | 关闭管理器，并将关闭期间的所有卸载失败聚合为 `AggregateException`。 | 存在异步加载器或宿主同步上下文时务必使用 `DisposeAsync()`。 |

## 常见陷阱与最佳实践

::: danger 严禁丢弃或内联解引用资源租约（`GF_Life_001`）
诸如 `(await manager.AcquireAsync<Texture>("hero.png")).Resource` 的写法会立刻丢弃 `IResourceHandle<T>`，导致引用计数永久泄漏、资源无法卸载。安装 `GeWuYou.GFramework.Analyzers` 后，错误级诊断 **`GF_Life_001`** 会在编译期直接阻断未捕获或未释放的资源租约。
:::

::: warning 在释放加载器或 DI 容器前先归还全部租约
由于 `ResourceManager.DisposeAsync()` 不会阻塞等待消费端持有的活跃租约，如果提前释放了拥有原生 `IResourceLoader<T>` 的 DI `ServiceProvider`，后续延迟释放的租约将尝试通过已销毁的加载器执行卸载。请在销毁容器前归还所有业务租约。
:::

::: warning 加载器的线程亲和性
`ResourceManager` 内部使用 `ConfigureAwait(false)`，不会自动把回调派发回引擎主线程。若引擎要求在主线程执行资源加载或卸载，请在 `IResourceLoader<T>` 适配器中显式处理线程切换。
:::

## 相关主题

- [加载 Godot 资源](../godot/resource.md) — 面向 Godot 引擎的资源加载器适配。
- [资源管理教程](../tutorials/resource-management.md) — 场景级租约管理与预加载实战。
- [静态分析器](../analyzers/index.md) — 了解 `GF_Life_001` 如何在编译期强制保障租约安全。
- [对象池](./pool.md) — 按键复用可重置的可变对象。
