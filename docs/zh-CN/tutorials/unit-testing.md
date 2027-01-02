---
title: "测试游戏规则与用例"
description: "结合纯 C# NUnit 单元测试、显式小型测试替身与 Godot 无头冒烟自检，分层验证业务规则与原生接线。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Godot.Acceptance", "GeWuYou.GFramework.Testing", "GeWuYou.GFramework.Godot.Testing"]
host: ".NET 10（单元测试）与 Godot 4.8 .NET（自检）"
key_apis: ["GodotAcceptance", "GodotHostLifecycle", "RunUseCases", "MonkeyFuzzRunner", "SimulationMatrixRunner", "SimulationMatrixReportFormatter", "ReflectionGateContractAssert", "HeadlessSceneHarness", "GodotInputSimulator"]
difficulty: "intermediate"
---

# 测试游戏规则与用例 {#overview}

高效的游戏测试应当清晰分为两层：**毫秒级、零引擎依赖的纯 C# 单元测试**用于守卫领域规则与应用用例，**聚焦的 Godot 无头冒烟自检**用于验证真实 `SceneTree` 节点、信号、`PackedScene` 绑定、`AudioServer` 与 `user://` 持久化路径。

| 测试分层 | 验证内容 | 工具与耗时 | 仓库参考示例 |
| --- | --- | --- | --- |
| **纯 C# 单元测试** | 玩法规则、快照合法性校验、保存/删档失败恢复、异步操作串行化、程序集依赖方向 | `dotnet test`（NUnit），毫秒级，无需 Godot 二进制 | `Samples/DodgeTheCreeps.Advanced.Tests/RunUseCasesTests.cs` |
| **Godot 无头自检** | `PackedScene` 根类型检查、`GodotUiRoot` 生命周期、`GodotPauseHandler`、`GodotFileStorage`、跨进程读档 | `godot --headless --path ... -- --smoke`（配合 `GodotAcceptance`），秒级 | `Samples/GodotIntegration` 与 `Samples/DodgeTheCreeps` |

## 前置条件与目标

- **前置条件**：仓库匹配的 .NET SDK（若同时运行原生自检，还需 Godot 4.8 .NET）。
- **学习目标**：掌握 `RunUseCasesTests` 如何用显式小型测试替身断言用例的可观察结果，并在本地运行测试套件。

## 模式一：用小型测试替身断言用例的可观察结果

在 `Samples/DodgeTheCreeps.Advanced.Tests/RunUseCasesTests.cs` 中，测试不依赖重型 Mock 框架，而是手写两个极简内存替身（`Board : IRunBoard` 与 `Store : IRunStore`），用 `List<string>` 记录调用轨迹并通过属性注入故障或异步屏障（`SaveFailure`、`DeleteFailure`、`SaveCompletion`）：

```csharp
// 取自 Samples/DodgeTheCreeps.Advanced.Tests/RunUseCasesTests.cs 的测试模式
[Test]
public async Task SaveFailurePreservesUnsavedChanges()
{
    var trace = new List<string>();
    var session = new GameSession();
    session.Begin(restored: false);

    using var runs = new RunUseCases(
        session,
        new Board(trace),
        new Store(trace) { SaveFailure = true });

    Assert.ThrowsAsync<InvalidOperationException>(async () =>
        await runs.SaveAsync().ConfigureAwait(false));

    // 可观察业务不变量：写入失败绝不能清除未保存脏标记
    Assert.That(session.HasChanges, Is.True);
}
```

`RunUseCasesTests` 在完全不接触磁盘或 Godot 的前提下验证了多类高价值边界：
- **取消恢复**：`IRunStore.LoadAsync` 返回 `null` 时保留当前棋盘不变。
- **持久化异常**：写入失败保留 `session.HasChanges == true`；死亡删档失败仍立即退役该局，防止 IO 异常复活已结束存档。
- **跨 `await` 串行化**：在 `Store.SaveAsync` 中插入 `TaskCompletionSource` 屏障，证明排队中的 `StartAsync` 会等待旧保存完成且不会混淆局次代际。
- **边界值校验**：`RunRules.ValidateSnapshot` 在进入引擎前拦截 `NaN` / `Infinity` 坐标或非法计分小数计时器。

## 模式二：用静态契约断言守卫架构与 NativeAOT 边界

