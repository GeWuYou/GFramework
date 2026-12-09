# CQRS benchmarks

[简体中文](#简体中文) · [English](#english)

## 简体中文

用 BenchmarkDotNet 分层测量请求、通知与流式 CQRS 路径，并与 `MediatR` 及 NuGet `Mediator` 做同条件对照；默认同时导出 Full JSON 报告以配合 `scripts/benchmark_compare.py` 做基线对比。比较结果时保留运行时、硬件与构建配置。

基准类别：`Micro`、`Allocation`、`Macro`、`Startup`。

[查看使用说明](https://gewuyou.github.io/GFramework/zh-CN/core/cqrs.html)

## English

Measure CQRS request, notification, and streaming paths with BenchmarkDotNet against `MediatR` and NuGet `Mediator`, exporting Full JSON reports for `scripts/benchmark_compare.py`. Record the runtime, hardware, and build configuration when comparing results.

Benchmark categories: `Micro`, `Allocation`, `Macro`, `Startup`.

[Read the guide](https://gewuyou.github.io/GFramework/core/cqrs.html)

## 运行 · Run

```bash
# 运行全部 CQRS 基准
dotnet run --project GFramework.Cqrs.Benchmarks -c Release -- --filter '*'

# 按类别筛选（例如 Micro 或 Startup）
dotnet run --project GFramework.Cqrs.Benchmarks -c Release -- --anyCategories Micro --job short
```
