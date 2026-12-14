// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Diagnostics;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     运行时性能监控与诊断包写入器的标准依赖注入注册扩展。
/// </summary>
public static class RuntimePerformanceServiceCollectionExtensions
{
    /// <summary>
    ///     向依赖注入容器注册单例 <see cref="IRuntimePerformanceMonitor" />。
    /// </summary>
    /// <param name="services">目标服务集合。</param>
    /// <param name="configure">可选的配置委托。</param>
    /// <returns>原始服务集合，便于链式调用。</returns>
    public static IServiceCollection AddRuntimePerformanceMonitor(
        this IServiceCollection services,
        Action<RuntimePerformanceOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        var options = new RuntimePerformanceOptions();
        configure?.Invoke(options);
        var normalized = RuntimePerformanceMonitor.NormalizeCopy(options);

        services.TryAddSingleton<IRuntimePerformanceMonitor>(sp =>
            new RuntimePerformanceMonitor(normalized, sp.GetService<ILogger<RuntimePerformanceMonitor>>()));
        return services;
    }

    /// <summary>
    ///     向依赖注入容器注册单例 <see cref="IDiagnosticBundleWriter" />。
    /// </summary>
    /// <param name="services">目标服务集合。</param>
    /// <returns>原始服务集合，便于链式调用。</returns>
    public static IServiceCollection AddDiagnosticBundleWriter(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddSingleton<IDiagnosticBundleWriter, ZipDiagnosticBundleWriter>();
        return services;
    }
}
