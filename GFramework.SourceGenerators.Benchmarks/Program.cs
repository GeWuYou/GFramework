// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Running;

namespace GFramework.SourceGenerators.Benchmarks;

/// <summary>
///     提供 Roslyn 源生成器基准测试套件的统一命令行入口。
/// </summary>
internal static class Program
{
    /// <summary>
    ///     使用 <see cref="BenchmarkSwitcher" /> 执行命令行指定的源生成器基准测试。
    /// </summary>
    /// <param name="args">透传给 BenchmarkDotNet 的命令行参数。</param>
    private static void Main(string[] args)
    {
        BenchmarkSwitcher
            .FromAssembly(typeof(Program).Assembly)
            .Run(args, GeneratorBenchmarkHelper.CreateConfig(args));
    }
}
