// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Order;

namespace GFramework.Benchmarks;

/// <summary>
///     提供运行时基准测试套件的统一 BenchmarkDotNet 配置，确保每次运行均输出内存诊断与机器可读的 Full JSON 报告。
/// </summary>
internal static class BenchmarkSuiteConfig
{
    /// <summary>
    ///     创建运行时基准套件使用的默认配置实例。
    /// </summary>
    /// <returns>在默认环境配置上追加内存诊断器与 Full JSON 导出器的 <see cref="IConfig" /> 实例。</returns>
    public static IConfig Create()
    {
        return DefaultConfig.Instance
            .AddDiagnoser(MemoryDiagnoser.Default)
            .AddExporter(JsonExporter.Full)
            .WithOrderer(new DefaultOrderer(SummaryOrderPolicy.FastestToSlowest, MethodOrderPolicy.Declared));
    }
}
