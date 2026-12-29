// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Cqrs;

/// <summary>
///     声明程序集内由源码生成器产出的 CQRS 处理器注册器类型元数据。
/// </summary>
/// <remarks>
///     该特性由源码生成器自动添加到消费端程序集，供编译期工具链与诊断检查识别当前程序集生成的
///     <see cref="ICqrsHandlerRegistry" /> 类型；运行时组合根应直接通过
///     <c>services.AddCqrsHandlers(CqrsRegistration.CreateRegistry())</c> 注册处理器。
/// </remarks>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class CqrsHandlerRegistryAttribute(Type registryType) : Attribute
{
    /// <summary>
    ///     获取承载 CQRS 处理器注册逻辑的注册器类型。
    /// </summary>
    public Type RegistryType { get; } = registryType ?? throw new ArgumentNullException(nameof(registryType));
}
