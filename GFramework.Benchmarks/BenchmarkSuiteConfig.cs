// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using System.Reflection;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Order;
using BenchmarkDotNet.Toolchains;
using BenchmarkDotNet.Toolchains.CsProj;
using BenchmarkDotNet.Toolchains.DotNetCli;

namespace GFramework.Benchmarks;

/// <summary>
///     提供运行时基准测试套件的统一 BenchmarkDotNet 配置，确保每次运行均输出内存诊断、机器可读的 Full JSON 报告并绑定显式项目路径。
/// </summary>
internal static class BenchmarkSuiteConfig
{
    private const string ProjectPathMetadataKey = "GFrameworkBenchmarkProjectPath";
    private const string BenchmarkTargetFrameworkMoniker = "net10.0";

    /// <summary>
    ///     创建运行时基准套件使用的默认配置实例。
    /// </summary>
    /// <param name="args">透传给 BenchmarkDotNet 的命令行参数，用于检测是否显式覆盖工具链。</param>
    /// <returns>在默认环境配置上追加内存诊断器、Full JSON 导出器及显式项目工具链的 <see cref="IConfig" /> 实例。</returns>
    public static IConfig Create(string[]? args = null)
    {
        var config = DefaultConfig.Instance
            .AddDiagnoser(MemoryDiagnoser.Default)
            .AddExporter(JsonExporter.Full)
            .WithOrderer(new DefaultOrderer(SummaryOrderPolicy.FastestToSlowest, MethodOrderPolicy.Declared));

        if (!HasExplicitToolchainOverride(args) &&
            TryCreateExplicitProjectToolchain(typeof(BenchmarkSuiteConfig).Assembly, out var toolchain))
        {
            config = config.AddJob(Job.Default.WithToolchain(toolchain).AsMutator());
        }

        return config;
    }

    private static bool HasExplicitToolchainOverride(string[]? args)
    {
        if (args is null)
        {
            return false;
        }

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg.Equals("--inProcess", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("--inProcessEmit", StringComparison.OrdinalIgnoreCase) ||
                arg.StartsWith("--inProcess=", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("--toolchain", StringComparison.OrdinalIgnoreCase) ||
                arg.StartsWith("--toolchain=", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("--runtimes", StringComparison.OrdinalIgnoreCase) ||
                arg.StartsWith("--runtimes=", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("-r", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("--cli", StringComparison.OrdinalIgnoreCase) ||
                arg.StartsWith("--cli=", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if ((arg.Equals("--job", StringComparison.OrdinalIgnoreCase) ||
                 arg.Equals("-j", StringComparison.OrdinalIgnoreCase)) &&
                i + 1 < args.Length &&
                args[i + 1].Contains("inprocess", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (arg.StartsWith("--job=", StringComparison.OrdinalIgnoreCase) &&
                arg.Contains("inprocess", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryCreateExplicitProjectToolchain(Assembly assembly, out IToolchain toolchain)
    {
        foreach (var metadata in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (string.Equals(metadata.Key, ProjectPathMetadataKey, StringComparison.Ordinal) &&
                !string.IsNullOrWhiteSpace(metadata.Value) &&
                File.Exists(metadata.Value))
            {
                var generator = new ExplicitProjectCsProjGenerator(metadata.Value);
                toolchain = new Toolchain(
                    $"{BenchmarkTargetFrameworkMoniker}-explicit",
                    generator,
                    new DotNetCliBuilder(BenchmarkTargetFrameworkMoniker, customDotNetCliPath: null!, logOutput: false),
                    new DotNetCliExecutor(customDotNetCliPath: null!));
                return true;
            }
        }

        toolchain = null!;
        return false;
    }

    /// <summary>
    ///     使用构建期嵌入的显式 <c>.csproj</c> 绝对路径定位基准工程，避免主仓库存在嵌套 <c>.worktrees/</c> 时触发重复项目扫描错误。
    /// </summary>
    /// <param name="projectFilePath">当前基准程序集对应的 <c>.csproj</c> 绝对路径。</param>
    private sealed class ExplicitProjectCsProjGenerator(string projectFilePath)
        : CsProjGenerator(
            BenchmarkTargetFrameworkMoniker,
            cliPath: null!,
            packagesPath: null!,
            runtimeFrameworkVersion: null!,
            isNetCore: true)
    {
        private readonly string _projectFilePath = projectFilePath;

        /// <inheritdoc />
        protected override FileInfo GetProjectFilePath(Type benchmarkTarget, ILogger logger)
        {
            return File.Exists(_projectFilePath)
                ? new FileInfo(_projectFilePath)
                : base.GetProjectFilePath(benchmarkTarget, logger);
        }
    }
}
