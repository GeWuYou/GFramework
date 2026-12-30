---
title: "运行时性能监控与诊断包导出"
description: "面向生产环境与玩家反馈排查的低消耗运行时帧性能监控、看门狗告警与自包含 ZIP 诊断包导出。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions", "GeWuYou.GFramework.Godot"]
host: "any-dotnet"
key_apis: ["IRuntimePerformanceMonitor", "RuntimePerformanceMonitor", "RuntimePerformanceOptions", "ExclusiveScopeTracker", "EmaHitchDetector", "DiagnosticSessionJournal", "DiagnosticTextSanitizer", "IDiagnosticBundleWriter", "ZipDiagnosticBundleWriter", "DiagnosticBundleBudgetOptions", "DiagnosticEventRingBuffer", "HitchRingBuffer<TSample>", "FrameTimeHistogram", "NamedLatencyTracker", "DiagnosticExportWatermark", "GodotPerformanceMonitorNode", "GodotDiagnosticsCoordinator", "EngineGaugePeakTracker", "DiagnosticSummaryOptions", "GodotEngineLogCollector", "GodotDiagnosticEnvironmentCollector"]
difficulty: "intermediate"
---

# 运行时性能监控与诊断包导出

`GFramework.Core` 与 `GFramework.Godot` 提供面向生产环境与玩家反馈排查的低消耗运行时性能监控、看门狗告警与自包含诊断包导出能力。

## 核心设计目标

- **默认低消耗帧监控**：使用固定长度环形缓冲与预索引阶段槽位，在不触发告警的稳态帧循环中保持 **0 字节托管堆分配**，适合在 Release 构建中默认开启并由游戏设置页按需关闭；可通过 `RuntimePerformanceOptions.StartupWarmupFrames`（范围 `0..600`）跳过冷启动着色器编译与资源预热帧，避免冷启动误报严重卡顿。
- **可选详细追踪**：通过 `RuntimePerformanceOptions.DetailedScopesEnabled` 与 `GcTrackingEnabled` 按需开启分阶段计时拆解（`BeginScope`）和 GC/托管分配追踪。
- **冷却限流与抑制源**：对单帧尖峰、严重卡顿、持续劣化、阶段预算超标和 GC 突增进行冷却限流，并支持 `Suppress("focus_loss")` / `Suppress("scene_transition")` 抑制切换期误报。`GcSpike` 告警消息与 `FormatAlertLine` 同步携带当帧 GC 代际增量与托管分配字节数（`alloc=...KB`）；快照指标与 `FormatSummary` 额外保留会话累计 GC 次数（`gc.total_gen0/1/2`）、峰值单帧分配（`gc.peak_alloc_bytes`）与分类告警计数（`alerts.*`）。
- **跨会话诊断留痕与文本脱敏**：通过 `DiagnosticSessionJournal` 在 `<rootDir>/sessions/<SessionId>/` 下原子持久化会话元数据（`meta.json`）、崩溃报告（`crash_report.json`）与自定义产物，支持按保留上限滚动清理历史会话及启动时检测上次异常退出（`PreviousUncleanSession`）；配合 `DiagnosticTextSanitizer` 剥离 UTF-8 BOM、脱敏多平台用户主目录前缀并安全读取尾部日志。
- **独占阶段归因、EMA 卡顿检测与引擎峰值统计**：使用 `ExclusiveScopeTracker`（`ExclusiveScopeToken`、`ExclusiveScopeFrameSample`）在嵌套阶段中扣除子阶段耗时精准归因（阶段名称首次注册后稳态调用保持 0 字节分配）；用 `EmaHitchDetector`（`EmaHitchDetectorOptions`、`EmaHitchEvaluation`）搭配 `HitchRingBuffer<TSample>` 实现自适应卡顿判定，并在 `GodotDiagnosticsCoordinator` 中借助 `EngineGaugePeakTracker` 与 `DiagnosticSummaryOptions` 汇总引擎指标峰值。
- **一键诊断包导出**：通过 `IDiagnosticBundleWriter`（默认实现 `ZipDiagnosticBundleWriter`）将性能快照、告警日志、脱敏运行环境、引擎日志与历史会话产物安全原子打包为 `.zip`。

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
    options.StartupWarmupFrames = 60;
});
services.AddDiagnosticBundleWriter();
```

如需跨运行会话记录崩溃与异常退出状态，请在应用宿主根节点持有 `DiagnosticSessionJournal` 贯穿整个进程生命周期，并在异常与正常退出回调中分别记录：

```csharp
// 在应用/宿主根节点上持有 _journal，直到进程退出再释放活动会话锁：
_journal = new DiagnosticSessionJournal(diagnosticsRootPath, maxRetainedSessions: 5);
var previousUnclean = _journal.StartSession(appVersion);
if (previousUnclean is not null)
{
    // 上一次运行未正常退出，可提示用户导出诊断包或自动归档。
}

