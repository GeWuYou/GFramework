# GeWuYou.GFramework.Game.Modding

[简体中文](#简体中文) · [English](#english)

## 简体中文

面向 `.NET 10` 的隔离代码 Mod 宿主包，通过按包隔离的非回收 `AssemblyLoadContext`（进程生命周期，切换 Mod 选择需重启进程）与显式准入票据（`CodeModAdmission`）加载、启动并停止社区代码扩展，同时保持 `GeWuYou.GFramework.Game` 核心运行时精简且 AOT 友好。

- **隔离加载与边界**：`GameModHost`、`GameModLoadContext` 与 `GameModHostOptions` 严格隔离宿主共享程序集与 Mod 私有依赖（依赖边界治理，非安全沙箱）。
- **显式安全准入**：`CodeModAdmission` 确保代码 Mod 仅在经宿主 `TrustPolicy` 批准并通过 `GameModHost.PrepareAsync` 预备后，才会与内容包计划协同加载。
- **可选扩展**：如需在隔离宿主内使用运行时补丁，可额外安装 `GeWuYou.GFramework.Game.Harmony`。

[代码 Mod 手册](https://gewuyou.github.io/GFramework/zh-CN/game/code-mods.html) · [内容包手册](https://gewuyou.github.io/GFramework/zh-CN/game/content-packs.html)

## English

Isolated code-mod hosting for `.NET 10`, using package-scoped non-collectible `AssemblyLoadContext` instances (process-lifetime; changing selection requires restarting the process) and explicit `CodeModAdmission` tickets to prepare, start, and stop community code extensions while keeping `GeWuYou.GFramework.Game` lean and AOT-clean.

- **Isolated hosting**: `GameModHost`, `GameModLoadContext`, and `GameModHostOptions` separate shared host contracts from mod-private dependencies (dependency hygiene, not a security sandbox).
- **Explicit admission**: `CodeModAdmission` gates content plans that declare executable code behind explicit `TrustPolicy` approval via `GameModHost.PrepareAsync`.
- **Optional patching**: pair with `GeWuYou.GFramework.Game.Harmony` when runtime method patching is required.

[Code Mods Manual](https://gewuyou.github.io/GFramework/game/code-mods.html) · [Content Packs Manual](https://gewuyou.github.io/GFramework/game/content-packs.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Game.Modding
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Game.Content;
using GFramework.Game.Modding;

ContentLoadPlan plan = /* resolved via ContentPackDiscovery + ContentPackResolver */;
await using var host = await GameModHost.PrepareAsync(plan, new GameModHostOptions
{
    GameId = "my-game",
    CodeApiVersion = "1.0.0",
    TrustPolicy = stamp => trustedPackIds.Contains(stamp.Id),
});
await host.StartAsync();
```
