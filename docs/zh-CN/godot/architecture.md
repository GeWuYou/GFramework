---
title: "Godot 宿主装配"
description: "在 Godot 主线程启动 GFramework 服务、使用 GodotGameHost 管理优雅退出，并运行隔离验收测试。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotGameHost", "GodotHostLifecycle", "GodotRuntimeExtensions.AddGodotGameRuntime", "GodotRuntimeOptions", "IGodotUiInputBridgeAccessor", "GodotThemeSync", "GodotDiagnosticsRuntime", "GodotAcceptance", "ModalTightnessAuditOptions", "UiBorderAuditOptions", "FormWidthAuditOptions"]
difficulty: "intermediate"
---

# Godot 宿主装配 {#overview}

Godot 宿主负责把引擎的 `SceneTree` 生命周期与 GFramework 的依赖注入容器及异步服务桥接起来。核心原则是：在场景树就绪的主线程上建立 `IGameDispatcher`，在 `ConfigureServices` / `InstallModules` 配置阶段只做声明式登记（不访问场景树），在服务启动前挂载宿主所需的原生根节点，并在退出时等待所有已注册组件停止后再释放节点或退出场景树。

直接继承 `Architecture`（需要异步宿主启动时实现 `IAsyncArchitectureHost`）并在 `GodotGameHost` 中完成装配，通过 `services.AddModule(...)` 登记功能模块、通过 `services.AddGodotGameRuntime(...)` 注册 Godot 运行时服务。基于 `Architecture` 与 `IAsyncArchitectureHost` 的最小装配示例见下方代码：

<<< ../../../Samples/GodotIntegration/GettingStarted/QuickStartArchitecture.cs{csharp}

## 使用 `GodotGameHost` 与 `GodotThemeSync` 复用根宿主生命周期

为避免在每个游戏里重复编写退出拦截、主题同步、互斥异步动作边界与优雅停机逻辑，可直接继承 `GFramework.Godot.Host.GodotGameHost`（该基类实现了 `ISceneRoot`，并将状态流转委托给不依赖原生节点的纯托管协调器 `GodotHostLifecycle`）：

```mermaid
flowchart TD
    Ready["主线程触发 _Ready()"] --> Setup["设置 ProcessMode.Always 并关闭 AutoAcceptQuit"]
    Setup --> Theme["ApplyWindowTheme 与 ThemeDB 默认字体回退"]
    Theme --> Mount["创建 SceneMountRoot (Pausable) 与 GodotUiRoot"]
    Mount --> Startup["Lifecycle.StartAsync -> OnHostStartupAsync(dispatcher)"]
    Startup --> ReadyCheck{"启动是否成功?"}
    ReadyCheck -- "成功" --> Running["IsReady = true -> 下一帧 _Process 触发一次 OnPostStartup()"]
    ReadyCheck -- "异常" --> Failure["FailureObserved -> OnHostFailure -> ForceQuit()"]
    Running --> Actions["RequestAction(Func<Task>) (互斥异步动作边界)"]
    Running --> Close["CloseRequested / RequestQuit() / RequestQuitAsync()"]
    Close --> Drain["等待 StartupTask 与 CurrentActionTask 完成"]
    Drain --> Confirm{"ConfirmShutdownAsync()?"}
    Confirm -- "返回 false 或抛异常" --> Resume["CancelShutdown (IsClosing = false, 可重试)"]
    Confirm -- "返回 true 或 ForceQuit" --> Teardown["OnHostShutdownAsync() -> DetachUiRootAsync() -> GetTree().Quit(ExitCode)"]
    Failure --> Drain
```

在 `_Ready` 中，`GodotGameHost` 会自动完成以下工作：
- 将宿主自身设为 `ProcessModeEnum.Always`，保证游戏暂停时宿主与暂停菜单仍能响应；同时自动创建默认 `ProcessModeEnum.Pausable` 的 `SceneMountRoot` 容器，使采用默认 `Inherit` 模式的玩法场景在全局暂停时自动冻结。
- 关闭 `GetTree().AutoAcceptQuit`，并将窗口 `CloseRequested` 信号连接到 `RequestQuit`。
- 若节点设置了 `Theme`，调用 `GodotThemeSync.ApplyWindowTheme(GetWindow(), Theme, SyncDefaultThemeFallback)` 同步窗口主题及 `ThemeDB` 默认回退字体，防止 `CanvasLayer` 浮层或弹窗控件回退到引擎内置字体。
- 创建绑定到 Godot 主线程的 `SynchronizationContextGameDispatcher` 与借出的 `GodotUiRoot`，然后启动 `OnHostStartupAsync(Dispatcher)`。
- 提供 `ObserveNonFatalUiAction`（同步与异步重载）安全观测非致命 UI 回调，避免手写 `async void` 或误触发致命退出；同时提供 `RegisterOwnedDisposable` 与 `RegisterOwnedNode`，在优雅停机或 `_ExitTree` 时按登记逆序幂等释放托管资源与原生节点。