// 在未处理异常回调中线程安全写入脱敏崩溃报告（永不抛出异常）：
void OnUnhandledException(Exception exception)
{
    _journal.WriteCrashReport(exception, contextSummary: "scene=gameplay");
}

// 在正常退出回调中标记干净关闭并释放锁：
void OnApplicationExiting()
{
    _journal.MarkCleanShutdown();
    _journal.Dispose();
}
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

1. 挂载 `GodotPerformanceMonitorNode`，自动每 `0.5s` 采集 Draw Calls、图元数、对象/节点数与静态内存（告警触发瞬间也会即时刷新一次引擎指标，避免 `dc=` 计数滞后），并在窗口失焦时自动抑制告警；可将 `SessionId` 与 `DiagnosticSessionJournal.SessionId` 对齐，并通过 `SessionLogHeaderProvider` 追加环境头信息，导出或退出前可调用 `FlushLogWriter()` 安全刷盘且不关闭后台日志通道：

```csharp
var perfNode = new GodotPerformanceMonitorNode
{
    Monitor = monitor,
    SessionId = journal.SessionId,
    StartupWarmupFrames = 60,
    LogDirectoryPath = ProjectSettings.GlobalizePath("user://perf_logs"),
    SessionLogHeaderProvider = () => $"# Version={appVersion}"
};
AddChild(perfNode);
```

2. 可选将监控器绑定到 `GodotFpsOverlay` 以在帧率角标旁展示平均/P95 帧耗时与告警计数：

```csharp
fpsOverlay.AttachPerformanceMonitor(monitor, showDetailedMetrics: true);
```

3. 采集 Godot 当前与上一次轮转引擎日志（`godot.log` / `godot*.log`），并与历史会话产物一同打包导出自包含 `.zip` 诊断包：

```csharp
perfNode.FlushLogWriter();
var env = GodotDiagnosticEnvironmentCollector.CollectCurrent();
var snapshot = perfNode.CaptureSnapshotWithEngineGauges();
var (currentLog, previousLog) = GodotEngineLogCollector.CollectCurrent();

var extraEntries = new List<DiagnosticBundleEntry>
{
    new("settings_sanitized.json", sanitizedSettingsJson)
};
if (currentLog is not null)
{
    extraEntries.Add(new DiagnosticBundleEntry($"engine_logs/{currentLog.FileName}", currentLog.Content));
}
if (previousLog is not null)
{
    extraEntries.Add(new DiagnosticBundleEntry($"engine_logs/{previousLog.FileName}", previousLog.Content));
}

foreach (var session in journal.EnumerateRecentSessions(maxCount: 2, excludeCurrent: true))
{
    foreach (var (artifactName, artifactContent) in session.Artifacts)
    {
        var safeContent = DiagnosticTextSanitizer.SanitizePathAndSecrets(artifactContent);
        extraEntries.Add(new DiagnosticBundleEntry(
            $"recent_sessions/{session.Metadata.SessionId}/{artifactName}",
            safeContent));
    }
}

var entries = GodotDiagnosticEnvironmentCollector.BuildBundleEntries(
    env,
    snapshot,
    perfNode.GetBufferedWarningLines(),
    extraEntries: extraEntries);

bundleWriter.WriteZip(outputZipPath, entries);
```

