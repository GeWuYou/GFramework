# Runtime benchmarks

[简体中文](#简体中文) · [English](#english)

## 简体中文

使用 BenchmarkDotNet 分层测量 `GFramework.Core`、`GFramework.Game`、`GFramework.Ecs.Arch` 与 `GFramework.Gameplay.Stats` 的运行时性能与托管内存分配。

基准类别：

- `Micro`：单组件热路径（事件分发、协程调度、对象池、数值格式化、属性计算）。
- `Allocation`：稳态托管分配观测（启用 `MemoryDiagnoser`）。
- `Macro`：端到端多实体更新、状态机切换、YAML 配置加载与文档存档往返。
- `Startup`：架构容器初始化与销毁冷启动开销。

## English

Measure runtime throughput, latency, and managed allocations across `GFramework.Core`, `GFramework.Game`, `GFramework.Ecs.Arch`, and `GFramework.Gameplay.Stats` with BenchmarkDotNet.

Benchmark categories:

- `Micro`: Hot-path primitives (event dispatch, coroutine scheduling, pooling, numeric formatting, stat evaluation).
- `Allocation`: Steady-state managed allocation tracking with `MemoryDiagnoser`.
- `Macro`: End-to-end workloads (ECS entity updates, state machine transitions, YAML config loading, save round-trips).
- `Startup`: Cold architecture initialization and teardown overhead.

## 运行 · Run

```bash
# 运行全部运行时基准（默认输出 Full JSON 与 GitHub Markdown）
dotnet run --project GFramework.Benchmarks -c Release -- --filter '*'

# 按类别筛选（例如仅运行 Micro 类别并采用 short 模式）
dotnet run --project GFramework.Benchmarks -c Release -- --anyCategories Micro --job short

# 仅执行快速冒烟（dry）
dotnet run --project GFramework.Benchmarks -c Release -- --filter "*StatEvaluator*" --job dry
```
