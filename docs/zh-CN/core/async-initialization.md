---
title: "异步初始化"
description: "在启动阶段异步等待文件或网络首载、传递取消令牌、接入异步宿主，并在部分初始化失败时自动回滚。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["IAsyncInitializable", "IAsyncDestroyable", "IAsyncLifecycle", "IAsyncArchitectureHost", "Architecture.InitializeAsync", "Architecture.WaitUntilReadyAsync", "GF_Life_003"]
difficulty: "intermediate"
---

# 异步初始化 {#overview}

游戏与应用通常需要在开放用户输入之前，先异步加载配置表、存档索引、本地化语言包或完成网络握手。实现 `IAsyncInitializable`（`GFramework.Core.Abstractions.Lifecycle.IAsyncInitializable`）可以把这些 I/O 放进 `Architecture.InitializeAsync(cancellationToken)`，既不阻塞构造函数，也不卡死宿主线程。

`Architecture` 保证启动期 I/O 按既定顺序完成后再发布 `ArchitecturePhase.Ready`；若途中出现失败或取消，架构会自动对所有已经开始启动的组件执行逆序清理。

## 启动、宿主接线与失败回滚流程 {#flow}

执行 `InitializeAsync(cancellationToken)` 时，`Architecture` 按以下步骤推进：

1. 将调用方的 `CancellationToken` 链接到内部启动取消源（因此外部并发调用 `DestroyAsync()` 也会取消在途启动）。
2. 在调用组件的 `InitializeAsync(token)` **之前**，先将其加入已启动列表。
3. 所有组件初始化完成后，若架构实现了 `IAsyncArchitectureHost`，则等待 `StartHostAsync(token)`；否则调用同步 `OnStarted()`。
4. 仅当宿主接线成功后，才切换至 `ArchitecturePhase.Ready`，并同时完成 `InitializeAsync()` 与 `WaitUntilReadyAsync()`。
5. 只要任意步骤抛出异常或触发取消，`Architecture` 会先执行完整逆序清理（`OnStoppingAsync` -> 已启动组件逆序停止 -> `OnStoppedAsync` -> `ServiceProvider.DisposeAsync()`），切换至 `ArchitecturePhase.Faulted`，随后将失败或取消结果传递给 `InitializeAsync()` 和 `WaitUntilReadyAsync()` 的所有等待者。

```mermaid
sequenceDiagram
    participant Host as "宿主 (Host)"
    participant Arch as "Architecture"
    participant CompA as "组件 A (order: 0)"
    participant CompB as "组件 B (order: 10)"

    Host->>Arch: "InitializeAsync(ct)"
    Arch->>CompA: "InitializeAsync(linkedCt)"
    CompA-->>Arch: "完成"
    Arch->>CompB: "InitializeAsync(linkedCt)"
    CompB--xArch: "抛出 IOException 或 OperationCanceledException"
    Arch->>Arch: "进入 Stopping 并执行 OnStoppingAsync()"
    Arch->>CompB: "DestroyAsync() (部分初始化清理)"
    Arch->>CompA: "DestroyAsync() (按启动逆序)"
    Arch->>Arch: "OnStoppedAsync() + Provider.DisposeAsync()"
    Arch->>Arch: "切换至 Faulted"
    Arch--xHost: "向 InitializeAsync 与 WaitUntilReadyAsync 传播异常或取消"
```

如果回滚清理过程本身也抛出异常，`Architecture` 会将启动错误与清理错误合并为 `AggregateException("Startup and cleanup failed.", error, cleanupError)`。

## 支持取消与部分初始化清理的示例 {#example}

始终将 `cancellationToken` 传递给实际等待的异步操作，并确保 `DestroyAsync()` 对尚未分配完的字段安全：

```csharp
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Architectures;
using Microsoft.Extensions.DependencyInjection;

public sealed class SaveIndexComponent(string indexPath) : IAsyncLifecycle
{
    private FileStream? _lockStream;
    public string[] Entries { get; private set; } = [];

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _lockStream = File.Open(indexPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);

        using var reader = new StreamReader(_lockStream, leaveOpen: true);
        var content = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        Entries = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    public async ValueTask DestroyAsync()
    {
        // 即使 InitializeAsync 在打开 _lockStream 前失败也能安全退出。
        if (_lockStream is not null)
        {
            await _lockStream.FlushAsync().ConfigureAwait(false);
            await _lockStream.DisposeAsync().ConfigureAwait(false);
            _lockStream = null;
        }
    }
}

public sealed class AsyncHostArchitecture(string indexPath) : Architecture, IAsyncArchitectureHost
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddComponent(_ => new SaveIndexComponent(indexPath), order: 0);
    }

    public ValueTask StartHostAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // 所有组件就绪后再挂载 UI、监听端口或初始化主场景。
        return ValueTask.CompletedTask;
    }
}
```

