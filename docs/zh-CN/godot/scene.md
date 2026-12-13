---
title: "挂载 Godot 场景"
description: "把 PackedScene 接到通用场景路由器。"
---

# 挂载 Godot 场景 {#overview}

在 Godot 主线程上把 `PackedScene` 注册到 `GodotSceneRegistry`。用 `GodotSceneFactory` 实例化场景，把工厂、宿主的 `ISceneRoot` 和主线程调度器交给 `SceneRouter`。根对象负责添加和移除节点。

```csharp
var registry = new GodotSceneRegistry()
    .RegisterGodotScene<Control>("play", GD.Load<PackedScene>("res://scenes/play.tscn"), static root =>
    {
        root.MouseFilter = Control.MouseFilterEnum.Ignore;
    });
var factory = new GodotSceneFactory(registry);
await using var scenes = new SceneRouter(factory, sceneRoot, dispatcher);
await scenes.ReplaceAsync("play", cancellationToken: cancellationToken);
```

若自定义 `ISceneFactory` 只需使用 `Create<TNode>(PackedScene, string, Action<TNode>)`，可直接调用无参构造函数 `new GodotSceneFactory()` 而无需传入空注册表。`sceneRoot` 与 `dispatcher` 由宿主提供。停机时先等待路由器关闭，再释放场景树中的根。操作说明见[场景路由](../game/scene.md)。

## 在挂载前绑定场景根节点

场景需要从宿主接收配置时，在项目的 `ISceneFactory.Create(string sceneKey)` 实现中调用强类型重载。例如，UI 容器需要将未处理的鼠标事件留给底层控件：

```csharp
// 在 Godot 线程上执行。scene 是宿主提供的 PackedScene。
return factory.Create<Control>(scene, sceneKey, static root =>
{
    root.MouseFilter = Control.MouseFilterEnum.Ignore;
});
```

回调收到的是尚未挂载的根节点。可以在回调中赋值或注入依赖，并将完整场景的挂载交给 `SceneRouter`。需要访问场景树的工作放到节点的 `_Ready`。工厂在绑定后选择节点提供的行为或按原生节点类型创建行为。根类型不符时，异常包含场景键、资源路径和类型。校验、绑定或行为创建失败时，工厂会回收新实例。

[原生接入示例](../../../Samples/GodotIntegration/GettingStarted/QuickStartSmoke.cs)覆盖挂载前绑定、类型错误、绑定抛错时释放实例，以及按键创建场景。

## 默认转场遮罩

继承 `GodotSceneTransitionCurtain` 提供全屏 Curtain 控件。可选覆写 TipLayer、PrepareTransition 和 SetProgress 来绘制提示与材质。由 SceneTransitionCoordinator 串行推进，点击或按键跳过停留。失败、取消和退出场景树时恢复输入，`HideImmediately` 可手动复位。

## 启动开屏序列覆盖层

使用 `GodotSplashOverlay` 在独立高优先级 `CanvasLayer`（默认 `Layer = 120`）上串行播放多张启动开屏幻灯片。每张幻灯片通过 `GodotSplashSlide` 提供按需创建控件的工厂与可选入场/每帧进度回调，时间推进与跳过逻辑由纯托管状态机 `SplashSequenceController` 驱动。

```csharp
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

- 在挂载底层主界面前先调用 `CoverWithBackground` 可防止冷启动首帧闪露主菜单；底层遮罩即将淡出时通过 `onRevealStarting` 触发音乐淡入并立即解除输入拦截。
- 播放期间会屏蔽底层输入：`Escape` 或 `ui_cancel` 跳过全部剩余幻灯片，其余按键、点击或手柄输入平滑快退并跳过当前幻灯片。
- 自动化无头测试与冒烟验收可将 `SplashPlaybackOptions.SkipImmediately` 设为 `true` 实现零延迟直通；离线视觉截图可调用 `ShowPreviewSlide` 同步展示指定幻灯片的停留期静帧。