```csharp
using System.Threading.Tasks;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Godot.Host;

public partial class MyGameHost : GodotGameHost
{
    private MyArchitecture? _architecture;

    protected override async Task OnHostStartupAsync(IGameDispatcher dispatcher)
    {
        _architecture = new MyArchitecture(this, UiRoot, dispatcher);
        await _architecture.InitializeAsync().ConfigureAwait(true);
    }

    protected override async Task OnHostShutdownAsync()
    {
        if (_architecture is not null)
        {
            await _architecture.DestroyAsync().ConfigureAwait(true);
        }
    }
}
```

## 运行时组合与退出契约

### 使用 `AddGodotGameRuntime` 统一注册运行时服务

在唯一组合根中调用 `services.AddGodotGameRuntime(dispatcher, routes, uiRoot, factory, sceneRoot, curtain, skipAnimation, options)`，替代原先分散的调度器、`AddGameUi`、`AddGameScenes` 与转场协调器注册。

- `AddGodotGameRuntime` 内部通过 `GameRuntimeModule` 组合各项服务，停机时按确定性的生命周期顺序统一停止 UI、场景、暂停处理器、输入桥接与转场帷幕。
- 通过 `GodotRuntimeOptions` 声明式控制是否自动装配输入桥接（`WireUiInputBridge`，默认 `true`），并通过 `GodotUiInputBridgeOptions` 配置 `CancelAction`、`ConfirmAction`、`NavigationActions`、`EnableFocusRecovery`、`UnhandledCancelAsync`、`RunAction` 与 `Configure`。
- 未显式指定 `UiInputBridge.RunAction` 且 `sceneRoot` 继承自 `GodotGameHost` 时，UI 动作默认自动接入 `GodotGameHost.RequestAction` 受控互斥边界；可通过强类型属性（`GodotGameHost.UiInputBridge`、`GodotUiRoot.InputBridge`）或 DI（`IGodotUiInputBridgeAccessor`）直接访问桥接节点，无需按字符串名称在场景树中查找。
- 接入前请移除原先单独登记的调度器、`AddGameUi`、`AddGameScenes` 与对应转场注册；UI 或场景服务重复注册会抛出 `InvalidOperationException`，且校验在副本上执行，不会留下半成品注册。
- 业务服务、设置模型、存档仓库与领域对象仍由应用自行显式登记。

```csharp
using GFramework.Godot.Host;
using GFramework.Godot.UI;
using Microsoft.Extensions.DependencyInjection;

services.AddGodotGameRuntime(
    dispatcher,
    routes,
    uiRoot,
    sceneFactory,
    sceneRoot,
    curtain: transitionCurtain,
    skipAnimation: isHeadless,
    options: new GodotRuntimeOptions
    {
        WireUiInputBridge = true,
        UiInputBridge = new GodotUiInputBridgeOptions
        {
            CancelAction = "ui_cancel",
            ConfirmAction = "ui_accept",
            EnableFocusRecovery = true,
            UnhandledCancelAsync = openPauseMenuAsync,
        },
    });
```

### 就绪状态、关闭确认与致命故障处理

`GodotHostLifecycle` 在不依赖任何 Godot 原生节点的前提下协调启动、互斥动作与关闭（因此可在纯 C# 单元测试中覆盖全部状态迁移）：

