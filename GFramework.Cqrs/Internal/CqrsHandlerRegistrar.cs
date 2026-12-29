// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Cqrs.Internal;

/// <summary>
///     通过显式传入的 <see cref="ICqrsHandlerRegistry" /> 注册 CQRS 处理器与编译期生成的 invoker 描述符。
///     该注册流水线完全基于编译期强类型元数据运行，不执行程序集扫描或反射激活。
/// </summary>
internal static partial class CqrsHandlerRegistrar
{
    /// <summary>
    ///     描述 generated invoker descriptor 在 registrar 预热阶段使用的 request/response 类型对键。
    /// </summary>
    /// <param name="RequestType">请求运行时类型。</param>
    /// <param name="ResponseType">响应运行时类型。</param>
    private readonly record struct InvokerDescriptorKey(Type RequestType, Type ResponseType);

    /// <summary>Registers an explicitly created registry without assembly discovery or reflective activation.</summary>
    /// <param name="services">The composition root.</param>
    /// <param name="registry">A consumer-created generated registry instance.</param>
    /// <param name="logger">Registration diagnostics.</param>
    internal static void RegisterGeneratedRegistry(IServiceCollection services, ICqrsHandlerRegistry registry, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(logger);
        RegisterGeneratedRegistries(services, [registry], GetAssemblySortKey(registry.GetType().Assembly), logger);
    }

    /// <summary>
    ///     生成程序集显示键，用于注册期结构化诊断日志。
    /// </summary>
    private static string GetAssemblySortKey(Assembly assembly)
    {
        return assembly.FullName ?? assembly.GetName().Name ?? assembly.ToString();
    }

    /// <summary>
    ///     当 generated registry 同时提供 request invoker 元数据时，把该 provider 注册到当前容器中。
    /// </summary>
    /// <param name="services">目标服务集合。</param>
    /// <param name="registry">当前已激活的 generated registry。</param>
    /// <param name="assemblyName">当前程序集的稳定名称。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="pending">Validated entries held until the entire registry batch succeeds.</param>
    private static void RegisterGeneratedRequestInvokerProvider(
        IServiceCollection services,
        ICqrsHandlerRegistry registry,
        string assemblyName,
        ILogger logger,
        List<CqrsRequestInvokerDescriptorEntry> pending)
    {
        if (registry is not ICqrsRequestInvokerProvider provider)
            return;

        RegisterGeneratedRequestInvokerDescriptors(provider, assemblyName, logger, pending);
        services.AddSingleton(provider);
        if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
        {
            logger.LogDebug("Registered CQRS request invoker provider {ProviderType} for assembly {AssemblyName}.", provider.GetType().FullName, assemblyName);
        }
    }

    /// <summary>
    ///     读取 generated request invoker provider 中当前可见的描述符，并收集等待批量提交。
    /// </summary>
    private static void RegisterGeneratedRequestInvokerDescriptors(
        ICqrsRequestInvokerProvider provider,
        string assemblyName,
        ILogger logger,
        List<CqrsRequestInvokerDescriptorEntry> pending)
    {
        if (provider is not IEnumeratesCqrsRequestInvokerDescriptors descriptorSource)
            return;

        var descriptors = ReadGeneratedRequestDescriptors(descriptorSource, assemblyName, logger);
        if (descriptors == null)
            return;

        var registeredKeys = new HashSet<InvokerDescriptorKey>();
        foreach (var descriptorEntry in descriptors)
        {
            if (descriptorEntry is null)
            {
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
                {
                    logger.LogWarning("Ignoring null generated CQRS request invoker descriptor entry from provider {ProviderType} in assembly {AssemblyName}.", provider.GetType().FullName, assemblyName);
                }
                continue;
            }

            var descriptorKey = new InvokerDescriptorKey(
                descriptorEntry.RequestType,
                descriptorEntry.ResponseType);

            if (!TryValidateEnumeratedRequestInvokerDescriptor(provider, descriptorEntry, assemblyName, logger))
                continue;

            if (!registeredKeys.Add(descriptorKey))
            {
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
                {
                    logger.LogWarning("Ignoring duplicate generated CQRS request invoker descriptor for {RequestType} -> {ResponseType} from provider {ProviderType} in assembly {AssemblyName}.", descriptorEntry.RequestType.FullName, descriptorEntry.ResponseType.FullName, provider.GetType().FullName, assemblyName);
                }
                continue;
            }

            pending.Add(descriptorEntry);
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
            {
                logger.LogDebug("Validated generated CQRS request invoker descriptor for {RequestType} -> {ResponseType} from assembly {AssemblyName}.", descriptorEntry.RequestType.FullName, descriptorEntry.ResponseType.FullName, assemblyName);
            }
        }
    }

