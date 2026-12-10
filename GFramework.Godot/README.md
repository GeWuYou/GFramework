# Godot

[简体中文](#简体中文) · [English](#english)

## 简体中文

将 GFramework 的服务与 Godot .NET 场景树接线。安装后选择场景、UI、输入、存储或协程等原生适配，用引擎线程的调度器装配。

`GFramework.Godot` 依赖 `GFramework.Game`，并通过它取得 `GFramework.Core` 和游戏契约。需要从 `project.godot` 生成项目常量，或需要节点查找、信号绑定等编译期辅助时，在 Godot 工程中另装 `GFramework.Godot.SourceGenerators`。

需要在挂载前给游戏场景注入依赖时，使用 `GodotSceneFactory.Create<TNode>` 校验并绑定原生根节点。页面可以在 `UiRegistry` 上用 `RegisterGodotScene<TControl, TArgs>` 登记页面场景的根节点类型，在挂载前通过回调绑定页面参数。输入重绑可使用 `GodotInputBindingStore` 与 `InputRebindOptions`，通过 `TrySetPrimaryBinding`、`MergeSnapshot`、`ExportOverrides` / `ApplyOverrides` 与 `BindingsChanged` 增量同步 `InputMap`。

[Godot 接入](https://gewuyou.github.io/GFramework/zh-CN/godot/) · [玩家文件与 JSON](https://gewuyou.github.io/GFramework/zh-CN/godot/storage) · [场景 UI 与节点归属](https://gewuyou.github.io/GFramework/zh-CN/godot/ui)

## English

Connect GFramework services to a Godot .NET scene tree. Choose native adapters for scenes, UI, input, storage, or coroutines and compose them with the engine-thread dispatcher.

`GFramework.Godot` depends on `GFramework.Game`, which brings in `GFramework.Core` and the game contracts. For generated constants from `project.godot` or build-time helpers such as node lookups and signal bindings, add `GFramework.Godot.SourceGenerators` to the Godot project.

Use `GodotSceneFactory.Create<TNode>` to validate a game scene root and bind dependencies before mounting. Use `RegisterGodotScene<TControl, TArgs>` on `UiRegistry` to bind page arguments to a typed scene root before mounting. For scoped `InputMap` rebinding, use `GodotInputBindingStore` with `InputRebindOptions`, `TrySetPrimaryBinding`, `MergeSnapshot`, `ExportOverrides` / `ApplyOverrides`, and `BindingsChanged`.

[Godot integration](https://gewuyou.github.io/GFramework/godot/) · [Player files and JSON](https://gewuyou.github.io/GFramework/godot/storage) · [Scene UI and node ownership](https://gewuyou.github.io/GFramework/godot/ui)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot
```
