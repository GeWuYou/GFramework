---
title: "运行时性能监控与诊断包导出"
description: "面向生产环境与玩家反馈排查的低消耗运行时帧性能监控、看门狗告警与自包含 ZIP 诊断包导出。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions", "GeWuYou.GFramework.Godot"]
host: "any-dotnet"
key_apis: ["IRuntimePerformanceMonitor", "RuntimePerformanceMonitor", "RuntimePerformanceOptions", "IDiagnosticBundleWriter", "ZipDiagnosticBundleWriter", "GodotPerformanceMonitorNode", "GodotDiagnosticEnvironmentCollector"]
difficulty: "intermediate"
---

# 运行时性能监控与诊断包导出

`GFramework.Core` 与 `GFramework.Godot` 提供面向生产环境与玩家反馈排查的低消耗运行时性能监控、看门狗告警与自包含诊断包导出能力。

## 核心设计目标

- **默认低消耗帧监控**：使用固定长度环形缓冲与预索引阶段槽位，在不触发告警的稳态帧循环中保持 **0 字节托管堆分配**，适合在 Release 构建中默认开启并由游戏设置页按需关闭。
- **可选详细追踪**：通过 `RuntimePerformanceOptions.DetailedScopesEnabled` 与 `GcTrackingEnabled` 按需开启分阶段计时拆解（`BeginScope`）和 GC/托管分配追踪。
- **冷却限流与抑制源**：对单帧尖峰、严重卡顿、持续劣化、阶段预算超标和 GC 突增进行冷却限流，并支持 `Suppress("focus_loss")` / `Suppress("scene_transition")` 抑制切换期误报。`GcSpike` 告警消息与 `FormatAlertLine` 同步携带当帧 GC 代际增量与托管分配字节数（`alloc=...KB`）；快照指标与 `FormatSummary` 额外保留会话累计 GC 次数（`gc.total_gen0/1/2`）、峰值单帧分配（`gc.peak_alloc_bytes`）与分类告警计数（`alerts.*`）。
- **一键诊断包导出**：通过 `IDiagnosticBundleWriter`（默认实现 `ZipDiagnosticBundleWriter`）将性能快照、告警日志、脱敏运行环境及自定义配置安全原子打包为 `.zip`。

## 快速接入（Core）

```csharp
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

services.AddRuntimePerformanceMonitor(options =>
{
    options.Enabled = true;
    options.DetailedScopesEnabled = false;
    options.GcTrackingEnabled = false;
    options.AutoLogWarnings = true;
});
services.AddDiagnosticBundleWriter();
```

在游戏主循环中记录帧耗时与可选阶段作用域：

```csharp
using (monitor.BeginScope("sim.step"))
{
    StepSimulation(deltaSeconds);
}

monitor.RecordFrame(deltaSeconds);
```

## Godot 集成

1. 挂载 `GodotPerformanceMonitorNode`，自动每 `0.5s` 采集 Draw Calls、图元数、对象/节点数与静态内存（告警触发瞬间也会即时刷新一次引擎指标，避免 `dc=` 计数滞后），并在窗口失焦时自动抑制告警：

```csharp
var perfNode = new GodotPerformanceMonitorNode
{
    Monitor = monitor,
    LogDirectoryPath = ProjectSettings.GlobalizePath("user://perf_logs")
};
AddChild(perfNode);
```

2. 可选将监控器绑定到 `GodotFpsOverlay` 以在帧率角标旁展示平均/P95 帧耗时与告警计数：

```csharp
fpsOverlay.AttachPerformanceMonitor(monitor, showDetailedMetrics: true);
```

3. 一键导出自包含 `.zip` 诊断包：

```csharp
var env = GodotDiagnosticEnvironmentCollector.CollectCurrent();
var snapshot = perfNode.CaptureSnapshotWithEngineGauges();
var entries = GodotDiagnosticEnvironmentCollector.BuildBundleEntries(
    env,
    snapshot,
    perfNode.GetBufferedWarningLines(),
    extraEntries: [new DiagnosticBundleEntry("settings_sanitized.json", sanitizedSettingsJson)]);

bundleWriter.WriteZip(outputZipPath, entries);
```
