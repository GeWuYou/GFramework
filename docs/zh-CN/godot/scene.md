---
title: "挂载 Godot 场景"
description: "将 PackedScene 资产接入 SceneRouter、在挂载前绑定根节点、配置转场帷幕以及播放启动开屏序列。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotSceneRegistry", "GodotSceneLoadingProgress", "GodotSceneFactory", "SceneBehaviorFactory", "GodotSceneTransitionCurtain", "GodotFadeTransitionCurtain", "GodotSplashOverlay", "GodotSplashSlide", "SplashSequenceController", "SplashPlaybackOptions"]
difficulty: "intermediate"
---

# 挂载 Godot 场景 {#overview}

`GodotSceneRegistry` 与 `GodotSceneFactory` 将 Godot `PackedScene` 资产接入引擎无关的 `SceneRouter`。在 Godot 主线程上登记场景，将工厂、宿主 `ISceneRoot`（例如 `GodotGameHost`）和主线程 `IGameDispatcher` 交给 `SceneRouter`（或通过 `services.AddGodotGameRuntime(...)` 统一注册），即可由路由器负责场景挂载、切换与卸载。

```csharp
using GFramework.Game.Scene;
using GFramework.Godot.Scene;
using Godot;

var registry = new GodotSceneRegistry()
    .RegisterGodotScene<Control>("play", GD.Load<PackedScene>("res://scenes/play.tscn"), static root =>
    {
        root.MouseFilter = Control.MouseFilterEnum.Ignore;
    });

var factory = new GodotSceneFactory(registry);
await using var scenes = new SceneRouter(factory, sceneRoot, dispatcher);
await scenes.ReplaceAsync("play", cancellationToken: cancellationToken);
```

若自定义 `ISceneFactory` 仅需使用强类型 `Create<TNode>(PackedScene, string, Action<TNode>)` 辅助方法，可直接调用无参构造函数 `new GodotSceneFactory()`，无需传入空注册表。停机时务必先等待 `SceneRouter` 释放，再释放场景树中的根容器。通用路由栈操作见[场景路由](../game/scene.md)。

## 在挂载前绑定场景根节点 {#pre-mount-binding}

场景需要从宿主接收依赖或初始配置时，可在项目的 `ISceneFactory.Create(string sceneKey)` 中调用 `GodotSceneFactory.Create<TNode>` 强类型重载：

```csharp
// 在 Godot 主线程执行。scene 是宿主提供的 PackedScene。
return factory.Create<Control>(scene, sceneKey, static root =>
{
    root.MouseFilter = Control.MouseFilterEnum.Ignore;
});
```

- 回调收到的是刚实例化、**尚未挂载**的根节点。适合在回调中注入依赖或配置属性，并把挂载时机交给 `SceneRouter`；需要访问场景树的逻辑应放在节点的 `_Ready` 中。
- 绑定完成后，`GodotSceneFactory` 会校验根节点仍然存活、未入删除队列且仍处于游离状态，随后优先调用节点实现的 `ISceneBehaviorProvider.GetScene()`，否则通过 `SceneBehaviorFactory.Create(node, sceneKey)` 按原生节点类型创建行为（`ControlSceneBehavior`、`Node2DSceneBehavior`、`Node3DSceneBehavior` 或 `GenericSceneBehavior`）。
- 根节点类型不匹配时，抛出的 `InvalidOperationException` 会包含 `sceneKey`、`PackedScene.ResourcePath` 与实际类型。类型校验、绑定回调或行为创建任一步骤失败，工厂都会自动释放新实例。

[原生接入示例](../../../Samples/GodotIntegration/GettingStarted/QuickStartSmoke.cs)完整覆盖了挂载前绑定、类型错误诊断、绑定抛错时释放实例以及按键创建场景。

## 异步场景加载与注册 {#async-registration}

使用 `GodotSceneRegistry.RegisterGodotSceneAsync`（无类型或强类型 `<TNode>` 重载）桥接 `GodotThreadedResourceLoader` 与引擎无关的 `IProgress<ISceneLoadingProgress>`（`GodotSceneLoadingProgress`），在后台加载 `PackedScene` 并仅于写入注册表完成后发出 `IsCompleted = true` 通知：

