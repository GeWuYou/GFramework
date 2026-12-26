// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Cqrs.Internal;

/// <summary>
///     Captures an immutable snapshot of DI service lifetimes from the composition root's
///     <see cref="IServiceCollection" /> when the owning <see cref="IServiceProvider" /> resolves this service.
/// </summary>
/// <remarks>
///     <para>
///         Registered via a singleton factory so each <see cref="IServiceProvider" /> built from the same
///         <see cref="IServiceCollection" /> gets its own independent snapshot covering handlers and behaviors
///         registered before or after <c>AddCqrsRuntime()</c> / <c>AddScopedCqrsRuntime()</c>.
///         The <see cref="IServiceCollection" /> reference is never retained by this instance.
///     </para>
///     <para>
///         When no <see cref="CqrsLifetimeRegistry" /> is registered (e.g., direct
///         <c>CqrsRuntimeFactory.CreateRuntime(provider)</c>), callers must fail closed and avoid
///         caching handler or behavior instances.
///     </para>
/// </remarks>
internal sealed class CqrsLifetimeRegistry
{
    private readonly Snapshot _snapshot;

    /// <summary>
    ///     Initializes an immutable lifetime snapshot for the owning service provider.
    /// </summary>
    /// <param name="services">The service collection whose descriptors are snapshotted when the provider resolves this registry.</param>
    /// <param name="dispatcherLifetime">The DI lifetime of the owning CQRS dispatcher.</param>
    public CqrsLifetimeRegistry(IServiceCollection services, ServiceLifetime dispatcherLifetime)
    {
        ArgumentNullException.ThrowIfNull(services);
        _snapshot = Snapshot.Build(services);
        DispatcherLifetime = dispatcherLifetime;
    }

    /// <summary>
    ///     Gets the DI lifetime configured for the owning CQRS dispatcher.
    /// </summary>
    public ServiceLifetime DispatcherLifetime
    {
        get;
    }

    /// <summary>
    ///     Determines whether a single-service lookup (<see cref="IServiceProvider.GetService(Type)" />)
    ///     can be safely cached for the lifetime of the dispatcher.
    /// </summary>
    /// <param name="closedServiceType">The closed handler service type being resolved.</param>
    /// <param name="openGenericServiceType">Optional open-generic definition that may also satisfy the lookup.</param>
    /// <param name="dispatcherLifetime">The lifetime of the dispatcher that would hold the cached instance.</param>
    /// <returns><see langword="true" /> only when the resolved instance cannot outlive its DI lifetime.</returns>
    public bool CanCacheSingleService(
        Type closedServiceType,
        Type? openGenericServiceType,
        ServiceLifetime dispatcherLifetime)
    {
        ArgumentNullException.ThrowIfNull(closedServiceType);

        var snapshot = GetSnapshot();
        if (!snapshot.IsComplete)
            return false;

        var hasClosed = snapshot.TryGet(closedServiceType, out var closedSummary);
        ServiceLifetimeSummary openSummary = default;
        var hasOpen = openGenericServiceType is not null &&
                      snapshot.TryGet(openGenericServiceType, out openSummary);

        if (!hasClosed && !hasOpen)
            return false;

        if (hasClosed && !hasOpen)
            return IsLifetimeCacheable(closedSummary.LastLifetime, dispatcherLifetime);

        if (!hasClosed)
            return IsLifetimeCacheable(openSummary.LastLifetime, dispatcherLifetime);

        // If an open generic descriptor was registered after the closed descriptor, we cannot evaluate
        // generic type constraints from descriptors alone, so require both candidates to be cacheable.
        if (openSummary.LastIndex > closedSummary.LastIndex)
        {
            return IsLifetimeCacheable(closedSummary.LastLifetime, dispatcherLifetime) &&
                   IsLifetimeCacheable(openSummary.LastLifetime, dispatcherLifetime);
        }

        return IsLifetimeCacheable(closedSummary.LastLifetime, dispatcherLifetime);
    }

