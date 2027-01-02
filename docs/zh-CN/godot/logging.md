---
title: "输出到 Godot 控制台"
description: "通过 GodotLog 与 GodotLoggerOptions 将标准 Microsoft.Extensions.Logging（ILoggerFactory 与 ILogger<T>）接入 Godot 控制台。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotLog", "GodotLog.Provider", "GodotLog.Configure", "GodotLog.CreateLogger", "GodotLog.Shutdown", "GodotLoggerOptions", "GodotLoggerMode", "GodotDiagnosticsRuntime", "GodotDiagnosticsRuntimeOptions", "GodotFailureOverlay"]
difficulty: "beginner"
---

# 输出到 Godot 控制台 {#overview}

`GFramework.Godot.Logging.GodotLog` 将标准 `Microsoft.Extensions.Logging`（`ILoggerFactory` 与 `ILogger<T>`）接到 Godot 控制台输出，内置 `appsettings.json` 自动发现与热重载，在 `Debug` 模式下支持 BBCode 彩色模板，在 `Release` 模式下输出纯文本模板。

## 将 `GodotLog.Provider` 接入架构

GFramework 刻意不提供进程级全局默认日志覆写，以避免多个架构实例或测试运行相互污染日志。请在每个宿主的 `ILoggerFactory` 中添加 `GodotLog.Provider`，并通过构造函数向业务服务注入 `ILogger<T>`：

```csharp
using GFramework.Godot.Logging;
using Microsoft.Extensions.Logging;

// 可选：在首次真正写出日志前通过代码覆写默认选项
GodotLog.Configure(options =>
{
    options.Mode = GodotLoggerMode.Debug;
    options.DebugMinLevel = LogLevel.Debug;
    options.ReleaseMinLevel = LogLevel.Information;
});

using var loggerFactory = LoggerFactory.Create(builder =>
{
    builder.SetMinimumLevel(LogLevel.Debug);
    builder.AddProvider(GodotLog.Provider);
    // 可在同一工厂中继续挂载其他输出提供者（如文件日志）
});

var logger = loggerFactory.CreateLogger<MyGameHost>();
logger.LogInformation("宿主已初始化，配置文件：{ConfigPath}", GodotLog.ConfigurationPath ?? "defaults");
```

对于未接入 DI 的脚本或快速原型，可直接调用 `GodotLog.CreateLogger<MyNode>()` 或 `GodotLog.CreateLogger("MyCategory")`。

## 配置生命周期与选项

| 成员 | 行为与时机 |
| --- | --- |
| `GodotLog.Configure(Action<GodotLoggerOptions>)` | 覆写 `Mode`、`DebugMinLevel`、`ReleaseMinLevel`、`DebugOutputTemplate`、`ReleaseOutputTemplate` 与 `Colors`。必须在首次日志读取配置**之前**调用，否则抛出 `InvalidOperationException`。 |
| `GodotLog.ConfigurationPath` | 查询自动发现的 `appsettings.json` 路径，且不会提前固化配置源。 |
| `GodotLoggerOptions.Mode` | `GodotLoggerMode.Debug` 使用带 BBCode 颜色的 `DebugOutputTemplate`；`GodotLoggerMode.Release` 使用纯文本 `ReleaseOutputTemplate`。 |
| `GodotLog.Shutdown()` | 供独立服务器或测试在退出时停止配置文件监听器并释放 `GodotLog.Provider`；调用后再访问 `Provider` 或 `CreateLogger` 会抛出 `ObjectDisposedException`。 |

::: tip 尽早在编辑器中验证输出
初次配置后，建议在 Godot 编辑器中分别触发一条 `LogInformation` 和一条带异常的 `LogError`，确认日志级别、分类名、颜色与异常堆栈正确显示在输出与调试器错误面板中。
:::

## 一站式运行时诊断与主题感知错误覆盖层 {#diagnostics-runtime}

使用 `GFramework.Godot.Diagnostics.GodotDiagnosticsRuntime` 可通过单个 `IDisposable` 入口一次性完成以下运行时诊断接线：`GodotLog.Provider`（经非拥有适配器包装，释放运行时 `ILoggerFactory` 不会误销毁进程级日志提供器）、全局未处理异常与未观察任务异常捕获（`GodotDiagnosticsCoordinator`）、可选 `GodotHostLifecycle.FailureObserved` 故障转发以及主题感知的 `GodotFailureOverlay`：

```csharp
using GFramework.Godot.Diagnostics;
using Godot;

var diagnostics = new GodotDiagnosticsRuntime(new GodotDiagnosticsRuntimeOptions
{
    RootDirectory = ProjectSettings.GlobalizePath("user://"),
    AppVersion = "1.0.0",
    AttachGlobalCrashHandlers = true,
});
RegisterOwnedDisposable(diagnostics);
diagnostics.AttachHostLifecycle(Lifecycle);
diagnostics.AttachFailureOverlay(this);
```

- **主题感知的 `GodotFailureOverlay`**：按"显式 `ThemeTokens` &gt; 活动窗口/项目 `Theme`（经 `GodotThemeTokens.FromTheme(...)` 解析，支持 `PanelThemeTypeVariation` 复用主题面板变体）&gt; `GodotThemeTokens.CreateDefaultDark()` 优雅降级"的顺序解析颜色、边框、圆角与字号，无硬编码内联色值耦合。
- **主线程安全**：后台线程触发的 `AppDomain` / `TaskScheduler` 异常立即落盘崩溃报告并写日志，同时通过 `Callable.CallDeferred` 安全切回 Godot 主线程展示错误覆盖层。

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "Core 应用日志", "description": "了解按架构隔离日志、分类过滤与结构化日志作用域。", "href": "/core/logging", "badge": "Core" },
  { "title": "Godot 宿主装配", "description": "将自定义 ILoggerFactory 配置接入 Godot 宿主架构。", "href": "/godot/architecture", "badge": "宿主" },
  { "title": "Godot 读写路径", "description": "了解基于白名单导出本地诊断包而不泄露原始异常信息的做法。", "href": "/godot/storage#diagnostics-bundle", "badge": "诊断" }
]' />
