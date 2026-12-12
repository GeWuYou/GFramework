// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using BenchmarkDotNet.Running;
using GFramework.Benchmarks.Game;

namespace GFramework.Benchmarks;

/// <summary>
///     提供 GFramework 运行时基准测试套件的统一命令行入口。
/// </summary>
internal static class Program
{
    /// <summary>
    ///     使用 <see cref="BenchmarkSwitcher" /> 执行命令行指定的运行时基准测试。
    /// </summary>
    /// <param name="args">透传给 BenchmarkDotNet 的命令行参数。</param>
    private static void Main(string[] args)
    {
        // The supervisor outlives all normal BenchmarkDotNet worker processes.
        var parent = Directory.CreateTempSubdirectory("gf-bench-");
        try
        {
            Environment.SetEnvironmentVariable(ModLifecycleBenchmarks.InstallationRootVariable, parent.FullName);
            var summaries = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly)
                .Run(args, BenchmarkSuiteConfig.Create(args));
            foreach (var summary in summaries)
            {
                if (summary.HasCriticalValidationErrors)
                    Environment.ExitCode = 1;
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable(ModLifecycleBenchmarks.InstallationRootVariable, value: null);
            parent.Delete(recursive: true);
        }
    }
}