    /// <summary>
    ///     当 generated registry 同时提供 stream invoker 元数据时，把该 provider 注册到当前容器中。
    /// </summary>
    private static void RegisterGeneratedStreamInvokerProvider(
        IServiceCollection services,
        ICqrsHandlerRegistry registry,
        string assemblyName,
        ILogger logger,
        List<CqrsStreamInvokerDescriptorEntry> pending)
    {
        if (registry is not ICqrsStreamInvokerProvider provider)
            return;

        RegisterGeneratedStreamInvokerDescriptors(provider, assemblyName, logger, pending);
        services.AddSingleton(provider);
        if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
        {
            logger.LogDebug("Registered CQRS stream invoker provider {ProviderType} for assembly {AssemblyName}.", provider.GetType().FullName, assemblyName);
        }
    }

    /// <summary>
    ///     读取 generated stream invoker provider 中当前可见的描述符，并收集等待批量提交。
    /// </summary>
    private static void RegisterGeneratedStreamInvokerDescriptors(
        ICqrsStreamInvokerProvider provider,
        string assemblyName,
        ILogger logger,
        List<CqrsStreamInvokerDescriptorEntry> pending)
    {
        if (provider is not IEnumeratesCqrsStreamInvokerDescriptors descriptorSource)
            return;

        var descriptors = ReadGeneratedStreamDescriptors(descriptorSource, assemblyName, logger);
        if (descriptors == null)
            return;

        var registeredKeys = new HashSet<InvokerDescriptorKey>();
        foreach (var descriptorEntry in descriptors)
        {
            if (descriptorEntry is null)
            {
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
                {
                    logger.LogWarning("Ignoring null generated CQRS stream invoker descriptor entry from provider {ProviderType} in assembly {AssemblyName}.", provider.GetType().FullName, assemblyName);
                }
                continue;
            }

            var descriptorKey = new InvokerDescriptorKey(
                descriptorEntry.RequestType,
                descriptorEntry.ResponseType);

            if (!TryValidateEnumeratedStreamInvokerDescriptor(provider, descriptorEntry, assemblyName, logger))
                continue;

            if (!registeredKeys.Add(descriptorKey))
            {
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
                {
                    logger.LogWarning("Ignoring duplicate generated CQRS stream invoker descriptor for {RequestType} -> {ResponseType} from provider {ProviderType} in assembly {AssemblyName}.", descriptorEntry.RequestType.FullName, descriptorEntry.ResponseType.FullName, provider.GetType().FullName, assemblyName);
                }
                continue;
            }

            pending.Add(descriptorEntry);
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
            {
                logger.LogDebug("Validated generated CQRS stream invoker descriptor for {RequestType} -> {ResponseType} from assembly {AssemblyName}.", descriptorEntry.RequestType.FullName, descriptorEntry.ResponseType.FullName, assemblyName);
            }
        }
    }

