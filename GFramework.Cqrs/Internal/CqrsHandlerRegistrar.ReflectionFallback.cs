// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Cqrs.Abstractions.Cqrs;

namespace GFramework.Cqrs.Internal;

/// <summary>
///     承载 CQRS 处理器反射回退发现、程序集类型加载与内部元数据缓存类型。
/// </summary>
internal static partial class CqrsHandlerRegistrar
{
    /// <summary>
    ///     获取指定实现类型上所有受支持的 CQRS handler 接口，并缓存筛选与排序结果。
    /// </summary>
    /// <param name="implementationType">要分析的处理器实现类型。</param>
    /// <returns>当前实现类型声明的受支持 handler 接口列表。</returns>
    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    private static IReadOnlyList<Type> GetSupportedHandlerInterfaces(Type implementationType)
    {
        ArgumentNullException.ThrowIfNull(implementationType);

        return SupportedHandlerInterfacesCache.GetOrAdd(
            implementationType,
            ResolveSupportedHandlerInterfaces);
    }

    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    private static IReadOnlyList<Type> ResolveSupportedHandlerInterfaces(Type implementationType)
    {
        return [.. implementationType
            .GetInterfaces()
            .Where(IsSupportedHandlerInterface)
            .OrderBy(GetTypeSortKey, StringComparer.Ordinal)];
    }

    /// <summary>
    ///     根据当前服务集合创建已注册 handler 映射的快速索引，避免 reflection fallback 路径重复线性扫描服务描述符。
    /// </summary>
    /// <param name="services">当前容器的服务描述符集合。</param>
    /// <returns>已存在的 handler 映射集合。</returns>
    private static HashSet<HandlerMapping> CreateRegisteredHandlerMappings(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return [.. services
            .Where(static descriptor => descriptor.ImplementationType is not null)
            .Select(static descriptor => new HandlerMapping(descriptor.ServiceType, descriptor.ImplementationType!))];
    }

    /// <summary>
    ///     根据生成器提供的 fallback 清单或整程序集扫描结果，获取本轮要注册的候选处理器类型。
    /// </summary>
    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    private static IReadOnlyList<Type> GetCandidateHandlerTypes(
        Assembly assembly,
        ILogger logger,
        ReflectionFallbackMetadata? reflectionFallbackMetadata)
    {
        return reflectionFallbackMetadata is { HasExplicitTypes: true }
            ? reflectionFallbackMetadata.Types
            : GetLoadableTypes(assembly, logger);
    }

    /// <summary>
    ///     获取生成注册器要求运行时继续补充反射扫描的 handler 元数据。
    /// </summary>
    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    private static ReflectionFallbackMetadata? GetReflectionFallbackMetadata(
        Assembly assembly,
        ILogger logger)
    {
        var assemblyName = GetAssemblySortKey(assembly);
        var fallbackAttributes = assembly
            .GetCustomAttributes(typeof(CqrsReflectionFallbackAttribute), inherit: false)
            .OfType<CqrsReflectionFallbackAttribute>()
            .ToList();

        if (fallbackAttributes.Count == 0)
            return null;

        var resolvedTypes = new List<Type>();
        AppendDirectFallbackTypes(fallbackAttributes, resolvedTypes, assemblyName, logger);
        AppendNamedFallbackTypes(assembly, fallbackAttributes, resolvedTypes, assemblyName, logger);

        return new ReflectionFallbackMetadata(
            [.. resolvedTypes
                .Distinct()
                .OrderBy(GetTypeSortKey, StringComparer.Ordinal)]);
    }

    /// <summary>
    ///     追加 attribute 里直接携带的 fallback 类型，并过滤掉跨程序集误声明的条目。
    /// </summary>
    /// <param name="fallbackAttributes">当前程序集上的 fallback attribute 集合。</param>
    /// <param name="resolvedTypes">待补充的已解析类型集合。</param>
    /// <param name="assemblyName">当前程序集的稳定名称。</param>
    /// <param name="logger">日志记录器。</param>
    private static void AppendDirectFallbackTypes(
        IReadOnlyList<CqrsReflectionFallbackAttribute> fallbackAttributes,
        List<Type> resolvedTypes,
        string assemblyName,
        ILogger logger)
    {
        foreach (var fallbackType in fallbackAttributes
                     .SelectMany(static attribute => attribute.FallbackHandlerTypes)
                     .Where(static type => type is not null)
                     .Distinct()
                     .OrderBy(GetTypeSortKey, StringComparer.Ordinal))
        {
            if (!string.Equals(
                    GetAssemblySortKey(fallbackType.Assembly),
                    assemblyName,
                    StringComparison.Ordinal))
            {
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
                {
                    logger.LogWarning("Generated CQRS reflection fallback type {FallbackType} was declared on assembly {AssemblyName} but belongs to assembly {ActualAssembly}. Skipping mismatched fallback entry.", fallbackType.FullName, assemblyName, GetAssemblySortKey(fallbackType.Assembly));
                }
                continue;
            }

            resolvedTypes.Add(fallbackType);
        }
    }

