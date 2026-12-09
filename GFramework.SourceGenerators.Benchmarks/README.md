# Source generator benchmarks

[简体中文](#简体中文) · [English](#english)

## 简体中文

使用 BenchmarkDotNet 与 Roslyn `CSharpGeneratorDriver` 测量全部 4 个增量源生成器（`GFramework.Core.SourceGenerators`、`GFramework.Cqrs.SourceGenerators`、`GFramework.Game.SourceGenerators`、`GFramework.Godot.SourceGenerators`）的冷运行（Cold）、热缓存命中（Warm）与无关文件增量编辑（Incremental）延迟及托管分配。

基准类别：`Generator`、`Startup`。

## English

Measure Roslyn `CSharpGeneratorDriver` Cold, Warm cached, and Incremental unrelated-edit latency and allocations across all four incremental source generators (`Core`, `Cqrs`, `Game`, and `Godot`) using BenchmarkDotNet.

Benchmark categories: `Generator`, `Startup`.

## 运行 · Run

```bash
# 运行全部源生成器基准
dotnet run --project GFramework.SourceGenerators.Benchmarks -c Release -- --filter '*'

# 运行快速冒烟（dry）
dotnet run --project GFramework.SourceGenerators.Benchmarks -c Release -- --filter "*CoreSourceGeneratorBenchmarks*" --job dry
```
