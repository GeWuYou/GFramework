---
title: "代码模组与 Harmony"
description: "在桌面 .NET 游戏中以显式玩家授权、隔离加载上下文与可选 Harmony 补丁机制接入可信代码模组。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Game.Harmony"]
host: ".NET 8/9/10（桌面端）"
key_apis: ["IGameMod", "IGameModContext", "GameModHost", "GameModHostOptions", "CodeModAdmission", "HarmonyModExtension", "IModPatchService"]
difficulty: "advanced"
---

# 代码模组与 Harmony {#overview}

当声明式的[资料型内容包](./content-packs.md)不足以表达新增玩法逻辑时，桌面 .NET 游戏可通过代码模组加载编译好的 C# 程序集。`GameModHost` 提供显式信任闸门（未配置 `TrustPolicy` 时默认拒绝全部代码包），通过 `GameModLoadContext` 隔离每个模组的私有依赖、仅共享宿主声明的契约程序集，并在宿主 `IGameDispatcher` 上串行驱动 `InitializeAsync`、`StartAsync` 与 `StopAsync`。

```mermaid
sequenceDiagram
    participant Host as "游戏启动流程"
    participant Resolver as "ContentPackResolver"
    participant ModHost as "GameModHost"
    participant Catalog as "ContentCatalogLoader"
    participant Mod as "IGameMod (宿主线程)"

    Host->>Resolver: Resolve(packs, profile, compatibility + CodeApiVersion)
    Resolver-->>Host: ContentLoadPlan
    Host->>Host: 提示玩家并持久化指纹授权
    Host->>ModHost: PrepareAsync(plan, options + TrustPolicy)
    ModHost-->>Host: modHost (携带 Admission)
    Host->>Catalog: LoadAsync(plan, modHost.Admission)
    Catalog-->>Host: ContentCatalog
    Host->>Host: 准备原生资源
    Host->>ModHost: StartAsync()
    ModHost->>Mod: InitializeAsync(context) -> StartAsync()
    Note over Host,Mod: 游戏运行中...
    Host->>ModHost: StopAsync() / DisposeAsync()
    ModHost->>Mod: 逆序 StopAsync() 并释放作用域与补丁
```

## 编写模组 {#authoring}

1. 将游戏的公开扩展接口抽离到独立的共享契约程序集（可参考 `Samples/DodgeTheCreeps.ModApi`）。
2. 模组工程引用兼容版本的共享契约程序集，避免耦合宿主内部实现。
3. 在 `content-pack.json` 的 `code` 配置段中声明 DLL 相对路径、入口类型全名以及兼容的 `CodeApiVersion` 区间。
4. 以 `public`、非抽象、非泛型的具体类实现 `IGameMod`，并提供公开无参构造函数：

```csharp
using System.Threading;
using System.Threading.Tasks;
using GFramework.Game.Abstractions.Modding;

public sealed class BonusScoreMod : IGameMod
{
    public Task InitializeAsync(IGameModContext context, CancellationToken cancellationToken)
    {
        // 在此处通过 context 注册玩法扩展与受管资源，不要提前进入玩法循环。
        return Task.CompletedTask;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        // 在 ContentCatalog 与原生资源就绪后激活运行时行为。
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        // 停止业务活动；即便 InitializeAsync 中途失败也会触发本清理回调。
        return Task.CompletedTask;
    }
}
```

完整共享契约结构见 [Dodge the Creeps 模组契约](../../../Samples/DodgeTheCreeps.ModApi) 示例。

## 启动与信任 {#session}

1. 调用 `ContentPackResolver.Resolve` 解析 `ContentLoadPlan`，并在 `ContentHostCompatibility` 中显式设置 `CodeApiVersion`。
2. 在界面中明确告知玩家 DLL 将以游戏进程权限运行，并按精确的 `ContentPackStamp`（包 ID、版本与文件指纹）保存玩家授权记录。
3. 调用 `GameModHost.PrepareAsync(plan, options)`，传入 `SharedAssemblies`、`Services`、`Dispatcher` 与 `TrustPolicy`（省略 `TrustPolicy` 会拒绝所有代码模组）。
4. 将 `modHost.Admission` 传入 `ContentCatalogLoader.LoadAsync(plan, modHost.Admission)`，确保内容加载阶段校验代码包已通过活跃模组宿主准入。
5. 完成原生资源准备后，调用 `await modHost.StartAsync()` 启动模组。
6. 结束会话时，先停止玩法循环，再等待 `modHost.StopAsync()` / `modHost.DisposeAsync()` 完成清理。