    /// <summary>读取生成请求描述符，并在枚举失败或空结果时记录告警。</summary>
    private static IReadOnlyList<CqrsRequestInvokerDescriptorEntry>? ReadGeneratedRequestDescriptors(
        IEnumeratesCqrsRequestInvokerDescriptors descriptorSource, string assemblyName, ILogger logger)
    {
        IReadOnlyList<CqrsRequestInvokerDescriptorEntry>? descriptors;
        try
        {
            descriptors = descriptorSource.GetDescriptors();
        }
        catch (Exception exception)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Failed to enumerate generated CQRS request invoker descriptors from provider {ProviderType} in assembly {AssemblyName}: {ErrorMessage}", descriptorSource.GetType().FullName, assemblyName, exception.Message);
            }
            return null;
        }

        if (descriptors is null)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Ignoring generated CQRS request invoker descriptors from provider {ProviderType} in assembly {AssemblyName} because GetDescriptors() returned null.", descriptorSource.GetType().FullName, assemblyName);
            }
            return null;
        }

        return descriptors;
    }

    /// <summary>读取生成流式描述符，并在枚举失败或空结果时记录告警。</summary>
    private static IReadOnlyList<CqrsStreamInvokerDescriptorEntry>? ReadGeneratedStreamDescriptors(
        IEnumeratesCqrsStreamInvokerDescriptors descriptorSource, string assemblyName, ILogger logger)
    {
        IReadOnlyList<CqrsStreamInvokerDescriptorEntry>? descriptors;
        try
        {
            descriptors = descriptorSource.GetDescriptors();
        }
        catch (Exception exception)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Failed to enumerate generated CQRS stream invoker descriptors from provider {ProviderType} in assembly {AssemblyName}: {ErrorMessage}", descriptorSource.GetType().FullName, assemblyName, exception.Message);
            }
            return null;
        }

        if (descriptors is null)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Ignoring generated CQRS stream invoker descriptors from provider {ProviderType} in assembly {AssemblyName} because GetDescriptors() returned null.", descriptorSource.GetType().FullName, assemblyName);
            }
            return null;
        }

        return descriptors;
    }

    /// <summary>
    ///     校验 request descriptor 枚举项是否与 provider 的显式查询结果保持一致。
    /// </summary>
    private static bool TryValidateEnumeratedRequestInvokerDescriptor(
        ICqrsRequestInvokerProvider provider,
        CqrsRequestInvokerDescriptorEntry descriptorEntry,
        string assemblyName,
        ILogger logger)
    {
        try
        {
            if (!provider.TryGetDescriptor(
                    descriptorEntry.RequestType,
                    descriptorEntry.ResponseType,
                    out var resolvedDescriptor) ||
                resolvedDescriptor is null)
            {
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
                {
                    logger.LogWarning("Ignoring generated CQRS request invoker descriptor for {RequestType} -> {ResponseType} from provider {ProviderType} in assembly {AssemblyName} because TryGetDescriptor did not return a matching descriptor.", descriptorEntry.RequestType.FullName, descriptorEntry.ResponseType.FullName, provider.GetType().FullName, assemblyName);
                }
                return false;
            }

            if (!resolvedDescriptor.InvokerMethod.Equals(descriptorEntry.Descriptor.InvokerMethod) ||
                resolvedDescriptor.HandlerType != descriptorEntry.Descriptor.HandlerType)
            {
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
                {
                    logger.LogWarning("Ignoring generated CQRS request invoker descriptor for {RequestType} -> {ResponseType} from provider {ProviderType} in assembly {AssemblyName} because the enumerated descriptor does not match TryGetDescriptor.", descriptorEntry.RequestType.FullName, descriptorEntry.ResponseType.FullName, provider.GetType().FullName, assemblyName);
                }
                return false;
            }

            return true;
        }
        catch (Exception exception)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Ignoring generated CQRS request invoker descriptor for {RequestType} -> {ResponseType} from provider {ProviderType} in assembly {AssemblyName} because TryGetDescriptor threw: {ErrorMessage}", descriptorEntry.RequestType.FullName, descriptorEntry.ResponseType.FullName, provider.GetType().FullName, assemblyName, exception.Message);
            }
            return false;
        }
    }

    /// <summary>
    ///     校验 stream descriptor 枚举项是否与 provider 的显式查询结果保持一致。
    /// </summary>
    private static bool TryValidateEnumeratedStreamInvokerDescriptor(
        ICqrsStreamInvokerProvider provider,
        CqrsStreamInvokerDescriptorEntry descriptorEntry,
        string assemblyName,
        ILogger logger)
    {
        try
        {
            if (!provider.TryGetDescriptor(
                    descriptorEntry.RequestType,
                    descriptorEntry.ResponseType,
                    out var resolvedDescriptor) ||
                resolvedDescriptor is null)
            {
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
                {
                    logger.LogWarning("Ignoring generated CQRS stream invoker descriptor for {RequestType} -> {ResponseType} from provider {ProviderType} in assembly {AssemblyName} because TryGetDescriptor did not return a matching descriptor.", descriptorEntry.RequestType.FullName, descriptorEntry.ResponseType.FullName, provider.GetType().FullName, assemblyName);
                }
                return false;
            }

            if (!resolvedDescriptor.InvokerMethod.Equals(descriptorEntry.Descriptor.InvokerMethod) ||
                resolvedDescriptor.HandlerType != descriptorEntry.Descriptor.HandlerType)
            {
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
                {
                    logger.LogWarning("Ignoring generated CQRS stream invoker descriptor for {RequestType} -> {ResponseType} from provider {ProviderType} in assembly {AssemblyName} because the enumerated descriptor does not match TryGetDescriptor.", descriptorEntry.RequestType.FullName, descriptorEntry.ResponseType.FullName, provider.GetType().FullName, assemblyName);
                }
                return false;
            }

            return true;
        }
        catch (Exception exception)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Ignoring generated CQRS stream invoker descriptor for {RequestType} -> {ResponseType} from provider {ProviderType} in assembly {AssemblyName} because TryGetDescriptor threw: {ErrorMessage}", descriptorEntry.RequestType.FullName, descriptorEntry.ResponseType.FullName, provider.GetType().FullName, assemblyName, exception.Message);
            }
            return false;
        }
    }

    /// <summary>
    ///     当 generated registry 同时提供 notification invoker 元数据时，把该 provider 注册到当前容器中。
    /// </summary>
    private static void RegisterGeneratedNotificationInvokerProvider(
        IServiceCollection services,
        ICqrsHandlerRegistry registry,
        string assemblyName,
        ILogger logger,
        List<CqrsNotificationInvokerDescriptorEntry> pending)
    {
        if (registry is not ICqrsNotificationInvokerProvider provider)
            return;

        RegisterGeneratedNotificationInvokerDescriptors(provider, assemblyName, logger, pending);
        services.AddSingleton(provider);
        if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
        {
            logger.LogDebug("Registered CQRS notification invoker provider {ProviderType} for assembly {AssemblyName}.", provider.GetType().FullName, assemblyName);
        }
    }

    private static void RegisterGeneratedNotificationInvokerDescriptors(
        ICqrsNotificationInvokerProvider provider,
        string assemblyName,
        ILogger logger,
        List<CqrsNotificationInvokerDescriptorEntry> pending)
    {
        if (provider is not IEnumeratesCqrsNotificationInvokerDescriptors descriptorSource)
            return;

        var descriptors = ReadGeneratedNotificationDescriptors(descriptorSource, assemblyName, logger);
        if (descriptors is null)
            return;

        var registeredTypes = new HashSet<Type>();
        foreach (var descriptorEntry in descriptors)
        {
            if (descriptorEntry is null)
            {
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
                {
                    logger.LogWarning("Ignoring null generated CQRS notification invoker descriptor entry from provider {ProviderType} in assembly {AssemblyName}.", provider.GetType().FullName, assemblyName);
                }
                continue;
            }

            if (!TryValidateEnumeratedNotificationInvokerDescriptor(provider, descriptorEntry, assemblyName, logger))
                continue;

            if (!registeredTypes.Add(descriptorEntry.NotificationType))
            {
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
                {
                    logger.LogWarning("Ignoring duplicate generated CQRS notification invoker descriptor for {NotificationType} from provider {ProviderType} in assembly {AssemblyName}.", descriptorEntry.NotificationType.FullName, provider.GetType().FullName, assemblyName);
                }
                continue;
            }

            pending.Add(descriptorEntry);
        }
    }

    private static IReadOnlyList<CqrsNotificationInvokerDescriptorEntry>? ReadGeneratedNotificationDescriptors(
        IEnumeratesCqrsNotificationInvokerDescriptors descriptorSource,
        string assemblyName,
        ILogger logger)
    {
        IReadOnlyList<CqrsNotificationInvokerDescriptorEntry>? descriptors;
        try
        {
            descriptors = descriptorSource.GetDescriptors();
        }
        catch (Exception exception)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Failed to enumerate generated CQRS notification invoker descriptors from provider {ProviderType} in assembly {AssemblyName}: {ErrorMessage}", descriptorSource.GetType().FullName, assemblyName, exception.Message);
            }
            return null;
        }

        if (descriptors is null)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Ignoring generated CQRS notification invoker descriptors from provider {ProviderType} in assembly {AssemblyName} because GetDescriptors() returned null.", descriptorSource.GetType().FullName, assemblyName);
            }
            return null;
        }

        return descriptors;
    }

    private static bool TryValidateEnumeratedNotificationInvokerDescriptor(
        ICqrsNotificationInvokerProvider provider,
        CqrsNotificationInvokerDescriptorEntry descriptorEntry,
        string assemblyName,
        ILogger logger)
    {
        try
        {
            if (!provider.TryGetDescriptor(descriptorEntry.NotificationType, out var resolvedDescriptor) ||
                resolvedDescriptor is null)
            {
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
                {
                    logger.LogWarning("Ignoring generated CQRS notification invoker descriptor for {NotificationType} from provider {ProviderType} in assembly {AssemblyName} because TryGetDescriptor did not return a matching descriptor.", descriptorEntry.NotificationType.FullName, provider.GetType().FullName, assemblyName);
                }
                return false;
            }

            if (!resolvedDescriptor.InvokerMethod.Equals(descriptorEntry.Descriptor.InvokerMethod) ||
                resolvedDescriptor.HandlerType != descriptorEntry.Descriptor.HandlerType)
            {
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
                {
                    logger.LogWarning("Ignoring generated CQRS notification invoker descriptor for {NotificationType} from provider {ProviderType} in assembly {AssemblyName} because the enumerated descriptor does not match TryGetDescriptor.", descriptorEntry.NotificationType.FullName, provider.GetType().FullName, assemblyName);
                }
                return false;
            }

            return true;
        }
        catch (Exception exception)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Ignoring generated CQRS notification invoker descriptor for {NotificationType} from provider {ProviderType} in assembly {AssemblyName} because TryGetDescriptor threw: {ErrorMessage}", descriptorEntry.NotificationType.FullName, provider.GetType().FullName, assemblyName, exception.Message);
            }
            return false;
        }
    }
}