```csharp
using GFramework.Game.Abstractions.Scene;
using GFramework.Godot.Data;
using GFramework.Godot.Scene;
using Godot;

var loader = new GodotThreadedResourceLoader();
var progress = new Progress<ISceneLoadingProgress>(p =>
{
    UpdateLoadingBar(p.SceneKey, p.Progress, p.IsCompleted);
});

await registry.RegisterGodotSceneAsync<Control>(
    "arena",
    "res://scenes/arena.tscn",
    loader,
    bind: static root => root.MouseFilter = Control.MouseFilterEnum.Ignore,
    progress: progress,
    cancellationToken: cancellationToken).ConfigureAwait(true);
```

- 重复注册相同键名会在发起异步资源加载前立即抛出 `ArgumentException` 快速失败。
- `IsCompleted = true` 严格在场景写入注册表之后触发，监听者收到完成回调时可直接按 `sceneKey` 切换场景。

## 默认转场遮罩 {#transition-curtain}

- 如需零样板纯色淡入淡出转场，直接使用开箱即用的 **`GodotFadeTransitionCurtain`**（`CanvasLayer` + 全屏 `ColorRect`，默认 `OverlayLayer = 110`），可配置 `FadeColor`、`CloseDurationSeconds`、`OpenDurationSeconds` 与 `UseReducedMotion`。
- 如需自定义转场视觉，继承 `GFramework.Godot.Scene.GodotSceneTransitionCurtain`（继承 `CanvasLayer` 并实现 `ISceneTransitionCurtain`）即可提供全屏转场帷幕，由 `SceneTransitionCoordinator` 串行协调：

```mermaid
sequenceDiagram
    participant Coord as "SceneTransitionCoordinator"
    participant Curtain as "GodotSceneTransitionCurtain"
    participant Router as "SceneRouter"
    Coord->>Curtain: "CloseAsync() (拦截输入, 进度 0 -> 1)"
    Coord->>Router: "ReplaceAsync(sceneKey)"
    Coord->>Curtain: "OpenAsync() (可选可跳过 TipLayer 停留, 进度 1 -> 0)"
    Curtain->>Curtain: "HideImmediately() (恢复底层输入)"
```

- 子类必须实现 `Curtain` 属性，返回用于遮挡全屏的 `Control`。
- 按需覆写 `TipLayer`、`PrepareTransition()`、`SetProgress(float)`、`ShaderProgressParameter`、`CloseSeconds`、`OpenSeconds` 与 `HoldSeconds`。
- 当 `ShaderProgressParameter` 非空且 `Curtain.Material` 为 `ShaderMaterial` 时，默认 `SetProgress` 会自动写入对应着色器参数；否则默认调整 `Curtain` 的透明度。
- 激活期间 `_Input` 会吞掉输入，任意点击或按键会跳过提示停留阶段；发生异常、取消或节点退出场景树时会自动调用 `HideImmediately()` 恢复输入。
- 离线或自动化截图验收可直接调用 `ShowPreview(showTip)` 同步展示进度为 `1.0` 的静止满幕画面。

## 启动开屏序列覆盖层 {#splash-overlay}

使用 `GodotSplashOverlay` 在独立高优先级 `CanvasLayer`（默认 `DefaultLayer = 120`，`ProcessMode = ProcessModeEnum.Always`）上串行播放多张启动开屏幻灯片。每张幻灯片通过 `GodotSplashSlide` 提供按需创建控件的 `CreateContent` 工厂及可选 `OnEntered`、`OnUpdate`、`OnExiting` 回调，时间推进、跳过冷却与无障碍降级由引擎无关的状态机 `SplashSequenceController` 驱动。

```csharp
using GFramework.Godot.Scene;
using Godot;

var splash = new GodotSplashOverlay { Name = "IntroSplashOverlay" };
AddChild(splash);

var options = new SplashPlaybackOptions
{
    BackgroundColor = new Color(0.031f, 0.039f, 0.059f, 1f),
    ReducedMotion = reducedMotion,
    SkipImmediately = isHeadlessOrSmoke,
    SkipHintText = "Press any key to skip",
};

if (!options.SkipImmediately)
{
    splash.CoverWithBackground(options.BackgroundColor);
}

var slides = new[]
{
    new GodotSplashSlide
    {
        CreateContent = CreatePrimaryCard,
        Timing = SplashSlideTiming.Default,
        OnEntered = PlayIntroStinger,
    },
};

await splash.PlayAsync(slides, options, onRevealStarting: StartMenuBgmFadeIn);
```