```csharp
using GFramework.Game.Harmony;
using GFramework.Game.Modding;

await using var modHost = await GameModHost.PrepareAsync(
    plan,
    new GameModHostOptions
    {
        GameId = "my-game",
        CodeApiVersion = "1.0.0",
        Services = serviceProvider,
        Dispatcher = gameDispatcher,
        LoggerFactory = loggerFactory,
        SharedAssemblies = [typeof(IMyGameModApi).Assembly],
        TrustPolicy = stamp => approvedStamps.Contains(stamp),
        Extensions = [new HarmonyModExtension()] // 可选：仅当宿主允许 Harmony 补丁时启用
    }).ConfigureAwait(false);

var catalog = await catalogLoader.LoadAsync(plan, modHost.Admission).ConfigureAwait(false);
// 基于 catalog 准备原生资源...
await modHost.StartAsync().ConfigureAwait(false);
```

### 按需启用 Harmony 补丁

基础包 `GeWuYou.GFramework.Game` 与 `GeWuYou.GFramework.Godot` 从不加载 Harmony。仅当桌面宿主需要支持方法级补丁时：

- 在宿主安装 `GeWuYou.GFramework.Game.Harmony`，并将 `new HarmonyModExtension()` 加入 `GameModHostOptions.Extensions`（能力标识为 `"harmony"`）。
- 每个模组会获得绑定到无冲突 `OwnerId`（由 `HarmonyModExtension.GetOwnerId(gameId, modId)` 生成）的独立 `IModPatchService` 作用域。
- 模组通过 `PatchAll(assembly)` 或 `Patch(...)` 注入补丁，通过 `GetPatches()` 查询诊断；模组停止时，宿主自动调用 `UnpatchAll()` 仅撤销该 owner 的补丁，不影响其他模组。
- 凡是公开契约接口已提供的扩展点，请优先直接实现接口，仅将 Harmony 用于契约尚未覆盖的场景。

## 关闭时的线程调度与进程重启 {#shutdown}

- 在宿主 `IGameDispatcher` 仍可接收任务时等待 `StopAsync`（或 `DisposeAsync`）。
- 如果调度器在执行清理前拒绝请求，恢复调度后可再次调用 `StopAsync` 或 `DisposeAsync`；已经执行过的停止回调与作用域释放不会重复执行。
- 停止或启动失败后的 `GameModHost` 不能重新启动。
- 释放注册项与服务作用域**不会**卸载进程内已加载的 .NET 程序集；更改启用模组、模组版本或加载顺序后必须重启游戏进程。

::: danger 安全与隔离边界
`GameModLoadContext` 仅用于隔离模组私有依赖、避免程序集版本冲突，**不是**安全沙箱。切勿在未经玩家显式同意的情况下自动批准未验证的 DLL。
:::

## 核心 API 与契约

| 类型 | 命名空间 | 职责 | 线程与所有权 |
| --- | --- | --- | --- |
| `IGameMod` | `GFramework.Game.Abstractions.Modding` | 模组入口生命周期契约（`InitializeAsync`、`StartAsync`、`StopAsync`） | 在 `GameModHostOptions.Dispatcher` 上顺序调用 |
| `GameModHost` | `GFramework.Game.Modding` | 审批指纹、加载程序集、驱动模组生命周期并提供 `Admission` | 每个进程会话单一实例；调用方等待 `DisposeAsync()` |
| `GameModHostOptions` | `GFramework.Game.Modding` | 声明 `GameId`、`CodeApiVersion`、`TrustPolicy`、`SharedAssemblies` 与 `Extensions` | `Services`、`Dispatcher` 与 `LoggerFactory` 仍归调用方所有 |
| `HarmonyModExtension` | `GFramework.Game.Harmony` | 可选 `IGameModExtension`（`"harmony"`），在默认上下文共享单一 Harmony 引擎 | 为每个模组创建独立 `HarmonyPatchScope`（`IModPatchService`） |
| `IModPatchService` | `GFramework.Game.Harmony` | 模组局部补丁管理（`PatchAll`、`Patch`、`UnpatchAll`、`GetPatches`、`OwnerId`） | 作用域内同步串行化；停机时由宿主撤销 |

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "DLC 与资料型模组", "description": "无需自定义 C# 代码时，优先使用声明式资料型内容包。", "href": "/game/content-packs", "badge": "数据"},
  {"title": "数据与版本化存档", "description": "通过 ModSavePolicy 与 SaveDocumentAsync 安全持久化各模组的存档块。", "href": "/game/data#mod-data", "badge": "持久化"}
]' />
