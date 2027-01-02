---
title: "Godot 扩展方法"
description: "面向 Godot 虚拟路径识别、安全节点操作、链式信号连接与节点寿命绑定订阅的运行时扩展方法。"
packages: ["GeWuYou.GFramework.Godot"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotPathExtensions", "NodeExtensions", "SubscriptionExtensions.DisposeWhenNodeExits", "SignalFluentExtensions.Signal"]
difficulty: "beginner"
---

# Godot 扩展方法 {#overview}

`GFramework.Godot.Extensions` 提供一组面向 Godot 主线程的轻量扩展方法，减少重复的节点判空与有效性校验，并让 GFramework 事件订阅直接绑定到节点的在树寿命。

## 扩展入口一览

| 任务 | 入口类型 | 核心方法 |
| --- | --- | --- |
| 识别 Godot 虚拟路径 | `GodotPathExtensions` | `IsResPath()`、`IsUserPath()`、`IsGodotPath()` |
| 安全节点检查与树查询 | `NodeExtensions` | `IsValidNode()`、`IsInvalidNode()`、`WaitUntilReadyAsync()`、`GetOrCreateNode<T>()`、`ForEachChild<T>()`、`SetInputAsHandled()`、`DisableInput()`、`EnableInput()`、`SafeCallDeferred()`、`OfType<T>()` |
| 让 `IDisposable` 订阅跟随节点寿命 | `SubscriptionExtensions` | `DisposeWhenNodeExits(Node)` |
| 链式配置原生信号连接 | [SignalFluentExtensions](./signal.md) | `Signal(StringName)`、`WithFlags(...)`、`To(...)`、`ToAndCall(...)` |

## 常用示例

### 将应用事件订阅绑定到节点在树生命周期

通过 `DisposeWhenNodeExits(this IDisposable, Node)` 让 `Event<T>` 订阅在节点触发 `TreeExiting` 时自动释放，同时返回一个可提前 `Dispose()` 的复合句柄且不会重复释放；释放前内置 `GodotObject.IsInstanceValid` 守卫，即使目标节点已被销毁也会安全跳过信号退订并释放内部订阅，不会抛出 `ObjectDisposedException`：

```csharp
using System;
using GFramework.Core.Events;
using GFramework.Godot.Extensions;
using Godot;

public partial class ScoreHud : Label
{
    private IDisposable? _scoreBinding;

    public void Bind(Event<int> scoreChanged)
    {
        _scoreBinding?.Dispose();
        _scoreBinding = scoreChanged
            .Register(score => Text = $"Score: {score}")
            .DisposeWhenNodeExits(this);
    }
}
```

### 安全节点检查、异步挂载与路径检查

```csharp
using GFramework.Godot.Extensions;
using Godot;

if ("user://saves/slot1.json".IsUserPath())
{
    // 可写用户数据路径
}

var hud = this.GetOrCreateNode<Control>("HudRoot");
var title = new Label { Name = "Title", Text = "Ready" };
hud.AddChild(title);
await title.WaitUntilReadyAsync();

if (oldPanel is not null && GodotObject.IsInstanceValid(oldPanel) && !oldPanel.IsQueuedForDeletion())
{
    oldPanel.QueueFree();
}
```

::: tip 统一通过 `PauseStackManager` 管理暂停
请始终通过 [`PauseStackManager` 与 `GodotPauseHandler`](./pause.md) 协调全局或分组暂停，不要直接写入 `GetTree().Paused`，避免关闭一个弹窗时误恢复其他暂停持有者的状态。
:::

编译期节点字段注入（`[GetNode]`）与静态信号绑定（`[BindNodeSignal]`）见[Godot 源码生成器](../source-generators/index.md)。

## 核心 API 与契约

| 类型 | 命名空间 | 线程要求 | 说明 |
| --- | --- | --- | --- |
| `GodotPathExtensions` | `GFramework.Godot.Extensions` | 线程安全纯字符串工具 | 基于 `StringComparison.Ordinal` 识别 `res://` 与 `user://`。 |
| `NodeExtensions` | `GFramework.Godot.Extensions` | Godot 主线程 | `IsValidNode` / `IsInvalidNode` / `SafeCallDeferred` 自动防御空引用、已释放与已入删除队列实例；`WaitUntilReadyAsync` 支持取消并在节点已就绪时立即返回。 |
| `SubscriptionExtensions` | `GFramework.Godot.Extensions` | Godot 主线程 | 保证 `node.TreeExiting` 钩子与被包装的 `IDisposable` 仅精确解绑一次，并在解绑前通过 `GodotObject.IsInstanceValid` 防御已释放节点导致的 `ObjectDisposedException`。 |

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "连接 Godot 信号", "description": "使用 SignalFluentExtensions 与 SignalBuilder 以链式风格连接原生信号。", "href": "/godot/signal", "badge": "信号" },
  { "title": "Godot 源码生成器", "description": "在编译期生成节点绑定、信号接线与 InputActions 常量。", "href": "/source-generators/index", "badge": "生成器" },
  { "title": "挂载 Godot UI", "description": "在强类型 UI 页面中管理打开期间的事件订阅。", "href": "/godot/ui#page-subscriptions", "badge": "UI" }
]' />
