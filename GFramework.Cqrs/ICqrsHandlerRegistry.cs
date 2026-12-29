// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Cqrs;

/// <summary>
///     定义由源码生成器或显式组合根提供的 AOT 安全 CQRS 处理器注册器契约。
/// </summary>
/// <remarks>
///     组合根通过 <c>AddCqrsHandlers(ICqrsHandlerRegistry)</c> 或 <see cref="CqrsRuntimeModule" />
///     直接传入实现该接口的注册器实例，全程不执行程序集反射扫描。
///     日志基于标准 <see cref="Microsoft.Extensions.Logging.ILogger" />，由运行时注册流水线传入。
/// </remarks>
public interface ICqrsHandlerRegistry
{
    /// <summary>
    ///     将当前程序集中的 CQRS 处理器映射注册到目标服务集合。
    /// </summary>
    /// <param name="services">承载处理器映射的服务集合。</param>
    /// <param name="logger">用于记录注册诊断信息的标准日志器。</param>
    void Register(IServiceCollection services, ILogger logger);
}