    /// <summary>
    ///     追加 attribute 里以类型名声明的 fallback 条目，并保留逐项失败的诊断能力。
    /// </summary>
    /// <param name="assembly">当前待解析的程序集。</param>
    /// <param name="fallbackAttributes">当前程序集上的 fallback attribute 集合。</param>
    /// <param name="resolvedTypes">待补充的已解析类型集合。</param>
    /// <param name="assemblyName">当前程序集的稳定名称。</param>
    /// <param name="logger">日志记录器。</param>
    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    private static void AppendNamedFallbackTypes(
        Assembly assembly,
        IReadOnlyList<CqrsReflectionFallbackAttribute> fallbackAttributes,
        ICollection<Type> resolvedTypes,
        string assemblyName,
        ILogger logger)
    {
        foreach (var typeName in fallbackAttributes
                     .SelectMany(static attribute => attribute.FallbackHandlerTypeNames)
                     .Where(static name => !string.IsNullOrWhiteSpace(name))
                     .Distinct(StringComparer.Ordinal)
                     .Order(StringComparer.Ordinal))
        {
            TryAppendNamedFallbackType(assembly, resolvedTypes, assemblyName, typeName, logger);
        }
    }

    /// <summary>
    ///     解析并追加单个按名称声明的 fallback 类型，同时保留“找不到”与“加载异常”两类不同日志语义。
    /// </summary>
    /// <param name="assembly">当前待解析的程序集。</param>
    /// <param name="resolvedTypes">待补充的已解析类型集合。</param>
    /// <param name="assemblyName">当前程序集的稳定名称。</param>
    /// <param name="typeName">要解析的完整类型名。</param>
    /// <param name="logger">日志记录器。</param>
    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    private static void TryAppendNamedFallbackType(
        Assembly assembly,
        ICollection<Type> resolvedTypes,
        string assemblyName,
        string typeName,
        ILogger logger)
    {
        try
        {
            var type = assembly.GetType(typeName, throwOnError: false, ignoreCase: false);
            if (type is null)
            {
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
                {
                    logger.LogWarning("Generated CQRS reflection fallback type {TypeName} could not be resolved in assembly {AssemblyName}. Skipping targeted fallback entry.", typeName, assemblyName);
                }
                return;
            }

            resolvedTypes.Add(type);
        }
        catch (Exception exception)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Generated CQRS reflection fallback type {TypeName} failed to load in assembly {AssemblyName}: {ErrorMessage}", typeName, assemblyName, exception.Message);
            }
        }
    }

    /// <summary>
    ///     安全获取程序集中的可加载类型，并在部分类型加载失败时保留其余处理器注册能力。
    /// </summary>
    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    private static IReadOnlyList<Type> GetLoadableTypes(Assembly assembly, ILogger logger)
    {
        return LoadableTypesCache.GetOrAdd(
            assembly,
            logger,
            LoadAndSortTypes);
    }

    /// <summary>
    ///     分析并缓存指定程序集上的 generated-registry 与 fallback 元数据。
    /// </summary>
    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    private static AssemblyRegistrationMetadata AnalyzeAssemblyRegistrationMetadata(
        Assembly assembly,
        ILogger logger)
    {
        var registryTypes = assembly
            .GetCustomAttributes(typeof(CqrsHandlerRegistryAttribute), inherit: false)
            .OfType<CqrsHandlerRegistryAttribute>()
            .Select(static attribute => attribute.RegistryType)
            .Where(static type => type is not null)
            .Distinct()
            .OrderBy(GetTypeSortKey, StringComparer.Ordinal)
            .ToArray();

        var reflectionFallbackMetadata = GetReflectionFallbackMetadata(assembly, logger);
        return new AssemblyRegistrationMetadata(registryTypes, reflectionFallbackMetadata);
    }

    /// <summary>
    ///     分析并缓存 registry 类型的可激活性，避免每次注册都重复检查接口实现与构造函数。
    /// </summary>
    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    private static RegistryActivationMetadata AnalyzeRegistryActivation(Type registryType)
    {
        var implementsRegistryContract = typeof(ICqrsHandlerRegistry).IsAssignableFrom(registryType);
        if (!implementsRegistryContract)
            return new RegistryActivationMetadata(implementsRegistryContract: false, registryType.IsAbstract, factory: null);

        if (registryType.IsAbstract)
            return new RegistryActivationMetadata(implementsRegistryContract: true, isAbstract: true, factory: null);

        var constructor = registryType.GetConstructor(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            Type.EmptyTypes,
            modifiers: null);

        return constructor is null
            ? new RegistryActivationMetadata(implementsRegistryContract: true, isAbstract: false, factory: null)
            : new RegistryActivationMetadata(
implementsRegistryContract: true,
isAbstract: false,
                CreateRegistryFactory(constructor));
    }

    /// <summary>Activates metadata only for explicitly selected assembly/type registration paths.</summary>
    /// <param name="constructor">The validated runtime-discovered constructor.</param>
    /// <returns>A cached factory; generated consumers pass an instance and never enter this path.</returns>
    private static Func<ICqrsHandlerRegistry> CreateRegistryFactory(ConstructorInfo constructor) =>
        () => (ICqrsHandlerRegistry)constructor.Invoke(parameters: null);

    /// <summary>
    ///     首次命中未生成 registry 的程序集时加载并排序全部可扫描类型，后续复用缓存结果。
    /// </summary>
    [RequiresUnreferencedCode(ReflectionDiscoveryWarning)]
    private static IReadOnlyList<Type> LoadAndSortTypes(Assembly assembly, ILogger logger)
    {
        try
        {
            return [.. assembly.GetTypes()
                .Where(static type => type is not null)
                .OrderBy(GetTypeSortKey, StringComparer.Ordinal)];
        }
        catch (ReflectionTypeLoadException exception)
        {
            return RecoverLoadableTypes(assembly, exception, logger);
        }
    }

    /// <summary>
    ///     记录部分类型加载失败，并返回仍然可用的类型集合。
    /// </summary>
    private static IReadOnlyList<Type> RecoverLoadableTypes(
        Assembly assembly,
        ReflectionTypeLoadException exception,
        ILogger logger)
    {
        var assemblyName = GetAssemblySortKey(assembly);
        if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
        {
            logger.LogWarning("CQRS handler scan partially failed for assembly {AssemblyName}. Continuing with loadable types.", assemblyName);
        }

        foreach (var loaderException in exception.LoaderExceptions.Where(static ex => ex is not null))
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning))
            {
                logger.LogWarning("Failed to load one or more types while scanning {AssemblyName}: {ErrorMessage}", assemblyName, loaderException!.Message);
            }
        }

        return [.. exception.Types
            .Where(static type => type is not null)
            .Cast<Type>()
            .OrderBy(GetTypeSortKey, StringComparer.Ordinal)];
    }

    /// <summary>
    ///     判断指定类型是否可作为可实例化处理器。
    /// </summary>
    private static bool IsConcreteHandlerType(Type type)
    {
        return type is { IsAbstract: false, IsInterface: false } && !type.ContainsGenericParameters;
    }

    /// <summary>
    ///     判断接口是否为当前运行时支持的 CQRS 处理器接口。
    /// </summary>
    private static bool IsSupportedHandlerInterface(Type type)
    {
        if (!type.IsGenericType)
            return false;

        var definition = type.GetGenericTypeDefinition();
        return definition == typeof(IRequestHandler<,>) ||
               definition == typeof(INotificationHandler<>) ||
               definition == typeof(IStreamRequestHandler<,>);
    }

    /// <summary>
    ///     生成程序集排序键，保证跨运行环境的处理器注册顺序稳定。
    /// </summary>
    private static string GetAssemblySortKey(Assembly assembly)
    {
        return assembly.FullName ?? assembly.GetName().Name ?? assembly.ToString();
    }

    /// <summary>
    ///     生成类型排序键，保证同一程序集内的处理器与接口映射顺序稳定。
    /// </summary>
    private static string GetTypeSortKey(Type type)
    {
        return type.FullName ?? type.Name;
    }

    private readonly record struct HandlerMapping(Type ServiceType, Type ImplementationType);

    private readonly record struct GeneratedRegistrationResult(
        bool UsedGeneratedRegistry,
        bool RequiresReflectionFallback,
        ReflectionFallbackMetadata? ReflectionFallbackMetadata)
    {
        public static GeneratedRegistrationResult NoGeneratedRegistry()
        {
            return new GeneratedRegistrationResult(
                UsedGeneratedRegistry: false,
                RequiresReflectionFallback: false,
                ReflectionFallbackMetadata: null);
        }

        public static GeneratedRegistrationResult FullyHandled()
        {
            return new GeneratedRegistrationResult(
                UsedGeneratedRegistry: true,
                RequiresReflectionFallback: false,
                ReflectionFallbackMetadata: null);
        }

        public static GeneratedRegistrationResult WithReflectionFallback(
            ReflectionFallbackMetadata reflectionFallbackMetadata)
        {
            ArgumentNullException.ThrowIfNull(reflectionFallbackMetadata);

            return new GeneratedRegistrationResult(
                UsedGeneratedRegistry: true,
                RequiresReflectionFallback: true,
                ReflectionFallbackMetadata: reflectionFallbackMetadata);
        }
    }

    /// <summary>
    ///     描述某个程序集在生成注册器之后仍需运行时补扫的 handler 元数据。
    /// </summary>
    /// <remarks>
    ///     该对象把“是否存在精确 fallback 类型列表”与“是否只能回退到整程序集扫描”收敛为同一份内部状态，
    ///     供注册流水线后续阶段统一判断。
    /// </remarks>
    private sealed class ReflectionFallbackMetadata(IReadOnlyList<Type> types)
    {
        /// <summary>
        ///     获取需要通过运行时反射补充注册的 handler 类型集合。
        /// </summary>
        public IReadOnlyList<Type> Types { get; } = types ?? throw new ArgumentNullException(nameof(types));

        /// <summary>
        ///     获取当前是否持有精确的 fallback 类型清单。
        /// </summary>
        public bool HasExplicitTypes => Types.Count > 0;
    }

    /// <summary>
    ///     描述单个程序集在注册阶段提取到的 generated registry 与 reflection fallback 元数据。
    /// </summary>
    private sealed class AssemblyRegistrationMetadata(
        IReadOnlyList<Type> registryTypes,
        ReflectionFallbackMetadata? reflectionFallbackMetadata)
    {
        /// <summary>
        ///     获取程序集上声明的 generated registry 类型集合。
        /// </summary>
        public IReadOnlyList<Type> RegistryTypes
        {
            get;
        } =
            registryTypes ?? throw new ArgumentNullException(nameof(registryTypes));

        /// <summary>
        ///     获取该程序集是否还要求运行时补充 reflection fallback。
        /// </summary>
        public ReflectionFallbackMetadata? ReflectionFallbackMetadata { get; } = reflectionFallbackMetadata;
    }

    /// <summary>
    ///     缓存 generated registry 激活所需的类型判定结果与工厂委托。
    /// </summary>
    /// <remarks>
    ///     该缓存把“是否实现契约”“是否为抽象类型”“是否已构建激活委托”封装为不可变快照，
    ///     避免对同一 registry 类型重复执行反射分析。
    /// </remarks>
    private sealed class RegistryActivationMetadata(
        bool implementsRegistryContract,
        bool isAbstract,
        Func<ICqrsHandlerRegistry>? factory)
    {
        /// <summary>
        ///     获取目标类型是否实现了 <see cref="ICqrsHandlerRegistry" />。
        /// </summary>
        public bool ImplementsRegistryContract { get; } = implementsRegistryContract;

        /// <summary>
        ///     获取目标类型是否为抽象类型。
        /// </summary>
        public bool IsAbstract { get; } = isAbstract;

        /// <summary>
        ///     获取可用于实例化 registry 的工厂委托。
        /// </summary>
        public Func<ICqrsHandlerRegistry>? Factory { get; } = factory;
    }
}