| 成员 | 行为与契约 |
| --- | --- |
| `IsReady` | 仅在启动成功、未发生异常且尚未进入关闭阶段时为 `true`。`OnPostStartup()` 仅在此状态下于下一帧 `_Process` 触发一次。 |
| `RequestAction(Func<Task>)` | 在就绪且空闲时接纳一个互斥异步动作（如页面切换、存档或场景切换）；若正在关闭、已失败或已有动作执行中则返回 `false`。 |
| `RequestQuit()` | 同步退出入口（适用于窗口信号、按钮点击，或在 `OnHostStartupAsync` / `RequestAction` 回调内部调用），安排在当前受控回调完成后延后执行退出。 |
| `RequestQuitAsync()` | 面向外部调用方的共享可等待退出任务。若在受控回调内部等待自身退出，会抛出 `InvalidOperationException` 以防止自死锁。 |
| `ConfirmShutdownAsync()` | 返回 `false` 会取消本次关闭并恢复 `IsClosing = false`；抛出异常则记录到 `ConfirmationError` 并使等待任务失败，同时保留会话供用户重试。 |
| `ForceQuit()` | 发生不可恢复故障时跳过关闭确认（包括打断正在等待中的确认框），但仍等待启动与已接纳动作完成，且 `OnHostShutdownAsync` 只执行一次。 |

::: warning 不要在受控回调内部 `await RequestQuitAsync()`
在 `OnHostStartupAsync` 或 `RequestAction(...)` 回调内部需要退出应用时，请调用同步的 **`RequestQuit()`**（不可恢复故障时调用 `ForceQuit()`）。在受控回调中等待 `RequestQuitAsync()` 会被直接拒绝并抛出 `InvalidOperationException`，因为退出流程本身需要等待该回调结束。
:::

## 隔离验收（`GodotAcceptance`）

`GFramework.Godot.Acceptance.GodotAcceptance` 随独立包 `GeWuYou.GFramework.Godot.Acceptance` 提供（并已包含在 `GeWuYou.GFramework.Godot.All` 中），用于在真实 Godot 工程中运行无头冒烟自检与渲染截图验收，而不会污染玩家本地存档或在 CI 环境中播放音频。

```csharp
using System;
using System.Threading.Tasks;
using GFramework.Game.Serializer;
using GFramework.Godot.Acceptance;
using Godot;

var acceptance = new GodotAcceptance(OS.GetCmdlineUserArgs(), "--my-custom-smoke");
var serializer = new JsonSerializer(MyAppJsonContext.Default);
using var storage = acceptance.CreateStorage(serializer);
acceptance.ConfigureAudio(audioService); // 当 acceptance.IsIsolated 为 true 时静音

var exitCode = await GodotAcceptance.RunAsync(
    Lifecycle,
    async ct =>
    {
        await GodotAcceptance.WaitFramesAsync(this, count: 2, ct).ConfigureAwait(true);
        if (acceptance.Has("--capture"))
        {
            await GodotAcceptance.CaptureAsync(GetViewport(), "artifacts/menu.png", ct).ConfigureAwait(true);
        }
    },
    timeout: TimeSpan.FromSeconds(15)).ConfigureAwait(true);
```

- **隔离触发标志与无异常解析**：传入 `--smoke`、`--capture`、`--capture-dir` 或工程自定义的 `additionalFlags` 时，`IsIsolated` 自动为 `true`。可使用 `GodotAcceptance.TryParse(...)` 进行无异常解析，默认拒绝空白参数值（除非显式配置 `AcceptanceFlagSpec.AllowBlankValue = true`）并支持互斥参数组（`AcceptanceFlagSpec.ExclusiveGroup` 或显式互斥组集合）。
- **4 套运行期 UI 探针配置选项集**：内置 `GodotUiReadabilityProbe`（`UiReadabilityOptions.CreateDesktopStandard()` / `CreateCompactViewport()` / `CreateStrictAccessibility()`，支持 `MinLineHeightRatio` 行高比）、`ModalTightnessAudit`（`ModalTightnessAuditOptions`）、`UiBorderAuditProbe`（`UiBorderAuditOptions`，含圆角裁剪与同层边框重叠）与 `FormWidthAudit`（`FormWidthAuditOptions` / `FormRowWidthMetrics`，含多行标签列宽对齐漂移），均配套 `FormatDiagnostics(...)` 诊断输出。
- **存储与序列化器一致**：`CreateStorage()` 在隔离模式下返回 `InMemoryStorage`，常规模式下返回 `GodotFileStorage`。若设置模型或存档仓库需要类型化读写，请使用 `CreateStorage(serializer)` 传入相同的 `ISerializer`。
- **音频静音**：在挂载 `GodotAudioService` 前调用 `ConfigureAudio(audioService)`，使隔离运行自动静默。
- **超时与截图**：`RunAsync` 会将超时和未处理异常记录到 `GodotHostLifecycle` 并返回最终退出码，测试操作必须响应传入的 `CancellationToken`。纯无头自检使用 `WaitFramesAsync`；渲染截图需在带显示的隔离环境（如虚拟显示帧缓冲）中调用 `CaptureAsync`，它会等待 `RenderingServer.FramePostDraw` 并检查 PNG 写盘结果。

