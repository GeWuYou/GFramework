// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     提供将 <see cref="GodotAcceptance" /> 与 <see cref="IAcceptanceContext" /> 注册到依赖注入容器的扩展方法。
/// </summary>
public static class GodotAcceptanceExtensions
{
    /// <summary>
    ///     创建并将 <see cref="GodotAcceptance" /> 及其只读契约 <see cref="IAcceptanceContext" /> 注册为单例服务，
    ///     使下游模块可通过依赖注入读取隔离状态与命令行参数。
    /// </summary>
    /// <param name="services">组合根的服务集合。</param>
    /// <param name="arguments">宿主用户命令行参数。</param>
    /// <param name="additionalFlags">除内置验收标志外会触发隔离的选项。</param>
    /// <returns>包含验收上下文服务的原集合。</returns>
    public static IServiceCollection AddGodotAcceptance(
        this IServiceCollection services,
        string[] arguments,
        params string[] additionalFlags)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddGodotAcceptance(new GodotAcceptance(arguments, additionalFlags));
    }

    /// <summary>
    ///     使用结构化验收标志规格创建并注册 <see cref="GodotAcceptance" /> 及其只读契约 <see cref="IAcceptanceContext" />。
    /// </summary>
    /// <param name="services">组合根的服务集合。</param>
    /// <param name="arguments">宿主用户命令行参数。</param>
    /// <param name="flagSpecs">除内置验收标志外附加的验收标志规格集合。</param>
    /// <returns>包含验收上下文服务的原集合。</returns>
    public static IServiceCollection AddGodotAcceptance(
        this IServiceCollection services,
        string[] arguments,
        IEnumerable<AcceptanceFlagSpec> flagSpecs)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddGodotAcceptance(new GodotAcceptance(arguments, flagSpecs));
    }

    /// <summary>
    ///     将既有的 <see cref="GodotAcceptance" /> 实例及其只读契约 <see cref="IAcceptanceContext" /> 注册为单例服务。
    /// </summary>
    /// <param name="services">组合根的服务集合。</param>
    /// <param name="acceptance">已创建的验收上下文实例。</param>
    /// <returns>包含验收上下文服务的原集合。</returns>
    public static IServiceCollection AddGodotAcceptance(
        this IServiceCollection services,
        GodotAcceptance acceptance)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(acceptance);
        services.AddSingleton(acceptance);
        services.AddSingleton<IAcceptanceContext>(acceptance);
        return services;
    }
}
