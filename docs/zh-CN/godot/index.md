---
title: "Godot 集成"
description: "通过 GeWuYou.GFramework.Godot.All 与 GodotGameStrict 预设，将场景、UI、输入、音频、资源、渲染、相机与存档稳妥接入 Godot 4.8 .NET（net10.0）。"
packages: ["GeWuYou.GFramework.Godot.All", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Godot.Acceptance", "GeWuYou.GFramework.Godot.Vfx", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotGameHost", "GodotRuntimeExtensions.AddGodotGameRuntime", "GodotRuntimeOptions", "GodotUiRoot", "GodotSceneFactory", "GodotThreadedResourceLoader", "GodotUiInputBridge", "GodotAudioService", "GodotTopDownCamera2D"]
difficulty: "beginner"
---

# Godot 集成 {#overview}

在 Godot 4.8 `.NET` 里把原型跑起来很快，但一旦进入正式开发，真正拖慢进度的往往是同一批“胶水问题”：场景切换后事件订阅漏释放、暂停界面弹出来却按不回游戏、手柄切进来后 UI 焦点丢在虚空、首战放技能时着色器编译突然掉帧、不同分辨率与异形屏把 HUD 挤出边缘。

`GeWuYou.GFramework.Godot` 系列包把 GFramework 的纯 C# 领域运行时（`Core` 与 `Game`）接到 Godot 原生节点体系上——让你的规则、存档、状态机与数值可以脱离引擎做毫秒级单元测试，同时用一套经过实战打磨的薄适配层管住 `SceneTree`、`Control`、`PackedScene`、`InputMap`、`AudioServer`、`RenderingServer` 与 `user://` / `res://` 路径。

## 一行装包与编译器护栏 {#quick-install}

如果你正在开发一个完整的 **Godot 4.8 `.NET`（`net10.0`）** 游戏工程，最省心的起点是安装一站式聚合元包 **`GeWuYou.GFramework.Godot.All`**，并从第 1 天起开启 **`GodotGameStrict`**（或 `GodotStrict`）静态分析器预设：

```bash
dotnet add package GeWuYou.GFramework.Godot.All
```

```xml
<Project Sdk="Godot.NET.Sdk/4.8.0">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <!-- 开启 GodotGameStrict：在编译期统一守卫反射、确定性、句柄生命周期与 Godot 规范 -->
    <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="GeWuYou.GFramework.Godot.All" Version="5.0.0" />
  </ItemGroup>
</Project>
```

::: info 聚合包里包含什么，何时改用细粒度包？
- **`GeWuYou.GFramework.Godot.All`** 不包含自身运行时 DLL，它一次性聚合 `Godot`、`Godot.Acceptance`、`Godot.Vfx`、`Godot.Networking`、`Game.SourceGenerators`、`Godot.SourceGenerators` 与 `GFramework.Analyzers`（运行时统一面向 `net10.0`，生成器/分析器为编译期 `netstandard2.0`）。如需加载 YAML 配置表，按需额外安装 `GeWuYou.GFramework.Godot.Yaml`。
- **纯领域类库与单元测试工程不要装 `Godot.All`**：继续只引用 `GeWuYou.GFramework.Core`、`GeWuYou.GFramework.Game` 或 `.Abstractions`（统一 `net10.0`），确保业务测试无需启动 Godot。
- 如果只需要基础宿主与 UI/场景/音频适配而不需要验收工具、特效或联机，也可以单独安装 `GeWuYou.GFramework.Godot` 与 `GeWuYou.GFramework.Analyzers`。
:::

## 按当前阶段选阅读路径 {#path-chooser}

你不需要一口气读完所有手册。按当下手头要解决的问题直接切入：