在宿主启动边界调用：

```csharp
using var startupCts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
await using var app = new AsyncHostArchitecture("saves.idx");

await app.InitializeAsync(startupCts.Token).ConfigureAwait(false);
// 此时 app.IsReady 为 true，可以安全开放界面或请求入口。
```

## 观察就绪状态与线程约束 {#readiness-and-threading}

### `WaitUntilReadyAsync()` 与 `IsReady`

- `IsReady` 是同步快照属性，仅在 `CurrentPhase == ArchitecturePhase.Ready` 且尚未进入停止流程时返回 `true`。
- `WaitUntilReadyAsync()` 返回使用 `TaskCreationOptions.RunContinuationsAsynchronously` 创建的共享 `Task`。多个宿主子系统可以并发等待它；若启动失败或被取消，等待者会在回滚彻底完成后收到同一个终止结果。若在从未启动前就调用了 `DestroyAsync()`，`WaitUntilReadyAsync()` 会以 `ObjectDisposedException` 失败。

### 同步上下文与 `GF_Life_003`

纯 C# 类库组件（如上例中的 `SaveIndexComponent`）可以使用 `ConfigureAwait(false)`。但在 `IAsyncArchitectureHost`、`Godot.Node` 子类、`SceneBehaviorBase<T>`、`IGodotUiLifecycle` 与 `GodotUiView` 等绑定宿主同步上下文的类型中，切勿丢弃 `SynchronizationContext`。`GeWuYou.GFramework.Analyzers` 会在这些类型中检测到 `ConfigureAwait(false)` 时报告 `GF_Life_003` 警告。

## 核心 API 与契约 {#api-reference}

| API | 命名空间 | 职责 | 契约与约束 |
| --- | --- | --- | --- |
| `IAsyncInitializable.InitializeAsync(CancellationToken)` | `GFramework.Core.Abstractions.Lifecycle` | 组件异步初始化 | 必须响应 `CancellationToken`，并保证中途失败后 `DestroyAsync` 可安全清理 |
| `IAsyncDestroyable.DestroyAsync()` | `GFramework.Core.Abstractions.Lifecycle` | 组件异步业务停止 | 正常停止与启动失败回滚都会调用；必须兼容部分初始化状态 |
| `IAsyncArchitectureHost.StartHostAsync(CancellationToken)` | `GFramework.Core.Abstractions.Architectures` | 组件启动后的异步宿主接线 | 必须配合 `InitializeAsync()`；失败会触发组件逆序回滚 |
| `Architecture.InitializeAsync(CancellationToken)` | `GFramework.Core.Architectures` | 执行配置、组件启动与宿主接线 | 一次性调用；重复调用会抛出 `InvalidOperationException` |
| `Architecture.WaitUntilReadyAsync()` | `GFramework.Core.Architectures` | 等待就绪或最终失败/取消 | 与 `InitializeAsync()` 共享结果；失败时仅在回滚完成后结束 |

## 常见陷阱 {#pitfalls}

::: warning 存在异步组件或异步宿主时禁止调用同步 `Initialize()`
只要架构实现了 `IAsyncArchitectureHost` 或任意已注册组件实现了 `IAsyncInitializable`，调用同步 `Architecture.Initialize()` 会直接抛出 `InvalidOperationException`。
:::

::: danger 禁止在 `InitializeAsync()` 或 `StartHostAsync()` 内部调用 `DestroyAsync()`
在启动回调中等待自身销毁会抛出 `InvalidOperationException`。需要中止启动时请抛出异常或取消外部 `CancellationToken`，由 `Architecture` 自动执行回滚。
:::

::: warning 在 `InitializeAsync()` 完成前不要开放界面或请求入口
务必等待 `await app.InitializeAsync(ct)`（或 `await app.WaitUntilReadyAsync()`）完成后再启用按钮交互、网络消息分发或主循环逻辑，避免访问到半初始化的服务。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"应用装配与生命周期","description":"完整了解 Architecture 各阶段转换以及 OnStoppingAsync / OnStoppedAsync 钩子。","href":"/core/architecture","badge":"生命周期"},
  {"title":"生命周期组件","description":"掌握 AddComponent 排序、服务键唯一性校验与所有权规则。","href":"/core/lifecycle","badge":"生命周期"},
  {"title":"编译期分析器","description":"了解 GF_Life_003 等编译期生命周期保护规则。","href":"/analyzers/index","badge":"诊断"},
  {"title":"Godot 宿主装配","description":"查看 Godot 4.8 中如何结合 IAsyncArchitectureHost 与主线程调度。","href":"/godot/architecture","badge":"Godot"}
]' />