### 非交互式开发探测脚本（`GodotDevScriptRunner`）

当需要在 CI、虚拟帧缓冲（如 Xvfb）或 AI 代理调试循环中一次性串联"跳转状态 → 等待渲染帧 → 截图 → UI 可读性审计 → 导出运行期 JSON 状态"时，可使用 `GFramework.Godot.Acceptance.GodotDevScriptRunner`：

- 内置指令：`wait <N>f|<N>ms|<N>`、`capture <pngPath>`、`ui-audit <jsonPath> [pngPath] [--strict]`、`dump-state <jsonPath>`、`quit`。
- 其余指令自动委托给 `GodotDevScriptOptions.ExecuteCommandAsync`，状态导出委托给 `DumpStateJsonAsync`，最终输出零反射 JSON 格式的 `GodotDevScriptReport`。

::: tip 跟随最小接入教程实操
继续阅读[最小 Godot 接入教程](../tutorials/godot-integration.md)，完整运行 `QuickStartArchitecture` 的启动与关闭流程。
:::

## 核心 API 与契约

| 类型 | 命名空间 | 线程要求 | 所有权与释放 |
| --- | --- | --- | --- |
| `GodotGameHost` | `GFramework.Godot.Host` | Godot 主线程 | 继承 `Control` 并实现 `ISceneRoot`；持有 `SceneMountRoot`、`UiRoot` 与 `Lifecycle`。 |
| `GodotHostLifecycle` | `GFramework.Godot.Host` | 宿主 `SynchronizationContext`（引擎无关） | 纯托管协调器，可在单元测试中直接复用。 |
| `GodotRuntimeExtensions` | `GFramework.Godot.Host` | 组合根配置阶段 | 注册 `GameRuntimeModule` 与 `IGodotUiInputBridgeAccessor`，按序停止 UI、场景、转场与输入桥接服务。 |
| `GodotRuntimeOptions` | `GFramework.Godot.Host` | 组合根配置阶段 | 声明式开关并配置 `GodotUiInputBridge`（`WireUiInputBridge`、`UiInputBridge`）。 |
| `IGodotUiInputBridgeAccessor` | `GFramework.Godot.Host` | 线程安全只读 | 向依赖注入消费者提供运行时自动装配 `GodotUiInputBridge` 的强类型访问（`Current`、`IsAttached`）。 |
| `GodotThemeSync` | `GFramework.Godot.Host` | Godot 主线程 | 静态工具，同步窗口主题与 `ThemeDB` 默认字体回退。 |
| `GodotAcceptance` | `GFramework.Godot.Acceptance` | Godot 主线程 | 支持无异常 `TryParse`、互斥参数组与空白值拒绝；调用方负责释放 `CreateStorage(...)` 返回的存储实例。 |
| `GodotDevScriptRunner` | `GFramework.Godot.Acceptance` | Godot 主线程 | 按序执行开发探测脚本、截图、UI 审计与状态导出并写入 `GodotDevScriptReport`。 |
| `ModalTightnessAuditOptions` / `UiBorderAuditOptions` / `FormWidthAuditOptions` / `UiReadabilityOptions` | `GFramework.Godot.Acceptance` | 纯托管 / Godot 主线程 | 4 套开箱即用的运行期 UI 审计预设选项集（`CreateDefault`、`CreateCompactViewport`、`CreateStrict` / `CreateHighDpi` / `CreateStrictAccessibility`）与 `FormatDiagnostics(...)`。 |

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "挂载 Godot UI", "description": "注册类型化 PackedScene 页面、对话框以及打开期间的订阅管理。", "href": "/godot/ui", "badge": "UI" },
  { "title": "挂载 Godot 场景", "description": "连接 PackedScene 玩法场景、转场帷幕与启动开屏序列。", "href": "/godot/scene", "badge": "场景" },
  { "title": "最小 Godot 接入教程", "description": "逐步了解 QuickStartArchitecture 并运行无头快速启动自检。", "href": "/tutorials/godot-integration", "badge": "教程" },
  { "title": "应用 Godot 设置", "description": "在主线程接线音频、图形、本地化与输入绑定的持久化。", "href": "/godot/setting", "badge": "设置" }
]' />
