---
title: "编排游戏状态切换"
description: "使用 GFramework 的串行异步 StateMachine 与 AsyncStateBase 组织菜单、游玩、退出守卫与返回导航。"
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8 / 9 / 10（宿主无关）"
key_apis: ["StateMachine", "IStateMachine", "AsyncStateBase", "IAsyncState", "StateChangedEvent"]
difficulty: "beginner"
---

# 编排游戏状态切换 {#overview}

游戏顶层流程（例如 `MenuState` 与 `PlayingState`）经常涉及异步切换（加载关卡、离开游玩前执行退出守卫确认），且绝不能因为并发触发而错乱。`GFramework.Core.State.StateMachine` 提供串行化的异步状态转换、退出条件守卫（`CanTransitionToAsync`）、支持 `GoBackAsync()` 的有界历史栈、隔离异常的 `StateChanged` 通知以及幂等停机（`StopAsync()`）。

```mermaid
stateDiagram-v2
    [*] --> MenuState : "ChangeToAsync<MenuState>()"
    MenuState --> PlayingState : "ChangeToAsync<PlayingState>()"
    PlayingState --> PlayingState : "CanTransitionToAsync == false (退出被拒绝)"
    PlayingState --> MenuState : "GoBackAsync() (守卫放行)"
    MenuState --> [*] : "StopAsync()"
    PlayingState --> [*] : "StopAsync()"
```

## 前置条件与目标

- **前置条件**：.NET 8 / 9 / 10 SDK 与 `GeWuYou.GFramework.Core`。
- **学习目标**：通过构造函数注入定义继承 `AsyncStateBase` 的 `MenuState` 与 `PlayingState`，完成注册与 `StateChanged` 观察，验证退出被拒绝时保持原状态，并掌握 `GoBackAsync()` 与 `StopAsync()`。

## 分步实现

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.State;
using GFramework.Core.State;

public sealed class MenuState(Action<string> updateView) : AsyncStateBase
{
    public override Task OnEnterAsync(IState? from, CancellationToken cancellationToken = default)
    {
        updateView("Menu");
        return Task.CompletedTask;
    }
}

public sealed class PlayingState(Func<Task<bool>> confirmLeaveAsync, Action<string> updateView) : AsyncStateBase
{
    public override Task OnEnterAsync(IState? from, CancellationToken cancellationToken = default)
    {
        updateView("Playing");
        return Task.CompletedTask;
    }

    public override Task<bool> CanTransitionToAsync(IState target, CancellationToken cancellationToken = default)
    {
        // 返回菜单前校验退出条件（例如确认是否放弃未保存进度）
        return target is MenuState ? confirmLeaveAsync() : Task.FromResult(true);
    }
}

public static class GameFlowExample
{
    public static async Task RunAsync()
    {
        var allowLeave = false;
        var activeScreen = string.Empty;

        await using var machine = new StateMachine(maxHistorySize: 5);
        machine.StateChanged += (_, e) => activeScreen = $"Transitioned -> {e.NewState.GetType().Name}";

        // 1. 首次切换前完成全部状态注册（首次 ChangeToAsync 后注册表冻结）
        machine
            .Register(new MenuState(screen => activeScreen = screen))
            .Register(new PlayingState(() => Task.FromResult(allowLeave), screen => activeScreen = screen));

        // 2. 先进入菜单，再切换到游玩状态
        await machine.ChangeToAsync<MenuState>();
        await machine.ChangeToAsync<PlayingState>();

        // 3. 守卫拒绝离开 -> 保持在 PlayingState 并返回 false
        var leftEarly = await machine.GoBackAsync();
        // leftEarly == false, machine.Current is PlayingState

        // 4. 守卫放行 -> GoBackAsync 返回 MenuState
        allowLeave = true;
        var returnedToMenu = await machine.GoBackAsync();
        // returnedToMenu == true, machine.Current is MenuState

        // 5. 游戏退出时有序停止状态机
        await machine.StopAsync();
    }
}
```

::: warning 避免回调重入并明确状态资源所有权
- **禁止在回调内重入切换**：切勿在 `OnEnterAsync`、`OnExitAsync` 或 `CanTransitionToAsync` 中等待同一状态机的 `ChangeToAsync`、`GoBackAsync` 或 `StopAsync`，状态机会直接拒绝重入以防止死锁。后续切换应由外部协调器或在 `StateChanged` 之后触发。
- **状态由宿主借用**：`StopAsync()` 只调用业务退出钩子，不会对注册的状态执行 `IDisposable.Dispose()`；状态持有的资源由宿主负责释放。
- **观察者异常隔离**：`StateChanged` 订阅方抛出的异常会被隔离记录，不会导致状态机进入 `Fault` 状态。
:::

## 验证

在单元测试中验证以下四条核心不变量（或在仓库根目录直接运行 Core 状态机测试）：
1. 进入 `MenuState` 并切换至 `PlayingState` 按顺序触发 `StateChanged`。
2. `CanTransitionToAsync` 返回 `false` 时，`ChangeToAsync<MenuState>()` 与 `GoBackAsync()` 均返回 `false` 且 `machine.Current` 保持为 `PlayingState`。
3. 守卫放行后 `GoBackAsync()` 成功切回 `MenuState`。
4. `await machine.StopAsync()` 等待当前切换完成、执行退出清理并将 `Current` 置空。

```bash
dotnet test GFramework.Core.Tests -c Release --filter "FullyQualifiedName~StateMachine"
```

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "Core 异步状态机参考", "description": "了解 Fault 语义、CanChangeToAsync、历史栈查询与取消行为。", "href": "/core/state-machine", "badge": "参考指南" },
  { "title": "Godot 宿主装配", "description": "通过 IGameDispatcher 在 Godot 主线程驱动状态机操作。", "href": "/godot/architecture", "badge": "Godot" },
  { "title": "测试游戏规则与用例", "description": "为游戏流程与领域规则编写快速的纯 C# 单元测试。", "href": "/tutorials/unit-testing", "badge": "测试" }
]' />