## 结构化遥测原语、独占耗时与有界诊断包导出 {#telemetry-and-budget}

- **独占阶段耗时**：启用 `RuntimePerformanceOptions.DetailedScopesEnabled` 后，`RuntimePerformanceMonitor` 会为嵌套 `BeginScope` 同步累计自身独占耗时（`PerformanceScopeStats.ExclusiveLastMs` / `ExclusiveAverageMs` / `ExclusiveMaxMs`），剔除子作用域耗时，且保持稳态 **0 字节托管堆分配**。
- **结构化遥测原语**：
  - `DiagnosticEventRingBuffer`（`DiagnosticEventEntry`）：有界环形结构化事件日志（支持时间戳、分类、级别与消息裁剪）。
  - `HitchRingBuffer<TSample>`：按阈值延迟构造卡顿上下文样本的环形缓冲区，零分配跳过正常帧并防护回调重入。
  - `FrameTimeHistogram`（`FrameHistogramSnapshot`）：无锁可重置帧耗时分桶直方图，快速输出分桶分布。
  - `NamedLatencyTracker`（`LatencyCounterSnapshot`）：按操作名跟踪耗时累计、峰值与最近一次耗时。
  - `DiagnosticExportWatermark`（`DiagnosticExportWatermarkSnapshot`）：维护导出水印（上次导出时间、告警序号与引擎日志字节偏移），避免重复打包已导出日志片段。
- **字节预算受控的 ZIP 导出**：`ZipDiagnosticBundleWriter.WriteZipWithBudget(outputZipPath, entries, budgetOptions)` 支持通过 `DiagnosticBundleBudgetOptions` 配置 `MaxBundleBytes`、`DroppablePrefixes`、`TrimmableEntryPaths` 与 `FallbackTailMaxChars`。写入器在内存中构建压缩包，超限时先移除可丢弃前缀条目，再渐进裁剪可截断条目的尾部；若仍超预算则抛出 `InvalidOperationException` 且不落盘目标文件，否则原子替换输出路径。
- **Godot 增量日志、一站式水位导出与 FPS 浮层扩展**：`GodotEngineLogCollector.ReadSliceSince(...)` 支持从上次偏移增量读取 `godot.log` 并自动剔除尾部不完整 UTF-8 多字节序列；`GodotDiagnosticsCoordinator.ExportBundleWithWatermark(...)` 与 `ExportBundleWithWatermarkAsync(...)` 将“预留水位 -> 采集引擎日志增量与新增结构化事件（`godot_engine_delta.log` / `diagnostic_events.log`） -> 写出预算压缩包 -> 成功后提交水位”封装为单一入口，调用方无需手动维护序号与偏移游标；`GodotFpsOverlay.ExtraLinesProvider` 支持在帧率角标下方附加动态诊断行（清空提供器时自动刷新文本缓存）。

```csharp
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Godot.Diagnostics;
using GFramework.Godot.UI;

// 一站式异步导出：自动预留水位、采集增量日志与结构化事件、按预算写出 ZIP 并提交水位
var result = await coordinator.ExportBundleWithWatermarkAsync(
    fileNamePrefix: "diag",
    entryFactory: prev => [new DiagnosticBundleEntry("summary.txt", $"PrevExport={prev.ExportIndex}")],
    monitorNode: perfMonitorNode);

// 在 Godot 主线程恢复后于 FPS 角标下方追加业务侧诊断行
fpsOverlay.ExtraLinesProvider = () => $"Entities: {activeEntities}\nActiveViewports: {activeViewports}";
```
