---
title: "在场景间管理资源"
description: "按场景使用方获取强类型资源租约，切换前通过 Retain() 移交所有权，并验证确定性的资源卸载。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Godot"]
host: ".NET 8 / 9 / 10（宿主无关）与 Godot 4.8 .NET"
key_apis: ["ResourceManager", "IResourceManager", "IResourceHandle<T>", "IResourceLoader<T>", "AutoReleaseStrategy", "ManualReleaseStrategy"]
difficulty: "intermediate"
---

# 在场景间管理资源 {#overview}

当场景 A 切换到场景 B 且两者共用同一份大型资源（例如图集或音频库）时，朴素加载很容易导致重复加载，或者在场景 B 仍在使用时就被场景 A 提前卸载。`GFramework.Core.Resource.ResourceManager` 通过独立的引用计数租约（`IResourceHandle<T>`）解决这一问题：每个使用方只管理自己的租约，在旧场景释放租约**之前**通过 `Retain()` 为新场景创建独立租约即可实现无缝移交。

```mermaid
sequenceDiagram
    participant SceneA as "场景 A (即将退出)"
    participant RM as "ResourceManager (AutoReleaseStrategy)"
    participant Loader as "IResourceLoader<T>"
    participant SceneB as "场景 B (即将进入)"
    SceneA->>RM: "AcquireAsync<Atlas>(path)"
    RM->>Loader: "LoadAsync(path) (首次加载)"
    RM-->>SceneA: "leaseA (引用计数 = 1)"
    SceneA->>SceneB: "leaseB = leaseA.Retain() (引用计数 = 2)"
    SceneA->>RM: "leaseA.Dispose() (引用计数 = 1, 保持常驻)"
    Note over SceneB: "场景 B 直接使用 leaseB.Resource，零重复加载"
    SceneB->>RM: "leaseB.Dispose() (引用计数 = 0)"
    RM->>Loader: "Unload(resource) (精确卸载一次)"
```

## 前置条件与目标

- **前置条件**：.NET 8 / 9 / 10 SDK 与 `GeWuYou.GFramework.Core`（若在 Godot 主线程包装 `ResourceLoader`，同时引入 `GeWuYou.GFramework.Godot`）。
- **学习目标**：在场景 A 获取租约，通过 `Retain()` 移交给场景 B，释放场景 A 租约而不触发卸载，并验证场景 B 退出后加载器精确执行一次卸载。

## 分步演练：跨场景租约移交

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

        // 1. 场景 A 获取自己的租约（LoadCount == 1）
        var sceneALease = await resources.AcquireAsync<FakeAtlas>("atlases/world", cancellationToken);

        // 2. 场景 A 退出前，为场景 B 创建独立租约
        var sceneBLease = sceneALease.Retain();

        // 3. 场景 A 退出并释放旧租约；由于场景 B 仍持有租约，资源保持已加载状态
        sceneALease.Dispose();
        // loader.LoadCount == 1, loader.UnloadCount == 0, resources.LoadedResourceCount == 1

        // 4. 场景 B 安全使用资源，退出后释放最后一份租约触发卸载
        _ = sceneBLease.Resource.Path;
        sceneBLease.Dispose();
        // loader.UnloadCount == 1, resources.LoadedResourceCount == 0
    }
}
```

::: warning 所有权与线程边界
- **释放容器前归还所有租约**：外部注册的 `IResourceLoader<T>` 由调用方持有，其 `Unload` 能力必须存活到最后一份 `IResourceHandle<T>` 释放完毕。
- **不自动派发到引擎线程**：`ResourceManager` 不会自动切回 Godot 主线程；若加载器访问原生 Godot API，请在加载器内通过 `IGameDispatcher` 显式调度。
- **合理选择释放策略**：`ResourceManager` 默认采用 `ManualReleaseStrategy`（需显式调用 `Unload<T>` / `UnloadAll()`）；希望在最后一份租约释放时自动卸载请设置 `AutoReleaseStrategy`。注意 `PreloadAsync<T>` 会固定条目直到显式卸载或管理器关闭。
:::

## 验证清单

为你的场景切换流程编写轻量单元测试（借助上述 `CountingAtlasLoader`）并校验四点：
1. **单次加载**：场景 A 获取与场景 B 移交期间 `LoadCount` 始终为 `1`。
2. **取消隔离**：取消某次 `AcquireAsync<T>(path, ct)` 只取消该调用方的等待，不影响同路径其他并发等待者。
3. **租约失效守卫**：`leaseA.Dispose()` 后访问 `leaseA.Resource` 抛出异常，同时 `leaseB.IsValid` 仍为 `true`。
4. **精确卸载**：仅在 `sceneBLease.Dispose()` 后，`UnloadCount` 变为 `1` 且 `LoadedResourceCount` 归零。

可在仓库根目录运行 Core 资源测试查看完整参考用例：

```bash
dotnet test GFramework.Core.Tests -c Release --filter "FullyQualifiedName~Resource"
```

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "Core 资源租约", "description": "查阅 ResourceManager、释放策略与预加载的完整 API。", "href": "/core/resource", "badge": "Core" },
  { "title": "加载 Godot 资源", "description": "对比 GodotResourceRepository、GodotAssetCache 与 Core 资源租约。", "href": "/godot/resource", "badge": "Godot" },
  { "title": "挂载 Godot 场景", "description": "将资源租约生命周期绑定到 SceneRouter 场景切换。", "href": "/godot/scene", "badge": "场景" }
]' />
