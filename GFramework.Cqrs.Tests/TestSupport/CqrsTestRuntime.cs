// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Cqrs;

namespace GFramework.Cqrs.Tests.TestSupport;

/// <summary>
///     为测试项目提供与生产一致的 AOT 安全 CQRS 接线入口。
/// </summary>
public static class CqrsTestRuntime
{
    /// <summary>
    ///     为测试容器补齐默认 CQRS runtime 注册。
    /// </summary>
    /// <param name="container">目标测试容器。</param>
    /// <exception cref="ArgumentNullException"><paramref name="container" /> 为 <see langword="null" />。</exception>
    public static void RegisterInfrastructure(ServiceTestHost container)
    {
        ArgumentNullException.ThrowIfNull(container);

        // 幂等包装：测试 SetUp 与 RegisterRegistry 可能各自触发一次安装。
        var services = container.Services;
        if (services.Any(static descriptor => descriptor.ServiceType == typeof(GFramework.Cqrs.Abstractions.Cqrs.ICqrsRuntime)))
        {
            return;
        }

        // CQRS 运行时不要求进程级日志；未提供工厂时使用空输出。
        services.AddCqrsRuntime();
    }

    /// <summary>
    ///     通过与生产一致的无反射注册入口接入指定的 <see cref="ICqrsHandlerRegistry" />。
    /// </summary>
    /// <param name="container">承载处理器映射的测试容器。</param>
    /// <param name="registry">显式提供的 handler registry 实例。</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="container" /> 或 <paramref name="registry" /> 为 <see langword="null" />。
    /// </exception>
    public static void RegisterRegistry(ServiceTestHost container, ICqrsHandlerRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(container);
        ArgumentNullException.ThrowIfNull(registry);

        RegisterInfrastructure(container);
        container.Services.AddCqrsHandlers(registry);
    }
}