- **零闪烁冷启动**：在挂载底层主界面前先调用 `CoverWithBackground` 防止冷启动首帧闪露主菜单；底层遮罩即将淡出时通过 `onRevealStarting` 触发音乐淡入并立即解除输入拦截。
- **输入隔离与跳过**：播放期间自动屏蔽底层输入；`Escape` / `ui_cancel` 跳过全部剩余幻灯片（`SplashSkipMode.SkipAll`），其余按键、鼠标、触控或手柄输入平滑快退并跳过当前幻灯片（`SplashSkipMode.SkipCurrentSlide`）。
- **无头自检与视觉预览**：无头测试与冒烟验收将 `SplashPlaybackOptions.SkipImmediately` 设为 `true` 即可零延迟直通；离线截图验收可调用 `ShowPreviewSlide(slides, index, options, normalizedHoldProgress)` 同步展示指定幻灯片停留期静帧。

::: warning 仅限主线程与串行播放
`GodotSceneFactory`、`GodotSceneTransitionCurtain` 与 `GodotSplashOverlay` 的所有公开成员都必须在 Godot 主线程调用。`GodotSceneTransitionCurtain.CloseAsync` 与 `GodotSplashOverlay.PlayAsync` 均要求节点已处于 `SceneTree` 内，且会拒绝并发重入调用并抛出 `InvalidOperationException`。
:::

## 核心 API 与契约

| 类型 | 命名空间 | 线程要求 | 所有权与释放 |
| --- | --- | --- | --- |
| `GodotSceneRegistry` | `GFramework.Godot.Scene` | Godot 主线程 | 存储 `PackedScene` 映射、强类型挂载前绑定回调与 `RegisterGodotSceneAsync` 异步进度注册。 |
| `GodotSceneLoadingProgress` | `GFramework.Godot.Scene` | 纯托管 | `RegisterGodotSceneAsync` 上报的不可变 `ISceneLoadingProgress` 进度快照。 |
| `GodotSceneFactory` | `GFramework.Godot.Scene` | Godot 主线程 | 实例化场景；失败时自动释放新节点防止泄漏。 |
| `GodotSceneTransitionCurtain` | `GFramework.Godot.Scene` | Godot 主线程 | `CanvasLayer` 抽象基类；异常、取消或 `_ExitTree` 自动恢复输入。 |
| `GodotFadeTransitionCurtain` | `GFramework.Godot.Scene` | Godot 主线程 | 开箱即用的 `CanvasLayer` + `ColorRect` 淡入淡出转场幕布（默认层序 `110`）。 |
| `GodotSplashOverlay` | `GFramework.Godot.Scene` | Godot 主线程 | `CanvasLayer`（`DefaultLayer = 120`）；切页或退出时自动释放临时控件。 |
| `SplashSequenceController` | `GFramework.Godot.Scene` | 纯托管（可脱离引擎单测） | 驱动幻灯片阶段推进、跳过冷却与静帧预览快照。 |

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "Godot 宿主装配", "description": "通过 AddGodotGameRuntime 统一注册 SceneRouter、UiService 与可选转场帷幕。", "href": "/godot/architecture", "badge": "宿主" },
  { "title": "挂载 Godot UI", "description": "在玩法场景之上叠加类型化 HUD、暂停页与设置窗口。", "href": "/godot/ui", "badge": "UI" },
  { "title": "通用场景路由", "description": "深入了解 ReplaceAsync、PushAsync、PopAsync 与转场协调器契约。", "href": "/game/scene", "badge": "Game" },
  { "title": "制作 Godot 小游戏", "description": "在 Dodge the Creeps 示例中查看 SceneRouter 与玩法世界协作。", "href": "/tutorials/godot-complete-project", "badge": "教程" }
]' />
