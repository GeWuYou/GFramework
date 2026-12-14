---
title: "Godot 集成"
description: "将 GFramework 的场景、UI、输入、音频、设置、协程与存档接入 Godot 4.8 .NET（net10.0）。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotGameHost", "GodotRuntimeExtensions.AddGodotGameRuntime", "GodotUiRoot", "GodotSceneFactory", "GodotFileStorage", "GodotInputBindingStore", "GodotSettings"]
difficulty: "beginner"
---

# Godot 集成 {#overview}

`GeWuYou.GFramework.Godot` 将 GFramework 的引擎无关运行时（`GeWuYou.GFramework.Core` 与 `GeWuYou.GFramework.Game`）适配到 **Godot 4.8 .NET（`net10.0`）**。它负责桥接 Godot 的 `SceneTree`、`Control` 视图、`PackedScene` 资产、`InputMap`、`AudioServer`、`TranslationServer` 与 `user://` / `res://` 存储，同时让你的领域规则保持纯 C# 并可独立进行单元测试。

::: info 包与目标框架要求
- **`GeWuYou.GFramework.Godot`** 目标框架为 **`net10.0`**，需搭配 **Godot 4.8 .NET**（`GodotSharp`）使用。
- **`GeWuYou.GFramework.Godot.Networking`** 同样面向 **`net10.0`**，提供不侵入 `SceneTree` 联机状态的独立 Godot ENet 传输适配。
- **`GeWuYou.GFramework.Godot.Vfx`** 同样面向 **`net10.0`**，作为独立可选包提供精灵图集清单、动作节拍编排、局部顿帧与震屏、预算化特效池与 `gl_compatibility` 着色器。
- 非 Godot 核心包（`GeWuYou.GFramework.Core`、`GeWuYou.GFramework.Game` 等）多目标支持 `net8.0;net9.0;net10.0`，因此纯领域逻辑与单元测试工程无需引用任何 Godot 依赖。
:::

## 核心线程与所有权约定

接入各子系统前，请始终遵循以下三条 Godot 适配层不变量：

| 约定 | 原因 | 推荐做法 |
| --- | --- | --- |
| **Godot 主线程亲和性** | `Node`、`Control`、`SceneTree`、`InputMap`、`AudioServer`、`DisplayServer` 与 `ProjectSettings.GlobalizePath` 均非线程安全。 | 在 `_Ready()` 捕获 `SynchronizationContext.Current` 构建 `SynchronizationContextGameDispatcher`（或直接继承 `GodotGameHost`），并将同一个 `IGameDispatcher` 传给 UI、场景与设置服务。 |
| **先停服务再释放根节点** | 打开中的页面、场景行为、暂停作用域与在途存档均依赖存活的 `GodotUiRoot`、`SceneRoot` 与 `IGameDispatcher`。 | 在 `QueueFree()` 或 `GetTree().Quit()` 之前，始终先等待 `UiService.StopAsync()`、`SceneRouter.StopAsync()`、`GodotSettingsRuntime.StopAsync()` 或 `Architecture.DestroyAsync()` 完成。 |
| **借用原生根节点** | 场景树中的宿主节点归 Godot 所有；框架服务借用已挂载根节点，并负责管理由工厂实例化的子视图。 | 启动服务前先将 `GodotUiRoot` 与场景容器挂入宿主节点；工厂回调创建的 `PackedScene` 根节点保持未挂载状态，交由服务统一挂载与回收。 |

```mermaid
flowchart LR
    Host["GodotGameHost (主线程)"] --> Dispatcher["IGameDispatcher (SynchronizationContext)"]
    Host --> UiRoot["GodotUiRoot (CanvasLayer 层级栈)"]
    Host --> SceneRoot["SceneMountRoot (Pausable 容器)"]
    Dispatcher --> Runtime["AddGodotGameRuntime (UiService + SceneRouter)"]
    Runtime --> UiRoot
    Runtime --> SceneRoot
    Host --> Infra["存储 / 设置 / InputMap / 暂停 / 协程"]
```

