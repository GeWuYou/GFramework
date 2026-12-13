---
title: "暂停请求"
description: "通过独立令牌、暂停分组与 RAII 作用域安全组合菜单、过场与子系统的重叠暂停请求。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["PauseStackManager", "IPauseStackManager", "PauseToken", "PauseScope", "PauseGroup", "IPauseHandler", "PauseStateChangedEventArgs"]
difficulty: "beginner"
---

# 暂停请求 {#overview}

`PauseStackManager` 用基于令牌的多分组暂停栈替代脆弱的布尔标记 `isPaused`。当暂停菜单、设置弹窗与过场动画同时生效时，每个发起方都持有自己的 `PauseToken`（或 `PauseScope`）并独立结束请求；只有当该分组的最后一个活跃令牌弹出时，才会真正恢复运行。

## 适用场景

只要两个或以上独立功能可能同时请求暂停（例如新手引导弹窗期间打开背包，或过场动画期间窗口失去焦点），就应使用 `IPauseStackManager`。独立令牌确保关闭其中一个界面绝不会提前解除另一个功能的暂停状态。

## 令牌与分组生命周期

每个 `PauseGroup`（`Global`、`Gameplay`、`Animation`、`Audio`、`Custom1`–`Custom3`）维护各自独立的暂停栈。`IPauseHandler` 与 `OnPauseStateChanged` 仅在边沿状态变化时触发（深度 `0 -> 1` 触发暂停，深度 `1 -> 0` 触发恢复）。令牌支持**任意顺序**弹出，不必严格遵循后进先出：

```mermaid
flowchart TD
    Running["分组运行中 (Depth = 0)"] -->|"Push('暂停菜单')"| Paused1["已暂停 (Depth = 1) -> 通知 IPauseHandler(true)"]
    Paused1 -->|"Push('过场动画') 或 using PauseScope"| Paused2["已暂停 (Depth = 2) -> 已处于暂停态（不重复通知）"]
    Paused2 -->|"乱序 Pop(menuToken)"| Paused1B["仍暂停 (Depth = 1：过场动画生效中)"]
    Paused1B -->|"释放 PauseScope / Pop(cutsceneToken)"| Resumed["分组恢复 (Depth = 0) -> 通知 IPauseHandler(false)"]
```

## 安装

安装 `GeWuYou.GFramework.Core`（支持 `net8.0`、`net9.0` 与 `net10.0`）：

```bash
dotnet add package GeWuYou.GFramework.Core
```

## 最小可运行示例

注册 `IPauseHandler` 将暂停边沿事件桥接到模拟层或引擎适配器；事件驱动的 UI 路由使用 `Push`/`Pop`，词法作用域内的短操作使用 `PauseScope`：

```csharp
using System;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Pause;
using GFramework.Core.Pause;

public sealed class SimulationPauseHandler : IPauseHandler
{
    public int Priority => 0; // 数值越小越先执行。

    public void OnPauseStateChanged(PauseGroup group, bool isPaused)
    {
        if (group is PauseGroup.Global or PauseGroup.Gameplay)
        {
            Console.WriteLine($"[{group}] Simulation paused = {isPaused}");
        }
    }
}

public static class PauseDemo
{
    public static async Task RunAsync()
    {
        await using var pauses = new PauseStackManager();
        pauses.RegisterHandler(new SimulationPauseHandler());

        // 事件驱动请求自行保管 PauseToken。
        PauseToken menuToken = pauses.Push("Pause menu", PauseGroup.Gameplay);

        // 短作用域操作使用 PauseScope + using 自动弹出。
        using (pauses.PauseScope("Settings dialog", PauseGroup.Gameplay))
        {
            Console.WriteLine($"Depth: {pauses.GetPauseDepth(PauseGroup.Gameplay)}"); // 2
            Console.WriteLine($"Reasons: {string.Join(", ", pauses.GetPauseReasons(PauseGroup.Gameplay))}");
        } // Settings dialog 弹出 -> 深度变为 1，仍保持暂停。

        // 弹出最后一个令牌后恢复 Gameplay（深度 1 -> 0）并通知处理器。
        pauses.Pop(menuToken);
    }
}
```

