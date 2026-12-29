# GeWuYou.GFramework.Game.Harmony

[简体中文](#简体中文) · [English](#english)

## 简体中文

为经过批准的桌面端代码模组提供按模组归属管理的 Harmony 方法补丁应用与安全卸载，避免多个模组互相覆盖且无法回滚。

本包基于 `GeWuYou.GFramework.Game.Modding` 的模组宿主构建；仅需在调用 `GameModHost.PrepareAsync` 的桌面宿主工程中安装，并将 `HarmonyModExtension` 加入模组会话配置。

[代码模组指南](https://gewuyou.github.io/GFramework/zh-CN/game/code-mods.html)

## English

Provides mod-owned Harmony method patching and clean rollback for approved desktop code mods so patches stay isolated and removable per mod.

Built on the mod host in `GeWuYou.GFramework.Game.Modding`. Install this package only in desktop host projects that invoke `GameModHost.PrepareAsync` and register `HarmonyModExtension` in the session options.

[Code Mods Guide](https://gewuyou.github.io/GFramework/game/code-mods.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Game.Harmony
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Game.Harmony;
using GFramework.Game.Modding;

var options = new GameModHostOptions
{
    GameId = "my-game",
    CodeApiVersion = "1.0.0",
    Extensions = [new HarmonyModExtension()],
};
```