    /// <summary>
    ///     Determines whether an <see cref="IEnumerable{T}" /> resolution (all matching registrations,
    ///     including open generics) can be safely cached as an instance array for the dispatcher's lifetime.
    /// </summary>
    /// <param name="closedServiceType">The closed service element type (not <see cref="IEnumerable{T}" />).</param>
    /// <param name="openGenericServiceType">Optional open-generic definition (e.g., <c>typeof(IPipelineBehavior&lt;,&gt;)</c>).</param>
    /// <param name="dispatcherLifetime">The lifetime of the dispatcher that would hold the cached array.</param>
    /// <returns><see langword="true" /> when every matching descriptor is cacheable (or zero registrations exist).</returns>
    public bool CanCacheEnumerableService(
        Type closedServiceType,
        Type? openGenericServiceType,
        ServiceLifetime dispatcherLifetime)
    {
        ArgumentNullException.ThrowIfNull(closedServiceType);

        var snapshot = GetSnapshot();
        if (!snapshot.IsComplete)
            return false;

        // Explicit IEnumerable<T> registrations (e.g., factory delegates) bypass individual element
        // descriptors and may carry their own lifetime or return arbitrary instances.
        if (snapshot.HasExplicitEnumerableRegistration(closedServiceType))
            return false;

        if (snapshot.TryGet(closedServiceType, out var closedSummary) &&
            !AreAllLifetimesCacheable(closedSummary, dispatcherLifetime))
        {
            return false;
        }

        if (openGenericServiceType is not null &&
            snapshot.TryGet(openGenericServiceType, out var openSummary) &&
            !AreAllLifetimesCacheable(openSummary, dispatcherLifetime))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    ///     Checks whether any non-keyed descriptor exists for the closed service type or its open-generic definition.
    /// </summary>
    /// <param name="closedServiceType">The closed service element type.</param>
    /// <param name="openGenericServiceType">Optional open-generic definition.</param>
    /// <returns><see langword="true" /> if at least one matching descriptor was registered.</returns>
    public bool HasAnyRegistration(Type closedServiceType, Type? openGenericServiceType)
    {
        ArgumentNullException.ThrowIfNull(closedServiceType);

        var snapshot = GetSnapshot();
        if (!snapshot.IsComplete)
            return true;

        if (snapshot.Contains(closedServiceType) || snapshot.HasExplicitEnumerableRegistration(closedServiceType))
            return true;

        return openGenericServiceType is not null && snapshot.Contains(openGenericServiceType);
    }

    private Snapshot GetSnapshot() => _snapshot;

    private static bool IsLifetimeCacheable(ServiceLifetime serviceLifetime, ServiceLifetime dispatcherLifetime)
    {
        return dispatcherLifetime switch
        {
            ServiceLifetime.Singleton => serviceLifetime == ServiceLifetime.Singleton,
            ServiceLifetime.Scoped => serviceLifetime is ServiceLifetime.Singleton or ServiceLifetime.Scoped,
            _ => false,
        };
    }

    private static bool AreAllLifetimesCacheable(ServiceLifetimeSummary summary, ServiceLifetime dispatcherLifetime)
    {
        return dispatcherLifetime switch
        {
            ServiceLifetime.Singleton => !summary.HasTransient && !summary.HasScoped,
            ServiceLifetime.Scoped => !summary.HasTransient,
            _ => false,
        };
    }

    private readonly struct ServiceLifetimeSummary(
        ServiceLifetime lastLifetime,
        int lastIndex,
        bool hasTransient,
        bool hasScoped)
    {
        public ServiceLifetime LastLifetime { get; } = lastLifetime;

        public int LastIndex { get; } = lastIndex;

        public bool HasTransient { get; } = hasTransient;

        public bool HasScoped { get; } = hasScoped;

        public ServiceLifetimeSummary With(ServiceLifetime lifetime, int index)
        {
            return new ServiceLifetimeSummary(
                lifetime,
                index,
                HasTransient || lifetime == ServiceLifetime.Transient,
                HasScoped || lifetime == ServiceLifetime.Scoped);
        }
    }

    private sealed class Snapshot(
        Dictionary<Type, ServiceLifetimeSummary> entries,
        HashSet<Type>? explicitEnumerableElementTypes,
        bool isComplete)
    {
        private const int MaxCopyAttempts = 4;

        /// <summary>表示因服务集合持续并发修改而回退的不完整快照（fail-closed）。</summary>
        public static Snapshot Incomplete { get; } = new([], explicitEnumerableElementTypes: null, isComplete: false);

        /// <summary>获取该快照是否完整捕获了全部服务描述符。</summary>
        public bool IsComplete { get; } = isComplete;

        /// <summary>判断快照中是否包含指定服务类型的注册摘要。</summary>
        public bool Contains(Type serviceType) => entries.ContainsKey(serviceType);

        /// <summary>判断是否显式注册了 <c>IEnumerable&lt;elementType&gt;</c> 服务，避免运行时调用 <c>MakeGenericType</c>。</summary>
        public bool HasExplicitEnumerableRegistration(Type elementType) =>
            explicitEnumerableElementTypes is not null && explicitEnumerableElementTypes.Contains(elementType);

        /// <summary>尝试获取指定服务类型的注册生命周期摘要。</summary>
        public bool TryGet(Type serviceType, out ServiceLifetimeSummary summary) =>
            entries.TryGetValue(serviceType, out summary);

        /// <summary>从服务集合构建不可变生命周期快照；若并发修改重试耗尽则返回 <see cref="Incomplete" />。</summary>
        public static Snapshot Build(IServiceCollection? services)
        {
            if (services is null)
                return new Snapshot([], explicitEnumerableElementTypes: null, isComplete: true);

            // 使用防御性拷贝重试抵御组合根被并发修改时的竞态；若持续冲突则安全降级为不完整快照（fail-closed）。
            if (!TryCopyDescriptors(services, out var descriptors))
                return Incomplete;

            if (descriptors.Length == 0)
                return new Snapshot([], explicitEnumerableElementTypes: null, isComplete: true);

            var map = new Dictionary<Type, ServiceLifetimeSummary>(descriptors.Length);
            HashSet<Type>? explicitEnumerableElements = null;
            for (var i = 0; i < descriptors.Length; i++)
            {
                var descriptor = descriptors[i];
                if (descriptor is null || descriptor.IsKeyedService)
                    continue;

                var serviceType = descriptor.ServiceType;
                if (serviceType.IsGenericType &&
                    !serviceType.IsGenericTypeDefinition &&
                    serviceType.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                {
                    (explicitEnumerableElements ??= []).Add(serviceType.GetGenericArguments()[0]);
                }

                var lifetime = descriptor.Lifetime;
                if (map.TryGetValue(serviceType, out var existing))
                {
                    map[serviceType] = existing.With(lifetime, i);
                }
                else
                {
                    map[serviceType] = new ServiceLifetimeSummary(
                        lifetime,
                        i,
                        lifetime == ServiceLifetime.Transient,
                        lifetime == ServiceLifetime.Scoped);
                }
            }

            return new Snapshot(map, explicitEnumerableElements, isComplete: true);
        }

        private static bool TryCopyDescriptors(IServiceCollection services, out ServiceDescriptor[] descriptors)
        {
            for (var attempt = 0; attempt < MaxCopyAttempts; attempt++)
            {
                try
                {
                    var expectedCount = services.Count;
                    if (expectedCount == 0)
                    {
                        descriptors = [];
                        return true;
                    }

                    var buffer = new ServiceDescriptor[expectedCount];
                    services.CopyTo(buffer, 0);
                    if (services.Count == expectedCount)
                    {
                        descriptors = buffer;
                        return true;
                    }
                }
                catch (ArgumentException)
                {
                    // IServiceCollection 在 CopyTo 期间扩容或缩容，重试抓取一致快照。
                }
                catch (InvalidOperationException)
                {
                    // IServiceCollection 在并发修改期间抛出集合已变更异常，重试抓取一致快照。
                }
            }

            descriptors = [];
            return false;
        }
    }
}
