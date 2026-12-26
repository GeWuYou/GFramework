// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0


using System.Diagnostics.CodeAnalysis;
using GFramework.Cqrs.Abstractions.Cqrs;

namespace GFramework.Cqrs.Internal;

/// <summary>
///     在架构初始化期间扫描并注册 CQRS 处理器。
///     运行时会优先尝试使用源码生成的程序集级注册器，以减少冷启动阶段的反射开销；
///     当目标程序集没有生成注册器，或注册器不可用时，再回退到运行时反射扫描。
/// </summary>
internal static partial class CqrsHandlerRegistrar
{
    /// <summary>
    ///     描述 generated invoker descriptor 在 registrar 预热阶段使用的 request/response 类型对键。
    /// </summary>
    /// <param name="RequestType">请求运行时类型。</param>
    /// <param name="ResponseType">响应运行时类型。</param>
    private readonly record struct InvokerDescriptorKey(Type RequestType, Type ResponseType);

    // 卸载安全的进程级缓存：程序集元数据只按弱键复用。
    // 若程序集来自 collectible AssemblyLoadContext，被回收后会重新分析，而不会被静态缓存永久钉住。
    private static readonly WeakKeyCache<Assembly, AssemblyRegistrationMetadata> AssemblyMetadataCache =
        new();

    // 卸载安全的进程级缓存：registry 类型的构造分析可跨容器复用，但不应阻止类型卸载。
    private static readonly WeakKeyCache<Type, RegistryActivationMetadata> RegistryActivationMetadataCache =
        new();

    // 卸载安全的进程级缓存：可加载类型列表只在程序集存活期间保留；
    // 若程序集卸载，后续重新加载后的首次注册会重新执行 GetTypes()/恢复逻辑。
    private static readonly WeakKeyCache<Assembly, IReadOnlyList<Type>> LoadableTypesCache =
        new();

    // 卸载安全的进程级缓存：同一 handler 类型跨容器重复注册时，
    // 复用已筛选且排序好的 supported handler interface 列表，避免重复执行 GetInterfaces()。
    private static readonly WeakKeyCache<Type, IReadOnlyList<Type>> SupportedHandlerInterfacesCache =
        new();

    private const string ReflectionDiscoveryWarning =
        "Assembly-based CQRS handler discovery scans types reflectively. Prefer AddCqrsHandlers(ICqrsHandlerRegistry) for trimmed and NativeAOT applications.";

    /// <summary>
    ///     扫描指定程序集并注册所有 CQRS 请求/通知/流式处理器。
    /// </summary>
    /// <param name="services">目标容器。</param>
    /// <param name="assemblies">要扫描的程序集集合。</param>
    /// <param name="logger">日志记录器。</param>
    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    public static void RegisterHandlers(
        IServiceCollection services,
        IEnumerable<Assembly> assemblies,
        ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assemblies);
        ArgumentNullException.ThrowIfNull(logger);