| 你现在最想解决什么 | 推荐起点 | 你会拿到什么 |
| --- | --- | --- |
| 第一次在 Godot 4.8 中跑通 GFramework | [最小 Godot 接入教程](../tutorials/godot-integration.md) · [制作 Godot 完整小游戏](../tutorials/godot-complete-project.md) | 可直接运行的工程骨架、启动关闭顺序与无头自检 |
| 搭好主线程调度、组合根与生命周期边界 | [Godot 宿主装配](./architecture.md) | `GodotGameHost`、`AddGodotGameRuntime` 与优雅停机顺序 |
| 做页面栈、模态框、手柄焦点恢复、安全区与多语言 | [挂载 Godot UI](./ui.md) · [UI 输入与组件](./ui-components.md) | `GodotUiRoot`、`GodotUiInputBridge`、`GodotSafeAreaContainer`、`GodotLocalizedControlBinder` |
| 解决加载卡顿、背景流式切场与材质编译掉帧 | [加载 Godot 资源](./resource.md) · [Godot 渲染与视口](./rendering.md) | `GodotThreadedResourceLoader`、`GodotShaderPrewarmer`、`SubViewportBakeGate` |
| 做多变体音效、UI 焦点/悬停音效与程序化 SFX | [Godot 音频服务与程序化音效](./audio.md) | `GodotAudioService`、`GodotUiAudioBinder`、`ProceduralAudio` |
| 做俯视策略镜头、鼠标锚点缩放与可配置震屏 | [Godot 相机与镜头震动](./camera.md) · [视觉特效与打击感编排](./vfx.md) | `GodotTopDownCamera2D`、`CameraTraumaController`、`CombatFeelCoordinator` |

## 三条必须守住的 Godot 适配不变量 {#invariants}

接入任何子系统之前，先记住以下三条底层约定——绝大多数线上偶发崩溃和关闭期报错都源自违背了其中之一：

| 约定 | 为什么重要 | 正确做法 |
| --- | --- | --- |
| **Godot 主线程亲和性** | `Node`、`Control`、`SceneTree`、`InputMap`、`AudioServer` 与 `DisplayServer` 都不是线程安全的。 | 在 `_Ready()` 中捕获主线程 `SynchronizationContext`（或直接继承 `GodotGameHost`），把同一个 `IGameDispatcher` 交给 UI、场景与设置服务；节点异步代码严禁写 `.ConfigureAwait(false)`。 |
| **先停服务，再拆场景树** | 打开中的页面、场景行为、暂停栈与异步保存都依赖存活的根节点与主线程调度器。 | 在 `QueueFree()` 或 `GetTree().Quit()` 前，先 `await` 完成 `UiService.StopAsync()`、`SceneRouter.StopAsync()`、`SettingsSystem.StopAsync()` / `SettingsModel.StopAsync()` 或 `Architecture.DestroyAsync()`。 |
| **宿主借用根节点，工厂移交游离节点** | 场景树里的容器节点归 Godot 所有，而路由实例化的子场景由框架负责挂载与释放。 | 先把 `GodotUiRoot` 与场景容器挂入宿主，再启动服务；工厂回调返回尚未 `AddChild` 的游离 `Control` / `Node`，交由服务统一托管与 `QueueFree()`。 |

```mermaid
flowchart LR
    Host["GodotGameHost (主线程)"] --> Dispatcher["IGameDispatcher (SynchronizationContext)"]
    Host --> UiRoot["GodotUiRoot (CanvasLayer 层级栈)"]
    Host --> SceneRoot["SceneMountRoot (Pausable 容器)"]
    Dispatcher --> Runtime["AddGodotGameRuntime (UiService + SceneRouter)"]
    Runtime --> UiRoot
    Runtime --> SceneRoot
    Host --> Infra["音频 / 资源 / 渲染 / 相机 / 设置 / 存储 / 协程"]
```

## 全量手册导航 {#manual-map}

### 宿主、场景与交互 {#map-host-ui}