## 适配能力导航

按需查阅对应子系统的原生适配指南：

| 功能领域 | 指南 | 核心 API |
| --- | --- | --- |
| 宿主装配与隔离验收 | [Godot 宿主装配](./architecture.md) | `GodotGameHost`、`GodotHostLifecycle`、`AddGodotGameRuntime`、`GodotAcceptance` |
| 原生 UI 与可读性探针 | [挂载 Godot UI](./ui.md) | `GodotUiRoot`、`RegisterGodotScene`、`IGodotUiLifecycle`、`GodotUiMotion`、`GodotUiReadabilityProbe` |
| 场景路由与开屏覆盖层 | [挂载 Godot 场景](./scene.md) | `GodotSceneRegistry`、`GodotSceneFactory`、`GodotSceneTransitionCurtain`、`GodotSplashOverlay` |
| 输入与按键重绑 | [适配 Godot InputMap](./input.md) | `GodotInputBindingStore`、`InputRebindOptions`、`GodotInputBindingsSettings` |
| 设置、音频与本地化 | [应用 Godot 设置](./setting.md) · [音频服务与程序化音效](./audio.md) | `GodotSettings`、`GodotAudioService`、`AudioCueCatalog`、`ProceduralPcmSynth`、`GodotLocalizationService` |
| 视觉特效、编排与着色器 | [视觉特效、打击感编排与着色器](./vfx.md) | `SpriteSheetManifestParser`、`ActTimelinePlayer`、`HitstopController`、`CameraTraumaController`、`VfxBudgetPool`、`GodotVfxService`、`GodotVisualShaders` |
| 读写路径与诊断包 | [Godot 读写路径](./storage.md) | `GodotFileStorage`、`StorageSnapshot`、`res://` 与 `user://` |
| 资源仓储与资产缓存 | [加载 Godot 资源](./resource.md) | `GodotResourceRepository<TKey, TResource>`、`GodotAssetCache` |
| 场景树暂停与信号 | [暂停](./pause.md) · [信号](./signal.md) | `GodotPauseHandler`、`SignalFluentExtensions`、`SignalBuilder` |
| 协程与节点对象池 | [协程](./coroutine.md) · [节点池](./pool.md) | `Timing`、`Segment`、`CoroutineNodeExtensions`、`AbstractNodePoolSystem<TKey, TNode>` |
| 日志与运行时扩展 | [日志](./logging.md) · [扩展方法](./extensions.md) | `GodotLog`、`NodeExtensions`、`GodotPathExtensions`、`SubscriptionExtensions` |
| 可运行参考示例 | [Godot 运行示例](./runtime-sample.md) | `Samples/GodotIntegration` 交互与无头自检套件 |

::: tip 从最小可运行场景开始
如果你是首次将 GFramework 接入 Godot，建议先运行[最小 Godot 接入教程](../tutorials/godot-integration.md)，确认 Godot 4.8 .NET 工具链正常并观察 `QuickStartArchitecture` 的启动与关闭顺序，再按需扩展其余模块。
:::

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "Godot 宿主装配", "description": "了解主线程调度器、GodotGameHost 生命周期、AddGodotGameRuntime 与隔离验收测试。", "href": "/godot/architecture", "badge": "推荐入口" },
  { "title": "最小 Godot 接入教程", "description": "构建并运行 QuickStart.tscn，体验类型化页面、确认框与无头自检。", "href": "/tutorials/godot-integration", "badge": "教程" },
  { "title": "挂载 Godot UI", "description": "注册 PackedScene 页面与对话框、管理视图订阅以及无障碍动效。", "href": "/godot/ui", "badge": "UI" },
  { "title": "运行 Godot 示例", "description": "体验启动、暂停、按键重绑、存档继续与命令行自检流程。", "href": "/godot/runtime-sample", "badge": "示例" }
]' />