        foreach (var assembly in assemblies
                     .Where(static assembly => assembly is not null)
                     .Distinct()
                     .OrderBy(GetAssemblySortKey, StringComparer.Ordinal))
        {
            var generatedRegistrationResult =
                TryRegisterGeneratedHandlers(services, assembly, logger);
            if (generatedRegistrationResult is { UsedGeneratedRegistry: true, RequiresReflectionFallback: false })
                continue;

            RegisterAssemblyHandlers(
                services,
                assembly,
                logger,
                generatedRegistrationResult.ReflectionFallbackMetadata);
        }
    }

    /// <summary>
    ///     直接激活并注册单个 generated registry，避免调用方为了只接入一个 benchmark registry
    ///     而额外扫描同一程序集里的其他 registry / handler。
    /// </summary>
    /// <param name="services">承载 generated registry 注册结果的目标容器。</param>
    /// <param name="registryType">要直接激活的 generated registry 类型。</param>
    /// <param name="logger">当前注册过程使用的日志记录器。</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="services" />、<paramref name="registryType" /> 或 <paramref name="logger" /> 为 <see langword="null" />。
    /// </exception>
    /// <exception cref="InvalidOperationException">指定 registry 类型不满足 generated registry 运行时契约。</exception>
    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    internal static void RegisterGeneratedRegistry(
        IServiceCollection services,
        Type registryType,
        ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(registryType);
        ArgumentNullException.ThrowIfNull(logger);

        var assemblyName = GetAssemblySortKey(registryType.Assembly);
        if (!TryCreateGeneratedRegistry(registryType, assemblyName, logger, out var registry))
        {
            throw new InvalidOperationException(
                $"Unable to activate generated CQRS handler registry {registryType.FullName} in assembly {assemblyName}.");
        }

        RegisterGeneratedRegistries(services, [registry], assemblyName, logger);
    }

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
    ///     优先使用程序集级源码生成注册器完成 CQRS 映射注册。
    /// </summary>
    /// <param name="services">目标服务集合。</param>
    /// <param name="assembly">当前要处理的程序集。</param>
    /// <param name="logger">日志记录器。</param>
    /// <returns>生成注册器的使用结果。</returns>
    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    private static GeneratedRegistrationResult TryRegisterGeneratedHandlers(
        IServiceCollection services,
        Assembly assembly,
        ILogger logger)
    {
        var assemblyName = GetAssemblySortKey(assembly);

        try
        {
            var assemblyMetadata = AssemblyMetadataCache.GetOrAdd(
                assembly,
                logger,
                AnalyzeAssemblyRegistrationMetadata);
            var registryTypes = assemblyMetadata.RegistryTypes;

            if (registryTypes.Count == 0)
                return GeneratedRegistrationResult.NoGeneratedRegistry();

            if (!TryCreateGeneratedRegistries(registryTypes, assemblyName, logger, out var registries))
                return GeneratedRegistrationResult.NoGeneratedRegistry();

            RegisterGeneratedRegistries(services, registries, assemblyName, logger);
            return BuildGeneratedRegistrationResult(
                assemblyMetadata.ReflectionFallbackMetadata,
                assemblyName,
                logger);
        }
        catch (Exception exception)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Generated CQRS handler registry discovery failed for assembly {AssemblyName}. Falling back to reflection scan.", assemblyName);
            }
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Failed to use generated CQRS handler registry for assembly {AssemblyName}: {ErrorMessage}", assemblyName, exception.Message);
            }
            return GeneratedRegistrationResult.NoGeneratedRegistry();
        }
    }

    /// <summary>
    ///     注册单个程序集里的所有 CQRS 处理器映射。
    /// </summary>
    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    private static void RegisterAssemblyHandlers(
        IServiceCollection services,
        Assembly assembly,
        ILogger logger,
        ReflectionFallbackMetadata? reflectionFallbackMetadata)
    {
        var registeredMappings = CreateRegisteredHandlerMappings(services);
        var assemblyLifetime = ResolveHandlerLifetime(
            assembly.GetCustomAttributes(typeof(CqrsHandlerLifetimeAttribute), inherit: false)
                .OfType<CqrsHandlerLifetimeAttribute>()
                .FirstOrDefault());
        foreach (var implementationType in GetCandidateHandlerTypes(assembly, logger, reflectionFallbackMetadata)
                     .Where(IsConcreteHandlerType))
        {
            var handlerInterfaces = GetSupportedHandlerInterfaces(implementationType);

            if (handlerInterfaces.Count == 0)
                continue;

            var implementationLifetime = ResolveHandlerLifetime(
                implementationType.GetCustomAttribute<CqrsHandlerLifetimeAttribute>(inherit: false),
                assemblyLifetime);

            foreach (var handlerInterface in handlerInterfaces)
            {
                if (!registeredMappings.Add(new HandlerMapping(handlerInterface, implementationType)))
                {
                    if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
                    {
                        logger.LogDebug("Skipping duplicate CQRS handler {ImplementationType} as {HandlerInterface}.", implementationType.FullName, handlerInterface.FullName);
                    }
                    continue;
                }

                // Class-level [CqrsHandlerLifetime] overrides assembly-level; default remains Transient
                // to preserve historical isolation semantics for handlers with mutable state.
                services.Add(ServiceDescriptor.Describe(handlerInterface, implementationType, implementationLifetime));
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
                {
                    logger.LogDebug("Registered CQRS handler {ImplementationType} as {HandlerInterface}.", implementationType.FullName, handlerInterface.FullName);
                }
            }
        }
    }

    private static ServiceLifetime ResolveHandlerLifetime(
        CqrsHandlerLifetimeAttribute? attribute,
        ServiceLifetime fallback = ServiceLifetime.Transient)
    {
        if (attribute is null)
            return fallback;

        return attribute.Lifetime switch
        {
            CqrsHandlerLifetime.Scoped => ServiceLifetime.Scoped,
            CqrsHandlerLifetime.Singleton => ServiceLifetime.Singleton,
            _ => ServiceLifetime.Transient,
        };
    }

    /// <summary>
    ///     激活当前程序集声明的所有 generated registry；若任一 registry 不满足运行时契约，则整批回退到反射扫描。
    /// </summary>
    /// <param name="registryTypes">程序集声明的 generated registry 类型列表。</param>
    /// <param name="assemblyName">用于诊断的程序集稳定名称。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="registries">成功激活后的 registry 实例。</param>
    /// <returns>当全部 registry 都可安全激活时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    private static bool TryCreateGeneratedRegistries(
        IReadOnlyList<Type> registryTypes,
        string assemblyName,
        ILogger logger,
        out IReadOnlyList<ICqrsHandlerRegistry> registries)
    {
        var activatedRegistries = new List<ICqrsHandlerRegistry>(registryTypes.Count);
        foreach (var registryType in registryTypes)
        {
            if (!TryCreateGeneratedRegistry(registryType, assemblyName, logger, out var registry))
            {
                registries = [];
                return false;
            }

            activatedRegistries.Add(registry);
        }

        registries = activatedRegistries;
        return true;
    }

    /// <summary>
    ///     激活单个 generated registry，并在契约不满足时输出与原先完全一致的回退诊断。
    /// </summary>
    /// <param name="registryType">要分析的 generated registry 类型。</param>
    /// <param name="assemblyName">当前程序集的稳定名称。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="registry">激活成功后的 registry 实例。</param>
    /// <returns>当 registry 可安全使用时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    private static bool TryCreateGeneratedRegistry(
        Type registryType,
        string assemblyName,
        ILogger logger,
        [NotNullWhen(true)] out ICqrsHandlerRegistry? registry)
    {
        var activationMetadata = RegistryActivationMetadataCache.GetOrAdd(
            registryType,
            AnalyzeRegistryActivation);

        if (!activationMetadata.ImplementsRegistryContract)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Ignoring generated CQRS handler registry {RegistryType} in assembly {AssemblyName} because it does not implement {RegistryContract}.", registryType.FullName, assemblyName, typeof(ICqrsHandlerRegistry).FullName);
            }
            registry = null;
            return false;
        }

        if (activationMetadata.IsAbstract)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Ignoring generated CQRS handler registry {RegistryType} in assembly {AssemblyName} because it is abstract.", registryType.FullName, assemblyName);
            }
            registry = null;
            return false;
        }

        if (activationMetadata.Factory is null)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Ignoring generated CQRS handler registry {RegistryType} in assembly {AssemblyName} because it does not expose an accessible parameterless constructor.", registryType.FullName, assemblyName);
            }
            registry = null;
            return false;
        }

        registry = activationMetadata.Factory();
        return true;
    }

    /// <summary>
    ///     当 generated registry 同时提供 request invoker 元数据时，把该 provider 注册到当前容器中。
    /// </summary>
    /// <param name="services">目标服务集合。</param>
    /// <param name="registry">当前已激活的 generated registry。</param>
    /// <param name="assemblyName">当前程序集的稳定名称。</param>
    /// <param name="logger">日志记录器。</param>
    /// <remarks>
    ///     provider 作为 registry 的附加能力注册到容器后，dispatcher 才能在首次请求分发时优先消费编译期生成的 invoker 元数据。
    ///     若 registry 不实现该契约，则保持现有纯反射 request binding 创建语义。
    /// </remarks>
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
    ///     读取 generated request invoker provider 中当前可见的描述符，并写入 dispatcher 的进程级弱缓存。
    /// </summary>
    /// <param name="provider">当前已激活的 request invoker provider。</param>
    /// <param name="assemblyName">当前程序集的稳定名称。</param>
    /// <param name="logger">日志记录器。</param>
    /// <remarks>
    ///     运行时当前只要求 provider 暴露可枚举的描述符集合，而不是在 dispatcher 首次命中时再回调容器。
    ///     这样 request dispatch binding 的静态缓存创建仍然只依赖类型键，不需要依赖具体容器实例。
    /// </remarks>
    /// <param name="pending">Validated entries held until the entire registry batch succeeds.</param>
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
    /// <param name="services">目标服务集合。</param>
    /// <param name="registry">当前已激活的 generated registry。</param>
    /// <param name="assemblyName">当前程序集的稳定名称。</param>
    /// <param name="logger">日志记录器。</param>
    /// <remarks>
    ///     provider 作为 registry 的附加能力注册到容器后，dispatcher 才能在首次建流时优先消费编译期生成的 invoker 元数据。
    ///     若 registry 不实现该契约，则保持现有纯反射 stream binding 创建语义。
    /// </remarks>
    /// <param name="pending">Validated entries held until the entire registry batch succeeds.</param>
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
    ///     读取 generated stream invoker provider 中当前可见的描述符，并写入 dispatcher 的进程级弱缓存。
    /// </summary>
    /// <param name="provider">当前已激活的 stream invoker provider。</param>
    /// <param name="assemblyName">当前程序集的稳定名称。</param>
    /// <param name="logger">日志记录器。</param>
    /// <remarks>
    ///     运行时当前只要求 provider 暴露可枚举的描述符集合，而不是在 dispatcher 首次命中时再回调容器。
    ///     这样 stream dispatch binding 的静态缓存创建仍然只依赖类型键，不需要依赖具体容器实例。
    /// </remarks>
    /// <param name="pending">Validated entries held until the entire registry batch succeeds.</param>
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

    /// <summary>读取生成描述符，并将枚举失败或空结果保留为明确的反射回退诊断。</summary>
    /// <param name="descriptorSource">已经确认支持枚举的 provider。</param>
    /// <param name="assemblyName">当前程序集名称。</param>
    /// <param name="logger">保留既有日志字段和级别的记录器。</param>
    /// <returns>可见描述符；不能安全枚举时返回 null。</returns>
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
                logger.LogWarning("Failed to enumerate generated CQRS request invoker descriptors from provider {ProviderType} in assembly {AssemblyName}. Falling back to runtime reflection for request invokers: {ErrorMessage}", descriptorSource.GetType().FullName, assemblyName, exception.Message);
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

    /// <summary>读取生成描述符，并将枚举失败或空结果保留为明确的反射回退诊断。</summary>
    /// <param name="descriptorSource">已经确认支持枚举的 provider。</param>
    /// <param name="assemblyName">当前程序集名称。</param>
    /// <param name="logger">保留既有日志字段和级别的记录器。</param>
    /// <returns>可见描述符；不能安全枚举时返回 null。</returns>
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
                logger.LogWarning("Failed to enumerate generated CQRS stream invoker descriptors from provider {ProviderType} in assembly {AssemblyName}. Falling back to runtime reflection for stream invokers: {ErrorMessage}", descriptorSource.GetType().FullName, assemblyName, exception.Message);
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
    /// <param name="provider">当前正在预热的 request invoker provider。</param>
    /// <param name="descriptorEntry">当前枚举到的描述符条目。</param>
    /// <param name="assemblyName">当前程序集的稳定名称。</param>
    /// <param name="logger">日志记录器。</param>
    /// <returns>当该枚举项可安全写入 dispatcher 缓存时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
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
    /// <param name="provider">当前正在预热的 stream invoker provider。</param>
    /// <param name="descriptorEntry">当前枚举到的描述符条目。</param>
    /// <param name="assemblyName">当前程序集的稳定名称。</param>
    /// <param name="logger">日志记录器。</param>
    /// <returns>当该枚举项可安全写入 dispatcher 缓存时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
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
                logger.LogWarning("Failed to enumerate generated CQRS notification invoker descriptors from provider {ProviderType} in assembly {AssemblyName}. Falling back to runtime reflection for notification invokers: {ErrorMessage}", descriptorSource.GetType().FullName, assemblyName, exception.Message);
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

    /// <summary>
    ///     将 generated registry 的 fallback 元数据转换为统一的注册结果，并记录下一阶段是定向补扫还是整程序集扫描。
    /// </summary>
    /// <param name="reflectionFallbackMetadata">生成注册器声明的反射补扫元数据。</param>
    /// <param name="assemblyName">当前程序集的稳定名称。</param>
    /// <param name="logger">日志记录器。</param>
    /// <returns>描述 generated registry 是否已完全处理当前程序集的结果对象。</returns>
    private static GeneratedRegistrationResult BuildGeneratedRegistrationResult(
        ReflectionFallbackMetadata? reflectionFallbackMetadata,
        string assemblyName,
        ILogger logger)
    {
        if (reflectionFallbackMetadata is null)
            return GeneratedRegistrationResult.FullyHandled();

        if (reflectionFallbackMetadata.HasExplicitTypes)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
            {
                logger.LogDebug("Generated CQRS registry for assembly {AssemblyName} requested targeted reflection fallback for {HandlerCount} unsupported handler type(s).", assemblyName, reflectionFallbackMetadata.Types.Count);
            }
        }
        else
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
            {
                logger.LogDebug("Generated CQRS registry for assembly {AssemblyName} requested full reflection fallback for unsupported handlers.", assemblyName);
            }
        }

        return GeneratedRegistrationResult.WithReflectionFallback(reflectionFallbackMetadata);
    }
}
