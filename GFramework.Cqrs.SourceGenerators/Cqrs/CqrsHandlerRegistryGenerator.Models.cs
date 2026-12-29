// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Cqrs.SourceGenerators.Cqrs;

/// <summary>
///     为当前编译程序集生成零反射 CQRS 处理器注册器的数据模型定义。
/// </summary>
public sealed partial class CqrsHandlerRegistryGenerator
{
    private readonly record struct RequestInvokerRegistrationSpec(
        string RequestTypeDisplayName,
        string ResponseTypeDisplayName,
        bool IsPubliclyAccessible = false,
        bool IsSealed = false,
        bool IsValueType = false);

    private readonly record struct StreamInvokerRegistrationSpec(
        string RequestTypeDisplayName,
        string ResponseTypeDisplayName,
        bool IsPubliclyAccessible = false,
        bool IsSealed = false,
        bool IsValueType = false);

    private readonly record struct NotificationInvokerRegistrationSpec(
        string NotificationTypeDisplayName,
        bool IsPubliclyAccessible = false,
        bool IsSealed = false,
        bool IsValueType = false);

    private readonly record struct HandlerRegistrationSpec(
        string HandlerInterfaceDisplayName,
        string ImplementationTypeDisplayName,
        string HandlerInterfaceLogName,
        string ImplementationLogName,
        RequestInvokerRegistrationSpec? RequestInvokerRegistration,
        StreamInvokerRegistrationSpec? StreamInvokerRegistration,
        NotificationInvokerRegistrationSpec? NotificationInvokerRegistration = null);

    private readonly record struct GeneratedRegistrySourceShape(
        bool SupportsRequestInvokerProvider,
        ImmutableArray<RequestInvokerEmissionSpec> RequestInvokerEmissions,
        bool SupportsStreamInvokerProvider,
        ImmutableArray<StreamInvokerEmissionSpec> StreamInvokerEmissions,
        bool SupportsNotificationInvokerProvider,
        ImmutableArray<NotificationInvokerEmissionSpec> NotificationInvokerEmissions,
        bool SupportsDirectNotificationInvokerFactory = false)
    {
        /// <summary>指示是否应发射请求调用描述符提供者成员。</summary>
        public bool HasRequestInvokerProvider => SupportsRequestInvokerProvider && !RequestInvokerEmissions.IsDefaultOrEmpty;

        /// <summary>指示是否应发射流式调用描述符提供者成员。</summary>
        public bool HasStreamInvokerProvider => SupportsStreamInvokerProvider && !StreamInvokerEmissions.IsDefaultOrEmpty;

        /// <summary>指示是否应发射通知调用描述符提供者成员。</summary>
        public bool HasNotificationInvokerProvider =>
            SupportsNotificationInvokerProvider && !NotificationInvokerEmissions.IsDefaultOrEmpty;
    }

    private readonly record struct RequestInvokerEmissionSpec(
        string RequestTypeDisplayName,
        string ResponseTypeDisplayName,
        string HandlerInterfaceDisplayName,
        int MethodIndex);

    private readonly record struct StreamInvokerEmissionSpec(
        string RequestTypeDisplayName,
        string ResponseTypeDisplayName,
        string HandlerInterfaceDisplayName,
        int MethodIndex);

    private readonly record struct NotificationInvokerEmissionSpec(
        string NotificationTypeDisplayName,
        string HandlerInterfaceDisplayName,
        int MethodIndex);

    private readonly record struct ImplementationRegistrationSpec(
        string ImplementationTypeDisplayName,
        string ImplementationLogName,
        ImmutableArray<HandlerRegistrationSpec> DirectRegistrations,
        string? UnsupportedHandlerTypeMetadataName,
        int? ExplicitLifetime);

    private readonly struct HandlerCandidateAnalysis(
        string implementationTypeDisplayName,
        string implementationLogName,
        ImmutableArray<CqrsHandlerRegistryGenerator.HandlerRegistrationSpec> registrations,
        string? unsupportedHandlerTypeMetadataName,
        int? explicitLifetime) : IEquatable<HandlerCandidateAnalysis>
    {
        /// <summary>获取处理器实现类型的全局限定显示名。</summary>
        public string ImplementationTypeDisplayName { get; } = implementationTypeDisplayName;

        /// <summary>获取处理器实现类型的日志显示名。</summary>
        public string ImplementationLogName { get; } = implementationLogName;

        /// <summary>获取可直接静态注册的处理器接口集合。</summary>
        public ImmutableArray<HandlerRegistrationSpec> Registrations { get; } = registrations;

        /// <summary>当该处理器无法静态表示时，获取其元数据名称以用于 <c>GF_Cqrs_001</c> 诊断。</summary>
        public string? UnsupportedHandlerTypeMetadataName { get; } = unsupportedHandlerTypeMetadataName;

        /// <summary>获取处理器类上显式声明的生命周期枚举值。</summary>
        public int? ExplicitLifetime { get; } = explicitLifetime;

        /// <inheritdoc />
        public bool Equals(HandlerCandidateAnalysis other)
        {
            if (ExplicitLifetime != other.ExplicitLifetime ||
                !string.Equals(ImplementationTypeDisplayName, other.ImplementationTypeDisplayName,
                    StringComparison.Ordinal) ||
                !string.Equals(ImplementationLogName, other.ImplementationLogName, StringComparison.Ordinal) ||
                !string.Equals(
                    UnsupportedHandlerTypeMetadataName,
                    other.UnsupportedHandlerTypeMetadataName,
                    StringComparison.Ordinal) ||
                Registrations.Length != other.Registrations.Length)
            {
                return false;
            }

            for (var index = 0; index < Registrations.Length; index++)
            {
                if (!Registrations[index].Equals(other.Registrations[index]))
                    return false;
            }

            return true;
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            return obj is HandlerCandidateAnalysis other && Equals(other);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            unchecked
            {
                var hashCode = StringComparer.Ordinal.GetHashCode(ImplementationTypeDisplayName);
                hashCode = (hashCode * 397) ^ StringComparer.Ordinal.GetHashCode(ImplementationLogName);
                hashCode = (hashCode * 397) ^ (ExplicitLifetime ?? -1);
                hashCode = (hashCode * 397) ^
                           (UnsupportedHandlerTypeMetadataName is null
                               ? 0
                               : StringComparer.Ordinal.GetHashCode(UnsupportedHandlerTypeMetadataName));
                foreach (var registration in Registrations)
                {
                    hashCode = (hashCode * 397) ^ registration.GetHashCode();
                }

                return hashCode;
            }
        }
    }

    private readonly record struct GenerationEnvironment(
        bool GenerationEnabled,
        bool SupportsRequestInvokerProvider,
        bool SupportsStreamInvokerProvider,
        bool SupportsNotificationInvokerProvider,
        bool TypedInvokerFactoriesAvailable,
        int AssemblyHandlerLifetime,
        bool GenerateMediator,
        string MediatorTypeName,
        string MediatorNamespace,
        bool SupportsDirectDispatchRuntime = false,
        bool SupportsDirectNotificationInvokerFactory = false);
}
