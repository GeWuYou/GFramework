---
title: "场景路由"
description: "通过宿主管理场景栈、导航和生命周期。"
---

# 场景路由 {#overview}

## 装配路由器 {#setup}

向 `SceneRouter` 提供 `ISceneFactory`、`ISceneRoot` 和 `IGameDispatcher`。纯托管宿主可选 `InlineGameDispatcher`；Godot 使用[引擎适配](../godot/scene.md)和同一主线程调度器。

## 导航 {#navigation}

| 操作 | 调用 |
| --- | --- |
| 替换整个场景栈 | `ReplaceAsync` |
| 保留当前场景并叠加新场景 | `PushAsync` |
| 退出栈顶并恢复下层 | `PopAsync` |

使用返回结果处理守卫拒绝。将后续导航安排在生命周期回调之外。宿主退出时等待路由器停止，再释放场景根与调度器。

## 跨层转场协调 {#transition-coordinator}

当一次切换需要在单一黑幕或着色器扫掠帷幕内原子编排 `IUiService`、音频切换与 `ISceneRouter` 时，实现 `ISceneTransitionCurtain` 并通过 `AddSceneTransitionCoordinator` 注册 `SceneTransitionCoordinator`。`RunAsync` 会串行化并发切场、拒绝回调重入，并保证闭幕后即使核心动作失败也会执行 `OpenAsync` 揭幕；冒烟或无头模式下可通过 `skipAnimation` 或 `defaultSkipAnimation` 零延时直通。