| 功能领域 | 手册 | 核心 API |
| --- | --- | --- |
| 宿主装配与隔离验收 | [Godot 宿主装配](./architecture.md) | `GodotGameHost`、`GodotHostLifecycle`、`AddGodotGameRuntime`、`GodotAcceptance` |
| 场景路由与转场开屏 | [挂载 Godot 场景](./scene.md) | `GodotSceneRegistry`、`GodotSceneFactory`、`GodotSceneTransitionCurtain`、`GodotSplashOverlay` |
| UI 路由与生命周期 | [挂载 Godot UI](./ui.md) | `GodotUiRoot`、`GodotUiView`、`RegisterGodotScene`、`IGodotUiLifecycle`、`IGodotUiInitialFocus` |
| UI 输入桥接与常用组件 | [UI 输入与组件](./ui-components.md) | `GodotUiInputBridge`、`GodotSafeAreaContainer`、`GodotLocalizedControlBinder`、`GodotConfirmDialog`、`GodotToastStack`、`GodotAnchoredPopover`、`GodotUiMotion` |
| 输入映射与键位重绑 | [适配 Godot InputMap](./input.md) | `GodotInputBindingStore`、`InputRebindOptions`、`GodotInputBindingsSettings` |
| 场景树暂停与信号连接 | [暂停](./pause.md) · [信号](./signal.md) | `GodotPauseHandler`、`SignalFluentExtensions`、`SignalBuilder` |

### 视听、渲染、资源与基础设施 {#map-runtime}

| 功能领域 | 手册 | 核心 API |
| --- | --- | --- |
| 音频服务、UI 音效与程序化 SFX | [Godot 音频服务与程序化音效](./audio.md) | `GodotAudioService`、`GodotAudioServiceOptions`、`GodotUiAudioBinder`、`ProceduralAudio`、`GodotAudioSettings` |
| 资源目录、资产缓存与线程加载 | [加载 Godot 资源](./resource.md) | `GodotResourceRepository`、`GodotAssetCache`、`GodotThreadedResourceLoader`、`GodotThreadedLoadProgress` |
| 着色器预热、MSAA 与子视口 | [Godot 渲染与视口](./rendering.md) | `GodotShaderPrewarmer`、`GodotMsaaProbe`、`GodotSubViewportResolution`、`SubViewportBakeGate`、`ThrottledSubViewportController`、`GodotMultiMesh2DBuffer` |
| 俯视相机与创伤震屏 | [Godot 相机与镜头震动](./camera.md) | `GodotTopDownCamera2D`、`GodotTopDownCameraOptions`、`CameraTraumaController`、`CombatFeelCoordinator` |
| 视觉特效、打击感编排与着色器 | [视觉特效、打击感编排与着色器](./vfx.md) | `SpriteSheetManifestParser`、`ActTimelinePlayer`、`HitstopController`、`VfxBudgetPool`、`GodotVisualShaders` |
| 设置应用、存储路径与诊断 | [应用 Godot 设置](./setting.md) · [Godot 读写路径](./storage.md) | `GodotSettings`、`GodotAccessibilitySettings`、`GodotLocalizationService`、`GodotFileStorage` |
| 协程、节点池、日志与扩展 | [协程](./coroutine.md) · [节点池](./pool.md) · [日志](./logging.md) · [扩展方法](./extensions.md) | `Timing`、`AbstractNodePoolSystem`、`GodotLog`、`NodeExtensions` |
| 可运行参考示例 | [运行 Godot 示例](./runtime-sample.md) | `Samples/GodotIntegration` 交互与无头自检套件 |

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  { "title": "Godot 宿主装配", "description": "掌握主线程调度、GodotGameHost 生命周期与优雅停机顺序。", "href": "/godot/architecture", "badge": "推荐入口" },
  { "title": "挂载 Godot UI", "description": "用普通 Control PackedScene 注册类型化页面、弹窗与生命周期订阅。", "href": "/godot/ui", "badge": "UI 架构" },
  { "title": "UI 输入与组件", "description": "接入焦点恢复、控制器家族识别、安全区容器、多语言绑定与确认/提示组件。", "href": "/godot/ui-components", "badge": "UI 与输入" },
  { "title": "加载 Godot 资源", "description": "按需选择资源目录、渲染热路径资产缓存与后台多线程异步加载。", "href": "/godot/resource", "badge": "资源" }
]' />