直接调用 `GeWuYou.GFramework.Testing`（`GFramework.Testing.Contracts`）中的 `ReflectionGateContractAssert`，一行即可同时校验程序集依赖方向与源码目录的 NativeAOT 契约（拦截未豁免的 `dynamic`、运行时 `System.Reflection` 危险调用、缺少 `JsonTypeInfo`/`JsonSerializerContext` 的 `JsonSerializer.*` 调用以及纯领域层中的 `using Godot`）：

```csharp
using GFramework.Testing.Contracts;

[Test]
public void CoreMeetsLayerAndAotContracts()
{
    ReflectionGateContractAssert.AssertAssemblyDoesNotReference(
        typeof(GameSession).Assembly,
        ["Godot", "GFramework.Godot"]);

    ReflectionGateContractAssert.AssertNoViolations(
        coreSourceDirectory,
        ReflectionGateOptions.ForPureDomainLayer());
}
```

## 模糊测试、蒙特卡洛仿真矩阵与无头场景测试底座 {#fuzzing-simulation-headless}

除基础单元测试外，可通过 `GeWuYou.GFramework.Testing` 与独立测试包 `GeWuYou.GFramework.Godot.Testing` 补齐确定性模糊测试、平衡性蒙特卡洛仿真与无头场景步进验证（请仅将测试包引入测试工程，避免打包进发行运行时）：

```bash
dotnet add package GeWuYou.GFramework.Testing
dotnet add package GeWuYou.GFramework.Godot.Testing
```

- **种子化模糊测试（`MonkeyFuzzRunner<TState, TAction>`）**：通过确定性 `FuzzRandom` 驱动动作序列，配合 `IInvariantOracle<TState>` 在每步校验不变量，并在触发违例时输出含种子与重放序列的 `FuzzReproLog<TAction>`。
- **蒙特卡洛仿真矩阵与维度平衡报告（`SimulationMatrixRunner<TScenario, TResult>` + `SimulationMatrixReportFormatter`）**：按场景并发运行确定性多样本仿真，输出各队列胜率区间（`SimulationWinBand`）与分位数统计（`PercentileSummary`：Min/Mean/P10/P50/P90/P95/P99/Max），并通过 `GroupBy` 按业务维度聚合生成 `SimulationDimensionSummary`（局数、胜率、P10/P50/P90、异常计数与自定义指标均值），支持渲染确定性 Markdown 表格（`RenderMarkdown`）与零反射 `Utf8JsonWriter` JSON（`RenderJson`）。
- **无头场景与输入仿真（`HeadlessSceneHarness` + `GodotInputSimulator`）**：在纯 C# 单测中使用 `DeterministicSceneDriver` + `RecordingInputEventSink`，在真实 `godot --headless` 宿主持有 `SceneTree` 时替换为 `GodotSceneTreeDriver` + `GodotNativeInputEventSink`。职责分工清晰：`GeWuYou.GFramework.Godot.Testing` 专注单元测试场景与输入驱动，而运行时验收隔离（`GodotAcceptance`）、开发探测脚本、调试控制台与 UI 可读性探针独立位于 `GeWuYou.GFramework.Godot.Acceptance`（已包含在 `GeWuYou.GFramework.Godot.All` 中）。

```csharp
using GFramework.Godot.Testing;

var driver = new DeterministicSceneDriver();
var inputSink = new RecordingInputEventSink();
using var harness = new HeadlessSceneHarness(driver, inputSink);

await harness.Input.TapActionAsync("ui_accept", holdFrames: 2);
var wait = await harness.StepUntilAsync(() => driver.ProcessFrameCount >= 5, maxFrames: 10);
```

## 验证

在仓库根目录运行纯 C# 单元测试套件：

```bash
dotnet test Samples/DodgeTheCreeps.Advanced.Tests -c Release
```

对于原生节点、信号、UI 订阅与文件路径，再配合无头自检（可通过 [`GodotAcceptance`](../godot/architecture.md) 自动启用内存隔离存储与静音）补齐端到端覆盖：

```bash
godot --headless --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn -- --quickstart-smoke
```

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "组织进阶 Godot 项目", "description": "查看 RunUseCasesTests 背后的 Core / Godot / Tests 三工程分层。", "href": "/tutorials/godot-advanced-project", "badge": "架构" },
  { "title": "Godot 宿主装配", "description": "使用 GodotAcceptance 运行隔离冒烟与渲染截图验收。", "href": "/godot/architecture", "badge": "验收" },
  { "title": "运行 Godot 示例", "description": "运行无头原生自检与跨进程存档继续验证。", "href": "/godot/runtime-sample", "badge": "冒烟自检" }
]' />