## 核心 API 与契约

| API | 命名空间 | 职责 | 线程模型与所有权 |
| --- | --- | --- | --- |
| `PauseStackManager(ILogger? logger = null)` | `GFramework.Core.Pause` | 实现 `IPauseStackManager` 与 `IAsyncDestroyable` 的线程安全暂停管理器。 | 内部使用 `ReaderWriterLockSlim`；`IPauseHandler` 与 `OnPauseStateChanged` 通知始终在**锁外**派发。 |
| `Push(string reason, PauseGroup group = PauseGroup.Global)` | `GFramework.Core.Abstractions.Pause` | 推入一条暂停请求并返回唯一 `PauseToken`。 | 调用方拥有该令牌，必须在结束时传入 `Pop(token)`。 |
| `Pop(PauseToken token)` | `GFramework.Core.Abstractions.Pause` | 移除指定令牌（支持非栈顶令牌），找到并移除返回 `true`。 | 对 `PauseToken.Invalid` 或已失效令牌安全返回 `false`。 |
| `PauseScope(string reason, PauseGroup group = PauseGroup.Global)` | `GFramework.Core.Abstractions.Pause` | 推入请求并返回 `IDisposable`（`PauseScope`），在 `Dispose()` 时自动 `Pop`。 | 配合 `using` 使用；重复 `Dispose()` 幂等，不会误弹。 |
| `RegisterHandler(IPauseHandler)` / `UnregisterHandler(IPauseHandler)` | `GFramework.Core.Abstractions.Pause` | 按 `IPauseHandler.Priority` 升序注册子系统暂停适配器。 | 单个处理器异常会被记录并隔离，不会阻断其余处理器。 |
| `IsPaused(group)` / `GetPauseDepth(group)` / `GetPauseReasons(group)` | `GFramework.Core.Abstractions.Pause` | 查询指定 `PauseGroup` 的暂停状态与调试原因列表。 | 读锁保护；`GetPauseReasons` 返回原因快照列表。 |
| `ClearGroup(group)` / `ClearAll()` | `GFramework.Core.Abstractions.Pause` | 紧急清空单个或全部组的暂停请求并通知恢复。 | 先前签发的令牌随之失效，后续 `Pop` 返回 `false`。 |
| `DestroyAsync()` / `DisposeAsync()` | `GFramework.Core.Pause` | 标记管理器已销毁，向仍处于暂停的组补发恢复通知，并释放同步锁。 | 销毁后的操作抛出 `ObjectDisposedException`。 |

## 常见陷阱与最佳实践

::: warning 必须捕获每一个令牌与作用域（`GF_Life_002`）
丢弃 `Push(...)` 返回的 `PauseToken` 或 `PauseScope(...)` 返回的 `IDisposable`，会导致暂停栈上永久残留一条记录，使对应分组永远无法自然恢复。安装 `GeWuYou.GFramework.Analyzers` 后，诊断规则 **`GF_Life_002`** 会在编译期对被忽略的暂停句柄发出警告。
:::

::: warning 注意各暂停组彼此独立
`PauseGroup.Global`、`PauseGroup.Gameplay`、`PauseGroup.Animation` 与 `PauseGroup.Audio` 各自维护独立栈。查询 `IsPaused(PauseGroup.Gameplay)` **不会**自动反映 `PauseGroup.Global` 的状态，除非业务层或 `IPauseHandler` 显式同时响应两个组。
:::

::: tip 引擎层接入
在 Godot 项目中，请注册[引擎暂停适配](../godot/pause.md)将 `PauseGroup` 同步到 `SceneTree.Paused`，并在 UI 路由上配置暂停策略，避免业务代码直接读写 `SceneTree.Paused`。
:::

## 相关主题

- [Godot 引擎暂停适配](../godot/pause.md) — 与 `SceneTree.Paused` 和 UI 路由的集成方案。
- [暂停系统教程](../tutorials/pause-system.md) — 多层菜单与过场暂停实战演练。
- [静态分析器](../analyzers/index.md) — 了解 `GF_Life_002` 如何在编译期拦截泄漏的暂停句柄。
