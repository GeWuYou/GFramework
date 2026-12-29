# GeWuYou.GFramework.Game.Modding

[简体中文](#简体中文) · [English](#english)

## 简体中文

面向 `.NET 10` 的隔离代码 Mod 宿主包，通过可回收的 `AssemblyLoadContext` 与显式准入票据（`CodeModAdmission`）安全加载、启动并卸载社区代码扩展，同时保持 `GeWuYou.GFramework.Game` 核心运行时精简且 AOT 友好。

- **隔离加载与边界**：`GameModHost`、`GameModLoadContext` 与 `GameModHostOptions` 严格隔离宿主共享程序集与 Mod 私有依赖。
- **显式安全准入**：`CodeModAdmission` 确保代码 Mod 仅在经宿主批准后才会与内容包计划协同加载。
- **可选扩展**：如需在隔离宿主内使用运行时补丁，可额外安装 `GeWuYou.GFramework.Game.Harmony`。

[代码 Mod 手册](https://gewuyou.github.io/GFramework/zh-CN/game/code-mods.html) · [内容包手册](https://gewuyou.github.io/GFramework/zh-CN/game/content-packs.html)

## English

Isolated code-mod hosting for `.NET 10`, using collectible `AssemblyLoadContext` instances and explicit `CodeModAdmission` tickets to load, start, and unload community code extensions while keeping `GeWuYou.GFramework.Game` lean and AOT-clean.

- **Isolated hosting**: `GameModHost`, `GameModLoadContext`, and `GameModHostOptions` separate shared host contracts from mod-private assemblies.
- **Explicit admission**: `CodeModAdmission` gates content plans that declare executable code behind explicit host approval.
- **Optional patching**: pair with `GeWuYou.GFramework.Game.Harmony` when runtime method patching is required.

[Code Mods Manual](https://gewuyou.github.io/GFramework/game/code-mods.html) · [Content Packs Manual](https://gewuyou.github.io/GFramework/game/content-packs.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Game.Modding
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Game.Modding;

await using var host = new GameModHost(new GameModHostOptions
{
    AllowCodeMods = true,
});
```
